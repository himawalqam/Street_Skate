using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopTutorialPage
    {
        internal const string Title = "滑板图解";
        private static readonly Color InactiveTopic = new Color32(48, 70, 84, 255);
        private static readonly (string title, string image)[] Topics =
        {
            ("加速、刹车与跳跃", "01-controls"),
            ("挂钩甩线", "02-hook"),
            ("低顶管道", "03-duct"),
            ("磨杆供电", "04-grind"),
            ("弧坡与圆环", "05-curves"),
            ("刹车桥", "06-brake-bridge"),
            ("弹射板与风扇", "07-launch"),
            ("蓄能踏板与滚轮", "08-kinetic"),
            ("落点开关与升降台", "09-platforms"),
            ("巡逻车与裂缝板", "10-obstacles"),
            ("信标与吊梁接力", "11-relay")
        };

        private readonly Font font;
        private readonly bool webFont;
        private readonly Action playClick;
        private readonly Button[] topicButtons = new Button[Topics.Length];
        private readonly Image illustration;
        private int selected;

        internal GameObject Root { get; }
        internal RectTransform Card { get; }
        internal Button ActiveTopic => topicButtons[selected];

        internal RooftopTutorialPage(RectTransform parent, Font font, bool webFont, Action playClick, Action back)
        {
            this.font = font;
            this.webFont = webFont;
            this.playClick = playClick;
            var backdrop = CreateImage(parent, "Tutorial", true);
            Root = backdrop.gameObject;
            Root.SetActive(false);
            RooftopScreenLayout.Stretch(backdrop.rectTransform);
            backdrop.color = new Color32(10, 22, 36, 230);

            var plate = CreateImage(backdrop.rectTransform, "Tutorial card", false);
            Card = plate.rectTransform;
            Card.sizeDelta = new Vector2(1620f, 920f);
            RooftopComicUi.Plate(plate, RooftopComicUi.Ink);
            AddLabel(Card, Title, new Vector2(40f, -24f), new Vector2(300f, 72f), 51);
            AddButton("返回主页", new Vector2(1360f, -30f), new Vector2(220f, 62f), back);

            for (int i = 0; i < Topics.Length; i++)
            {
                int index = i;
                topicButtons[i] = AddButton(Topics[i].title, new Vector2(40f, -116f - 70f * i),
                    new Vector2(320f, 60f), () =>
                    {
                        playClick();
                        Select(index);
                    });
            }

            illustration = CreateImage(Card, "Illustrated instructions", false);
            Place(illustration.rectTransform, new Vector2(386f, -116f), new Vector2(1194f, 770f));
            illustration.preserveAspect = true;
            Select(0);
        }

        private void Select(int index)
        {
            topicButtons[selected].image.color = InactiveTopic;
            selected = index;
            topicButtons[selected].image.color = new Color32(40, 116, 112, 255);
            illustration.sprite = Resources.Load<Sprite>("Tutorial/" + Topics[selected].image);
        }

        private Button AddButton(string caption, Vector2 topLeft, Vector2 size, Action onClick)
        {
            var image = CreateImage(Card, caption, true);
            Place(image.rectTransform, topLeft, size);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            RooftopComicUi.Button(button, InactiveTopic);
            button.onClick.AddListener(() => onClick());
            Text label = AddLabel(image.rectTransform, caption, new Vector2(14f, 0f), size - new Vector2(28f, 0f), 30);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Text AddLabel(RectTransform parent, string caption, Vector2 topLeft, Vector2 size, int fontSize)
        {
            var label = new GameObject(caption, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = font;
            if (webFont) RooftopScreenLayout.SetWebFont(label, font);
            label.text = caption;
            label.raycastTarget = false;
            RooftopComicUi.PlaceText(label, topLeft, size, fontSize, RooftopComicUi.Paper);
            return label;
        }

        private static Image CreateImage(RectTransform parent, string name, bool raycast)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = raycast;
            return image;
        }

        private static void Place(RectTransform rect, Vector2 topLeft, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
        }
    }
}
