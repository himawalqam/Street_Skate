using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private bool trackControls;
        [SerializeField] private bool railSchoolMotion;
        [SerializeField] private CircleCollider2D railSchoolGroundHull;
        [SerializeField] private Vector2 trackBoardOffset;
        [SerializeField] private RooftopWallTrack[] wallTracks = Array.Empty<RooftopWallTrack>();

        private const float LandingLookAheadTime = 0.1f;
        private const float LandingLookAheadDistance = 1.35f;
        private const float DeckProbeDistance = 0.095f;
        private const float RailSchoolDeckProbeDistance = 0.055f;
        private float railSchoolBrake;
        private bool fallingFromRail;

        private Collider2D SupportHull
        {
            get
            {
                if (loopHull != null && loopHull.enabled) return loopHull;
                if (railSchoolGroundHull != null && railSchoolGroundHull.enabled) return railSchoolGroundHull;
                return footprint;
            }
        }

        private bool ReadNoseLift()
        {
            return touchLeft || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        }

        private void ResetTrackMotion()
        {
            fallingFromRail = false;
            if (!trackControls) return;

            ResetLoop();
            body.freezeRotation = false;
            body.rotation = 0f;
            body.angularVelocity = 0f;
        }

        private void SetRailSchoolGroundHull(bool active)
        {
            if (railSchoolGroundHull == null || railSchoolGroundHull.enabled == active) return;

            railSchoolGroundHull.enabled = active;
            footprint.enabled = !active && (loopHull == null || !loopHull.enabled);
            ConfigureBody();
        }

        private bool FindRailSchoolDeck(int contactCount, float step, out Vector2 normal)
        {
            normal = Vector2.up;
            float bestUp = 0.6f;
            bool foundContact = false;
            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal.y <= bestUp || Array.IndexOf(rails, contact.collider) >= 0) continue;

                bestUp = contact.normal.y;
                normal = contact.normal;
                foundContact = true;
            }

            if (foundContact) return true;

            Vector2 probeDirection = Vector2.down;
            float probeDistance = RailSchoolDeckProbeDistance;
            if (footprint.enabled && !wasGrounded && (jump.LaunchedOllie || fallingFromRail) &&
                !IsSomersaultPose && body.velocity.y < -4f)
            {
                // Detect roof contact this step before switching from the air hull to the rolling hull.
                Vector2 travel = (body.velocity + Physics2D.gravity * body.gravityScale * step) * step;
                probeDirection = travel.normalized;
                probeDistance = travel.magnitude;
            }

            int count = SupportHull.Cast(probeDirection, groundFilter, groundHits, probeDistance);
            float closest = probeDistance;
            bool wasRolling = wasGrounded && railSchoolGroundHull != null && railSchoolGroundHull.enabled;
            for (int index = 0; index < count; index++)
            {
                RaycastHit2D hit = groundHits[index];
                // Keep support through resting contact loss, but reject overlap normals on arrival.
                if (hit.distance >= closest || hit.normal.y < 0.6f ||
                    (hit.distance <= 0f && !wasRolling) ||
                    Array.IndexOf(rails, hit.collider) >= 0) continue;

                closest = hit.distance;
                normal = hit.normal;
            }

            return closest < probeDistance;
        }

        /// <summary>
        /// v7 全关统一地面速度模型（原 02 关专用 RailSchoolGroundSpeed）。
        /// 刹车有起刹延迟、滑行阻力随速度平方增长、推蹬是「起步猛 / 巡航收力」的 S 曲线，
        /// </summary>
        private float GroundSpeedAlongSurface(float speed, float step, bool carryLoopSpeed)
        {
            // 刹车/转向：速度越高刹车力越大，低速时仍能干净停住
            if (railSchoolBrake > 0f)
            {
                float deceleration = Mathf.Lerp(brakeLow, brakeHigh, Mathf.InverseLerp(0f, 4f, Mathf.Abs(speed)));
                if (CurrentSurface == RooftopSurface.Ice) deceleration *= 0.52f;
                return Mathf.MoveTowards(speed, 0f, deceleration * railSchoolBrake * step);
            }

            if (IsGrinding)
            {
                return Mathf.MoveTowards(speed, 0f, grindDrag * step);
            }

            // 滑行（无推蹬）：基础阻力 + 速度平方阻力（高速自然减速更明显）
            if (driveDirection == 0)
            {
                float drag = coastDragBase + speed * speed * (coastDragQuad + rollingAirDrag);
                drag *= crouching ? coastDragCrouchMult : 1f;
                if (CurrentSurface == RooftopSurface.Water) drag += 2.2f;
                if (CurrentSurface == RooftopSurface.Ice) drag *= 0.8f;
                return Mathf.MoveTowards(speed, 0f, drag * step);
            }

            if (CurrentSurface == RooftopSurface.Water && speed > TopSpeed * 0.89f)
                return Mathf.MoveTowards(speed, TopSpeed * 0.89f, 3.2f * step);

            // 超速：下蹲俯冲保住更多动量，站立则平稳回落到巡航速度；
            // 圆环助跑带需要额外速度，此时不抹平动量。
            if (speed > TopSpeed)
            {
                if (carryLoopSpeed) return speed;
                float drag = crouching ? tuckDrag : momentumDrag;
                return Mathf.MoveTowards(speed, TopSpeed, drag * step);
            }

            // 推蹬加速：S 曲线——起步猛，接近巡航时收力
            float t = Mathf.Clamp01(speed / TopSpeed);
            float push = Mathf.Lerp(pushLaunchAccel, pushCruiseAccel, t * t);
            float cap = CurrentSurface == RooftopSurface.Water ? TopSpeed * 0.89f : TopSpeed;
            return Mathf.MoveTowards(speed, cap, push * step);
        }

        private void AssistUphill(ref Vector2 velocity, Vector2 normal, int contactCount)
        {
            if (uphillAssist <= 0f || driveDirection == 0 || braking || railSchoolBrake > 0f ||
                normal.x * driveDirection >= -0.01f || velocity.x * driveDirection <= 0f) return;

            Vector2 tangent = new Vector2(normal.y, -normal.x);
            float cap = CurrentSurface == RooftopSurface.Water ? TopSpeed * 0.89f : TopSpeed;
            float carriedSpeed = Mathf.Clamp(approachVelocity.x * driveDirection, 0f, cap);
            float speed = Vector2.Dot(velocity, tangent) * normal.y * driveDirection;
            // 保住坡折前的水平动量。原有推蹬仍负责从低速加速。
            float missingSpeed = Mathf.Max(0f, carriedSpeed - speed);
            velocity += tangent * (missingSpeed * uphillAssist * driveDirection / normal.y);
            // 用切向力抵消本次物理步的坡面重力，保留正常的法向压力。
            // 探针单独命中时可能仍在空中，只有真实承重接触才能抵消重力。
            for (int index = 0; index < contactCount; index++)
            {
                if (Vector2.Dot(contacts[index].normal, normal) < 0.98f) continue;

                Vector2 gravity = Physics2D.gravity * body.gravityScale;
                body.AddForce(tangent * (-Vector2.Dot(gravity, tangent) * uphillAssist * body.mass));
                break;
            }
        }

        private float LandingSlope()
        {
            Vector2 velocity = body.velocity;
            if (velocity.y >= -1f) return 0f;

            float distance = Mathf.Min(velocity.magnitude * LandingLookAheadTime, LandingLookAheadDistance);
            int count = SupportHull.Cast(velocity.normalized, groundFilter, groundHits, distance);
            float closest = distance;
            float slope = 0f;
            for (int index = 0; index < count; index++)
            {
                RaycastHit2D hit = groundHits[index];
                if (hit.distance <= 0f || hit.distance >= closest || hit.normal.y < 0.65f ||
                    Vector2.Dot(velocity, hit.normal) >= 0f || hit.point.y > TrackPosition.y) continue;

                closest = hit.distance;
                slope = Mathf.Atan2(-hit.normal.x, hit.normal.y) * Mathf.Rad2Deg;
            }

            // Prepare for the slope while airborne without changing the trajectory or snapping to it.
            return slope * (1f - closest / distance);
        }

        private void AlignBoard(float angle, float angularSpeed = 0f, bool grounded = false)
        {
            float error = Mathf.DeltaAngle(body.rotation, angle);
            // A hard landing can put the rider on the side of the box, where gravity opposes recovery.
            float limit = grounded ? 9800f : 2600f;
            float stiffness = grounded ? 245f : 155f;
            float acceleration = Mathf.Clamp(error * stiffness + (angularSpeed - body.angularVelocity) * 22f, -limit, limit);
            body.AddTorque(acceleration * Mathf.Deg2Rad * body.inertia);
        }

        private RooftopWallTrack FindWallTrack()
        {
            float x = body.position.x;
            foreach (RooftopWallTrack track in wallTracks)
            {
                if (track.Contains(x)) return track;
            }

            return null;
        }
    }
}
