using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed partial class RooftopHud
    {
        [SerializeField] private bool comicArtwork;

        private void BindComicArtwork(RooftopComicTheme theme)
        {
            if (!comicArtwork) return;

            comicHud = true;
            normalSpeedColor = speedLabel.color;
            if (theme != null)
            {
                if (routeFill != null && routeFill.TryGetComponent(out Image progress)) progress.color = theme.accent;
                if (districtLabel != null) districtLabel.color = theme.accent;
            }
            mapStars = new Image[levelButtons.Length][];
            for (int index = 0; index < levelButtons.Length; index++)
                mapStars[index] = RooftopComicUi.FindStars((RectTransform)levelButtons[index].transform);
            resultStars = resultCard != null ? RooftopComicUi.FindStars(resultCard) : System.Array.Empty<Image>();
        }

#if UNITY_EDITOR
        public void BakeComicArtwork()
        {
            comicArtwork = true;
            ResolveHeaderModules();
            Color accent = RooftopComicUi.District(0);
            Color inset = new Color32(40, 62, 80, 255);
            foreach (RectTransform panel in new[] { mastheadBlock, scoreboardBlock, statusBlock })
            {
                if (panel != null) RooftopComicUi.Plate(panel.GetComponent<Image>(), RooftopComicUi.Ink);
            }
            if (routeBlock != null) RooftopComicUi.Plate(routeBlock.GetComponent<Image>(), inset);
            if (chargePanel != null) RooftopComicUi.Plate(chargePanel.GetComponent<Image>(), RooftopComicUi.Ink);
            if (routeFill != null && routeFill.TryGetComponent(out Image progress))
            {
                progress.sprite = null;
                progress.type = Image.Type.Simple;
                progress.color = accent;
            }
            if (pushFill != null)
            {
                pushFill.sprite = null;
                pushFill.type = Image.Type.Simple;
                pushFill.color = ChargeGold;
                pushFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                AddChargeDividers((RectTransform)pushFill.transform.parent);
            }
            if (pushLabel != null) pushLabel.text = "跳跃蓄力";
            RooftopComicUi.Button(mapButton, inset);
            RooftopComicUi.SkinOverlay(mapPanel);
            if (mapPanel != null)
            {
                foreach (RooftopAudioToggle toggle in mapPanel.GetComponentsInChildren<RooftopAudioToggle>(true))
                    toggle.ApplyComicSkin(HazardFont);
            }
            RooftopComicUi.SkinOverlay(resultPanel);
            RooftopComicUi.Button(retryButton, new Color32(166, 67, 49, 255));
            RooftopComicUi.Button(nextButton, new Color32(38, 100, 110, 255));

            speedLabel.fontStyle = FontStyle.BoldAndItalic;
            speedLabel.color = RooftopComicUi.Paper;
            if (stageTitle != null) stageTitle.color = RooftopComicUi.Paper;
            if (districtLabel != null) districtLabel.color = accent;
            if (collectionLabel != null) collectionLabel.color = RooftopComicUi.Gold;
            if (scoreLabel != null)
            {
                scoreLabel.color = RooftopComicUi.Paper;
                scoreLabel.fontStyle = FontStyle.Bold;
            }

            foreach (RooftopHoldButton hold in holdButtons) hold.BakeComicFace(inset);
            if (manualButton != null) manualButton.BakeComicFace(inset);
            BakeMapTickets();
            if (resultCard != null)
            {
                Image[] stars = RooftopComicUi.CreateStars(resultCard, new Vector2(1f, 1f), new Vector2(-112f, -28f), 23f);
                RooftopComicUi.ShowStars(stars, true, 0);
            }
            if (resultTitle != null)
            {
                resultTitle.color = RooftopComicUi.Paper;
                resultTitle.fontStyle = FontStyle.Bold;
            }
        }

        private static void AddChargeDividers(RectTransform meter)
        {
            for (int index = 1; index < 5; index++)
            {
                Image divider = RooftopComicUi.Decoration(meter, "Charge segment " + index, RooftopComicUi.Ink);
                RectTransform rect = divider.rectTransform;
                float at = index / 5f;
                rect.anchorMin = new Vector2(at, 0f);
                rect.anchorMax = new Vector2(at, 1f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(1.5f, 0f);
            }
        }

        private void BakeMapTickets()
        {
            for (int index = 0; index < levelButtons.Length; index++)
            {
                Button button = levelButtons[index];
                RooftopComicUi.Button(button, new Color32(42, 64, 83, 255));
                RectTransform rect = (RectTransform)button.transform;
                Text label = levelLabels[index];
                label.alignment = TextAnchor.MiddleLeft;
                label.fontStyle = FontStyle.BoldAndItalic;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 13;
                label.resizeTextMaxSize = 26;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(12f, 0f);
                label.rectTransform.offsetMax = new Vector2(-58f, 0f);
                label.text = $"{index + 1:00}";
                label.color = RooftopComicUi.District(index);
                Image[] stars = RooftopComicUi.CreateStars(rect, new Vector2(1f, 0.5f), new Vector2(-54f, 0f), 12f);
                RooftopComicUi.ShowStars(stars, true, 0);
            }
        }
#endif

        private void StyleMapLevel(int index, bool unlocked, int stars)
        {
            bool current = index == stageIndex;
            Color accent = RooftopComicUi.District(index);
            Text label = levelLabels[index];
            label.text = unlocked ? $"{index + 1:00}" : $"{index + 1:00}  未解锁";
            label.color = current ? RooftopComicUi.Ink : unlocked ? accent : RooftopComicUi.Dull;
            label.rectTransform.offsetMax = new Vector2(unlocked ? -58f : -7f, 0f);
            levelButtons[index].image.color = current ? RooftopComicUi.Gold :
                Color.Lerp(new Color32(32, 48, 72, 255), accent, unlocked ? 0.18f : 0.06f);
            RooftopComicUi.ShowStars(mapStars[index], unlocked, stars);
            if (current)
            {
                for (int icon = 0; icon < mapStars[index].Length; icon++)
                {
                    Image star = mapStars[index][icon];
                    if (star != null) star.color = icon < stars ? RooftopComicUi.Ink : new Color32(135, 98, 45, 255);
                }
            }
        }
    }
}
