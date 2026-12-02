using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopBrakeBridge : RooftopMechanism
    {
        [SerializeField] private Collider2D bridge;
        [SerializeField] private SpriteRenderer bridgeArt;
        [SerializeField] private SpriteRenderer switchArt;
        [SerializeField, Min(0.5f)] private float padHalfWidth = 4f;
        [SerializeField, Min(0.1f)] private float brakeSeconds = 0.35f;
        [SerializeField, Min(1f)] private float openSeconds = 6f;
        [SerializeField] private BoxCollider2D waitingBlocker;
        [SerializeField] private SpriteRenderer waitingPanel;
        [SerializeField] private float entryDistance;
        [SerializeField] private float safeExitDistance;

        private float held;
        private float timeLeft;
        private bool crossing;

        public bool IsOpen => timeLeft > 0f || crossing;
        internal Vector2 BrakePadStart => (Vector2)transform.position - Vector2.right * padHalfWidth;
        internal float BrakePadWidth => 2f * padHalfWidth;
        protected override SpriteRenderer EffectAnchor => switchArt;

        internal bool IsOnBrakePad
        {
            get
            {
                Vector2 delta = Rider.TrackPosition - (Vector2)transform.position;
                return Rider.IsOnDeck && Mathf.Abs(delta.x) <= padHalfWidth && Mathf.Abs(delta.y) < 0.6f;
            }
        }

        public override void ResetCycle()
        {
            held = 0f;
            timeLeft = 0f;
            crossing = false;
            UpdateState();
        }

        protected override void Step(float step)
        {
            Vector2 delta = Rider.TrackPosition - (Vector2)transform.position;
            bool holdingBrake = IsOnBrakePad && Rider.IsHoldingBrake && Mathf.Abs(Rider.HorizontalSpeed) < 1.45f;
            held = holdingBrake ? Mathf.Min(held + step, brakeSeconds) : 0f;
            timeLeft = held >= brakeSeconds ? openSeconds : Mathf.Max(0f, timeLeft - step);
            if (waitingBlocker != null)
            {
                if (crossing)
                {
                    if (Rider.IsOnDeck && (delta.x >= safeExitDistance || delta.x < entryDistance - 0.5f))
                        crossing = false;
                }
                else if (bridge.enabled && delta.x >= entryDistance && delta.x < safeExitDistance)
                {
                    crossing = true;
                }
            }
            UpdateState();
        }

        private void UpdateState()
        {
            bridge.enabled = IsOpen;
            bridgeArt.color = IsOpen ? Color.white : new Color(0.52f, 0.65f, 0.74f, 0.25f);
            if (waitingBlocker != null)
            {
                waitingBlocker.enabled = !IsOpen;
                waitingPanel.enabled = !IsOpen;
            }
            switchArt.color = IsOpen ? new Color(0.58f, 1f, 0.69f) :
                Color.Lerp(Color.white, new Color(1f, 0.64f, 0.33f), held / brakeSeconds);
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            float charge = held / brakeSeconds;
            float timer = crossing ? 1f : timeLeft / openSeconds;
            Color status = IsOpen ? Mint : Amber;
            Vector2 pad = (Vector2)transform.position + Vector2.up * 0.08f;
            const int segments = 12;
            for (int i = 0; i < segments; i++)
            {
                float fraction = (i + 0.5f) / segments;
                float distance = Mathf.Abs(fraction - 0.5f) * 2f;
                float alpha = IsOpen ? (distance <= timer ? 0.92f : 0.24f) : (distance <= charge ? 0.95f : 0.31f);
                Vector2 tick = pad + Vector2.right * Mathf.Lerp(-padHalfWidth, padHalfWidth, fraction);
                layer.Stroke(tick, tick + Vector2.right * (padHalfWidth / segments * 1.35f), 0.085f, Opacity(status, alpha));
            }

            Vector2 lamp = new Vector2(switchArt.bounds.center.x, switchArt.bounds.max.y + 0.18f);
            if (charge > 0f || IsOpen)
            {
                float pulse = Mathf.Repeat(EffectTime * (IsOpen ? 1.8f : 3.4f), 1f);
                layer.Ring(lamp, new Vector2(0.18f + 0.53f * pulse, 0.10f + 0.25f * pulse),
                    0.044f, Opacity(status, (1f - pulse) * 0.9f), 10);
            }

            if (!IsOpen || !layer.TryGetSpan(bridge, out Vector2 start, out Vector2 end)) return;

            Color rail = timer < 0.22f ? Color.Lerp(Coral, Amber, Mathf.PingPong(EffectTime * 7f, 1f)) : Mint;
            layer.Stroke(start, end, 0.065f, Opacity(rail, 0.77f));
            for (int i = 0; i < 8; i++)
            {
                float sweep = Mathf.Repeat(EffectTime * 0.52f + i / 8f, 1f);
                Vector2 point = Vector2.Lerp(start, end, sweep) + Vector2.up * 0.13f;
                layer.Chevron(point, Vector2.right, 0.16f, 0.048f, Opacity(rail, 0.83f));
            }
        }
    }
}
