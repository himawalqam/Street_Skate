using System.Collections.Generic;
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
            // 兼容仍带旧蓄力区间的远程关卡资源。
            if (chargePanel != null)
            {
                chargePanel.transform.Find("Peak label")?.gameObject.SetActive(false);
                chargePanel.transform.Find("Charge track/Peak charge marker")?.gameObject.SetActive(false);
            }
            normalSpeedColor = speedLabel.color;
            mapStars = new Image[levelButtons.Length][];
            for (int index = 0; index < levelButtons.Length; index++)
                mapStars[index] = RooftopComicUi.FindStars((RectTransform)levelButtons[index].transform);
            resultStars = resultCard != null ? RooftopComicUi.FindStars(resultCard) : System.Array.Empty<Image>();
            StyleRacePanels(theme != null ? theme.accent : RooftopComicUi.District(stageIndex));
        }

        private void StyleRacePanels(Color accent)
        {
            foreach (var block in new[] { mastheadBlock, routeBlock, scoreboardBlock, resultCard, mapCard })
                if (block != null && block.TryGetComponent(out Image panel)) panel.color = RooftopComicUi.Ink;
            if (districtLabel != null) districtLabel.color = accent;
            if (routeFill != null && routeFill.TryGetComponent(out Image bar)) bar.color = accent;
            RooftopComicUi.Emphasize(mapButton, RooftopComicUi.Flame);
            RooftopComicUi.Emphasize(closeMapButton, RooftopComicUi.Paper);
            RooftopComicUi.Emphasize(nextButton, RooftopComicUi.HudTeal);
            RooftopComicUi.Emphasize(retryButton, RooftopComicUi.Flame);
            if (resultCard != null && resultCard.Find("Result stripe")?.GetComponent<Image>() is Image stripe)
                stripe.color = accent;
            if (resultTitle != null) resultTitle.color = RooftopComicUi.Paper;
            if (resultDetail != null) resultDetail.color = RooftopComicUi.HudTeal;
            if (mapCard == null) return;
            if (mapCard.Find("Map title")?.GetComponent<Text>() is Text title)
            {
                title.fontSize = 36;
                title.verticalOverflow = VerticalWrapMode.Overflow;
            }

            // Older HUDs reserve five districts. Expand the existing tickets into the free column.
            if (campaign == null || campaign.Count <= 12 || campaign.Count > 16) return;
            int heading = 0, rule = 0;
            foreach (RectTransform child in mapCard)
            {
                if (child.name == "District heading") PositionColumn(child, heading++);
                if (child.name == "District stripe") PositionColumn(child, rule++);
            }
            for (int i = 0; i < Mathf.Min(levelButtons.Length, campaign.Count); i++)
                PositionColumn((RectTransform)levelButtons[i].transform, i / 4);
        }

        private static void PositionColumn(RectTransform rect, int column)
        {
            if (column >= 4)
            {
                rect.gameObject.SetActive(false);
                return;
            }
            rect.anchoredPosition = new Vector2(27 + column * 209, rect.anchoredPosition.y);
            rect.sizeDelta = new Vector2(198, rect.sizeDelta.y);
            if (rect.TryGetComponent(out Text heading))
            {
                heading.color = RooftopComicUi.District(column * 4);
                heading.fontSize = 19;
            }
            else if (rect.name == "District stripe")
                rect.GetComponent<Image>().color = RooftopComicUi.District(column * 4);
        }

