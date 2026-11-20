using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopStuntBeacon : RooftopMechanism
    {
        [SerializeField] private SpriteRenderer signal;
        [SerializeField] private Vector2 takeoffWindow;
        [SerializeField] private Vector2 landingWindow;
        [SerializeField] private float safetyLine;

        private bool eligibleFlight;

        public bool IsArmed { get; private set; }

        private void OnEnable()
        {
            if (Rider == null) return;

            Rider.OllieLaunched += OnOllie;
            Rider.SomersaultLanded += OnSomersault;
        }

        private void OnDisable()
        {
            if (Rider == null) return;

            Rider.OllieLaunched -= OnOllie;
            Rider.SomersaultLanded -= OnSomersault;
        }

        public override void ResetCycle()
        {
            eligibleFlight = false;
            IsArmed = false;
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

            IsArmed = true;
            signal.color = new Color(0.60f, 1f, 0.74f);
        }
    }
}
