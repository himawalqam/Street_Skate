using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopCounterweightRamp : RooftopMechanism
    {
        [SerializeField] private EdgeCollider2D ramp;
        [SerializeField] private SpriteRenderer rampArt;
        [SerializeField] private SpriteRenderer pedal;
        [SerializeField, Min(1f)] private float pedalLength = 4f;
        [SerializeField, Min(0.05f)] private float raiseSeconds = 0.24f;
        [SerializeField] private Vector2 liftAngles = new Vector2(8f, 17f);

        private Vector3 pedalRest;
        private Vector2 localRampTip;
        private float targetAngle;
        private float elapsed;

        protected override SpriteRenderer EffectAnchor => rampArt;

        private void Awake()
        {
            pedalRest = pedal.transform.localPosition;
            localRampTip = ramp.points[1];
        }

        public override void ResetCycle()
        {
            targetAngle = 0f;
            elapsed = 0f;
            ramp.enabled = false;
            ramp.transform.localRotation = Quaternion.identity;
            pedal.transform.localPosition = pedalRest;
        }

        internal bool TryPress(RooftopSkater.FlightLanding landing)
        {
            if (targetAngle > 0f || !landing.OnRoof || landing.Charge < 0f) return false;

            Vector2 local = transform.InverseTransformPoint(landing.End);
            if (local.x < 0f || local.x > pedalLength || Mathf.Abs(local.y) > 1.15f) return false;

            targetAngle = Mathf.Lerp(liftAngles.x, liftAngles.y, local.x / pedalLength);
            return true;
        }

        protected override void Step(float step)
        {
            if (targetAngle <= 0f || ramp.enabled) return;

            elapsed += step;
            float progress = Mathf.Clamp01(elapsed / raiseSeconds);
            float angle = Mathf.SmoothStep(0f, targetAngle, progress);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            pedal.transform.localPosition = pedalRest - Vector3.up * (0.1f * progress);
            if (progress >= 1f) ramp.enabled = true;
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Vector2 axle = ramp.transform.position;
            Vector2 tip = ramp.transform.TransformPoint(localRampTip);
            Color tint = ramp.enabled ? Mint : Amber;
            layer.Stroke(axle, tip, 0.065f, Opacity(tint, 0.7f));
            layer.Ring(axle, Vector2.one * 0.21f, 0.062f, tint);
            Vector2 pedalStart = (Vector2)transform.position + Vector2.up * 0.09f;
            layer.Stroke(pedalStart, pedalStart + Vector2.right * pedalLength, 0.07f, Opacity(tint, 0.72f));
        }
    }
}
