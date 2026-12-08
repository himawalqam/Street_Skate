using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        [SerializeField] private RectTransform gameplayHeader;
        [SerializeField] private RectTransform levelsBlock;
        [SerializeField] private RectTransform mastheadBlock;
        [SerializeField] private RectTransform statusBlock;
        [SerializeField] private RectTransform routeBlock;
        [SerializeField] private RectTransform scoreboardBlock;
        [SerializeField] private RooftopHoldButton manualButton;

        // 顶部信息簇的设计尺寸（scale = 1 时，单位与 HUD 1280x720 基准一致）。
        private const float HeaderMargin = 24f;
        private const float HeaderLevelsWidth = 86f;
        private const float HeaderLevelsHeight = 52f;
        private const float HeaderMastheadWidth = 153f;
        private const float HeaderLevelsGap = 10f;
        private const float HeaderRouteWidth = 238f;
        private const float HeaderPanelHeight = 68f;
        private const float HeaderRowTop = 20f;
        private const float HeaderStatusTop = 96f;
        private const float HeaderGap = 24f;
        private const float HeaderBaseScale = 1.42f;
        private const float HeaderMinScale = 0.5f;

        // 左簇右缘（Masthead 结束）与 Route 半宽之和，用于计算不重叠的最大缩放。
        private const float HeaderLeftExtent = HeaderMargin + HeaderLevelsWidth + HeaderLevelsGap + HeaderMastheadWidth;
        private const float HeaderRouteHalf = HeaderRouteWidth * 0.5f;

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

            ResolveHeaderModules();
            ConfigureTutorialBar();
            controlLayout = new RooftopControlLayout(holdButtons);
            if (chargePanel != null)
            {
                foreach (Graphic graphic in chargePanel.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;

                Transform meter = chargePanel.transform;
                Transform controls = touchControls != null ? touchControls.transform : null;
                if (controls != null && meter.parent == controls.parent && meter.GetSiblingIndex() > controls.GetSiblingIndex())
                    meter.SetSiblingIndex(controls.GetSiblingIndex());
            }
            Canvas.ForceUpdateCanvases();
            RefreshGameplayLayout();
        }

        /// <summary>
        /// 兼容旧预制体：序列化引用缺失时按固定路径补齐，避免整块布局失效。
        /// </summary>
        private void ResolveHeaderModules()
        {
            if (gameplayHeader == null) gameplayHeader = transform as RectTransform;
            if (levelsBlock == null) levelsBlock = FindHeader("Levels");
            if (mastheadBlock == null) mastheadBlock = FindHeader("Masthead");
            if (statusBlock == null) statusBlock = FindHeader("Action status");
            if (routeBlock == null) routeBlock = FindHeader("Route");
            if (scoreboardBlock == null) scoreboardBlock = FindHeader("Scoreboard");
        }

        private RectTransform FindHeader(string childName)
        {
            Transform host = safeFrame != null ? safeFrame : transform;
            Transform found = host.Find("Race information/" + childName);
            return found as RectTransform;
        }

        /// <summary>
        /// 顶部信息簇：容器本身保持 Stretch 不缩放，只按可用宽度等比缩放各模块，
        /// 并用锚点（左 / 中 / 右）完成横向响应式定位。
        /// </summary>
        private void RefreshGameplayLayout()
        {
            if (safeFrame == null) return;

            Vector2 size = safeFrame.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;

            gameplayFrameSize = size;
            float scale = ResolveHeaderScale(size.x);
            ApplyHeaderModules(scale, size.x);
            if (chargePanel != null) chargePanel.transform.localScale = Vector3.one * RooftopControlLayout.MeterScale(size);

            if (controlLayout == null) return;

            controlLayout.Resolve(size);
            foreach (RooftopHoldButton hold in holdButtons)
                controlLayout.Apply((RectTransform)hold.transform, hold.Action, size);
            if (manualButton != null) controlLayout.ApplyManual((RectTransform)manualButton.transform, size);
        }

        /// <summary>
        /// 触屏设备放大，宽度不足时整体等比缩小，
        /// 保证左簇与居中的 Route 不重叠。
        /// </summary>
        internal static float ResolveHeaderScale(float width)
        {
            float preferred = RooftopScreenLayout.UseLargerControls ? HeaderBaseScale : 1f;
            float capacity = (width * 0.5f - HeaderGap) / (HeaderLeftExtent + HeaderRouteHalf);
            return Mathf.Max(HeaderMinScale, Mathf.Min(preferred, capacity));
        }

        private void ApplyHeaderModules(float scale, float availableWidth)
        {
            // 要求：不允许对整个 Stretch 容器做倍率缩放。
            if (gameplayHeader != null) gameplayHeader.localScale = Vector3.one;

            float top = -HeaderRowTop * scale;
            float mastheadLeft = HeaderMargin + HeaderLevelsWidth + HeaderLevelsGap;
            PlaceHeader(mastheadBlock, new Vector2(mastheadLeft * scale, top), scale);
            float levelsInset = (HeaderPanelHeight - HeaderLevelsHeight) * 0.5f;
            PlaceHeader(levelsBlock, new Vector2(HeaderMargin * scale, top - levelsInset * scale), scale);
            if (statusBlock != null)
            {
                float width = Mathf.Clamp(availableWidth / scale - HeaderMargin * 2f, 0f, TutorialBarWidth);
                statusBlock.sizeDelta = new Vector2(width, TutorialBarHeight);
                PlaceHeader(statusBlock, new Vector2(HeaderMargin * scale, -HeaderStatusTop * scale), scale);
            }
            // Route 居中、Scoreboard 贴右，锚点负责定位，只同步缩放与纵向偏移。
            PlaceHeader(routeBlock, new Vector2(0f, top), scale);
            PlaceHeader(scoreboardBlock, new Vector2(-HeaderMargin * scale, top), scale);
        }

        private static void PlaceHeader(RectTransform block, Vector2 position, float scale)
        {
            if (block == null) return;

            // sizeDelta 保持设计尺寸，缩放统一由 localScale 承担，避免两处重复生效。
            block.anchoredPosition = position;
            block.localScale = Vector3.one * scale;
        }

        private void SetGameplayPanelsVisible(bool visible)
        {
            if (gameplayHeader != null) gameplayHeader.gameObject.SetActive(visible);
            if (chargePanel != null) chargePanel.SetActive(visible);
        }
    }
}
