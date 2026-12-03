using System;
using UnityEngine;
using UnityEngine.UI;
using Item = StreetSkate.RooftopWorkshopCatalog.Item;

namespace StreetSkate
{
    internal sealed class RooftopWorkshopPage
    {
        private static readonly Color Panel = new Color32(12, 27, 40, 255);
        private static readonly Color ButtonColor = new Color32(57, 76, 100, 255);
        private static readonly Color Accent = new Color32(123, 207, 225, 255);

        private readonly RooftopWorkshopCatalog catalog;
        private readonly Action playClick;
        private readonly Font font;
        private readonly bool webFont;
        private readonly Button[] rows;
        private readonly Text[] rowLabels;
        private readonly Image preview;
        private readonly Button unlock;
        private readonly Button equip;
        private readonly Text title;
        private readonly Text description;
        private readonly Text effect;
        private readonly Text state;
        private readonly Text equipped;
        private readonly Text feedback;
        private Item selectedDeck;
        private string pendingAdId;

        internal GameObject Root { get; }
        internal RectTransform Card { get; }
        internal Button BackButton { get; }

        internal RooftopWorkshopPage(RectTransform parent, RooftopWorkshopCatalog catalog, Font font, bool webFont,
            Action playClick, Action back)
        {
            this.catalog = catalog;
            this.font = font;
            this.webFont = webFont;
            this.playClick = playClick;
            RectTransform root = Rect(parent, "Skate Workshop");
            Root = root.gameObject;
            Root.SetActive(false);
            RooftopScreenLayout.Stretch(root);
            var backdrop = root.gameObject.AddComponent<Image>();
            backdrop.color = new Color32(10, 22, 36, 216);

            Card = Rect(root, "Workshop card");
            Card.sizeDelta = new Vector2(1472f, 826f);
            RooftopComicUi.Plate(Card.gameObject.AddComponent<Image>(), RooftopComicUi.Ink);
            Label(Card, "滑板工坊", 44, 24, 800, 76, 58, RooftopComicUi.Paper);
            BackButton = AddButton("返回主页", 1190, 32, 236, 66, back, out _);
            rows = new Button[catalog.Decks.Length];
            rowLabels = new Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i] = AddButton(string.Empty, 44, 125 + i * 95, 364, 83, () => Select(index), out rowLabels[i]);
                rowLabels[i].alignment = TextAnchor.MiddleLeft;
                RooftopScreenLayout.Stretch(rowLabels[i].rectTransform);
                rowLabels[i].rectTransform.offsetMin = new Vector2(24f, 0f);
                rowLabels[i].rectTransform.offsetMax = new Vector2(-20f, 0f);
            }

