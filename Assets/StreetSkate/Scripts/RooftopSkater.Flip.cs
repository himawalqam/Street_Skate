using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [Header("Board alignment")]
        [SerializeField, Min(0f)] private float spinAngularDrag = 2.2f;
        [SerializeField] private Vector2 riderCenterOfMass = new Vector2(0f, 0.8f);
        [SerializeField] private float airAlignStiffness = 78f;
        [SerializeField] private float airAlignDamping = 15f;
        [SerializeField] private float airAlignLimit = 2000f;
        [SerializeField] private float groundAlignStiffness = 130f;
        [SerializeField] private float groundAlignDamping = 19f;
        [SerializeField] private float groundAlignLimit = 3400f;
        [SerializeField, Range(0f, 90f)] private float flipLandingTolerance = 55f;

        [Header("Backflip boost")]
        [SerializeField, Min(0f)] private float flipLaunchForward = 2.2f;
        [SerializeField, Min(0f)] private float flipLaunchUpward = 2.2f;
        [SerializeField, Range(0f, 1f)] private float flipLaunchSpeedFalloff = 0.4f;

        private const float RollingPitchResponse = 30f;

        public bool FlipBailed { get; private set; }

        private bool IsSomersaultPose
        {
            get
            {
                AirTrick trick = jump.ActiveTrick != AirTrick.None ? jump.ActiveTrick : jump.LastCompletedTrick;
                return trick == AirTrick.Frontflip || trick == AirTrick.Backflip;
            }
        }

        private bool IsLandingMisaligned(Vector2 normal)
        {
            Vector2 boardUp = Vector2.up;
            if (IsSomersaultPose && trickBoard != null)
            {
                // 动画转动的是板面；把视觉姿势与当前物理步的刚体角度合起来判定。
                boardUp = transform.InverseTransformVector(trickBoard.TransformVector(Vector3.up));
            }
            return Vector2.Angle(body.GetRelativeVector(boardUp), normal) > flipLandingTolerance;
        }

        private void ApplyBoardAlignment(bool grounded, Vector2 normal, Vector2 surfaceNormal, float step)
        {
            if (grounded && railSchoolGroundHull != null && railSchoolGroundHull.enabled)
            {
                // 用当前接触面调整板头，只滤掉折线接缝处的小幅跳变。
                float pitch = Mathf.Atan2(-surfaceNormal.x, surfaceNormal.y) * Mathf.Rad2Deg;
                float blend = 1f - Mathf.Exp(-RollingPitchResponse * step);
                body.MoveRotation(Mathf.LerpAngle(body.rotation, pitch, blend));
                return;
            }

            float targetAngle = grounded ? Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg : LandingSlope();
            float stiffness = grounded ? groundAlignStiffness : airAlignStiffness;
            float damping = grounded ? groundAlignDamping : airAlignDamping;
            float limit = grounded ? groundAlignLimit : airAlignLimit;
            float acceleration = Mathf.DeltaAngle(body.rotation, targetAngle) * stiffness - body.angularVelocity * damping;
            body.AddTorque(Mathf.Clamp(acceleration, -limit, limit) * Mathf.Deg2Rad * body.inertia);
        }

        private void ApplyBackflipBoost()
        {
            float speed = Mathf.Abs(body.velocity.x);
            float direction = speed < 0.5f ? FacingDirection : Mathf.Sign(body.velocity.x);
            float falloff = Mathf.Lerp(1f, 1f - flipLaunchSpeedFalloff, Mathf.Clamp01(speed / TopSpeed));
            float launchScale = jump.LaunchedOllie ? 1f : 0.75f;
            Vector2 boost = new Vector2(direction * flipLaunchForward, flipLaunchUpward) * falloff * launchScale;
            body.AddForce(boost * body.mass, ForceMode2D.Impulse);
        }

        private bool CheckBodyFirstImpact(int contactCount)
        {
            if (!footprint.enabled) return false;

            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal.y < 0.35f) continue;

                float slope = Mathf.Atan2(-contact.normal.x, contact.normal.y) * Mathf.Rad2Deg;
                float pitch = Mathf.DeltaAngle(slope, body.rotation);
                float heightOnRider = Vector2.Dot(body.GetRelativeVector(Vector2.up), contact.point - body.position);
                bool bodyFirst = Mathf.Abs(pitch) >= 58f && heightOnRider >= trackBoardOffset.y + 0.48f;
                bool noseFirst = pitch * FacingDirection <= -65f;
                if (!bodyFirst && !noseFirst) continue;

                ReportBadLanding();
                return true;
            }

            return false;
        }

        private void ReportBadLanding()
        {
            FlipBailed = true;
            jump.YieldToTrack();
            ApplyVisualFacing();
            ReportImpact(0.92f);
        }
    }
}
