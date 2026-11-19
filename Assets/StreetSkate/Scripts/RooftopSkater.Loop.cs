using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private RooftopLoopTrack[] loopTracks = Array.Empty<RooftopLoopTrack>();
        [SerializeField] private CircleCollider2D loopHull;
        [SerializeField, Min(0f)] private float loopRollbackSpeed = 11f;
        [SerializeField, Min(0f)] private float loopRollbackAcceleration = 32f;

        private const float LoopEntryEnergyFactor = 6.1f;

        private RooftopLoopTrack activeLoop;
        private float loopAngle;
        private bool loopFalling;
        private bool loopRollingBack;
        private bool returningFromLoop;

        internal event System.Action LoopCompleted;

        public bool LoopFallImpact { get; private set; }

        private void InitializeLoops()
        {
            foreach (RooftopLoopTrack track in loopTracks)
            {
                track.SetArcs(false, false);
            }
        }

        private void ResetLoop()
        {
            ReleaseLoop();
            SetLoopHull(false);
            loopFalling = false;
            LoopFallImpact = false;
        }

        private RooftopLoopTrack FindLoopApproach()
        {
            if (loopHull == null) return null;

            foreach (RooftopLoopTrack track in loopTracks)
            {
                if (track.IsApproaching(TrackPosition)) return track;
            }

            return null;
        }

        private void UseApproachHull(RooftopLoopTrack approach, RooftopWallTrack wall)
        {
            if (activeLoop != null || loopFalling) return;

            // At downhill speed, a corner of the tall standing box can catch and bounce off the track.
            SetLoopHull(wall != null || (approach != null && approach.UsesGravityRun));
        }

        private void BoostLoopApproach(RooftopLoopTrack track, float step)
        {
            if (braking || driveDirection <= 0 || !track.IsOnBoostStrip(TrackPosition.x)) return;

            float target = Mathf.Sqrt(6.5f * GravityMagnitude * OrbitRadius(track));
            float acceleration = Mathf.Clamp((target - body.velocity.x) / step, 0f, 22f);
            body.AddForce(Vector2.right * (acceleration * body.mass));
        }

        private bool RideLoop(RooftopLoopTrack approach, int contactCount, bool brakeHeld)
        {
            if (loopFalling) return RecoverLoopDrop(contactCount, brakeHeld);

            if (activeLoop == null && !TryEnterLoop(approach)) return false;

            // v7：质心改为人物躯干中心后，圆环轨道几何改用碰撞盒（hull）中心，
            // 保证入环 / 环绕判定不受旋转中心调整影响。
            Vector2 toCenter = activeLoop.Center - body.GetRelativePoint(loopHull.offset);
            float orbitRadius = OrbitRadius(activeLoop);
            Vector2 inward = toCenter.normalized;
            Vector2 tangent = new Vector2(inward.y, -inward.x);
            float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
            loopAngle += Mathf.DeltaAngle(loopAngle, angle);
            float speed = Vector2.Dot(body.velocity, tangent);
            float gravityInward = Vector2.Dot(Physics2D.gravity * body.gravityScale, inward);
            float requiredSupport = speed * speed / orbitRadius - gravityInward;

            bool rolledBack = loopAngle > 15f && speed <= 0f;
            bool separated = loopAngle > 65f && toCenter.magnitude < orbitRadius - 0.17f;
            bool lostSupport = separated || (loopAngle > 90f && requiredSupport < -0.25f);
            if (loopAngle < 325f && lostSupport)
            {
                ReleaseLoop();
                loopFalling = true;
                approachSpeed = body.velocity.x;
                return RecoverLoopDrop(contactCount, brakeHeld);
            }

            if (!loopRollingBack && loopAngle < 325f &&
                (rolledBack || (brakeHeld && loopAngle > 15f && loopAngle < 180f)))
            {
                loopRollingBack = true;
                if (returningFromLoop) activeLoop.SetArcs(true, true);
            }

            Vector2 hullCenter = activeLoop.Center - toCenter;
            if (loopRollingBack)
            {
                if (loopAngle <= 6f && speed < 0f)
                {
                    RecoverLoopLanding(hullCenter, Vector2.up);
                    return false;
                }

                if (brakeHeld && speed > -loopRollbackSpeed)
                {
                    float backwardSpeed = BrakeTowardRollback(speed);
                    body.velocity += tangent * (backwardSpeed - speed);
                    speed = backwardSpeed;
                }
            }
            else
            {
                if (!returningFromLoop && loopAngle > 110f)
                {
                    activeLoop.SetArcs(true, true);
                    returningFromLoop = true;
                }
                if (loopAngle > 250f) activeLoop.SetArcs(false, true);
            }

            float exitX = railSchoolMotion ? hullCenter.x : body.position.x;
            if (loopAngle >= 357f && exitX >= activeLoop.Entry.x - 0.08f)
            {
                if (railSchoolMotion)
                {
                    // Keep the loop hull in place while returning the board to the exit deck.
                    body.rotation = 0f;
                    body.position = hullCenter - loopHull.offset;
                    body.angularVelocity = 0f;
                }
                ReleaseLoop();
                SetLoopHull(false);
                if (railSchoolMotion) SetRailSchoolGroundHull(true);
                LoopCompleted?.Invoke();
                return false;
            }

            float angularSpeed = speed / orbitRadius * Mathf.Rad2Deg;
            if (railSchoolMotion)
            {
                // Rotate around the contact hull center so alignment cannot pull the skater off the arc.
                body.rotation = angle;
                body.position = hullCenter - body.GetRelativeVector(loopHull.offset);
                body.angularVelocity = angularSpeed;
            }
            else if (loopAngle < 0f)
            {
                AlignBoard(0f, grounded: true);
            }
            else
            {
                AlignBoard(angle, angularSpeed, grounded: true);
            }
            SetPose(Pose.Crouch);
            return true;
        }

        private bool RecoverLoopDrop(int contactCount, bool brakeHeld)
        {
            if (HasBarrierImpact(contactCount))
            {
                LoopFallImpact = true;
                return true;
            }

            Vector2 velocity = body.velocity;
            for (int index = 0; index < contactCount; index++)
            {
                Vector2 normal = contacts[index].normal;
                if (normal.y <= 0.55f || Vector2.Dot(velocity, normal) > 1f) continue;

                if (IsLandingMisaligned(normal))
                {
                    LoopFallImpact = true;
                    return true;
                }

                RecoverLoopLanding(body.GetRelativePoint(loopHull.offset), normal);
                return false;
            }

            if (brakeHeld)
            {
                velocity.x = BrakeTowardRollback(velocity.x);
                body.velocity = velocity;
            }

            approachSpeed = velocity.x;
            AlignBoard(LandingSlope());
            return true;
        }

        private float BrakeTowardRollback(float speed)
        {
            return speed > -loopRollbackSpeed
                ? Mathf.MoveTowards(speed, -loopRollbackSpeed, loopRollbackAcceleration * Time.fixedDeltaTime)
                : speed;
        }

        private float LoopBackflipStartPhase()
        {
            // 脱轨前已经随圆弧转过一段，回撤时从当前倾角接入翻滚。
            float pitch = Mathf.DeltaAngle(LandingSlope(), body.rotation) * FacingDirection;
            return Mathf.Clamp(pitch / 360f, 0f, 0.5f);
        }

        private void RecoverLoopLanding(Vector2 hullCenter, Vector2 normal)
        {
            Vector2 boardContact = hullCenter - normal * loopHull.radius;
            body.rotation = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
            body.angularVelocity = 0f;
            body.position = boardContact - body.GetRelativeVector(trackBoardOffset);
            ReleaseLoop();
            loopFalling = false;
            SetLoopHull(false);
            if (railSchoolMotion) SetRailSchoolGroundHull(true);
        }

        private bool TryEnterLoop(RooftopLoopTrack track)
        {
            if (track == null) return false;

            Vector2 boardContact = loopHull.enabled
                ? body.GetRelativePoint(loopHull.offset) - Vector2.up * loopHull.radius
                : TrackPosition;
            Vector2 offset = boardContact - track.Entry;
            if (offset.x < -0.85f || offset.x > 0.1f || Mathf.Abs(offset.y) > 0.25f) return false;

            // 入环速度需要覆盖到环顶的高度差、向心力和轨道损失。
            float threshold = Mathf.Sqrt(LoopEntryEnergyFactor * GravityMagnitude * OrbitRadius(track));
            if (body.velocity.x < threshold) return false;
            if (!FindDeck(out Vector2 normal, out _) || Vector2.Dot(body.velocity, normal) > 1f) return false;

            activeLoop = track;
            activeLoop.SetArcs(true, false);
            SetLoopHull(true);
            returningFromLoop = false;
            loopRollingBack = false;
            loopAngle = 0f;
            wasGrounded = false;
            GrindingRail = null;
            IsOnDeck = true;
            return true;
        }

        private float GravityMagnitude => Mathf.Abs(Physics2D.gravity.y * body.gravityScale);

        private float OrbitRadius(RooftopLoopTrack track)
        {
            return track.Radius - loopHull.radius;
        }

        private void SetLoopHull(bool active)
        {
            if (loopHull == null || loopHull.enabled == active) return;

            if (active) SetRailSchoolGroundHull(false);
            loopHull.enabled = active;
            footprint.enabled = !active;
            ConfigureBody();
        }

        private void ReleaseLoop()
        {
            if (activeLoop == null) return;

            activeLoop.SetArcs(false, false);
            activeLoop = null;
            loopRollingBack = false;
            IsOnDeck = false;
        }
    }
}