            Image previewPlate = Block("Deck preview", 430, 125, 478, 558, Panel);
            RectTransform previewRect = Rect(previewPlate.rectTransform, "Deck");
            previewRect.sizeDelta = new Vector2(400f, 150f);
            preview = previewRect.gameObject.AddComponent<Image>();
            preview.preserveAspect = true;
            preview.raycastTarget = false;
            Image detailPlate = Block("Item details", 930, 125, 496, 558, Panel);
            RectTransform details = detailPlate.rectTransform;
            title = Label(details, string.Empty, 30, 22, 436, 88, 62, RooftopComicUi.Paper);
            description = Label(details, string.Empty, 30, 121, 436, 110, 33, RooftopComicUi.Paper);
            effect = Label(details, string.Empty, 30, 251, 436, 66, 34, Accent);
            state = Label(details, string.Empty, 30, 333, 436, 53, 33, RooftopComicUi.Gold);
            unlock = AddButton("观看广告解锁", 960, 569, 436, 78, RequestUnlock, out _);
            equip = AddButton("装备", 960, 569, 436, 78, EquipSelected, out _);
            Block("Equipment strip", 44, 709, 1382, 69, Panel);
            equipped = Label(Card, string.Empty, 69, 708, 670, 71, 31, RooftopComicUi.Paper);
            feedback = Label(Card, string.Empty, 752, 708, 643, 71, 30, RooftopComicUi.Gold);
            feedback.alignment = TextAnchor.MiddleRight;
        }

        internal void Open()
        {
            selectedDeck = RooftopWorkshopSave.Equipped(catalog.Decks);
            feedback.text = pendingAdId == null ? string.Empty : "正在等待广告结果…";
            Refresh();
        }

        private void Select(int index)
        {
            playClick();
            selectedDeck = catalog.Decks[index];
            Refresh();
        }

        private void RequestUnlock()
        {
            Item target = selectedDeck;
            if (pendingAdId != null || RooftopWorkshopSave.IsUnlocked(target)) return;

            playClick();
            var ads = RewardedVideoManager.Instance;
            if (ads == null)
            {
                feedback.text = "广告服务暂不可用，请稍后重试。";
                return;
            }

            pendingAdId = target.Id;
            feedback.text = $"正在请求「{target.Title}」的广告…";
            unlock.interactable = false;
            bool rewarded = false;
            bool completed = false;
            ads.Show(
                () =>
                {
                    if (completed || rewarded || pendingAdId != target.Id) return;

                    RooftopWorkshopSave.Unlock(target);
                    rewarded = true;
                    SetFeedback($"「{target.Title}」已解锁，可手动装备。");
                    Refresh();
                },
                _ =>
                {
                    if (completed) return;

                    completed = true;
                    pendingAdId = null;
                    SetFeedback(rewarded ? $"「{target.Title}」已解锁。" :
                        "广告暂不可用，请在 TapTap 内打开或稍后重试。");
                    Refresh();
                },
                _ =>
                {
                    if (completed) return;

                    completed = true;
                    pendingAdId = null;
                    if (!rewarded) SetFeedback("完整观看广告后才能解锁。");
                    Refresh();
                });
        }

        private void EquipSelected()
        {
            Item selected = selectedDeck;
            if (!RooftopWorkshopSave.IsUnlocked(selected)) return;

            playClick();
            RooftopWorkshopSave.Equip(selected);
            feedback.text = $"已装备「{selected.Title}」。";
            Refresh();
        }

        private void SetFeedback(string message)
        {
            if (feedback != null) feedback.text = message;
        }

        private void Refresh()
        {
            if (Root == null) return;

            Item equippedDeck = RooftopWorkshopSave.Equipped(catalog.Decks);
            Item selected = selectedDeck;
            for (int i = 0; i < rows.Length; i++)
            {
                Item item = catalog.Decks[i];
                rowLabels[i].text = $"{item.Title}  ·  {StateLabel(item, equippedDeck)}";
                rowLabels[i].color = item == selected ? Panel : RooftopComicUi.Paper;
                ((Image)rows[i].targetGraphic).color = item == selected ? Accent : ButtonColor;
            }

            title.text = selected.Title;
            description.text = selected.Description;
            effect.text = selected.EffectLabel;
            state.text = StateLabel(selected, equippedDeck);
            equipped.text = $"当前装备  {equippedDeck.Title}";
            bool unlocked = RooftopWorkshopSave.IsUnlocked(selected);
            unlock.gameObject.SetActive(!unlocked);
            unlock.interactable = pendingAdId == null;
            equip.gameObject.SetActive(unlocked && selected != equippedDeck);
            preview.sprite = selected.ResolveSprite(catalog.DeckPreview);
        }

        private static string StateLabel(Item item, Item equipped)
        {
            if (item == equipped) return "已装备";

            return RooftopWorkshopSave.IsUnlocked(item) ? "已解锁" : "未解锁";
        }

        private Button AddButton(string caption, float x, float y, float width, float height, Action click, out Text text)
        {
            Image image = Block(caption.Length == 0 ? "Item" : caption, x, y, width, height, ButtonColor);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            RooftopComicUi.Button(button, ButtonColor);
            button.onClick.AddListener(() => click());
            text = Label(image.rectTransform, caption, 0, 0, width, height, 35, RooftopComicUi.Paper);
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Image Block(string name, float x, float y, float width, float height, Color color)
        {
            RectTransform rect = Rect(Card, name);
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            RooftopComicUi.Plate(image, color);
            return image;
        }

        private Text Label(RectTransform parent, string text, float x, float y, float width, float height, int size, Color color)
        {
            var label = Rect(parent, text.Length == 0 ? "Label" : text).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.raycastTarget = false;
            RooftopComicUi.PlaceText(label, new Vector2(x, -y), new Vector2(width, height), size, color);
            if (webFont) RooftopScreenLayout.SetWebFont(label, font);
            return label;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