#if UNITY_EDITOR
        public void BakeComicArtwork(IReadOnlyDictionary<string, Sprite> artwork, Font font)
        {
            comicArtwork = true;
            hudFont = font;
            ResolveHeaderModules();
            Color accent = RooftopComicUi.District(0);
            BakeGameplayPanels(artwork);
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
            }
            if (pushLabel != null) pushLabel.text = "跳跃蓄力";
            RooftopComicUi.SkinOverlay(mapPanel);
            if (mapPanel != null)
            {
                foreach (RooftopAudioToggle toggle in mapPanel.GetComponentsInChildren<RooftopAudioToggle>(true))
                    toggle.ApplyComicSkin(HazardFont);
            }
            RooftopComicUi.SkinOverlay(resultPanel);
            RooftopComicUi.Button(retryButton, new Color32(166, 67, 49, 255));
            RooftopComicUi.Button(nextButton, new Color32(38, 100, 110, 255));

            speedLabel.fontStyle = FontStyle.Bold;
            speedLabel.color = RooftopComicUi.Paper;
            if (stageTitle != null) stageTitle.color = RooftopComicUi.Paper;
            if (districtLabel != null) districtLabel.color = accent;
            if (collectionLabel != null) collectionLabel.color = RooftopComicUi.Gold;
            if (scoreLabel != null)
            {
                scoreLabel.color = RooftopComicUi.Paper;
                scoreLabel.fontStyle = FontStyle.Bold;
            }

            foreach (RooftopHoldButton hold in holdButtons)
            {
                string artName = hold.Action switch
                {
                    RooftopSkater.Control.Jump => "Jump",
                    RooftopSkater.Control.Left => "Brake",
                    _ => "Accelerate"
                };
                hold.BakeComicFace(artwork[artName]);
            }
            if (manualButton != null) manualButton.BakeComicFace(null);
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
            ApplyHudFont();
        }

        private void BakeGameplayPanels(IReadOnlyDictionary<string, Sprite> artwork)
        {
            BakeStageHeader();
            SetPanelArtwork(statusBlock, artwork["Hint"]);
            statusBlock.GetComponent<Image>().type = Image.Type.Sliced;
            statusBlock.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;

            ApplyHeaderModules(1f, 1280f);
            ConfigureTutorialBar();
            statusLabel.color = RooftopComicUi.HudInk;
            statusLabel.fontStyle = FontStyle.Bold;

            var routeLabel = routeBlock.Find("Route label").GetComponent<Text>();
            RooftopComicUi.PlaceText(routeLabel, new Vector2(23f, -13f), new Vector2(88f, 25f), 15, RooftopComicUi.Paper);
            RooftopComicUi.PlaceText(speedLabel, new Vector2(110f, -12f), new Vector2(105f, 27f), 19, RooftopComicUi.Paper);
            speedLabel.alignment = TextAnchor.MiddleRight;
            var routeTrack = (RectTransform)routeFill.parent;
            routeTrack.anchoredPosition = new Vector2(24f, 16f);
            routeTrack.sizeDelta = new Vector2(188f, 9f);
            RooftopComicUi.Flat(routeTrack.GetComponent<Image>(), new Color32(58, 105, 114, 255));
            BakeScoreboard();
            BakeChargeMeter(artwork["Charge"]);
        }

        public void BakeStageHeader()
        {
            ResolveHeaderModules();
            levelsBlock.sizeDelta = new Vector2(HeaderLevelsWidth, HeaderLevelsHeight);
            RooftopComicUi.Button(mapButton, RooftopComicUi.Paper);
            Text mapLabel = levelsBlock.GetComponentInChildren<Text>(true);
            mapLabel.fontSize = 21;
            mapLabel.fontStyle = FontStyle.Bold;
            mapLabel.color = RooftopComicUi.HudInk;
            mapLabel.alignment = TextAnchor.MiddleCenter;
            mapLabel.raycastTarget = false;
            mapLabel.rectTransform.anchorMin = Vector2.zero;
            mapLabel.rectTransform.anchorMax = Vector2.one;
            mapLabel.rectTransform.offsetMin = Vector2.zero;
            mapLabel.rectTransform.offsetMax = Vector2.zero;

            mastheadBlock.sizeDelta = new Vector2(HeaderMastheadWidth, HeaderPanelHeight);
            RooftopComicUi.Plate(mastheadBlock.GetComponent<Image>(), RooftopComicUi.HudInk);
            RooftopComicUi.PlaceText(stageTitle, new Vector2(13f, -12f), new Vector2(127f, 25f), 17, RooftopComicUi.Paper);
            RooftopComicUi.PlaceText(districtLabel, new Vector2(13f, -35f), new Vector2(127f, 23f), 14, RooftopComicUi.HudTeal);
            districtLabel.verticalOverflow = VerticalWrapMode.Overflow;

            Transform thumbnail = mastheadBlock.Find("Stage illustration");
            if (thumbnail != null) DestroyImmediate(thumbnail.gameObject);

            routeBlock.sizeDelta = new Vector2(HeaderRouteWidth, HeaderPanelHeight);
            scoreboardBlock.sizeDelta = new Vector2(198f, HeaderPanelHeight);
            RooftopComicUi.Plate(routeBlock.GetComponent<Image>(), RooftopComicUi.HudInk);
            RooftopComicUi.Plate(scoreboardBlock.GetComponent<Image>(), RooftopComicUi.HudInk);
            RooftopComicUi.Flat(routeFill.parent.GetComponent<Image>(), new Color32(58, 105, 114, 255));
            ApplyHeaderModules(1f, 1280f);
        }

        private void BakeScoreboard()
        {
            var scoreCaption = scoreboardBlock.Find("Score caption").GetComponent<Text>();
            var tagCaption = scoreboardBlock.Find("Tag caption").GetComponent<Text>();
            RooftopComicUi.PlaceText(scoreCaption, new Vector2(44f, -10f), new Vector2(47f, 23f), 14, RooftopComicUi.Paper);
            RooftopComicUi.PlaceText(tagCaption, new Vector2(131f, -10f), new Vector2(53f, 23f), 14, RooftopComicUi.Paper);
            scoreCaption.verticalOverflow = VerticalWrapMode.Overflow;
            tagCaption.verticalOverflow = VerticalWrapMode.Overflow;
            RooftopComicUi.PlaceText(scoreLabel, new Vector2(17f, -31f), new Vector2(73f, 24f), 20, RooftopComicUi.Paper);
            RooftopComicUi.PlaceText(collectionLabel, new Vector2(110f, -31f), new Vector2(74f, 24f), 17, RooftopComicUi.Gold);
            scoreLabel.alignment = TextAnchor.MiddleCenter;
            collectionLabel.alignment = TextAnchor.MiddleCenter;
        }

        private void BakeChargeMeter(Sprite artwork)
        {
            var meter = (RectTransform)chargePanel.transform;
            meter.anchorMin = new Vector2(0.5f, 32f / 720f);
            meter.anchorMax = meter.anchorMin;
            meter.anchoredPosition = Vector2.zero;
            meter.sizeDelta = new Vector2(323f, 79f);
            SetPanelArtwork(meter, artwork);
            RooftopComicUi.PlaceText(pushLabel, new Vector2(46f, -13f), new Vector2(152f, 29f), 19, RooftopComicUi.Paper);
            var chargeTrack = (RectTransform)pushFill.transform.parent;
            chargeTrack.anchoredPosition = new Vector2(37f, 22f);
            chargeTrack.sizeDelta = new Vector2(256f, 11f);
            RooftopComicUi.Flat(chargeTrack.GetComponent<Image>(), Color.clear);
            for (int index = 1; index < 5; index++)
            {
                Transform old = chargeTrack.Find("Charge segment " + index);
                if (old != null) DestroyImmediate(old.gameObject);
            }
        }

        private static void SetPanelArtwork(RectTransform panel, Sprite artwork)
        {
            var image = panel.GetComponent<Image>();
            RooftopComicUi.Flat(image, Color.white);
            image.sprite = artwork;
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
