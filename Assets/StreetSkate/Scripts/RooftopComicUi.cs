using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public static class RooftopComicUi
    {
        internal static readonly Color Ink = new Color32(8, 28, 49, 255);
        internal static readonly Color Flame = new Color32(255, 128, 58, 255);
        internal static readonly Color Slate = new Color32(32, 62, 84, 255);
        public static readonly Color Paper = new Color32(255, 240, 205, 255);
        internal static readonly Color Gold = new Color32(255, 212, 59, 255);
        internal static readonly Color Dull = new Color32(131, 155, 169, 255);
        internal static readonly Color HudInk = new Color32(10, 34, 47, 244);
        internal static readonly Color HudTeal = new Color32(125, 213, 202, 255);

        private static readonly Color32[] DistrictColors =
        {
            new Color32(123, 207, 225, 255), new Color32(244, 193, 77, 255),
            new Color32(111, 214, 194, 255), new Color32(245, 157, 133, 255), new Color32(156, 171, 247, 255)
        };

        private static Sprite plate;
        private static Sprite star;

        internal static Color District(int stage) => DistrictColors[Mathf.Clamp(stage / 4, 0, DistrictColors.Length - 1)];

        internal static void Plate(Image image, Color color)
        {
            if (image == null) return;
            if (plate == null) plate = Resources.Load<Sprite>("Urban Comic/Cut Plate");
            image.sprite = plate;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static void Flat(Image image, Color color)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = color;
        }

        internal static void Button(Selectable button, Color color)
        {
            if (button == null) return;
            Plate(button.targetGraphic as Image, color);
            button.transition = Selectable.Transition.ColorTint;
            var states = button.colors;
            states.normalColor = Color.white;
            states.highlightedColor = new Color32(255, 231, 179, 255);
            states.selectedColor = states.highlightedColor;
            states.pressedColor = new Color32(190, 221, 225, 255);
            states.disabledColor = new Color32(147, 160, 176, 255);
            button.colors = states;
        }

        internal static void SkinOverlay(GameObject root)
        {
            if (root == null || root.transform.childCount == 0) return;
            if (root.TryGetComponent(out Image backdrop)) backdrop.color = new Color32(10, 22, 36, 216);
            Transform card = root.transform.GetChild(0);
            Plate(card.GetComponent<Image>(), Ink);
            foreach (Button item in card.GetComponentsInChildren<Button>(true))
                Button(item, Slate);
        }

        internal static void Emphasize(Button button, Color background)
        {
            if (button == null) return;
            Button(button, background);
            var text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.color = Ink;
        }

        internal static Image[] CreateStars(RectTransform parent, Vector2 anchor, Vector2 offset, float size)
        {
            if (star == null) star = Resources.Load<Sprite>("Urban Comic/Star");
            Image[] icons = FindStars(parent);
            for (int index = 0; index < icons.Length; index++)
            {
                Image image = icons[index] ?? Decoration(parent, "Rating star " + (index + 1), Dull);
                image.sprite = star;
                var rect = image.rectTransform;
                rect.anchorMin = anchor;
                rect.anchorMax = anchor;
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = Vector2.one * size;
                rect.anchoredPosition = offset + Vector2.right * index * (size + 3f);
                icons[index] = image;
            }
            return icons;
        }

        internal static Image[] FindStars(RectTransform parent)
        {
            var icons = new Image[3];
            for (int index = 0; index < icons.Length; index++)
                icons[index] = parent.Find("Rating star " + (index + 1))?.GetComponent<Image>();
            return icons;
        }

        public static Image Decoration(RectTransform parent, string name, Color color)
        {
            Image image = parent.Find(name)?.GetComponent<Image>();
            if (image == null)
            {
                image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(parent, false);
            }
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static void ShowStars(Image[] icons, bool visible, int earned)
        {
            for (int index = 0; index < icons.Length; index++)
            {
                if (icons[index] == null) continue;
                icons[index].enabled = visible;
                icons[index].color = index < earned ? Gold : Dull;
            }
        }

        public static void PlaceText(Text label, Vector2 topLeft, Vector2 size, int fontSize, Color color)
        {
            RectTransform rect = label.rectTransform;
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.up;
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Max(13, fontSize * 2 / 3);
            label.resizeTextMaxSize = fontSize;
        }
    }
}
