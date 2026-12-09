using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        private const float StreetLineReelStart = 5.8f;
        private const float StreetLineReelSpeed = 10.4f;
        private const float StreetLineReelTravel = 3.8f;
        private const float StreetLineSpeedLimit = 17f;
        private const float StreetLineReleaseBoost = 2.4f;
        private const float StreetLineMinimumReleaseSpeed = 10.5f;
        private const float StreetLineMaximumReleaseSpeed = 19f;
        private DistanceJoint2D streetLineJoint;
        private Vector2 streetLinePivot;
        private float streetLineStartLength;
        private float streetLineTargetLength;
        private float streetLineAge;
        private bool streetLineArmed;

        internal event System.Action StreetLineRequested;
        internal event System.Action<bool> StreetLineReleased;
        internal bool OnStreetLine => streetLineJoint != null && streetLineJoint.enabled;
        internal Vector2 StreetLineAttachment => body.worldCenterOfMass;
        internal float StreetLineTakeUp =>
            Mathf.InverseLerp(streetLineStartLength, streetLineTargetLength, streetLineJoint.distance);
        internal bool CanCatchStreetLine => streetLineJoint != null && IsRiding && !paused && !IsGuided &&
            !OnStreetLine && !IsOnDeck && !IsGrinding && jump.IsAirborne && !HitBarrier && !FlipBailed;
        internal bool IsOllieAirborne => jump.LaunchedOllie && jump.IsAirborne;

        internal bool IsOllieClearOfTakeoff(float airTime, float height) =>
            IsOllieAirborne && jump.AirTime >= airTime && JumpBoardPosition.y - jump.TakeoffHeight >= height;

        internal bool CanAttachStreetLine(Vector2 pivot) =>
            CanCatchStreetLine && pendingSpringLaunch.y <= 0f && body.velocity.x >= 2.6f &&
            pivot.x - body.position.x >= 0.65f && pivot.y - body.position.y >= 1f;

        internal void EnableStreetLine()
        {
            if (streetLineJoint != null) return;

            streetLineJoint = gameObject.AddComponent<DistanceJoint2D>();
            streetLineJoint.enabled = false;
            streetLineJoint.autoConfigureConnectedAnchor = false;
            streetLineJoint.autoConfigureDistance = false;
            streetLineJoint.maxDistanceOnly = false;
        }

        private void CancelStreetLineInput()
        {
            streetLineArmed = false;
            ReleaseStreetLine(false, false);
        }

        internal bool TryBeginStreetLine(Vector2 pivot)
        {
            if (!streetLineArmed || !CanAttachStreetLine(pivot)) return false;

            SetLoopHull(false);
            SetRailSchoolGroundHull(false);
            streetLineJoint.anchor = body.centerOfMass;
            streetLineJoint.connectedAnchor = pivot;
            Vector2 radial = body.worldCenterOfMass - pivot;
            float length = radial.magnitude;
            streetLineJoint.distance = length;
            streetLineStartLength = length;
            streetLineTargetLength = Mathf.Min(length, Mathf.Max(2.3f, length - StreetLineReelTravel));
            streetLinePivot = pivot;
            streetLineAge = 0f;
            streetLineArmed = false;

            Vector2 tangent = ForwardTangent(radial);
            float carry = Mathf.Clamp(Vector2.Dot(body.velocity, tangent), 6.8f, 14f);
            Vector2 launch = tangent * carry - radial.normalized * StreetLineReelStart;
            body.velocity = launch;
            body.angularVelocity = 0f;
            streetLineJoint.enabled = true;

            jump.YieldToTrack();
            jump.UpdateSupport(false, false, JumpBoardPosition.y, launch.y, false, 0f);
            flightStart = JumpBoardPosition;
            flightCharge = -1f;
            approachVelocity = launch;
            approachSpeed = launch.x;
            landingRebound = false;
            assistedLandingSpeed = 0f;
            wasGrounded = false;
            ClearStreetLineSupport();
            return true;
        }

        private bool HandleStreetLine(float step)
        {
            if (streetLineArmed)
            {
                if (CanCatchStreetLine) StreetLineRequested?.Invoke();
                else streetLineArmed = false;
            }
            if (!OnStreetLine) return false;

            int count = body.GetContacts(contacts);
            if (HasBarrierImpact(count))
            {
                HitBarrier = true;
                ReleaseStreetLine(false, false);
                return true;
            }

            if (streetLineAge > 0.2f)
            {
                for (int i = 0; i < count; i++)
                {
                    if (contacts[i].normal.y < 0.62f || Vector2.Dot(body.velocity, contacts[i].normal) > 0.5f)
                        continue;

                    ReleaseStreetLine(false, true);
                    return false;
                }
            }

            Vector2 radial = body.worldCenterOfMass - streetLinePivot;
            if (streetLineAge >= 1.95f ||
                radial.x > streetLineJoint.distance * 0.8f && radial.y < 0f)
            {
                ReleaseStreetLine(true, true);
                return false;
            }

            streetLineAge += step;
            bool payingOut = ReadBrake();
            float requestedLength = payingOut ? streetLineStartLength : streetLineTargetLength;
            float takeUpRate = Mathf.SmoothStep(StreetLineReelStart, StreetLineReelSpeed, streetLineAge / 0.16f);
            float reelSpeed = payingOut ? 4.8f : takeUpRate;
            streetLineJoint.distance = Mathf.MoveTowards(streetLineJoint.distance, requestedLength, reelSpeed * step);
            previousBrakeHeld = payingOut;
            Vector2 tangent = ForwardTangent(radial);
            float forward = Vector2.Dot(body.velocity, tangent);
            if (!payingOut && forward < StreetLineSpeedLimit)
                body.AddForce(tangent * (body.mass * (driveDirection > 0 ? 9.5f : 4.8f)));

            AlignAlongStreetLine(tangent, step);
            ClearStreetLineSupport();
            jump.UpdateSupport(false, false, JumpBoardPosition.y, body.velocity.y, false, step);
            approachVelocity = body.velocity;
            approachSpeed = body.velocity.x;
            SetPose(Pose.Ollie);
            RouteSampled?.Invoke(TrackPosition);
            return true;
        }

        private void ReleaseStreetLine(bool tangentLaunch, bool landingEligible)
        {
            if (!OnStreetLine) return;

            streetLineJoint.enabled = false;
            if (tangentLaunch)
            {
                body.velocity = StreetLineReleaseVelocity();
                approachVelocity = body.velocity;
                approachSpeed = body.velocity.x;
            }
            StreetLineReleased?.Invoke(landingEligible);
        }

        internal bool CanReleaseInto(RooftopStreetLineCrossing crossing)
        {
            if (!OnStreetLine || streetLineAge < 0.12f) return false;

            Vector2 velocity = StreetLineReleaseVelocity();
            if (velocity.x <= 0f) return false;

            const float step = 0.035f;
            Vector2 position = TrackPosition;
            float deckHeight = crossing.Landing.y + 0.18f;
            for (int tick = 0; tick < 60; tick++)
            {
                velocity.y += (Physics2D.gravity.y * body.gravityScale + AirGravityBias(velocity.y)) * step;
                Vector2 next = position + velocity * step;
                if (velocity.y < 0f && next.y <= deckHeight)
                {
                    if (position.y < deckHeight) return false;

                    float x = Mathf.Lerp(position.x, next.x, Mathf.InverseLerp(position.y, next.y, deckHeight));
                    return x >= crossing.Landing.x + 0.45f && x <= crossing.LandingEndX - 0.35f;
                }
                position = next;
            }
            return false;
        }

        private Vector2 StreetLineReleaseVelocity()
        {
            Vector2 tangent = ForwardTangent(body.worldCenterOfMass - streetLinePivot);
            float carry = Vector2.Dot(body.velocity, tangent);
            float speed = Mathf.Clamp(carry + StreetLineReleaseBoost, StreetLineMinimumReleaseSpeed, StreetLineMaximumReleaseSpeed);
            return tangent * speed;
        }

        private void ClearStreetLineSupport()
        {
            IsOnDeck = false;
            GrindingRail = null;
            SupportedDeck = null;
            CurrentSurface = RooftopSurface.Dry;
            ResetManual();
        }

        private void AlignAlongStreetLine(Vector2 tangent, float step)
        {
            float angle = Mathf.Clamp(Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg * 0.62f, -32f, 30f);
            body.MoveRotation(Mathf.MoveTowardsAngle(body.rotation, angle, step * 200f));
        }

        private static Vector2 ForwardTangent(Vector2 radial) =>
            new Vector2(-radial.y, radial.x).normalized;
    }
}
