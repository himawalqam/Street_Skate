using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopUpdraft : RooftopMechanism
    {
        [SerializeField] private SpriteRenderer fan;
        [SerializeField] private SpriteRenderer[] airflow;
        [SerializeField] private Vector2 size = new Vector2(8f, 15f);
        [SerializeField] private Vector2 acceleration = new Vector2(6f, 26f);
        [SerializeField, Min(0f)] private float cycleSeconds;
        [SerializeField, Min(0f)] private float activeSeconds = 2.4f;

        private float cycle;
        private bool started;
        private bool lastActive;

        public bool IsActive => cycleSeconds <= 0f || started && cycle < activeSeconds;
        public bool IsLifting { get; private set; }
        protected override SpriteRenderer EffectAnchor => fan;

        public override void ResetCycle()
        {
            cycle = 0f;
            started = false;
            IsLifting = false;
            lastActive = !IsActive;
            UpdateAppearance();
        }

        protected override void Step(float step)
        {
            Vector2 position = Rider.TrackPosition - (Vector2)transform.position;
            if (cycleSeconds > 0f && (started || position.x > -24f))
            {
                started = true;
                cycle = Mathf.Repeat(cycle + step, cycleSeconds);
            }

            bool inside = position.x >= 0f && position.x <= size.x && position.y >= 0f && position.y <= size.y;
            IsLifting = IsActive && inside && !Rider.IsOnDeck && !Rider.IsGuided;
            if (IsLifting) Rider.ApplyWind(acceleration);
            UpdateAppearance();
        }

        private void UpdateAppearance()
        {
            bool active = IsActive;
            if (lastActive == active) return;

            lastActive = active;
            fan.color = active ? Color.white : new Color(0.96f, 0.64f, 0.43f);
            foreach (SpriteRenderer arrow in airflow)
            {
                arrow.color = active ? new Color(0.58f, 1f, 0.93f, 0.2f) : new Color(0.70f, 0.52f, 0.41f, 0.08f);
            }
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Vector2 origin = transform.position;
            Bounds vent = fan.bounds;
            Vector2 outlet = new Vector2(vent.center.x, vent.max.y);
            Color slot = IsActive ? Mint : Amber;
            float span = vent.size.x * 0.76f;
            layer.Stroke(outlet - Vector2.right * span * 0.5f, outlet + Vector2.right * span * 0.5f,
                0.055f, Opacity(slot, IsActive ? 0.86f : 0.45f));
            if (!IsActive) return;

            Vector2 wind = acceleration.normalized;
            for (int i = 0; i < 7; i++)
            {
                float rise = Mathf.Repeat(EffectTime * (0.61f + i % 3 * 0.11f) + i * 0.43f, 1f);
                float lane = (i - 3f) / 3f;
                Vector2 start = outlet + new Vector2(lane * span * 0.45f + rise * 0.95f, 0.06f + rise * 5.4f);
                Vector2 bend = start + wind * (0.65f + rise * 0.59f) + Vector2.right * (lane * 0.19f);
                Vector2 tip = bend + wind * (0.52f + rise * 0.44f) + Vector2.right * (lane * 0.24f);
                float alpha = Mathf.Sin(rise * Mathf.PI) * (IsLifting ? 0.64f : 0.47f);
                layer.Stroke(start, bend, 0.025f, 0.23f, Opacity(Mint, 0f), Opacity(Mint, alpha));
                layer.Stroke(bend, tip, 0.23f, 0.015f, Opacity(Pale, alpha), Opacity(Mint, 0f));
            }

            for (int i = 0; i < 24; i++)
            {
                float t = Mathf.Repeat(EffectTime * (0.52f + (i % 3) * 0.09f) + i * 0.618034f, 1f);
                float lane = (i % 8 + 0.5f) / 8f;
                float y = t * size.y;
                float x = Mathf.Lerp(outlet.x - origin.x + (lane - 0.5f) * span, lane * size.x,
                    Mathf.SmoothStep(0f, 1f, t * 4f));
                x = Mathf.Clamp(x + Mathf.Sin(t * 5.4f + i) * 0.36f, 0.32f, size.x - 0.32f);
                Vector2 head = origin + new Vector2(x, y);
                Vector2 tail = head - wind * Mathf.Min(y, 0.65f + 1.12f * t + (i % 4) * 0.22f);
                float fade = Mathf.SmoothStep(0f, 1f, t * 9f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
                float alpha = fade * (IsLifting ? 0.89f : 0.63f);
                layer.Stroke(head, tail, 0.22f, 0.015f, Opacity(Mint, alpha * 0.25f), Opacity(Mint, 0f));
                layer.Stroke(head, tail, 0.09f, 0.013f, Opacity(Pale, alpha), Opacity(Mint, 0f));
                if (i % 5 == 0) layer.Chevron(head, wind, 0.28f, 0.045f, Opacity(Mint, alpha));
            }
        }
    }
}
