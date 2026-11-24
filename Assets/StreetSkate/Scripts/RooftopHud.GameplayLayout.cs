using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        [SerializeField] private RectTransform gameplayHeader;
        [SerializeField] private RooftopHoldButton manualButton;

        private RooftopControlLayout controlLayout;
        private Vector2 gameplayFrameSize;

        internal RooftopHoldButton[] LayoutControls => holdButtons;
        internal RectTransform LayoutMeter => chargePanel != null ? (RectTransform)chargePanel.transform : null;

        private void BindGameplayLayout(RooftopSkater rider, bool enableManual)
        {
            foreach (RooftopHoldButton hold in holdButtons) hold.Bind(rider);
            if (manualButton != null)
            {
                manualButton.Bind(rider);
                manualButton.gameObject.SetActive(enableManual);
            }

            if (safeFrame == null || holdButtons.Length != 3) return;

            controlLayout = new RooftopControlLayout(holdButtons, LayoutMeter);
            Canvas.ForceUpdateCanvases();
            RefreshGameplayLayout();
        }

        private void RefreshGameplayLayout()
        {
            if (safeFrame == null || controlLayout == null) return;

            Vector2 size = safeFrame.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;

            gameplayFrameSize = size;
            float scale = RooftopControlLayout.Scale(size);
            if (gameplayHeader != null) gameplayHeader.localScale = Vector3.one * scale;
            if (chargePanel != null) chargePanel.transform.localScale = Vector3.one * scale;
            controlLayout.Resolve(size);
            foreach (RooftopHoldButton hold in holdButtons)
                controlLayout.Apply((RectTransform)hold.transform, hold.Action, size);
            if (manualButton != null) controlLayout.ApplyManual((RectTransform)manualButton.transform, size);
        }

        private void SetGameplayPanelsVisible(bool visible)
        {
            if (gameplayHeader != null) gameplayHeader.gameObject.SetActive(visible);
            if (chargePanel != null) chargePanel.SetActive(visible);
        }
    }
}
