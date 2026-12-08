using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed partial class RooftopHud : MonoBehaviour
    {
        [SerializeField] private Text stageTitle;
        [SerializeField] private Text districtLabel;
        [SerializeField] private Font hudFont;
        [SerializeField] private Text collectionLabel;
        [SerializeField] private Text speedLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private RectTransform routeFill;
        [SerializeField] private Text pushLabel;
        [SerializeField] private Image pushFill;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private GameObject touchControls;
        [SerializeField] private RooftopHoldButton[] holdButtons = Array.Empty<RooftopHoldButton>();
        [SerializeField] private RectTransform safeFrame;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultDetail;
        [SerializeField] private Text retryLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mapButton;
        [SerializeField] private Button resultMapButton;
        [SerializeField] private Button closeMapButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private Button[] levelButtons = Array.Empty<Button>();
        [SerializeField] private Text[] levelLabels = Array.Empty<Text>();
        [SerializeField] private GameObject chargePanel;
        [SerializeField] private RectTransform mapCard;
        [SerializeField] private RectTransform resultCard;
        [Header("Highlight lettering")]
        [SerializeField, Min(32f)] private float highlightWidth = 250f;
        [SerializeField, Min(0.5f)] private float highlightDuration = 1.35f;
        [SerializeField] private Vector2 highlightAnchor = new Vector2(0.58f, 0.72f);

        private static Sprite[] highlightStickers;
        private UnityEngine.UI.Image highlightImage;
        private CanvasGroup highlightGroup;
        private Text highlightLabel;
        private Sequence highlightTween;
        private Sequence mapMotion;
        private Sequence resultMotion;
        private Tween scoreMotion;
        private Tween chargeMotion;
        private bool chargeWasSweet;
        private bool comicHud;
        private Image[][] mapStars;
        private Image[] resultStars;
        private int displayedSpeed = -1;
        private Color normalSpeedColor;
        private int displayedScore = -1;
        private int displayedChain = -1;
        private Rect lastSafeArea;
        private Vector2 lastCanvasSize;
        private RooftopCampaign campaign;
        private int stageIndex;
        private static readonly Color ChargeGold = new Color32(255, 212, 74, 255);
        private static readonly Color SweetSpot = new Color32(152, 242, 196, 255);
        private static readonly Color OverchargeOrange = new Color32(255, 130, 98, 255);

        public bool MapOpen => mapPanel != null && mapPanel.activeSelf;
        internal Font HazardFont => stageTitle != null ? stageTitle.font : null;
        public string TrickSummary { get; set; } = "未完成花式";

        private void Awake()
        {
            if (speedLabel != null) normalSpeedColor = speedLabel.color;
            ApplyHudFont();
        }

        private void ApplyHudFont()
        {
            if (hudFont == null) return;

            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            foreach (Text label in GetComponentsInChildren<Text>(true))
            {
                if (web) RooftopScreenLayout.SetWebFont(label, hudFont);
                else label.font = hudFont;
            }
        }

        public void Bind(RooftopRun run, RooftopSkater rider, RooftopCampaign stages, int index, RooftopComicTheme theme = null)
        {
            campaign = stages;
            stageIndex = index;
            if (run.HasGantryChallenge)
            {
                if (scoreLabel != null)
                {
                    scoreLabel.resizeTextForBestFit = true;
                    scoreLabel.resizeTextMinSize = 14;
                    scoreLabel.resizeTextMaxSize = scoreLabel.fontSize;
                }
            }
            BindGameplayLayout(rider, run.HasGantryChallenge);
            BindComicArtwork(theme);
            if (campaign != null)
            {
                resultDetail.rectTransform.offsetMin -= Vector2.up * 24f;
                resultDetail.alignment = TextAnchor.UpperLeft;
                resultDetail.resizeTextForBestFit = true;
                resultDetail.resizeTextMinSize = 16;
                resultDetail.resizeTextMaxSize = resultDetail.fontSize;

                Text replayLabel = restartButton != null ? restartButton.GetComponentInChildren<Text>(true) : null;
                if (replayLabel != null) replayLabel.text = "重新挑战";
            }

            if (campaign == null) return;

            RooftopCampaign.Level stage = campaign.GetLevel(index);
            if (stageTitle != null) stageTitle.text = $"{index + 1:00}  {stage.Title}";
            if (districtLabel != null) districtLabel.text = stage.District;

            retryButton.onClick.AddListener(run.Retry);
            nextButton.onClick.AddListener(run.Advance);
            restartButton.onClick.AddListener(run.Restart);
            mapButton.onClick.AddListener(run.OpenMap);
            resultMapButton.onClick.AddListener(run.OpenMap);
            closeMapButton.onClick.AddListener(run.CloseMap);
            if (homeButton != null) homeButton.onClick.AddListener(run.ReturnHome);
            for (int i = 0; i < levelButtons.Length; i++)
            {
                // 场景里的按钮比战役关卡多（旧版 20 关），多出来的直接隐藏，不要接线。
                if (i >= campaign.Count)
                {
                    levelButtons[i].gameObject.SetActive(false);
                    continue;
                }

                int level = i;
                levelButtons[i].onClick.AddListener(() => run.LoadLevel(level));
            }
        }

        private void LateUpdate() => ApplySafeArea(RooftopScreenLayout.SafeArea(), RooftopScreenLayout.UseLargerControls);

        private void ApplySafeArea(Rect area, bool largerControls)
        {
            if (safeFrame == null) return;

            bool areaChanged = area != lastSafeArea;
            if (areaChanged)
            {
                lastSafeArea = area;
                safeFrame.anchorMin = area.min;
                safeFrame.anchorMax = area.max;

                // 遮罩覆盖整个画布，卡片和触控区域仍服从安全区。
                if (mapPanel != null) RooftopScreenLayout.StretchOverSafeFrame((RectTransform)mapPanel.transform, area);
                if (resultPanel != null) RooftopScreenLayout.StretchOverSafeFrame((RectTransform)resultPanel.transform, area);
            }

            Vector2 canvasSize = ((RectTransform)safeFrame.parent).rect.size;
            if (canvasSize.x > 0f && canvasSize.y > 0f && (areaChanged || canvasSize != lastCanvasSize))
            {
                lastCanvasSize = canvasSize;
                RooftopScreenLayout.FitCard(mapCard, area, canvasSize, largerControls ? 1.16f : 1f);
                RooftopScreenLayout.FitCard(resultCard, area, canvasSize, largerControls ? 1.28f : 1f);
            }

            if (safeFrame.rect.size != gameplayFrameSize) RefreshGameplayLayout();
        }

        internal void ShowHighlight(RooftopHighlight highlight, bool onResult)
        {
            Sprite sticker = GetHighlightSticker(highlight);
            RectTransform frame = safeFrame != null ? safeFrame : transform as RectTransform;
            if (frame == null || sticker == null) return;

            if (highlightImage == null) CreateHighlightPopup(frame);

            highlightTween?.Kill();

            RectTransform rect = highlightImage.rectTransform;
            bool isFlip = highlight >= RooftopHighlight.FlipOne && highlight <= RooftopHighlight.FlipFive;
            Vector2 anchor = onResult ? new Vector2(0.5f, 0.85f) : highlightAnchor;
            bool mobile = RooftopScreenLayout.UseLargerControls;
            if (mobile && !onResult) anchor.y = Mathf.Min(anchor.y, 0.67f);
            float preferredWidth = mobile ? highlightWidth * 1.22f : highlightWidth;
            float width = Mathf.Min(preferredWidth, frame.rect.width * 0.36f);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(width, width * sticker.rect.height / sticker.rect.width);
            rect.SetAsLastSibling();
            Vector2 rest = isFlip ? new Vector2(-24f, 0f) : Vector2.zero;
            rect.anchoredPosition = rest + new Vector2(-38f, -10f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -9f);
            rect.localScale = Vector3.one;
            highlightImage.sprite = sticker;
            highlightLabel.gameObject.SetActive(isFlip);
            if (isFlip) highlightLabel.text = $"×{(int)highlight}";
            highlightGroup.alpha = 0f;
            highlightImage.gameObject.SetActive(true);

            const float entrance = 0.25f;
            const float exit = 0.22f;
            highlightTween = DOTween.Sequence().SetUpdate(true);
            highlightTween.Append(rect.DOAnchorPos(rest, entrance).SetEase(Ease.OutCubic));
            highlightTween.Join(rect.DOLocalRotate(Vector3.zero, entrance).SetEase(Ease.OutCubic));
            highlightTween.Join(highlightGroup.DOFade(1f, 0.09f));
            highlightTween.AppendInterval(Mathf.Max(0f, highlightDuration - entrance - exit));
            highlightTween.Append(rect.DOAnchorPos(rest + new Vector2(17f, 15f), exit).SetEase(Ease.InQuad));
            highlightTween.Join(highlightGroup.DOFade(0f, exit));
            highlightTween.OnComplete(() =>
            {
                highlightTween = null;
                highlightImage.gameObject.SetActive(false);
            });
        }

        private static Sprite GetHighlightSticker(RooftopHighlight highlight)
        {
            if (highlightStickers == null)
                highlightStickers = Resources.LoadAll<Sprite>("Highlight Voice/Praise Lettering");

            string artwork = highlight switch
            {
                RooftopHighlight.Loop => "Loop",
                RooftopHighlight.LongGap => "Gap",
                RooftopHighlight.PerfectJump or RooftopHighlight.PickupLetsDoThis or RooftopHighlight.PickupNotAfraid => "Perfect",
                _ => "Flip"
            };
            return Array.Find(highlightStickers, item => item.name == artwork);
        }

        private void CreateHighlightPopup(RectTransform frame)
        {
            var popup = new GameObject("Highlight lettering", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            popup.transform.SetParent(frame, false);
            highlightImage = popup.GetComponent<UnityEngine.UI.Image>();
            highlightImage.raycastTarget = false;
            highlightImage.preserveAspect = true;
            highlightGroup = popup.GetComponent<CanvasGroup>();
            highlightGroup.blocksRaycasts = false;
            highlightGroup.interactable = false;

            var badge = new GameObject("Highlight text", typeof(RectTransform), typeof(Text), typeof(Outline));
            badge.transform.SetParent(popup.transform, false);
            highlightLabel = badge.GetComponent<Text>();
            highlightLabel.raycastTarget = false;
            Font statusFont = statusLabel != null ? statusLabel.font : null;
            highlightLabel.font = statusFont != null ? statusFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            highlightLabel.fontSize = 38;
            highlightLabel.fontStyle = FontStyle.BoldAndItalic;
            highlightLabel.color = ChargeGold;
            highlightLabel.alignment = TextAnchor.MiddleLeft;
            RectTransform badgeRect = highlightLabel.rectTransform;
            badgeRect.anchorMin = new Vector2(1f, 0.53f);
            badgeRect.anchorMax = badgeRect.anchorMin;
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.sizeDelta = new Vector2(70f, 54f);
            badgeRect.anchoredPosition = new Vector2(3f, 0f);
            Outline outline = badge.GetComponent<Outline>();
            outline.effectColor = new Color32(11, 22, 34, 255);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        internal void HideHighlight()
        {
            highlightTween?.Kill();
            highlightTween = null;
            if (highlightImage != null) highlightImage.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            HideHighlight();
            mapMotion?.Kill();
            resultMotion?.Kill();
            scoreMotion?.Kill();
            chargeMotion?.Kill();
            if (scoreLabel != null) scoreLabel.rectTransform.localScale = Vector3.one;
            if (pushLabel != null) pushLabel.rectTransform.localScale = Vector3.one;
            chargeWasSweet = false;
        }

        public void ShowReady(int total)
        {
            resultMotion?.Kill();
            resultPanel.SetActive(false);
            SetGameplayPanelsVisible(!MapOpen);
            if (touchControls != null) touchControls.SetActive(!MapOpen);
            SetCollection(0, total);
            SetTelemetry(0f, 0f, false, false, 0f);
        }

        public void SetCollection(int count, int total)
        {
            collectionLabel.text = comicHud ? $"{count:00}/{total:00}" : $"{count:00} / {total:00}";
        }

        public void SetScore(int score, int chain)
        {
            if (scoreLabel == null || (displayedScore == score && displayedChain == chain)) return;

            bool increased = displayedScore >= 0 && score > displayedScore;
            displayedScore = score;
            displayedChain = chain;
            scoreLabel.text = chain > 0 ? $"{score:0000}   +{chain}" : $"{score:0000}";
            if (increased && Application.isPlaying)
            {
                scoreMotion?.Kill();
                scoreLabel.rectTransform.localScale = Vector3.one * 1.13f;
                scoreMotion = scoreLabel.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
        }

        public void SetTelemetry(float speed, float progress, bool grinding, bool charging, float charge,
            string actionStatus = null, bool relayBoost = false, bool swinging = false)
        {
            int rounded = Mathf.RoundToInt(speed * 3.6f);
            if (rounded != displayedSpeed)
            {
                displayedSpeed = rounded;
                speedLabel.text = $"{rounded:00} 公里/时";
            }
            Color speedColor = relayBoost ? SweetSpot : normalSpeedColor;
            if (speedLabel.color != speedColor) speedLabel.color = speedColor;

            SetRouteProgress(progress);
            string idleStatus = campaign != null ? BasicControlsGuide : string.Empty;
            string status = actionStatus ?? (grinding ? "滑杆中" : idleStatus);
            if (statusLabel.text != status) statusLabel.text = status;
            GameObject statusPanel = statusLabel.transform.parent.gameObject;
            bool showStatus = status.Length > 0;
            if (statusPanel.activeSelf != showStatus) statusPanel.SetActive(showStatus);
            if (swinging)
            {
                pushLabel.text = "挂线中";
                pushFill.color = SweetSpot;
                pushFill.rectTransform.anchorMax = Vector2.one;
                chargeWasSweet = false;
            }
            else
            {
                UpdateCharge(charging, charge);
            }
        }

        public void SetRouteProgress(float progress)
        {
            routeFill.anchorMax = new Vector2(progress, 1f);
        }

        public void ShowMap(bool open)
        {
            if (mapPanel == null) return;

            if (open)
            {
                // 地图面板可能有尚未使用的关卡按钮。
                // 越界的按钮必须隐藏，否则点击会走到不存在的关卡（IndexOutOfRangeException）。
                int count = campaign != null ? campaign.Count : 0;
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    bool exists = i < count;
                    if (levelButtons[i].gameObject.activeSelf != exists)
                        levelButtons[i].gameObject.SetActive(exists);
                    if (!exists) continue;

                    bool unlocked = campaign.IsUnlocked(i);
                    int stars = campaign.GetStars(i);
                    levelButtons[i].interactable = unlocked;
                    string number = $"{i + 1:00}";
                    string label = unlocked ? (stars > 0 ? $"{stars}/3" : "已解锁") : "未解锁";
                    if (comicHud)
                    {
                        StyleMapLevel(i, unlocked, stars);
                        continue;
                    }

                    if (i < levelLabels.Length && levelLabels[i] != null)
                    {
                        levelLabels[i].text = $"{number}   {label}";
                        levelLabels[i].color = i == stageIndex ? ChargeGold : new Color32(236, 240, 226, 255);
                    }
                }
            }

            mapPanel.SetActive(open);
            mapMotion?.Kill();
            if (open) mapMotion = RooftopUiMotion.Reveal(mapPanel);
            bool showGameplay = !open && !resultPanel.activeSelf;
            SetGameplayPanelsVisible(showGameplay);
            if (touchControls != null) touchControls.SetActive(showGameplay);
        }

        private void UpdateCharge(bool charging, float charge)
        {
            if (!charging) charge = 0f;
            float peakEnd = RooftopSkater.ChargePeak + RooftopSkater.ChargePeakTolerance;
            bool sweet = RooftopSkater.IsPeakCharge(charge);
            string label = "跳跃蓄力";
            if (charging) label = sweet ? "蓄力完成" : charge > peakEnd ? "力度下降" : "蓄力中";
            if (pushLabel.text != label) pushLabel.text = label;
            pushFill.color = sweet ? SweetSpot : charge > peakEnd ? OverchargeOrange : ChargeGold;
            pushFill.rectTransform.anchorMax = new Vector2(charge, 1f);
            if (charging && sweet && !chargeWasSweet && Application.isPlaying)
            {
                chargeMotion?.Kill();
                pushLabel.rectTransform.localScale = Vector3.one * 1.15f;
                chargeMotion = pushLabel.rectTransform.DOScale(1f, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
            chargeWasSweet = charging && sweet;
        }

        public void ShowResult(bool finished, int count, int total, float elapsed, int score, int stars, bool hitBarrier, bool checkpoint,
            bool fellFromLoop = false, int bestScore = -1, float bestTime = -1f,
            bool newRecord = false, bool flipBailed = false, string challenge = null, string hazardImpact = null)
        {
            speedLabel.text = "00 公里/时";
            speedLabel.color = normalSpeedColor;
            displayedSpeed = 0;
            resultTitle.text = finished ? (newRecord ? "刷新纪录  /  赛道通过" : "赛道通过") :
                hazardImpact ?? (fellFromLoop ? "跌出圆环" : flipBailed ? "翻滚落地失败" :
                hitBarrier ? "撞上路障" : "掉出赛道");
            resultDetail.text = finished
                ? $"{stars}/3 星   /   {elapsed:0.0} 秒   /   {score} 分"
                : $"{count}/{total} 金标   /   {score} 分";
            if (comicHud)
            {
                RooftopComicUi.ShowStars(resultStars, finished, stars);
                if (finished) resultDetail.text = $"{elapsed:0.0} 秒   /   {score} 分";
            }
            if (finished)
            {
                if (bestScore >= 0) resultDetail.text += $"   /   最高 {bestScore} 分";
                if (bestTime > 0f && !float.IsPositiveInfinity(bestTime))
                {
                    resultDetail.text += $"\n<size=16>最快   {bestTime:0.0} 秒" +
                        (newRecord ? "   /   新纪录" : "") + "</size>";
                }
                resultDetail.text += $"\n<size=16>花式   /   {TrickSummary}</size>";
            }
            if (!string.IsNullOrEmpty(challenge)) resultDetail.text += $"\n<size=16>{challenge}</size>";
#if UNITY_ANDROID && !UNITY_EDITOR
            const string checkpointRetryLabel = "检查点继续";
#else
            const string checkpointRetryLabel = "看广告 · 检查点继续";
#endif
            SetRetryLabel(checkpoint && !finished ? checkpointRetryLabel : "再试一次");
            if (retryButton != null) retryButton.gameObject.SetActive(!finished);
            if (nextButton != null) nextButton.gameObject.SetActive(finished && campaign != null && stageIndex + 1 < campaign.Count);
            if (touchControls != null) touchControls.SetActive(false);
            SetGameplayPanelsVisible(false);
            UpdateCharge(false, 0f);
            resultPanel.SetActive(true);
            resultMotion?.Kill();
            resultMotion = RooftopUiMotion.Reveal(resultPanel);
        }

        internal void SetRetryLabel(string text, bool interactable = true)
        {
            if (retryLabel != null) retryLabel.text = text;
            if (retryButton != null) retryButton.interactable = interactable;
        }

    }
}
