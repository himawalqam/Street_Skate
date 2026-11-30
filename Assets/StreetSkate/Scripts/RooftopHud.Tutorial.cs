using System;
using UnityEngine;
using UnityEngine.UI;
using Control = StreetSkate.RooftopSkater.Control;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        private static readonly Color TutorialDim = new Color(0.025f, 0.038f, 0.055f, 0.67f);
        private static readonly Color TutorialMint = new Color32(145, 246, 203, 255);
        private readonly Image[] tutorialCurtains = new Image[4];
        private readonly Image[] tutorialOutline = new Image[4];
        private RectTransform tutorialOverlay;
        private RectTransform tutorialTarget;
        private RectTransform tutorialCard;
        private Text tutorialTitle;
        private Text tutorialInstruction;
        private Text tutorialKey;
        private Image tutorialFill;

        internal bool ShowTutorial(string title, string instruction, Control control)
        {
            if (tutorialOverlay == null && !BuildTutorialOverlay()) return false;

            RooftopHoldButton button = Array.Find(holdButtons, hold => hold != null && hold.Action == control);
            tutorialTarget = button != null && button.gameObject.activeInHierarchy ? (RectTransform)button.transform : null;
            tutorialTitle.text = title;
            tutorialInstruction.text = instruction;
            tutorialKey.text = control == Control.Left ? "刹车   ·   Shift" : "跳跃   ·   Space";
            tutorialOverlay.gameObject.SetActive(true);
            tutorialOverlay.SetAsLastSibling();
            SetTutorialProgress(0f);
            return true;
        }

        internal void HideTutorial()
        {
            if (tutorialOverlay != null) tutorialOverlay.gameObject.SetActive(false);
        }

        internal void SetTutorialProgress(float progress)
        {
            if (tutorialOverlay == null || !tutorialOverlay.gameObject.activeSelf) return;

            float fill = Mathf.Clamp01(progress);
            Rect frame = tutorialOverlay.rect;
            float width = Mathf.Min(690f, frame.width * 0.82f);
            tutorialCard.sizeDelta = new Vector2(width, 146f);
            tutorialFill.rectTransform.anchorMax = new Vector2(fill, 0f);
            tutorialFill.enabled = fill > 0f;
            if (tutorialTarget == null)
            {
                SetTutorialRect(tutorialCurtains[0], frame.xMin, frame.yMin, frame.xMax, frame.yMax);
                for (int i = 1; i < 4; i++) tutorialCurtains[i].enabled = false;
                foreach (Image outline in tutorialOutline) outline.enabled = false;
                return;
            }

            Bounds target = RectTransformUtility.CalculateRelativeRectTransformBounds(tutorialOverlay, tutorialTarget);
            float left = Mathf.Clamp(target.min.x - 5f, frame.xMin, frame.xMax);
            float right = Mathf.Clamp(target.max.x + 5f, frame.xMin, frame.xMax);
            float bottom = Mathf.Clamp(target.min.y - 5f, frame.yMin, frame.yMax);
            float top = Mathf.Clamp(target.max.y + 5f, frame.yMin, frame.yMax);
            SetTutorialRect(tutorialCurtains[0], frame.xMin, frame.yMin, left, frame.yMax);
            SetTutorialRect(tutorialCurtains[1], right, frame.yMin, frame.xMax, frame.yMax);
            SetTutorialRect(tutorialCurtains[2], left, frame.yMin, right, bottom);
            SetTutorialRect(tutorialCurtains[3], left, top, right, frame.yMax);

            const float line = 2.5f;
            SetTutorialRect(tutorialOutline[0], left, bottom, right, bottom + line);
            SetTutorialRect(tutorialOutline[1], left, top - line, right, top);
            SetTutorialRect(tutorialOutline[2], left, bottom + line, left + line, top - line);
            SetTutorialRect(tutorialOutline[3], right - line, bottom + line, right, top - line);
            Color pulse = TutorialMint;
            pulse.a = Mathf.Lerp(0.72f, 1f, Mathf.PingPong(Time.unscaledTime * 1.8f, 1f));
            foreach (Image outline in tutorialOutline) outline.color = pulse;
        }

        private bool BuildTutorialOverlay()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return false;

            tutorialOverlay = new GameObject("Mechanism tutorial", typeof(RectTransform)).GetComponent<RectTransform>();
            tutorialOverlay.SetParent(canvas.rootCanvas.transform, false);
            tutorialOverlay.anchorMin = Vector2.zero;
            tutorialOverlay.anchorMax = Vector2.one;
            tutorialOverlay.sizeDelta = Vector2.zero;
            for (int i = 0; i < 4; i++)
                tutorialCurtains[i] = TutorialImage(tutorialOverlay, "Screen dimmer", TutorialDim, true);
            for (int i = 0; i < 4; i++)
                tutorialOutline[i] = TutorialImage(tutorialOverlay, "Button highlight", TutorialMint, false);

            Image card = TutorialImage(tutorialOverlay, "Instruction card", new Color32(17, 29, 44, 245), false);
            if (comicHud) RooftopComicUi.Plate(card, RooftopComicUi.Ink);
            tutorialCard = card.rectTransform;
            tutorialCard.anchorMin = new Vector2(0.5f, 0.77f);
            tutorialCard.anchorMax = tutorialCard.anchorMin;
            tutorialTitle = TutorialText(tutorialCard, "Mechanism name", 30, 38f, comicHud ? RooftopComicUi.Gold : TutorialMint);
            tutorialInstruction = TutorialText(tutorialCard, "Instruction", 23, -2f, comicHud ? RooftopComicUi.Paper : Color.white);
            tutorialKey = TutorialText(tutorialCard, "Keyboard binding", 18, -43f, TutorialMint);
            tutorialFill = TutorialImage(tutorialCard, "Hold progress", TutorialMint, false);
            RectTransform bar = tutorialFill.rectTransform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = Vector2.zero;
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = new Vector2(0f, 3f);
            return true;
        }

        private Text TutorialText(RectTransform parent, string name, int size, float y, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = statusLabel != null && statusLabel.font != null
                ? statusLabel.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            if (comicHud && name != "Instruction") label.fontStyle = FontStyle.Bold;
            label.color = color;
            label.raycastTarget = false;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(-24f, 40f);
            rect.anchoredPosition = new Vector2(0f, y);
            return label;
        }

        private static Image TutorialImage(RectTransform parent, string name, Color color, bool raycast)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static void SetTutorialRect(Image image, float left, float bottom, float right, float top)
        {
            image.enabled = right > left && top > bottom;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.one * 0.5f;
            rect.anchorMax = rect.anchorMin;
            rect.anchoredPosition = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);
            rect.sizeDelta = new Vector2(right - left, top - bottom);
        }
    }
}
