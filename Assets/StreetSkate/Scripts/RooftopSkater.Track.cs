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
        private const float LandingLookAheadDistance = 1.35f * SkatePace;
        private const float DeckProbeDistance = 0.095f;
        private const float RailSchoolDeckProbeDistance = 0.055f;
        private const float UphillDeckProbeDistance = 0.11f;
        private const float RollingDeckMinimumUp = 0.6f;
        private const float SolidTrackMinimumUp = 0.5f;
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

        private bool FindRailSchoolDeck(int contactCount, float step, out Vector2 normal, out Collider2D surface)
        {
            normal = Vector2.up;
            surface = null;
            float bestUp = 0f;
            bool foundContact = false;
            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal.y <= bestUp || contact.normal.y <= RollingDeckNormalMinimum(contact.collider) ||
                    Array.IndexOf(rails, contact.collider) >= 0) continue;

                bestUp = contact.normal.y;
                normal = contact.normal;
                surface = contact.collider;
                foundContact = true;
            }

            if (foundContact) return true;

            Vector2 probeDirection = Vector2.down;
            bool wasRolling = wasGrounded && railSchoolGroundHull != null && railSchoolGroundHull.enabled;
            bool rollingUphill = wasRolling && smoothedNormal.x * body.velocity.x < -0.01f;
            float probeDistance = rollingUphill ? UphillDeckProbeDistance : RailSchoolDeckProbeDistance;
            if (footprint.enabled && !wasGrounded && (jump.LaunchedOllie || fallingFromRail || assistedLandingSpeed > 0f) &&
                !IsBackflipPose && body.velocity.y < -4f)
            {
                // Detect roof contact this step before switching from the air hull to the rolling hull.
                Vector2 travel = (body.velocity + Physics2D.gravity * body.gravityScale * step) * step;
                probeDirection = travel.normalized;
                probeDistance = travel.magnitude;
            }

            int count = SupportHull.Cast(probeDirection, groundFilter, groundHits, probeDistance);
            float closest = probeDistance;
            for (int index = 0; index < count; index++)
            {
                RaycastHit2D hit = groundHits[index];
                // Keep support through resting contact loss, but reject overlap normals on arrival.
                if (hit.distance >= closest || hit.normal.y < RollingDeckNormalMinimum(hit.collider) ||
                    (hit.distance <= 0f && !wasRolling) ||
                    Array.IndexOf(rails, hit.collider) >= 0) continue;

                if (rollingUphill && hit.distance >= RailSchoolDeckProbeDistance &&
                    (!IsSolidTrackEdge(hit.collider) || hit.normal.x * body.velocity.x >= 0f)) continue;

                closest = hit.distance;
                normal = hit.normal;
                surface = hit.collider;
            }

            return closest < probeDistance;
        }

        private static float RollingDeckNormalMinimum(Collider2D collider)
        {
            // Solid track arcs can reach 60 degrees while the rolling hull still has contact.
            return IsSolidTrackEdge(collider) ? SolidTrackMinimumUp : RollingDeckMinimumUp;
        }

        private static bool IsSolidTrackEdge(Collider2D collider)
        {
            return collider is EdgeCollider2D && !collider.usedByEffector;
        }

        private void FollowUphillCurve(ref Vector2 velocity, Vector2 normal, int contactCount, float step)
        {
            if (normal.x * velocity.x >= -0.01f) return;

            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal != normal || !IsSolidTrackEdge(contact.collider)) continue;

                // Sample only the same surface ahead. A ramp lip or a gap has no continuation to follow.
                float advance = velocity.x * step;
                Vector2 ahead = contact.point + new Vector2(advance, -normal.x / normal.y * advance + 0.05f);
                PhysicsScene2D physics = gameObject.scene.GetPhysicsScene2D();
                int count = physics.Raycast(ahead, Vector2.down, 0.13f, groundFilter, groundHits);
                for (int hitIndex = 0; hitIndex < count; hitIndex++)
                {
                    RaycastHit2D hit = groundHits[hitIndex];
                    if (hit.collider != contact.collider || hit.distance <= 0f || hit.normal.y <= normal.y ||
                        hit.normal.x * velocity.x > 0f) continue;

                    // Shed separation speed before the convex transition would lift the board off the deck.
                    float outwardSpeed = Vector2.Dot(velocity, hit.normal);
                    if (outwardSpeed > 0f) velocity.y -= outwardSpeed / hit.normal.y;
                    break;
                }
                break;
            }
        }

        /// <summary>
        /// v7 全关统一地面速度模型（原 02 关专用 RailSchoolGroundSpeed）。
        /// 刹车有起刹延迟、滑行阻力随速度平方增长、推蹬是「起步猛 / 巡航收力」的 S 曲线，
        /// </summary>
        private float GroundSpeedAlongSurface(float speed, float step, bool carryLoopSpeed, bool ordinaryDeck, bool onRail)
        {
            // 刹车/转向：速度越高刹车力越大，低速时仍能干净停住
            if (railSchoolBrake > 0f)
            {
                float deceleration = Mathf.Lerp(brakeLow, brakeHigh,
                    Mathf.InverseLerp(0f, 4f * SkatePace, Mathf.Abs(speed))) * SkatePace;
                if (CurrentSurface == RooftopSurface.Ice) deceleration *= 0.52f;
                return Mathf.MoveTowards(speed, 0f, deceleration * railSchoolBrake * step);
            }

            if (onRail && (IsGrinding || driveDirection == 0)) return speed;

            // 滑行（无推蹬）：基础阻力 + 速度平方阻力（高速自然减速更明显）
            if (driveDirection == 0)
            {
                float normalizedSpeed = speed / SkatePace;
                float drag = coastDragBase + normalizedSpeed * normalizedSpeed * (coastDragQuad + rollingAirDrag);
                drag *= crouching ? coastDragCrouchMult : 1f;
                if (CurrentSurface == RooftopSurface.Water) drag += 2.2f;
                if (CurrentSurface == RooftopSurface.Ice) drag *= 0.8f;
                return Mathf.MoveTowards(speed, 0f, drag * coastDragScale * SkatePace * step);
            }

            float cap = CurrentSurface == RooftopSurface.Water ? equippedTopSpeed * 0.89f : equippedTopSpeed;
            bool boost = RelayBoost && ordinaryDeck && !carryLoopSpeed &&
                CurrentSurface == RooftopSurface.Dry && driveDirection > 0 && !braking;
            if (boost) cap += 1.5f * SkatePace;

            if (CurrentSurface == RooftopSurface.Water && speed > cap)
                return Mathf.MoveTowards(speed, cap, 3.2f * SkatePace * step);

            // 超速：下蹲俯冲保住更多动量，站立则平稳回落到巡航速度；
            // 圆环助跑带需要额外速度，此时不抹平动量。
            if (speed > cap)
            {
                if (carryLoopSpeed) return speed;
                float drag = crouching ? tuckDrag : momentumDrag;
                return Mathf.MoveTowards(speed, cap, drag * coastDragScale * SkatePace * step);
            }

            // 推蹬加速：S 曲线——起步猛，接近巡航时收力
            float t = Mathf.Clamp01(speed / (boost ? cap : equippedTopSpeed));
            float push = Mathf.Lerp(pushLaunchAccel, pushCruiseAccel, t * t) * accelerationScale * SkatePace;
            push *= Mathf.Lerp(1.2f, 1f, t);
            if (boost) push *= 1.35f;
            return Mathf.MoveTowards(speed, cap, push * step);
        }

        private void AssistUphill(ref Vector2 velocity, Vector2 normal, int contactCount)
        {
            if (uphillAssist <= 0f || driveDirection == 0 || braking || railSchoolBrake > 0f ||
                normal.x * driveDirection >= -0.01f || velocity.x * driveDirection <= 0f) return;

            Vector2 tangent = new Vector2(normal.y, -normal.x);
            float cap = CurrentSurface == RooftopSurface.Water ? equippedTopSpeed * 0.89f : equippedTopSpeed;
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

        private bool TryAssistedLaunch(RooftopWallTrack track, Collider2D support, float step, ref Vector2 velocity)
        {
            if (track == null || !track.LaunchReady || track.LandingSpeed <= 0f || support != track.Surface ||
                driveDirection <= 0 || braking || velocity.x <= 0f) return false;

            if (TrackPosition.x + velocity.x * step < track.LaunchLip.x) return false;

            assistedLandingSpeed = track.LandingSpeed;
            velocity = track.TakeoffVelocity;
            jump.ClearInput();
            return true;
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

        internal string TrackGuide
        {
            get
            {
                if (activeLoop != null || FindLoopApproach() != null) return "圆环 · 保持加速，沿轨道滑过";

                RooftopWallTrack wall = FindWallTrack();
                if (wall != null && wall.LaunchReady && wall.LandingSpeed > 0f)
                    return "弧坡飞跃 · 保持加速，滑到坡顶自动飞出";

                return null;
            }
        }
    }
}
