using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopGate : MonoBehaviour
    {
        [SerializeField] private Transform panel;
        [SerializeField] private BoxCollider2D blocker;
        [SerializeField] private SpriteRenderer signal;
        [SerializeField] private Transform rider;
        [SerializeField, Range(0f, 7f)] private float phaseOffset;
        [SerializeField, Min(0f)] private float startDistance;

        private const float WarningStarts = 1.35f;
        private const float OpeningStarts = 2.25f;
        private const float OpenAt = 2.85f;
        private const float ClosingStarts = 6.45f;
        private const float CycleEnd = 7.15f;
        private const float Travel = 2.45f;
        private static readonly Color StopColor = new Color32(246, 93, 69, 255);
        private static readonly Color CautionColor = new Color32(255, 203, 65, 255);
        private static readonly Color GoColor = new Color32(117, 243, 179, 255);

        private float phase;
        private float panelRestY;
        private bool paused = true;
        private bool started;

        public bool CanPass => !blocker.enabled;

        private void Awake()
        {
            panelRestY = panel.localPosition.y;
            ResetCycle();
        }

        public void ResetCycle()
        {
            phase = phaseOffset;
            started = startDistance <= 0f;
            ApplyPhase();
        }

        public void SetPaused(bool value)
        {
            paused = value;
        }

        private void FixedUpdate()
        {
            if (!paused) Advance(Time.fixedDeltaTime);
        }

        private void Advance(float seconds)
        {
            Vector3 delta = rider.position - transform.position;
            if (!started)
            {
                if (delta.x < -startDistance) return;
                started = true;
            }

            // Keep the passage open while the rider is inside it.
            if (phase >= ClosingStarts - 0.24f && phase <= ClosingStarts &&
                Mathf.Abs(delta.x) < 1.05f && delta.y > -0.3f && delta.y < 1.95f)
            {
                phase = ClosingStarts - 0.24f;
            }
            else
            {
                phase = Mathf.Repeat(phase + seconds, CycleEnd);
            }

            ApplyPhase();
        }

        private void ApplyPhase()
        {
            float opening = Mathf.InverseLerp(OpeningStarts, OpenAt, phase);
            float closing = 1f - Mathf.InverseLerp(ClosingStarts, CycleEnd, phase);
            float raised = Mathf.SmoothStep(0f, 1f, Mathf.Min(opening, closing));
            Vector3 position = panel.localPosition;
            position.y = panelRestY + Travel * raised;
            panel.localPosition = position;
            blocker.enabled = raised < 0.58f;
            bool warning = phase >= WarningStarts && phase < OpenAt || phase >= ClosingStarts - 0.62f;
            signal.color = warning ? Color.Lerp(StopColor, CautionColor, Mathf.PingPong(phase * 4f, 1f)) :
                CanPass ? GoColor : StopColor;
        }
    }
}
