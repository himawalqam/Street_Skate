using UnityEngine;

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
                arrow.color = active ? new Color(0.58f, 1f, 0.93f, 0.76f) : new Color(0.70f, 0.52f, 0.41f, 0.17f);
            }
        }
    }
}
