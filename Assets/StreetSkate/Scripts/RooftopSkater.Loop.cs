using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private RooftopLoopTrack[] loopTracks = Array.Empty<RooftopLoopTrack>();
        [SerializeField] private CircleCollider2D loopHull;

        private RooftopLoopTrack activeLoop;
        private float loopAngle;
        private bool loopFalling;
        private bool returningFromLoop;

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

        private bool RideLoop(RooftopLoopTrack approach, int contactCount)
        {
            if (loopFalling)
            {
                for (int i = 0; i < contactCount; i++)
                {
                    if (contacts[i].normal.y <= 0.4f) continue;

                    LoopFallImpact = true;
                    ReportImpact(0.92f);
                    break;
                }
                return true;
            }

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
            if (loopAngle < 325f && (rolledBack || lostSupport))
            {
                ReleaseLoop();
                loopFalling = true;
                IsOnDeck = false;
                SetPose(Pose.Fall);
                return true;
            }

            if (!returningFromLoop && loopAngle > 110f)
            {
                activeLoop.SetArcs(true, true);
                returningFromLoop = true;
            }
            if (loopAngle > 250f)
            {
                activeLoop.SetArcs(false, true);
            }
            Vector2 hullCenter = activeLoop.Center - toCenter;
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
                ObserveRouteLoop(activeLoop);
                ReleaseLoop();
                SetLoopHull(false);
                if (railSchoolMotion) SetRailSchoolGroundHull(true);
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
            jumpBuffer = 0f;
            SetPose(Pose.Crouch);
            return true;
        }

        private bool TryEnterLoop(RooftopLoopTrack track)
        {
            if (track == null) return false;

            Vector2 boardContact = loopHull.enabled
                ? body.GetRelativePoint(loopHull.offset) - Vector2.up * loopHull.radius
                : TrackPosition;
            Vector2 offset = boardContact - track.Entry;
            if (offset.x < -0.85f || offset.x > 0.1f || Mathf.Abs(offset.y) > 0.25f) return false;

            // Entry and completion are separate thresholds. Marginal speed can enter and then lose contact.
            float threshold = Mathf.Sqrt(4.55f * GravityMagnitude * OrbitRadius(track));
            if (body.velocity.x < threshold) return false;
            if (!FindDeck(out Vector2 normal, out _) || Vector2.Dot(body.velocity, normal) > 1f) return false;

            activeLoop = track;
            activeLoop.SetArcs(true, false);
            SetLoopHull(true);
            returningFromLoop = false;
            loopAngle = 0f;
            groundGrace = 0f;
            noseAngle = 0f;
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
            IsOnDeck = false;
        }
    }
}
