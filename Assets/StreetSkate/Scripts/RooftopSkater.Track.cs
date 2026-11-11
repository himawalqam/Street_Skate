using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private bool trackControls;
        [SerializeField] private RooftopWallTrack[] wallTracks = Array.Empty<RooftopWallTrack>();

        private const float LandingLookAheadTime = 0.1f;
        private const float LandingLookAheadDistance = 1.35f;
        private float noseAngle;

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

        private void ApplyNoseLift(bool grounded, Collider2D rail, Vector2 normal, float step, bool canLift)
        {
            // v4 A 案：接地 LIFT = 减速（见 RooftopSkater.Update），腾空 LIFT = 受控旋转。
            // 旧翘头扭矩与空中前向加速已移除，改由 RooftopSkater.Flip.cs 接管。
            // @trace MECH-004
            ApplyAirControl(grounded, rail, normal, step, canLift);
        }

        private float LandingSlope()
        {
            Vector2 velocity = body.velocity;
            if (velocity.y >= -1f) return 0f;

            Collider2D shape = loopHull != null && loopHull.enabled ? loopHull : footprint;
            float distance = Mathf.Min(velocity.magnitude * LandingLookAheadTime, LandingLookAheadDistance);
            int count = shape.Cast(velocity.normalized, groundFilter, groundHits, distance);
            float closest = distance;
            float slope = 0f;
            for (int index = 0; index < count; index++)
            {
                RaycastHit2D hit = groundHits[index];
                if (hit.distance <= 0f || hit.distance >= closest || hit.normal.y < 0.65f ||
                    Vector2.Dot(velocity, hit.normal) >= 0f || hit.point.y > body.position.y) continue;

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
