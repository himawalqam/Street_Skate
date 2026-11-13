using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    public sealed class RooftopHud : MonoBehaviour
    {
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
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private Button[] levelButtons = Array.Empty<Button>();
        [SerializeField] private Text[] levelLabels = Array.Empty<Text>();
        [SerializeField] private GameObject chargePanel;

        private int displayedSpeed = -1;
        private int displayedScore = -1;
        private int displayedChain = -1;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private RooftopCampaign campaign;
        private int stageIndex;
        private bool showRouteStars;
        private static readonly Color ChargeGold = new Color32(255, 212, 74, 255);
        private static readonly Color SweetSpot = new Color32(152, 242, 196, 255);
        private static readonly Color OverchargeOrange = new Color32(255, 130, 98, 255);

        public bool MapOpen => mapPanel != null && mapPanel.activeSelf;
        public string TrickSummary { get; set; } = "NO TRICKS";

        public void Bind(RooftopRun run, RooftopSkater rider, RooftopCampaign stages, int index, bool routeGoals = false)
        {
            campaign = stages;
            stageIndex = index;
            showRouteStars = routeGoals;
            foreach (RooftopHoldButton hold in holdButtons)
            {
                hold.Bind(rider);
            }

            if (routeGoals)
            {
                resultDetail.rectTransform.offsetMin -= Vector2.up * 24f;
                resultDetail.alignment = TextAnchor.UpperLeft;
                resultDetail.resizeTextForBestFit = true;
                resultDetail.resizeTextMinSize = 16;
                resultDetail.resizeTextMaxSize = resultDetail.fontSize;

                Text replayLabel = restartButton != null ? restartButton.GetComponentInChildren<Text>(true) : null;
                if (replayLabel != null) replayLabel.text = "REPLAY";
            }

            if (campaign == null) return;

            retryButton.onClick.AddListener(run.Retry);
            nextButton.onClick.AddListener(run.Advance);
            restartButton.onClick.AddListener(run.Restart);
            mapButton.onClick.AddListener(run.OpenMap);
            resultMapButton.onClick.AddListener(run.OpenMap);
            closeMapButton.onClick.AddListener(run.CloseMap);
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int level = i;
                levelButtons[i].onClick.AddListener(() => run.LoadLevel(level));
            }
        }

        private void LateUpdate()
        {
            if (safeFrame == null || Screen.width == 0 || Screen.height == 0) return;

            Rect area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (area == lastSafeArea && size == lastScreenSize) return;

            lastSafeArea = area;
            lastScreenSize = size;
            safeFrame.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            safeFrame.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
        }

        public void ShowReady(int total, string hint)
        {
            resultPanel.SetActive(false);
            if (touchControls != null) touchControls.SetActive(true);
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

            displayedScore = score;
            displayedChain = chain;
            scoreLabel.text = chain > 0 ? $"{score:0000}   +{chain}" : $"{score:0000}";
        }

        public void SetTelemetry(float speed, float progress, bool grinding, bool charging, float charge, string routeHint,
            string examHint = null)
        {
            int rounded = Mathf.RoundToInt(speed * 3.6f);
            if (rounded != displayedSpeed)
            {
                displayedSpeed = rounded;
                speedLabel.text = $"{rounded:00}  KM/H";
            }

            SetRouteProgress(progress);
            string status = examHint ?? (grinding ? "GRIND   /   HOLD OLLIE TO LINK" : routeHint);
            if (statusLabel.text != status) statusLabel.text = status;
            UpdateCharge(charging, charge);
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
                    int stars = showRouteStars ? campaign.GetRouteStars(i) : campaign.GetStars(i);
                    levelButtons[i].interactable = unlocked;
                    string number = $"{i + 1:00}";
                    string label = unlocked ? (stars > 0 ? $"{stars}/3" : "OPEN") : "LOCKED";
                    levelLabels[i].text = $"{number}   {label}";
                    levelLabels[i].color = i == stageIndex ? ChargeGold : new Color32(236, 240, 226, 255);
                }
            }

            mapPanel.SetActive(open);
            if (touchControls != null) touchControls.SetActive(!open && !resultPanel.activeSelf);
        }

        private void UpdateCharge(bool charging, float charge)
        {
            if (chargePanel != null && chargePanel.activeSelf != charging) chargePanel.SetActive(charging);
            float peakStart = RooftopSkater.ChargePeak - RooftopSkater.ChargePeakTolerance;
            float peakEnd = RooftopSkater.ChargePeak + RooftopSkater.ChargePeakTolerance;
            bool sweet = charge >= peakStart && charge <= peakEnd;
            string label = "HOLD OLLIE";
            if (charging) label = sweet ? "RELEASE NOW" : charge > peakEnd ? "POWER FADING" : "CHARGING";
            if (pushLabel.text != label) pushLabel.text = label;
            pushFill.color = sweet ? SweetSpot : charge > peakEnd ? OverchargeOrange : ChargeGold;
            pushFill.rectTransform.anchorMax = new Vector2(charge, 1f);
        }

        public void ShowResult(bool finished, int count, int total, float elapsed, int score, int stars, bool hitBarrier, bool checkpoint,
            bool fellFromLoop = false, string nextGoal = null, int bestScore = -1, float bestTime = -1f,
            bool newRecord = false, bool flipBailed = false, string missedExam = null)
        {
            speedLabel.text = "00  KM/H";
            displayedSpeed = 0;
            resultTitle.text = finished ? (newRecord ? "NEW RECORD  /  ROUTE CLEARED" : "ROUTE CLEARED") :
                missedExam != null ? "EXAM INCOMPLETE" : fellFromLoop ? "FELL FROM THE LOOP" : flipBailed ? "BAILED THE FLIP" :
                hitBarrier ? "HIT A BARRIER" : "MISSED THE ROOF";
            resultDetail.text = finished
                ? $"{stars}/3 STARS   /   {elapsed:0.0}s   /   {score} PTS"
                : missedExam ?? $"{count}/{total} TAGS   /   {score} PTS";
            if (finished)
            {
                if (bestScore >= 0) resultDetail.text += $"   /   BEST {bestScore}";
                if (bestTime > 0f && !float.IsPositiveInfinity(bestTime))
                {
                    resultDetail.text += $"\n<size=16>BEST TIME   {bestTime:0.0}s" +
                        (newRecord ? "   /   NEW RECORD" : "") + "</size>";
                }
                if (!string.IsNullOrEmpty(nextGoal))
                    resultDetail.text += $"\n<size=16>NEXT   /   {nextGoal}</size>";
                resultDetail.text += $"\n<size=16>FLIPS   /   {TrickSummary}</size>";
            }
            if (retryLabel != null)
            {
                retryLabel.text = checkpoint && !finished ? "CHECKPOINT" : campaign == null ? "ENTER  RETRY" : "TRY AGAIN";
            }

            if (retryButton != null) retryButton.gameObject.SetActive(!finished);
            if (nextButton != null) nextButton.gameObject.SetActive(finished && campaign != null && stageIndex + 1 < campaign.Count);
            if (touchControls != null) touchControls.SetActive(false);
            UpdateCharge(false, 0f);
            resultPanel.SetActive(true);
        }

        /// <summary>在结算面板详情末尾追加一行说明（漏做分段考核时使用）。</summary>
        public void AppendResultNote(string note)
        {
            if (string.IsNullOrEmpty(note)) return;

            resultDetail.text += "\n<size=16>" + note + "</size>";
        }
    }
}
