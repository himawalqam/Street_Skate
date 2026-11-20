using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        private const float ManualInputWindow = 0.22f;
        private const float ManualLandingWindow = 0.18f;
        private const float MinimumManualTime = 0.18f;

        private bool manualKeyHeld;
        private bool manualTouchHeld;
        private bool wasOnManualSurface;
        private float manualBuffer;
        private float manualLandingGrace;
        private float manualTime;
        private float manualPitch;
        private Quaternion manualRestRotation;

        internal Collider2D ManualSurface { get; set; }
        internal Collider2D SupportedDeck { get; private set; }
        internal bool IsManual { get; private set; }
        internal bool ManualQualified => IsManual && manualTime >= MinimumManualTime;

        private void SetManualInput(bool held, bool touch)
        {
            if (ManualSurface == null) return;

            bool previouslyHeld = manualKeyHeld || manualTouchHeld;
            if (touch) manualTouchHeld = held;
            else manualKeyHeld = held;
            if (held && !previouslyHeld) manualBuffer = ManualInputWindow;
        }

        private void UpdateManual(float step, float speed)
        {
            if (ManualSurface == null) return;

            bool onBridge = IsOnDeck && SupportedDeck == ManualSurface;
            if (onBridge && !wasOnManualSurface) manualLandingGrace = ManualLandingWindow;
            wasOnManualSurface = onBridge;

            bool canBalance = onBridge && !braking && !HitBarrier && speed >= 3f && (manualKeyHeld || manualTouchHeld);
            if (canBalance && !IsManual && manualLandingGrace > 0f && manualBuffer > 0f)
            {
                IsManual = true;
                manualBuffer = 0f;
            }

            IsManual &= canBalance;
            manualTime = IsManual ? manualTime + step : 0f;
            manualBuffer = Mathf.Max(0f, manualBuffer - step);
            manualLandingGrace = onBridge ? Mathf.Max(0f, manualLandingGrace - step) : 0f;
        }

        private void ApplyManualPose()
        {
            if (!IsManual && Mathf.Approximately(manualPitch, 0f)) return;

            manualPitch = Mathf.MoveTowards(manualPitch, IsManual ? 9f : 0f, Time.deltaTime * 130f);
            visual.localRotation = manualRestRotation * Quaternion.Euler(0f, 0f, manualPitch);
        }

        private void ResetManual()
        {
            manualKeyHeld = false;
            manualTouchHeld = false;
            wasOnManualSurface = false;
            manualBuffer = 0f;
            manualLandingGrace = 0f;
            manualTime = 0f;
            IsManual = false;
            SupportedDeck = null;
            if (visual != null && !Mathf.Approximately(manualPitch, 0f)) visual.localRotation = manualRestRotation;
            manualPitch = 0f;
        }
    }
}
