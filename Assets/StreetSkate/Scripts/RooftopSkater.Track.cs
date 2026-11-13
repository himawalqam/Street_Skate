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
        private float noseAngle;
        private float railSchoolBrake;
        private Vector2 railSchoolApproachVelocity;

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
            if (!trackControls) return;

            ResetLoop();
            body.freezeRotation = false;
            body.rotation = 0f;
            body.angularVelocity = 0f;
            noseAngle = 0f;
        }

        private void SetRailSchoolGroundHull(bool active)
        {
            if (railSchoolGroundHull == null || railSchoolGroundHull.enabled == active) return;

            railSchoolGroundHull.enabled = active;
            footprint.enabled = !active && (loopHull == null || !loopHull.enabled);
            ConfigureBody();
        }

        private void ApplyNoseLift(bool grounded, Collider2D rail, Vector2 normal, float step, bool canLift)
        {
            // v7：旋转物理全关统一，不再按 railSchoolMotion 分流。
            // railSchoolMotion 现在只保留给 02 关的接触检测 / 边缘半径特例。
            // @trace MECH-001, MECH-004
            ApplySpinPhysics(grounded, rail, normal, step, canLift);
        }

        private bool FindRailSchoolDeck(int contactCount, out Vector2 normal)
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

            const float probeDistance = 0.055f;
            int count = SupportHull.Cast(Vector2.down, groundFilter, groundHits, probeDistance);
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
        /// 上坡补偿按平滑后的坡度给，避免坡折处推力突变。TopSpeed 保持不变。
        /// </summary>
        private float GroundSpeedAlongSurface(float speed, float step, bool carryLoopSpeed, float uphillLoss)
        {
            // 刹车/转向：速度越高刹车力越大，低速时仍能干净停住
            if (railSchoolBrake > 0f)
            {
                float deceleration = Mathf.Lerp(brakeLow, brakeHigh, Mathf.InverseLerp(0f, 4f, Mathf.Abs(speed)));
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
                return Mathf.MoveTowards(speed, 0f, drag * step);
            }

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
            // 上坡补偿：推蹬时对抗 uphillLoss 的大部分
            push += uphillLoss * uphillAssist;
            return Mathf.MoveTowards(speed, TopSpeed, push * step);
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
            // v5 角速度驱动：空翻（flipActive）期间不叠加对齐扭矩，让角速度自然积分角度；
            // 只有落地后的接地帧才用受限扭矩辅助回正，避免"瞬回正"与旋转驱动打架。
            // @trace MECH-001, MECH-004
            if (flipActive) return;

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
