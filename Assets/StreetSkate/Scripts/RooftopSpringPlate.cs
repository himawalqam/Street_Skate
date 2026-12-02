using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopSpringPlate : RooftopMechanism
    {
        [SerializeField] private Collider2D plate;
        [SerializeField] private SpriteRenderer springArt;
        [SerializeField] private Vector2 launchVelocity = new Vector2(20f, 15f);
        [SerializeField, Min(0f)] private float upperLandingOffset;

        private const float AimStart = 0.42f;
        private Vector3 rest;
        private float compression;

        public int Bounces { get; private set; }
        internal Vector2 PlateStart => new Vector2(plate.bounds.min.x, plate.bounds.max.y);
        protected override SpriteRenderer EffectAnchor => springArt;

        private void Awake()
        {
            rest = springArt.transform.localPosition;
            ResetCycle();
        }

        public override void ResetCycle()
        {
            compression = 0f;
            Bounces = 0;
            UpdateAppearance();
        }

        protected override void Step(float step)
        {
            bool aimedLaunch = upperLandingOffset > 0f;
            if (compression <= 0f && Rider.SupportedDeck == plate && (!aimedLaunch || Bounces == 0))
            {
                compression = 1f;
                Rider.QueueSpringLaunch(aimedLaunch ? AimedVelocity() : launchVelocity);
                Bounces++;
            }
            else
            {
                compression = Mathf.Max(0f, compression - step * 4f);
            }

            UpdateAppearance();
        }

        private Vector2 AimedVelocity()
        {
            Bounds surface = plate.bounds;
            float boardX = Rider.TrackPosition.x;
            bool front = boardX < Mathf.Lerp(surface.min.x, surface.max.x, AimStart);
            float targetX = surface.max.x + (front ? 1.85f : upperLandingOffset);
            float flightSeconds = front ? 0.78f : 0.73f;
            float forwardSpeed = Mathf.Clamp((targetX - boardX) / flightSeconds, 6f, launchVelocity.x);
            return new Vector2(forwardSpeed, front ? launchVelocity.y * 0.77f : launchVelocity.y);
        }

        private void UpdateAppearance()
        {
            springArt.transform.localPosition = rest + Vector3.down * (0.22f * compression);
            springArt.color = Color.Lerp(Color.white, new Color(1f, 0.76f, 0.39f), compression);
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            if (!layer.TryGetSpan(plate, out Vector2 left, out Vector2 right)) return;

            layer.DeckLine(left, right, Color.Lerp(Opacity(Amber, 0.72f), Pale, compression));
            if (upperLandingOffset > 0f)
            {
                Vector2 aimStart = Vector2.Lerp(left, right, AimStart);
                layer.DeckLine(aimStart, right, Mint);
                layer.Chevron(aimStart + Vector2.up * 0.24f, Vector2.right, 0.32f, 0.045f, Mint);
            }

            if (compression <= 0f) return;

            float released = 1f - compression;
            Vector2 center = Vector2.Lerp(left, right, 0.5f);
            Vector2 direction = launchVelocity.normalized;
            Vector2 side = Vector2.Perpendicular(direction);
            float rise = 0.45f + 2.6f * released;
            layer.Ring(center + Vector2.up * (0.05f + released), new Vector2(0.5f + released * 1.35f, 0.12f + released * 0.38f),
                0.055f, Opacity(Amber, compression));
            for (int i = -2; i <= 2; i++)
            {
                Vector2 tip = center + direction * (rise - Mathf.Abs(i) * 0.16f) + side * i * (0.18f + released * 0.21f);
                layer.Stroke(tip, tip - direction * (0.34f + released * 0.62f), 0.075f, 0.012f,
                    Opacity(i == 0 ? Pale : Amber, compression), Opacity(Amber, 0f));
                if (i == 0) layer.Chevron(tip, direction, 0.30f, 0.06f, Opacity(Mint, compression));
            }
        }
    }
}
