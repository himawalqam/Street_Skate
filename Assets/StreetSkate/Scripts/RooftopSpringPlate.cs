using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopSpringPlate : RooftopMechanism
    {
        [SerializeField] private Collider2D plate;
        [SerializeField] private SpriteRenderer springArt;
        [SerializeField] private Vector2 launchVelocity = new Vector2(20f, 15f);

        private Vector3 rest;
        private float compression;

        public int Bounces { get; private set; }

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
            if (compression <= 0f && Rider.SupportedDeck == plate)
            {
                compression = 1f;
                Rider.QueueSpringLaunch(launchVelocity);
                Bounces++;
            }
            else
            {
                compression = Mathf.Max(0f, compression - step * 4f);
            }

            UpdateAppearance();
        }

        private void UpdateAppearance()
        {
            springArt.transform.localPosition = rest + Vector3.down * (0.22f * compression);
            springArt.color = Color.Lerp(Color.white, new Color(1f, 0.76f, 0.39f), compression);
        }
    }
}
