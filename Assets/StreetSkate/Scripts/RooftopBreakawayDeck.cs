using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopBreakawayDeck : RooftopMechanism
    {
        [SerializeField] private Collider2D floor;
        [SerializeField] private SpriteRenderer deckArt;
        [SerializeField, Min(0.1f)] private float supportSeconds = 0.42f;

        private Vector3 rest;
        private float elapsed;
        private bool cracking;
        internal bool CanTeachExit => Rider.SupportedDeck == floor;
        internal Vector2 TutorialDeckEnd => new Vector2(floor.bounds.max.x, floor.bounds.max.y);
        protected override SpriteRenderer EffectAnchor => deckArt;

        private void Awake()
        {
            rest = deckArt.transform.localPosition;
            ResetCycle();
        }

        public override void ResetCycle()
        {
            elapsed = 0f;
            cracking = false;
            floor.enabled = true;
            deckArt.enabled = true;
            deckArt.color = Color.white;
            deckArt.transform.localPosition = rest;
        }

        protected override void Step(float step)
        {
            if (!cracking)
            {
                if (Rider.SupportedDeck != floor) return;

                cracking = true;
            }

            elapsed += step;
            float fall = elapsed - supportSeconds;
            if (fall <= 0f)
            {
                deckArt.color = Mathf.Repeat(elapsed, 0.1f) < 0.05f ? new Color(1f, 0.65f, 0.37f) : Color.white;
                return;
            }

            floor.enabled = false;
            deckArt.transform.localPosition = rest + Vector3.down * (8f * fall * fall);
            deckArt.color = new Color(1f, 0.76f, 0.58f, 1f - Mathf.Clamp01(fall * 1.8f));
            deckArt.enabled = fall < 0.56f;
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            if (!layer.TryGetSpan(floor, out Vector2 left, out Vector2 right)) return;

            float fall = elapsed - supportSeconds;
            if (fall <= 0f)
            {
                float heat = cracking ? Mathf.Clamp01(elapsed / supportSeconds) : 0f;
                layer.DeckLine(left, right, Color.Lerp(Steel * 1.9f, Amber, heat));
                if (!cracking) return;

                for (int i = 1; i <= 5; i++)
                {
                    Vector2 crack = Vector2.Lerp(left, right, i / 6f);
                    Vector2 bend = crack + new Vector2(-0.10f, -0.19f);
                    Color hot = Opacity(i % 2 == 0 ? Coral : Amber, 0.45f + heat * 0.55f);
                    layer.Stroke(crack + new Vector2(0.12f, 0.09f), bend, 0.044f, hot);
                    layer.Stroke(bend, crack + new Vector2(0.10f, -0.40f * heat - 0.19f), 0.035f, hot);
                }
                return;
            }

            float fade = 1f - Mathf.Clamp01(fall / 0.55f);
            if (fade <= 0f) return;

            for (int i = 0; i < 12; i++)
            {
                Vector2 chip = Vector2.Lerp(left, right, (i + 0.5f) / 12f)
                    + new Vector2((i % 3 - 1) * fall * 1.9f, (i % 4 - 1.5f) * fall - 7f * fall * fall);
                Vector2 face = new Vector2(0.13f + 0.055f * (i % 3), 0.075f * (i % 5 - 2));
                layer.Stroke(chip, chip + face, 0.085f, Opacity(i % 3 == 0 ? Steel : Amber, fade));
            }
        }
    }
}
