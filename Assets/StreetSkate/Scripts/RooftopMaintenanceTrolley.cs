using UnityEngine;

namespace StreetSkate
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class RooftopMaintenanceTrolley : RooftopMechanism
    {
        [SerializeField] private SpriteRenderer vehicle;
        [SerializeField, Min(0.1f)] private float travel = 4f;
        [SerializeField, Min(2f)] private float period = 5f;
        [SerializeField, Range(0f, 1f)] private float startPhase = 0.4f;

        private Rigidbody2D body;
        private Vector2 dock;
        private float phase;
        private bool started;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            dock = body.position;
            ResetCycle();
        }

        public override void ResetCycle()
        {
            phase = startPhase;
            started = false;
            body.position = PositionAtPhase();
            vehicle.flipX = phase < 0.5f;
        }

        protected override void Step(float step)
        {
            if (!started)
            {
                if (Rider.TrackPosition.x < dock.x - travel - 15f) return;

                started = true;
            }

            phase = Mathf.Repeat(phase + step / period, 1f);
            body.MovePosition(PositionAtPhase());
            vehicle.flipX = phase < 0.5f;
        }

        private Vector2 PositionAtPhase()
        {
            return dock + Vector2.right * (travel * Mathf.Cos(phase * Mathf.PI * 2f));
        }
    }
}
