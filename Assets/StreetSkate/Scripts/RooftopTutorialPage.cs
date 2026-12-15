using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    internal sealed class RooftopTutorialPage
    {
        internal const string Title = "滑板图解";

        // Each plate has three beats. Text stays in uGUI so it remains sharp at the device scale.
        private static readonly (string title, string image, (string action, string detail)[] steps)[] Topics =
        {
            ("挂钩甩线", "02-hook", new[]
            {
                ("蓄力起跳", "在屋檐按住跳跃，\n松手后飞向挂点。"),
                ("空中再按", "离地后再次按住跳跃，\n抓住前方挂点。"),
                ("亮绿松手", "挂点变绿时松开跳跃，\n顺势飞向对面的接板区。")
            }),
            ("低顶管道", "03-duct", new[]
            {
                ("提前蹲下", "靠近管道入口时，\n按住跳跃压低身体。"),
                ("保持低姿态", "按住跳跃不松手，\n贴着屋顶滑过管道。"),
                ("出管再松手", "等身体和滑板都离开管道，\n再松开跳跃。")
            }),
            ("刹车桥", "06-brake-bridge", new[]
            {
                ("停在橙色条上", "按住刹车，\n让滑板停在感应条内。"),
                ("等绿灯亮起", "继续按住刹车，\n桥面展开后再松手。"),
                ("分两次跳", "加速跳上桥面，\n再起跳到对面的屋顶。")
            }),
            ("信标与吊梁接力", "11-relay", new[]
            {
                ("点亮信标", "完成两种不同的动作充能，\n充满后滑过信标领奖。"),
                ("金杆接吊梁", "起跳滑上金杆，\n落上吊梁前按住平衡。"),
                ("轻跳接杆", "分数亮起后松开平衡，\n从梁尾轻跳到下一根杆。")
            })
        };

        private readonly Font font;
        private readonly bool webFont;
        private readonly Button[] topicButtons = new Button[Topics.Length];
        private readonly Text[] captions = new Text[Topics.Length];
        private readonly Text[] actions = new Text[3];
        private readonly Text[] details = new Text[3];
        private readonly Image illustration;
        private int selected;

        internal GameObject Root { get; }
        internal RectTransform Card { get; }
        internal Button ActiveTopic => topicButtons[selected];

        internal RooftopTutorialPage(RectTransform parent, Font font, bool webFont, Action playClick, Action back)
        {
            this.font = font;
            this.webFont = webFont;
            var backdrop = CreateImage(parent, "Tutorial", true);
            Root = backdrop.gameObject;
            Root.SetActive(false);
            RooftopScreenLayout.Stretch(backdrop.rectTransform);
            backdrop.color = new Color32(4, 16, 31, 202);

            var plate = CreateImage(backdrop.rectTransform, "Tutorial card", false);
            Card = plate.rectTransform;
            Card.sizeDelta = new Vector2(1620, 920);
            RooftopComicUi.Plate(plate, RooftopComicUi.Ink);
            for (int i = 0; i < 2; i++)
            {
                var slash = Block("Speed stripe", 51 + i * 23, 36, 15, 51, i == 0 ? RooftopComicUi.Flame : RooftopComicUi.HudTeal);
                slash.rectTransform.localRotation = Quaternion.Euler(0, 0, -13);
            }
            Label(Card, Title, 115, 14, 370, 86, 54, RooftopComicUi.Paper);
            var exit = ButtonAt("返回主页", 1362, 25, 216, 67, back, out var exitLabel);
            exit.image.color = RooftopComicUi.Paper;
            exitLabel.color = RooftopComicUi.Ink;

            for (int i = 0; i < Topics.Length; i++)
            {
                int index = i;
                topicButtons[i] = ButtonAt(Topics[i].title, 42 + 387 * i, 116, 375, 90, () =>
                {
                    playClick();
                    Select(index);
                }, out captions[i]);
            }

            illustration = Block("Sequence", 42, 222, 1536, 480, Color.white);
            illustration.preserveAspect = true;
            Block("Captions", 42, 702, 1536, 182, RooftopComicUi.Paper);
            for (int i = 0; i < actions.Length; i++)
            {
                int x = 42 + 512 * i;
                if (i > 0) Block("Divider", x, 729, 2, 126, new Color32(205, 188, 156, 255));
                var number = Label(Card, "0" + (i + 1), x + 28, 712, 69, 60, 40, new Color32(184, 59, 23, 255));
                number.fontStyle = webFont ? FontStyle.Italic : FontStyle.BoldAndItalic;
                actions[i] = Label(Card, "", x + 102, 712, 395, 60, 39, RooftopComicUi.Ink);
                details[i] = Label(Card, "", x + 32, 772, 460, 98, 33, RooftopComicUi.Slate);
                details[i].fontStyle = FontStyle.Normal;
            }
            Select(0);
        }

        private void Select(int index)
        {
            topicButtons[selected].image.color = RooftopComicUi.Slate;
            captions[selected].color = RooftopComicUi.Paper;
            selected = index;
            topicButtons[index].image.color = RooftopComicUi.Flame;
            captions[index].color = RooftopComicUi.Ink;
            var topic = Topics[index];
            illustration.sprite = Resources.Load<Sprite>("Tutorial/" + topic.image);
            for (int i = 0; i < actions.Length; i++)
            {
                actions[i].text = topic.steps[i].action;
                details[i].text = topic.steps[i].detail;
            }
        }

        private Button ButtonAt(string caption, int x, int y, int w, int h, Action click, out Text label)
        {
            Image image = Block(caption, x, y, w, h, RooftopComicUi.Slate);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            RooftopComicUi.Button(button, RooftopComicUi.Slate);
            button.onClick.AddListener(() => click());
            label = Label(image.rectTransform, caption, 10, 0, w - 20, h, h > 70 ? 37 : 31, RooftopComicUi.Paper);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Text Label(RectTransform parent, string caption, int x, int y, int w, int h, int size, Color color)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = font;
            label.text = caption;
            label.raycastTarget = false;
            RooftopComicUi.PlaceText(label, new Vector2(x, -y), new Vector2(w, h), size, color);
            if (webFont) RooftopScreenLayout.SetWebFont(label, font);
            return label;
        }

        private Image Block(string name, int x, int y, int w, int h, Color tint)
        {
            var image = CreateImage(Card, name, false);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            image.color = tint;
            return image;
        }

        private static Image CreateImage(RectTransform parent, string name, bool raycast)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = raycast;
            return image;
        }
    }
}
