using UnityEngine;

namespace StreetSkate
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class RooftopLift : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float travel = 0.86f;
        [SerializeField] private float horizontalTravel;
        [SerializeField, Min(2f)] private float period = 5.6f;
        [SerializeField, Range(0f, 1f)] private float phaseOffset;

        private Rigidbody2D body;
        private Vector2 dock;
        private float phase;
        private bool paused = true;

        public float VerticalSpeed { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            dock = body.position;
            ResetCycle();
        }

        public void ResetCycle()
        {
            phase = phaseOffset;
            VerticalSpeed = 0f;
            body.position = PositionAt(phase);
        }

        public void SetPaused(bool value)
        {
            paused = value;
            if (paused) VerticalSpeed = 0f;
        }

        private void FixedUpdate()
        {
            if (!paused) Advance(Time.fixedDeltaTime);
        }

        private void Advance(float step)
        {
            phase = Mathf.Repeat(phase + step / period, 1f);
            Vector2 next = PositionAt(phase);
            VerticalSpeed = (next.y - body.position.y) / step;
            body.MovePosition(next);
        }

        private Vector2 PositionAt(float normalized)
        {
            float rise = 0.5f - 0.5f * Mathf.Cos(normalized * Mathf.PI * 2f);
            return dock + new Vector2(horizontalTravel, travel) * rise;
        }
    }
}
