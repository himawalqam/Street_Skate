using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopStuntBeacon : RooftopMechanism
    {
        [SerializeField] private SpriteRenderer signal;
        [SerializeField] private Vector2 takeoffWindow;
        [SerializeField] private Vector2 landingWindow;
        [SerializeField] private float safetyLine;

        private bool eligibleFlight;
        private float armedAt;

        public bool IsArmed { get; private set; }
        internal bool CanTeachBackflip => eligibleFlight && !IsArmed;
        protected override SpriteRenderer EffectAnchor => signal;

        private void OnEnable()
        {
            if (Rider == null) return;

            Rider.OllieLaunched += OnOllie;
            Rider.SomersaultLanded += OnSomersault;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Rider == null) return;

            Rider.OllieLaunched -= OnOllie;
            Rider.SomersaultLanded -= OnSomersault;
        }

        public override void ResetCycle()
        {
            eligibleFlight = false;
            IsArmed = false;
            armedAt = 0f;
            signal.color = new Color(1f, 0.57f, 0.33f);
        }

        protected override void Step(float step)
        {
            float x = Rider.TrackPosition.x;
            if (!IsArmed && x >= safetyLine && x <= safetyLine + 2.5f) Rider.TripHazard();
        }

        private void OnOllie()
        {
            float x = Rider.TrackPosition.x;
            eligibleFlight = x >= takeoffWindow.x && x <= takeoffWindow.y;
        }

        private void OnSomersault()
        {
            float x = Rider.TrackPosition.x;
            if (!eligibleFlight || x < landingWindow.x || x > landingWindow.y) return;

            if (!IsArmed) armedAt = EffectTime;
            IsArmed = true;
            signal.color = new Color(0.60f, 1f, 0.74f);
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Bounds beacon = signal.bounds;
            Vector2 lamp = new Vector2(beacon.center.x, beacon.max.y - 0.05f);
            Color status = IsArmed ? Mint : Amber;
            float pulse = Mathf.Repeat(EffectTime * (eligibleFlight ? 2.8f : 1.2f), 1f);
            layer.Ring(lamp, new Vector2(0.14f + pulse * 0.49f, 0.09f + pulse * 0.28f), 0.04f,
                Opacity(status, (1f - pulse) * 0.85f), 10);
            layer.Chevron(lamp + Vector2.up * (0.29f + pulse * 0.18f), Vector2.up, 0.18f, 0.042f,
                Opacity(status, 0.65f - pulse * 0.25f));
            if (!IsArmed) return;

            float age = Mathf.Clamp01((EffectTime - armedAt) / 0.72f);
            if (age >= 1f) return;

            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI / 4f;
                Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 start = lamp + ray * (0.2f + age * 0.98f);
                layer.Stroke(start, start + ray * 0.25f, 0.066f, 0.014f, Opacity(Pale, 1f - age), Opacity(Mint, 0f));
            }
        }
    }
}
