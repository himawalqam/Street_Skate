using UnityEngine;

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
    }
}
