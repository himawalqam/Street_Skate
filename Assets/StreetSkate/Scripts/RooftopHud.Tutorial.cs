using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        private const float TutorialBarWidth = 448f;
        private const float TutorialBarHeight = 32f;
        private const int TutorialFontSize = 18;
        private const string BasicControlsGuide = "按住加速前进 · 按住跳跃蓄力，松手起跳";
        private const float TutorialShadeAlpha = 0.55f;
        private const float TutorialCutoutPadding = 10f;
        private readonly Vector3[] tutorialButtonCorners = new Vector3[4];
        private RectTransform tutorialOverlay;
        private RectTransform tutorialButton;
        private Image[] tutorialShade;
        private Text tutorialLabel;
        private Outline tutorialOutline;

        internal void ShowTutorial(string prompt, RooftopSkater.Control action = RooftopSkater.Control.Jump)
        {
            if (tutorialOverlay == null) CreateTutorialOverlay();
            if (tutorialOverlay == null) return;

            SelectTutorialButton(action);
            SetTutorialPrompt(prompt);
            SetTutorialShadeBounds(tutorialShade[0], Vector2.zero, Vector2.one);
            for (int i = 1; i < tutorialShade.Length; i++) tutorialShade[i].gameObject.SetActive(false);
            tutorialOverlay.SetAsLastSibling();
            tutorialOverlay.gameObject.SetActive(true);
            SetTutorialReveal(0f);
        }

        internal void SetTutorialPrompt(string prompt) => tutorialLabel.text = prompt;

        internal void SetTutorialReveal(float progress)
        {
            if (tutorialOverlay == null) return;

            tutorialShade[0].color = new Color(0f, 0f, 0f, progress * TutorialShadeAlpha);
            if (progress < 1f) return;

            tutorialLabel.gameObject.SetActive(true);
            if (tutorialOutline != null)
            {
                tutorialOutline.enabled = true;
                RefreshTutorialCutout();
                for (int i = 1; i < tutorialShade.Length; i++) tutorialShade[i].gameObject.SetActive(true);
            }
        }

        internal void HideTutorial()
        {
            if (tutorialOverlay != null) tutorialOverlay.gameObject.SetActive(false);
            if (tutorialLabel != null) tutorialLabel.gameObject.SetActive(false);
            if (tutorialOutline != null) tutorialOutline.enabled = false;
        }

        private void CreateTutorialOverlay()
        {
            RectTransform canvasFrame = safeFrame != null ? safeFrame.parent as RectTransform : transform as RectTransform;
            if (canvasFrame == null) return;

            tutorialOverlay = new GameObject("Control tutorial", typeof(RectTransform)).GetComponent<RectTransform>();
            tutorialOverlay.SetParent(canvasFrame, false);
            RooftopScreenLayout.Stretch(tutorialOverlay);
            tutorialOverlay.gameObject.SetActive(false);

            tutorialShade = new Image[4];
            Color shade = new Color(0f, 0f, 0f, TutorialShadeAlpha);
            for (int i = 0; i < tutorialShade.Length; i++)
            {
                tutorialShade[i] = RooftopComicUi.Decoration(tutorialOverlay, $"Shade {i}", shade);
                RooftopScreenLayout.Stretch(tutorialShade[i].rectTransform);
            }

            var label = new GameObject("Control prompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            label.transform.SetParent(tutorialOverlay, false);
            tutorialLabel = label.GetComponent<Text>();
            tutorialLabel.font = statusLabel != null ? statusLabel.font : HazardFont;
            tutorialLabel.fontSize = 32;
            tutorialLabel.fontStyle = FontStyle.Bold;
            tutorialLabel.color = RooftopComicUi.Paper;
            tutorialLabel.alignment = TextAnchor.MiddleCenter;
            tutorialLabel.raycastTarget = false;
            tutorialLabel.rectTransform.anchorMin = new Vector2(0.15f, 0.69f);
            tutorialLabel.rectTransform.anchorMax = new Vector2(0.85f, 0.79f);
            tutorialLabel.rectTransform.offsetMin = Vector2.zero;
            tutorialLabel.rectTransform.offsetMax = Vector2.zero;
            label.SetActive(false);
        }

        private void SelectTutorialButton(RooftopSkater.Control action)
        {
            if (tutorialOutline != null) tutorialOutline.enabled = false;
            tutorialButton = null;
            tutorialOutline = null;

            foreach (RooftopHoldButton hold in holdButtons)
            {
                if (hold == null || hold.Action != action) continue;

                tutorialButton = (RectTransform)hold.transform;
                tutorialOutline = hold.gameObject.AddComponent<Outline>();
                tutorialOutline.effectColor = RooftopComicUi.Gold;
                tutorialOutline.effectDistance = new Vector2(5f, -5f);
                tutorialOutline.enabled = false;
                break;
            }
        }

        private void RefreshTutorialCutout()
        {
            if (tutorialOutline == null || !tutorialOutline.enabled) return;

            tutorialButton.GetWorldCorners(tutorialButtonCorners);
            Rect frame = tutorialOverlay.rect;
            Vector2 lower = tutorialOverlay.InverseTransformPoint(tutorialButtonCorners[0]);
            Vector2 upper = tutorialOverlay.InverseTransformPoint(tutorialButtonCorners[2]);
            Vector2 min = new Vector2(Mathf.InverseLerp(frame.xMin, frame.xMax, lower.x - TutorialCutoutPadding),
                Mathf.InverseLerp(frame.yMin, frame.yMax, lower.y - TutorialCutoutPadding));
            Vector2 max = new Vector2(Mathf.InverseLerp(frame.xMin, frame.xMax, upper.x + TutorialCutoutPadding),
                Mathf.InverseLerp(frame.yMin, frame.yMax, upper.y + TutorialCutoutPadding));

            SetTutorialShadeBounds(tutorialShade[0], Vector2.zero, new Vector2(min.x, 1f));
            SetTutorialShadeBounds(tutorialShade[1], new Vector2(max.x, 0f), Vector2.one);
            SetTutorialShadeBounds(tutorialShade[2], new Vector2(min.x, 0f), new Vector2(max.x, min.y));
            SetTutorialShadeBounds(tutorialShade[3], new Vector2(min.x, max.y), new Vector2(max.x, 1f));
        }

        private static void SetTutorialShadeBounds(Image image, Vector2 min, Vector2 max)
        {
            RectTransform rect = image.rectTransform;
            if (rect.anchorMin != min) rect.anchorMin = min;
            if (rect.anchorMax != max) rect.anchorMax = max;
        }

        private void SetActionStatus(string status)
        {
            if (statusLabel == null) return;

            if (statusLabel.text != status) statusLabel.text = status;
            GameObject panel = statusLabel.transform.parent.gameObject;
            bool visible = status.Length > 0;
            if (panel.activeSelf != visible) panel.SetActive(visible);
        }

        private void ConfigureTutorialBar()
        {
            if (statusLabel == null) return;

            statusLabel.fontSize = TutorialFontSize;
            statusLabel.resizeTextForBestFit = true;
            statusLabel.resizeTextMinSize = 14;
            statusLabel.resizeTextMaxSize = TutorialFontSize;
            statusLabel.rectTransform.offsetMin = new Vector2(18f, 0f);
            statusLabel.rectTransform.offsetMax = new Vector2(-20f, 0f);
        }
    }
}
