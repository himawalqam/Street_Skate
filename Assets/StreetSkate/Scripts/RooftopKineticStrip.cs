using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopKineticStrip : RooftopMechanism
    {
        private const float ChargeSeconds = 0.24f;

        [SerializeField] private SpriteRenderer stripArt;
        [SerializeField] private float length;
        [SerializeField] private float speedGain;
        [SerializeField] private bool requiresCharge;

        private float charge;
        private bool powered;

        internal bool RequiresCharge => requiresCharge;
        internal float Length => length;
        protected override SpriteRenderer EffectAnchor => stripArt;

        public override void ResetCycle()
        {
            charge = 0f;
            powered = false;
        }

        protected override void Step(float step)
        {
            Vector2 relative = Rider.TrackPosition - (Vector2)transform.position;
            float speed = Rider.HorizontalSpeed;
            bool ridingStrip = relative.x >= 0f && relative.x <= length && Mathf.Abs(relative.y) <= 0.28f &&
                Rider.IsOnDeck && !Rider.IsGrinding && !Rider.IsGuided && !Rider.IsHoldingBrake && speed > 0.5f;
            if (!ridingStrip)
            {
                ResetCycle();
                return;
            }

            if (requiresCharge)
                charge = Rider.IsCharging ? Mathf.Min(ChargeSeconds, charge + step) : 0f;

            powered = !requiresCharge || charge >= ChargeSeconds;
            if (!powered) return;

            if (requiresCharge) Rider.StabilizeJumpCharge();
            float available = RooftopSkater.TopSpeed + speedGain - speed;
            if (available > 0f)
                Rider.ApplyWind(Vector2.right * Mathf.Min(24f, available / step));
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Vector2 origin = transform.position;
            Color status = powered ? Mint : Amber;
            for (int i = 0; i < 3; i++)
            {
                Vector2 tip = origin + new Vector2(length * (0.23f + i * 0.27f), 0.09f);
                Vector2 direction = requiresCharge && !powered ? Vector2.down : Vector2.right;
                float alpha = powered || !requiresCharge || charge / ChargeSeconds >= (i + 1f) / 3f ? 0.86f : 0.34f;
                layer.Chevron(tip, direction, 0.18f, 0.045f, Opacity(status, alpha));
            }
        }
    }
}
