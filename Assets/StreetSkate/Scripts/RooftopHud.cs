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
        [SerializeField] private Font webChineseFont;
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
        private Text highlightCount;
        private Sequence highlightTween;
        private Sequence mapMotion;
        private Sequence resultMotion;
        private Tween scoreMotion;
        private Tween chargeMotion;
        private bool chargeWasSweet;
        private int displayedSpeed = -1;
        private Color normalSpeedColor;
        private int displayedScore = -1;
        private int displayedChain = -1;
        private Rect lastSafeArea;
        private Vector2 lastCanvasSize;
        private int guardWidth = -1;
        private int guardHeight = -1;
        private RooftopCampaign campaign;
        private int stageIndex;
        private static readonly Color ChargeGold = new Color32(255, 212, 74, 255);
        private static readonly Color SweetSpot = new Color32(152, 242, 196, 255);
        private static readonly Color OverchargeOrange = new Color32(255, 130, 98, 255);

        public bool MapOpen => mapPanel != null && mapPanel.activeSelf;
        public string TrickSummary { get; set; } = "未完成花式";

        private void Awake()
        {
            // 统一走全项目画布适配口径（等比 Expand），不再在运行时静默改写单个 scaler。
            // 这里同时扫描整个场景，首页 / 关卡 / 动态加载的 Canvas 都会被覆盖，不依赖额外组件。
            RooftopScreenLayout.ConfigureAllScalers();
            RooftopScreenLayout.LogDiagnostics("RooftopHud.Awake");

            if (speedLabel != null) normalSpeedColor = speedLabel.color;
            if (Application.platform != RuntimePlatform.WebGLPlayer || webChineseFont == null) return;

            foreach (Text label in GetComponentsInChildren<Text>(true))
                RooftopScreenLayout.SetWebFont(label, webChineseFont);
        }

        public void Bind(RooftopRun run, RooftopSkater rider, RooftopCampaign stages, int index)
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
                int level = i;
                levelButtons[i].onClick.AddListener(() => run.LoadLevel(level));
            }
        }

        private void LateUpdate()
        {
            // 分辨率 / 方向变化后重新统一缩放策略，避免宿主重置 CanvasScaler。
            if (Screen.width != guardWidth || Screen.height != guardHeight)
            {
                guardWidth = Screen.width;
                guardHeight = Screen.height;
                RooftopScreenLayout.ConfigureAllScalers();
                RooftopScreenLayout.LogDiagnostics("RooftopHud.LateUpdate");
            }

            if (safeFrame == null) return;

            Rect area = RooftopScreenLayout.SafeArea();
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
                bool largerControls = RooftopScreenLayout.UseLargerControls;
                RooftopScreenLayout.FitCard(mapCard, area, canvasSize, largerControls ? 1.16f : 1f);
                RooftopScreenLayout.FitCard(resultCard, area, canvasSize, largerControls ? 1.28f : 1f);
            }

            if (safeFrame.rect.size != gameplayFrameSize) RefreshGameplayLayout();
        }

        internal void ShowHighlight(RooftopHighlight highlight, bool onResult)
        {
            if (highlightStickers == null)
                highlightStickers = Resources.LoadAll<Sprite>("Highlight Voice/Praise Lettering");

            string artwork = highlight switch
            {
                RooftopHighlight.Loop => "Loop",
                RooftopHighlight.LongGap => "Gap",
                RooftopHighlight.PerfectJump => "Perfect",
                _ => "Flip"
            };
            Sprite sticker = Array.Find(highlightStickers, item => item.name == artwork);
            RectTransform frame = safeFrame != null ? safeFrame : transform as RectTransform;
            if (sticker == null || frame == null) return;

            if (highlightImage == null) CreateHighlightPopup(frame);

            highlightTween?.Kill();

            RectTransform rect = highlightImage.rectTransform;
            bool isFlip = highlight >= RooftopHighlight.FlipOne && highlight <= RooftopHighlight.FlipFive;
            Vector2 anchor = onResult ? new Vector2(0.5f, 0.85f) : highlightAnchor;
            float width = Mathf.Min(highlightWidth, frame.rect.width * 0.36f);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(width, width * sticker.rect.height / sticker.rect.width);
            rect.SetAsLastSibling();
            Vector2 rest = isFlip ? new Vector2(-24f, 0f) : Vector2.zero;
            rect.anchoredPosition = rest + new Vector2(-38f, -10f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -9f);
            // 入场动画只做等比缩放，避免出现非等比「压扁」帧。
            rect.localScale = Vector3.one * 0.73f;
            highlightImage.sprite = sticker;
            highlightCount.gameObject.SetActive(isFlip);
            if (isFlip) highlightCount.text = $"×{(int)highlight}";
            highlightGroup.alpha = 0f;
            highlightImage.gameObject.SetActive(true);

            const float entrance = 0.25f;
            const float exit = 0.22f;
            highlightTween = DOTween.Sequence().SetUpdate(true);
            highlightTween.Append(rect.DOAnchorPos(rest, entrance).SetEase(Ease.OutCubic));
            highlightTween.Join(rect.DOScale(1f, entrance).SetEase(Ease.OutBack, 1.6f));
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

            var badge = new GameObject("Flip streak count", typeof(RectTransform), typeof(Text), typeof(Outline));
            badge.transform.SetParent(popup.transform, false);
            highlightCount = badge.GetComponent<Text>();
            highlightCount.raycastTarget = false;
            Font statusFont = statusLabel != null ? statusLabel.font : null;
            highlightCount.font = statusFont != null ? statusFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            highlightCount.fontSize = 38;
            highlightCount.fontStyle = FontStyle.BoldAndItalic;
            highlightCount.alignment = TextAnchor.MiddleLeft;
            highlightCount.color = ChargeGold;
            RectTransform rect = highlightCount.rectTransform;
            rect.anchorMin = new Vector2(1f, 0.53f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(70f, 54f);
            rect.anchoredPosition = new Vector2(3f, 0f);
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

        public void ShowReady(int total, string hint)
        {
            resultMotion?.Kill();
            resultPanel.SetActive(false);
            SetGameplayPanelsVisible(!MapOpen);
            if (touchControls != null) touchControls.SetActive(!MapOpen);
            SetCollection(0, total);
            SetTelemetry(0f, 0f, false, false, 0f, hint);
        }

        public void SetCollection(int count, int total)
        {
            collectionLabel.text = $"{count:00} / {total:00}";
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

        public void SetTelemetry(float speed, float progress, bool grinding, bool charging, float charge, string routeHint,
            string actionHint = null, bool relayBoost = false, bool swinging = false)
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
            string status = actionHint ?? (grinding ? "滑杆中，按住跳跃准备接下一段" : routeHint);
            if (statusLabel.text != status) statusLabel.text = status;
            if (swinging)
            {
                pushLabel.text = "松手甩出";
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
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    bool unlocked = campaign.IsUnlocked(i);
                    int stars = campaign.GetStars(i);
                    levelButtons[i].interactable = unlocked;
                    string number = $"{i + 1:00}";
                    string label = unlocked ? (stars > 0 ? $"{stars}/3" : "已解锁") : "未解锁";
                    levelLabels[i].text = $"{number}   {label}";
                    levelLabels[i].color = i == stageIndex ? ChargeGold : new Color32(236, 240, 226, 255);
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
            string label = "按住跳跃";
            if (charging) label = sweet ? "现在松开" : charge > peakEnd ? "力度下降" : "蓄力中";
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
            bool newRecord = false, bool flipBailed = false, string challenge = null)
        {
            speedLabel.text = "00 公里/时";
            speedLabel.color = normalSpeedColor;
            displayedSpeed = 0;
            resultTitle.text = finished ? (newRecord ? "刷新纪录  /  赛道通过" : "赛道通过") :
                fellFromLoop ? "跌出圆环" : flipBailed ? "翻滚落地失败" :
                hitBarrier ? "撞上路障" : "掉出赛道";
            resultDetail.text = finished
                ? $"{stars}/3 星   /   {elapsed:0.0} 秒   /   {score} 分"
                : $"{count}/{total} 金标   /   {score} 分";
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
            SetRetryLabel(checkpoint && !finished ? "看广告 · 检查点继续" : campaign == null ? "回车重试" : "再试一次");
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
