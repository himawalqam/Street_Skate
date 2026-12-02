using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopLandingSwitch : RooftopMechanism
    {
        [SerializeField] private EdgeCollider2D landingPad;
        [SerializeField] private EdgeCollider2D hingedRoof;
        [SerializeField] private SpriteRenderer hingeArt;

        private const float LowAngle = -5f;
        private const float HighAngle = 17f;
        private const float RotationSeconds = 0.14f;
        private float turnTime;
        private bool selected;
        private bool upperRoute;

        internal Vector2 PadCenter => landingPad.bounds.center;
        protected override SpriteRenderer EffectAnchor => hingeArt;

        public override void ResetCycle()
        {
            selected = false;
            upperRoute = false;
            turnTime = 0f;
            SetHingeAngle(LowAngle);
        }

        protected override void Step(float step)
        {
            if (!selected && Rider.SupportedDeck == landingPad)
            {
                selected = true;
                upperRoute = Rider.TrackPosition.x >= landingPad.bounds.center.x;
            }

            if (!upperRoute || turnTime >= RotationSeconds) return;

            turnTime = Mathf.Min(RotationSeconds, turnTime + step);
            SetHingeAngle(Mathf.SmoothStep(LowAngle, HighAngle, turnTime / RotationSeconds));
        }

        private void SetHingeAngle(float angle)
        {
            hingedRoof.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            if (!layer.TryGetSpan(landingPad, out Vector2 left, out Vector2 right)) return;

            Vector2 middle = Vector2.Lerp(left, right, 0.5f);
            layer.DeckLine(left, middle, selected && !upperRoute ? Pale : Steel);
            layer.DeckLine(middle, right, selected && upperRoute ? Pale : Amber);
            layer.Chevron(Vector2.Lerp(left, middle, 0.5f) + Vector2.up * 0.20f,
                Vector2.right, 0.55f, 0.075f, Steel);
            layer.Chevron(Vector2.Lerp(middle, right, 0.5f) + Vector2.up * 0.25f,
                new Vector2(0.8f, 0.6f), 0.55f, 0.075f, Amber);
            if (layer.TryGetSpan(hingedRoof, out Vector2 axle, out Vector2 tip))
                layer.DeckLine(axle, tip, upperRoute ? Amber : Steel);
        }
    }
}
