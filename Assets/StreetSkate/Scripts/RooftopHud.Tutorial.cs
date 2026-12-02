using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        private const float TutorialBarWidth = 640f;
        private const float TutorialBarHeight = 44f;
        private const int TutorialFontSize = 25;

        private static string BasicControlsGuide => RooftopScreenLayout.UseLargerControls
            ? "按住加速前进 · 按住跳跃蓄力，松手起跳"
            : "D 加速 · Shift 刹车 · 按住 Space 蓄力，松开起跳";

        private void ConfigureTutorialBar()
        {
            if (statusLabel == null) return;

            statusLabel.fontSize = TutorialFontSize;
            statusLabel.resizeTextForBestFit = true;
            statusLabel.resizeTextMinSize = 19;
            statusLabel.resizeTextMaxSize = TutorialFontSize;
            statusLabel.rectTransform.offsetMin = new Vector2(14f, 0f);
            statusLabel.rectTransform.offsetMax = new Vector2(-20f, 0f);
        }
    }
}
