using UnityEngine;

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

        private float held;
        private float timeLeft;

        public bool IsOpen => timeLeft > 0f;

        public override void ResetCycle()
        {
            held = 0f;
            timeLeft = 0f;
            UpdateState();
        }

        protected override void Step(float step)
        {
            Vector2 delta = Rider.TrackPosition - (Vector2)transform.position;
            bool onPad = Mathf.Abs(delta.x) <= padHalfWidth && Mathf.Abs(delta.y) < 0.6f && Rider.IsOnDeck;
            bool holdingBrake = onPad && Rider.IsHoldingBrake && Mathf.Abs(Rider.HorizontalSpeed) < 1.45f;
            held = holdingBrake ? Mathf.Min(held + step, brakeSeconds) : 0f;
            timeLeft = held >= brakeSeconds ? openSeconds : Mathf.Max(0f, timeLeft - step);
            UpdateState();
        }

        private void UpdateState()
        {
            bridge.enabled = IsOpen;
            bridgeArt.color = IsOpen ? Color.white : new Color(0.52f, 0.65f, 0.74f, 0.25f);
            switchArt.color = IsOpen ? new Color(0.58f, 1f, 0.69f) :
                Color.Lerp(Color.white, new Color(1f, 0.64f, 0.33f), held / brakeSeconds);
        }
    }
}
