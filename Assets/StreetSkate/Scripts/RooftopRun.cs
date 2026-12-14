using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate
{
    public sealed partial class RooftopRun : MonoBehaviour
    {
        private static readonly ProfilerMarker InitializeStage = new ProfilerMarker("StreetSkate.Stage.Initialize");
        private static readonly ProfilerMarker SimulateRoute = new ProfilerMarker("StreetSkate.Stage.SampleRoute");

        [SerializeField] private RooftopSkater rider;
        [SerializeField] private Transform spawn;
        [SerializeField] private Transform finish;
        [SerializeField] private Transform[] pickups = Array.Empty<Transform>();
        [SerializeField] private Transform[] checkpoints = Array.Empty<Transform>();
        [SerializeField] private Camera routeCamera;
        [SerializeField] private RooftopCamera shotCamera;
        [SerializeField] private RooftopLift[] lifts = Array.Empty<RooftopLift>();
        [SerializeField] private RooftopMechanism[] routeMechanisms = Array.Empty<RooftopMechanism>();
        [SerializeField] private SpriteRenderer skyline;
        [SerializeField] private SpriteRenderer distanceLayer;
        [SerializeField] private RooftopDistrictArt districtArt;
        [SerializeField] private RooftopHud hud;
        [SerializeField] private RooftopCampaign campaign;
        [SerializeField] private int stageIndex;
        [SerializeField] private RooftopComicTheme comicTheme;
        [SerializeField] private float fallHeight = -4f;
        [SerializeField, Range(0.2f, 0.5f)] private float legacyRiderScreenX = RooftopCamera.DefaultRiderScreenX;
        [SerializeField] private RooftopCamera.Shot[] legacyTerrainShots = Array.Empty<RooftopCamera.Shot>();

        [Header("Speed presentation")]
        [SerializeField, Range(0f, 1f)] private float farCityScroll = 0.18f;
        [SerializeField, Range(0f, 1f)] private float middleCityScroll = 0.42f;
        [SerializeField, Range(0f, 1f)] private float nearCityScroll = 0.72f;
        [SerializeField, Range(1f, 2f)] private float foregroundScroll = 1.45f;
        [SerializeField, Range(0f, 1f)] private float foregroundOpacity = 0.72f;
        [SerializeField, Min(0f)] private float windStartSpeed = 8.6f;
        [SerializeField, Range(0f, 1f)] private float windOpacity = 0.32f;
        [SerializeField, Range(0f, 1f)] private float railSparkOpacity = 0.9f;

        private enum RunState { Ready, Riding, Fell, Finished }

        private const float CameraHeight = 1.55f;
        private const float PickupRadiusSquared = 0.65f;
        private const float PickupPraiseWindow = 2f;
        private const int PickupsPerPraise = 10;
        private const float RouteGuideInterval = 0.08f;
        private const int TagPoints = 100;
        private static readonly float PickupRadius = Mathf.Sqrt(PickupRadiusSquared);
        private readonly HashSet<Collider2D> scoredRails = new HashSet<Collider2D>();
        private readonly HashSet<Collider2D> chainRails = new HashSet<Collider2D>();
        private readonly HashSet<Collider2D> savedRails = new HashSet<Collider2D>();
        private readonly RooftopCombo combo = new RooftopCombo();
        private RunState state;
        private int collected;
        private int trickScore;
        private int savedTrickScore;
        private int comboScore;
        private int savedComboScore;
        private RooftopSurfaceFeedback surfaceFeedback;
        private SpriteRenderer farCity;
        private SpriteRenderer nearCity;
        private Sprite cityBuildings;
        private SpriteRenderer[] foreground = Array.Empty<SpriteRenderer>();
        private float cityHorizon;
        private int checkpointIndex = -1;
        private int checkpointAdRequestId;
        private bool checkpointAdPending;
        private bool[] savedPickups;
        private (Vector2 position, GameObject target)[] pickupsByX;
        private bool loading;
        private float elapsed;
        private float lastPickupAt;
        private int pickupStreak;
        private float cameraVelocity;
        private float verticalVelocity;
        private float legacyCameraSize;
        private float legacyZoomVelocity;
        private float cameraStart;
        private float cameraEnd;
        private float trackProgress;
        private RooftopAudio audioFeedback;
        private string trickText;
        private float trickTimer;
        private float nextRouteGuideTime;
        private string routeGuide;

        private int RatingScore => collected * TagPoints + trickScore;
        private int Score => RatingScore + comboScore;
        private int ChainPoints => chainRails.Count * (100 + 25 * (chainRails.Count - 1));

        private void Start()
        {
            using var sample = InitializeStage.Auto();
            if (districtArt != null && rider.UsesTrackControls)
            {
                rider.DistrictArt = districtArt;
            }
            surfaceFeedback = gameObject.AddComponent<RooftopSurfaceFeedback>();
            surfaceFeedback.Initialize();
            if (comicTheme != null)
            {
                rider.OllieLaunched += ShowOllieInk;
                rider.BoardTrickCaught += ShowTrickInk;
                rider.StreetLineReleased += ShowReleaseInk;
            }
            InitializeParallax();
            FindHighlightCrossings();
            InitializeRelay();
            InitializeStreetLines();
            InitializeRouteGuide();
            InitializeHazards();
            savedPickups = new bool[pickups.Length];
            pickupsByX = new (Vector2, GameObject)[pickups.Length];
            for (int i = 0; i < pickups.Length; i++)
            {
                Transform pickup = pickups[i];
                pickupsByX[i] = (pickup.position, pickup.gameObject);
            }
            Array.Sort(pickupsByX, (left, right) => left.position.x.CompareTo(right.position.x));

            legacyCameraSize = routeCamera.orthographicSize;
            cameraStart = spawn.position.x + LegacyCameraLead;
            cameraEnd = finish.position.x - 2f;
            if (hud.TryGetComponent(out audioFeedback))
            {
                audioFeedback.Bind();
                foreach (var button in hud.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    button.onClick.AddListener(PlayMenuAudio);
                rider.OllieLaunched += audioFeedback.PlayOllie;
                rider.BoardLanded += audioFeedback.PlayLanding;
            }
            rider.ManualSurface = HasGantryChallenge ? gantryBridge : null;
            hud.Bind(this, rider, campaign, stageIndex, comicTheme);
            rider.BoardTrickLanded += OnBoardTrickLanded;
            rider.BoardTrickCaught += OnBoardTrickCaught;
            rider.LoopCompleted += OnLoopCompleted;
            rider.SomersaultLanded += OnSomersaultLanded;
            rider.FlightLanded += OnFlightLanded;
            rider.RouteSampled += SampleRoute;
            Restart();
        }

        private void OnDisable()
        {
            ReleaseTutorialPause();
            checkpointAdPending = false;
            CancelHazards(false);
        }

        private void OnDestroy()
        {
            RooftopStageBundles.CancelPrefetch();
            DisposeStreetLines();
            relayEffects?.Dispose();
            if (cityBuildings != null) Destroy(cityBuildings);
            if (rider == null) return;

            rider.OllieLaunched -= ShowOllieInk;
            rider.BoardTrickCaught -= ShowTrickInk;
            rider.StreetLineReleased -= ShowReleaseInk;
            rider.BoardTrickLanded -= OnBoardTrickLanded;
            rider.BoardTrickCaught -= OnBoardTrickCaught;
            rider.LoopCompleted -= OnLoopCompleted;
            rider.SomersaultLanded -= OnSomersaultLanded;
            rider.FlightLanded -= OnFlightLanded;
            if (audioFeedback != null)
            {
                rider.OllieLaunched -= audioFeedback.PlayOllie;
                rider.BoardLanded -= audioFeedback.PlayLanding;
            }
            rider.RouteSampled -= SampleRoute;
        }

        private void OnBoardTrickLanded(string trick, int points)
        {
            trickScore += points;
            ShowCombo(trick, points, rail: false);
            if (relayEnabled) pendingFlightMove = RelayMove.Air;
        }

        private void OnBoardTrickCaught(string trick, int points)
        {
            ShowCombo(trick, points, rail: false, includeBasePoints: false);
            if (relayEnabled) pendingFlightMove = RelayMove.Air;
        }

        private void ShowCombo(string label, int points, bool rail, bool includeBasePoints = true)
        {
            int bonus = combo.Register(points, rider.TrackPosition.x, elapsed, rail);
            int chainCount = combo.Count(elapsed);
            comboScore += bonus;
            string action = includeBasePoints ? $"{label}   +{points}" : label;
            trickText = bonus > 0
                ? $"{action}   连招 ×{chainCount} +{bonus}"
                : action;
            trickTimer = 1.4f;
            hud.TrickSummary = trickText;
        }

        private void Update()
        {
            if (loading) return;
            trickTimer = Mathf.Max(0f, trickTimer - Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Escape) && campaign != null)
            {
                if (hud.MapOpen) CloseMap();
                else OpenMap();
                return;
            }

            if (hud.MapOpen) return;
            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
                return;
            }

            if (state == RunState.Ready)
            {
                if (rider.WantsToRide)
                {
                    audioFeedback?.StartMusic();
                    state = RunState.Riding;
                    rider.BeginRide();
                    PauseMechanisms(false);
                }
                return;
            }

            if (state != RunState.Riding)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    if (state == RunState.Finished && HasNextLevel()) Advance();
                    else Retry();
                }
                return;
            }

            Vector2 position = rider.TrackPosition;
            if (hazardImpact != null || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed || BelowRoute(position))
            {
                FailRun();
                return;
            }
            if (UpdateTutorial(position)) return;

            float progress = Mathf.InverseLerp(spawn.position.x, finish.position.x, position.x);
            if (rider.UsesTrackControls)
            {
                trackProgress = Mathf.Max(trackProgress, progress);
                progress = trackProgress;
            }
            float now = Time.time;
            if (now >= nextRouteGuideTime)
            {
                nextRouteGuideTime = now + RouteGuideInterval;
                routeGuide = RouteGuide(position);
            }

            string actionStatus = routeGuide ?? (trickTimer > 0f ? trickText : RelayGuide(position));
            hud.SetTelemetry(rider.Speed, progress, rider.IsGrinding, rider.IsCharging, rider.JumpCharge,
                actionStatus, rider.RelayBoost, rider.OnStreetLine);
            hud.SetScore(Score, ChainPoints + GantryPendingPoints);
        }

        private void SampleRoute(Vector2 position)
        {
            if (state != RunState.Riding || hud.MapOpen) return;

            using var sample = SimulateRoute.Auto();
            elapsed += Time.fixedDeltaTime;
            if (hazardImpact != null || rider.HitBarrier || rider.FlipBailed || rider.LoopFallImpact || BelowRoute(position)) return;
            if (TryPauseAtBrakeBridge(position)) return;

            SampleHazardRoute(position.x);
            RegisterRelayMove(pendingFlightMove);
            pendingFlightMove = RelayMove.None;
            CollectRailChain();
            rider.RelayBoost = relayEnabled && relay.IsBoosting(elapsed);
            surfaceFeedback?.Tick(rider.CurrentSurface, position, rider.HorizontalSpeed, rider.IsGrinding,
                windStartSpeed, windOpacity, railSparkOpacity, Time.fixedDeltaTime, rider.IsManual,
                rider.RelayBoost && !rider.IsHoldingBrake);
            UpdateGantry(position);
            CollectNearby(rider.PickupCenter);
            if (rider.IsGuided || rider.OnStreetLine) return;

            CaptureCheckpoints(position);
            if (ReachedFinish(position)) CompleteLevel();
        }

        private void FailRun()
        {
            ReleaseTutorialPause();
            state = RunState.Fell;
            string impact = hazardImpact;
            CancelHazards(false);
            StopHighlight();
            ResetHighlightRules();
            audioFeedback?.PlayCrash();
            rider.StopRide(true);
            surfaceFeedback?.Clear();
            combo.Reset();
            bool lostRelay = relayEnabled && relay.Charge > 0;
            ResetRelay();
            PauseMechanisms(true);
            chainRails.Clear();
            gantryProgress = GantryProgress.None;
            hud.SetScore(Score, 0);
            hud.ShowResult(false, collected, pickups.Length, elapsed, Score, 0, rider.HitBarrier, checkpointIndex >= 0,
                rider.LoopFallImpact, flipBailed: rider.FlipBailed,
                challenge: lostRelay ? "本段信标充能已清空" : null, hazardImpact: impact);
        }

        private bool ReachedFinish(Vector2 position)
        {
            return position.x >= finish.position.x && position.y > finish.position.y - 0.55f;
        }

        private void CollectRailChain()
        {
            Collider2D rail = rider.GrindingRail;
            if (rail != null && !scoredRails.Contains(rail))
            {
                chainRails.Add(rail);
                if (relayEnabled) relayGrindTime += Time.fixedDeltaTime;
            }
            if (rider.IsOnDeck && chainRails.Count > 0) BankChain();
        }

        private void BankChain()
        {
            if (chainRails.Count == 0) return;

            int points = ChainPoints + 40;
            trickScore += points;
            ShowCombo("磨杆", points, rail: true);
            if (relayGrindTime >= 0.2f) RegisterRelayMove(RelayMove.Grind);
            relayGrindTime = 0f;
            scoredRails.UnionWith(chainRails);
            chainRails.Clear();
        }

        private void CaptureCheckpoints(Vector2 position)
        {
            int previous = checkpointIndex;
            while (checkpointIndex + 1 < checkpoints.Length && ReachedCheckpoint(checkpoints[checkpointIndex + 1], position))
            {
                checkpointIndex++;
                SealRelaySection(checkpoints[checkpointIndex]);
            }
            if (checkpointIndex == previous) return;

            savedSealedSections = sealedSections;
            savedTrickScore = trickScore;
            savedComboScore = comboScore;
            savedGantryComplete = gantryComplete;
            SaveStreetLines();
            savedRails.Clear();
            savedRails.UnionWith(scoredRails);
            for (int i = 0; i < pickups.Length; i++)
                savedPickups[i] = pickups[i].gameObject.activeSelf;
        }

        private void CompleteLevel()
        {
            BankChain();
            SealRelaySection(finish, atFinish: true);
            state = RunState.Finished;
            CancelHazards(false);
            audioFeedback?.PlayClear();
            PauseMechanisms(true);
            ResetRelay();
            int stars = campaign == null ? 1 : campaign.EarnedStars(stageIndex, RatingScore);
            float previousBest = campaign != null ? campaign.GetBestTime(stageIndex) : float.PositiveInfinity;
            bool newRecord = elapsed < previousBest;
            campaign?.RecordClear(stageIndex, stars, elapsed, Score);
            rider.StopRide(false);
            surfaceFeedback?.Clear();
            hud.SetScore(Score, 0);
            int bestScore = campaign != null ? campaign.GetBestScore(stageIndex) : -1;
            float bestTime = campaign != null ? campaign.GetBestTime(stageIndex) : -1f;
            hud.ShowResult(true, collected, pickups.Length, elapsed, Score, stars, false, false,
                bestScore: bestScore, bestTime: bestTime, newRecord: newRecord, challenge: RunChallengeResult());
            if (HasNextLevel() && campaign.IsUnlocked(stageIndex + 1)) StartCoroutine(PrefetchAfterResults());
        }

        private IEnumerator PrefetchAfterResults()
        {
            yield return null;
            if (state == RunState.Finished && !loading) RooftopStageBundles.Prefetch(campaign.GetLevel(stageIndex + 1).SceneName);
        }

        public void Restart()
        {
            if (loading) return;

            checkpointIndex = -1;
            elapsed = 0f;
            ResetRun();
        }

        public void Retry()
        {
            if (loading || hud.MapOpen || checkpointAdPending) return;

            if (state != RunState.Fell)
            {
                Restart();
                return;
            }

            if (checkpointIndex < 0)
            {
                ResetRun();
                return;
            }

#if UNITY_EDITOR
            RequestCheckpointAd(RewardedVideoManager.ShowEditorPreview);
#elif UNITY_ANDROID
            ResetRun();
#else
            var ads = RewardedVideoManager.Instance;
            if (ads == null)
            {
                hud.SetRetryLabel("广告暂不可用");
                return;
            }

            RequestCheckpointAd(ads.Show);
#endif
        }

        private void RequestCheckpointAd(Action<Action, Action<string>, Action<bool>> showAd)
        {
            int requestId = ++checkpointAdRequestId;
            checkpointAdPending = true;
            hud.SetRetryLabel("正在加载广告…", interactable: false);
            showAd(
                () =>
                {
                    if (FinishCheckpointAdRequest(requestId)) ResetRun();
                },
                error =>
                {
                    if (!FinishCheckpointAdRequest(requestId)) return;

                    Debug.LogWarning($"[TapTap][Ad] 检查点广告失败：{error}", this);
                    int errorCode = RewardedVideoManager.Instance?.LastErrorCode ?? 0;
                    hud.SetRetryLabel(ShortAdFailure(error, errorCode));
                },
                completed =>
                {
                    if (!completed && FinishCheckpointAdRequest(requestId))
                    {
                        hud.SetRetryLabel("广告未看完 · 重试");
                    }
                });
        }

        private static string ShortAdFailure(string error, int errorCode)
        {
            switch (errorCode)
            {
                case 1000: return "广告服务异常 · 重试";
                case 1001: return "广告参数有误 · 重试";
                case 1002: return "广告位无效 · 重试";
                case 1003: return "广告服务异常 · 重试";
                case 1004: return "暂无广告 · 重试";
                case 1005: return "广告位审核中 · 重试";
                case 1006: return "广告位审核未通过";
                case 1007: return "广告能力受限";
                case 1008: return "广告位已关闭";
            }

            if (errorCode != 0) return $"广告错误 {errorCode} · 重试";
            if (string.IsNullOrEmpty(error)) return "广告不可用 · 重试";
            if (error.Contains("宿主不支持") || error.Contains("不是 TapTap"))
                return "宿主不支持 · 重试";
            if (error.Contains("广告位未生效") || error.Contains("instanceId") || error.Contains("广告位 ID"))
                return "广告位未生效 · 重试";
            if (error.Contains("超时")) return "广告超时 · 重试";
            if (error.Contains("网络")) return "网络异常 · 重试";
            if (error.Contains("填充") || error.Contains("库存") || error.Contains("暂无"))
                return "暂无填充 · 重试";
            if (error.Contains("展示失败") || error.Contains("展示激励视频异常")) return "广告展示失败 · 重试";
            if (error.Contains("加载失败") || error.Contains("加载激励视频异常")) return "广告加载失败 · 重试";
            return "广告不可用 · 重试";
        }

        private bool FinishCheckpointAdRequest(int requestId)
        {
            // 忽略重新挑战或离开关卡后才到达的旧广告回调。
            if (this == null || loading || !checkpointAdPending || requestId != checkpointAdRequestId) return false;

            checkpointAdPending = false;
            return true;
        }

        public void OpenMap()
        {
            if (campaign == null || loading || checkpointAdPending) return;

            ReleaseTutorialPause();
            StopHighlight();
            rider.SetPaused(true);
            PauseMechanisms(true);
            hud.ShowMap(true);
        }

        public void CloseMap()
        {
            if (loading) return;

            hud.ShowMap(false);
            rider.SetPaused(false);
            PauseMechanisms(state != RunState.Riding);
            if (state == RunState.Riding && tutorialStep == TutorialStep.Prompt) PauseForTutorial();
        }

        public void Advance()
        {
            if (state == RunState.Finished && HasNextLevel()) LoadLevel(stageIndex + 1);
        }

        private bool HasNextLevel()
        {
            return campaign != null && stageIndex + 1 < campaign.Count;
        }

        public void LoadLevel(int index)
        {
            if (loading || campaign == null) return;

            index = RooftopCampaign.ClampPublishedIndex(index);
            if (!campaign.IsUnlocked(index)) return;

            if (!RooftopStageLoader.TryLoad(campaign.GetLevel(index), hud.HazardFont, ResumeAfterFailedLoad)) return;
            loading = true;
            ReleaseTutorialPause();
            StopHighlight();
            rider.SetPaused(true);
            PauseMechanisms(true);
        }

        private void ResumeAfterFailedLoad()
        {
            loading = false;
            if (hud.MapOpen) return;

            rider.SetPaused(false);
            PauseMechanisms(state != RunState.Riding);
        }

        public void ReturnHome()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded(RooftopHome.SceneName)) return;

            loading = true;
            ReleaseTutorialPause();
            StopHighlight();
            rider.SetPaused(true);
            PauseMechanisms(true);
            RooftopStageBundles.CancelPrefetch();
            RooftopStageBundles.ReleaseShared();
            SceneManager.LoadSceneAsync(RooftopHome.SceneName);
        }

        private void LateUpdate()
        {
            PresentHighlight();
            float riderX = rider.TrackPosition.x;
            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                if (mechanism != null && mechanism.isActiveAndEnabled) mechanism.RenderEffects(riderX);
            }

            bool moving = state == RunState.Riding && !loading && !hud.MapOpen;
            DrawRelayMarker(moving || (state == RunState.Ready && !loading && !hud.MapOpen));
            DrawStreetLines(moving || (state == RunState.Ready && !loading && !hud.MapOpen));
            audioFeedback?.UpdateBoard(moving && (rider.IsOnDeck || rider.IsGuided), moving && rider.IsGrinding, rider.Speed);
            if (shotCamera != null)
            {
                shotCamera.StreetLineFocus = moving ? StreetLineCameraFocus() : null;
                shotCamera.HoldStreetLineWide = moving && HoldStreetLineWide;
                shotCamera.Tick();
                Vector3 position = routeCamera.transform.position;
                FrameParallax(position.x, position.y);
            }
            else
            {
                Vector2? pivot = moving ? StreetLineCameraFocus() : null;
                bool wide = moving && HoldStreetLineWide;
                float speed = Mathf.Clamp01(Mathf.Abs(rider.HorizontalSpeed) / RooftopSkater.TopSpeed);
                Vector2 board = rider.TrackPosition;
                RooftopCamera.Shot terrain = LegacyTerrainShot(board.x);
                float size = Mathf.Max(legacyCameraSize, terrain.size) * (1f + RooftopCamera.HighSpeedZoom * speed);
                if (wide) size = Mathf.Max(size, RooftopCamera.StreetLineLandingSize);
                if (pivot.HasValue)
                    size = Mathf.Max(size, Mathf.Min(13.5f, (pivot.Value.y - board.y + 1.5f) / 1.2f));
                routeCamera.orthographicSize = Mathf.SmoothDamp(routeCamera.orthographicSize, size, ref legacyZoomVelocity, 0.42f);
                float lookAhead = rider.FacingDirection * LegacyCameraLead;
                float target = Mathf.Clamp(rider.transform.position.x + lookAhead, cameraStart - 14f, cameraEnd);
                float x = Mathf.SmoothDamp(routeCamera.transform.position.x, target, ref cameraVelocity, 0.12f);
                float targetY = LegacyFollowY(board.y, terrain);
                if (wide || pivot.HasValue) targetY = Mathf.Max(targetY, board.y + 0.9f);
                float y = Mathf.SmoothDamp(routeCamera.transform.position.y, targetY, ref verticalVelocity, 0.32f);
                if (stageIndex == 0)
                    y = Mathf.Clamp(y, board.y - routeCamera.orthographicSize * 0.50f, board.y + routeCamera.orthographicSize * 0.62f);
                FrameRoute(x, y);
            }
        }

        private void ResetRun()
        {
            ReleaseTutorialPause();
            if (tutorialStep != TutorialStep.Complete) tutorialStep = TutorialStep.Waiting;

            checkpointAdPending = false;
            state = RunState.Ready;
            CancelHazards(true);
            PauseHazards(true);
            StopHighlight();
            ResetHighlightRules();
            Vector3 restart = checkpointIndex >= 0 ? checkpoints[checkpointIndex].position : spawn.position;
            collected = 0;
            lastPickupAt = float.NegativeInfinity;
            pickupStreak = 0;
            trickScore = checkpointIndex >= 0 ? savedTrickScore : 0;
            comboScore = checkpointIndex >= 0 ? savedComboScore : 0;
            gantryProgress = GantryProgress.None;
            gantryComplete = checkpointIndex >= 0 && savedGantryComplete;
            sealedSections = checkpointIndex >= 0 ? savedSealedSections : 0;
            ResetRelay(restart.x);
            combo.Reset();
            surfaceFeedback?.Clear();
            scoredRails.Clear();
            if (checkpointIndex >= 0) scoredRails.UnionWith(savedRails);
            chainRails.Clear();
            cameraVelocity = 0f;
            verticalVelocity = 0f;
            trickTimer = 0f;
            nextRouteGuideTime = 0f;
            routeGuide = null;
            Vector3 beforeReset = rider.transform.position;
            rider.ResetRider(restart);
            ResetStreetLines();
            foreach (RooftopLift lift in lifts)
            {
                lift.SetPaused(true);
                lift.ResetCycle();
            }
            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                mechanism.SetPaused(true);
                mechanism.ResetForRun();
            }
            for (int i = 0; i < pickups.Length; i++)
            {
                bool available = checkpointIndex < 0 || savedPickups[i];
                pickups[i].gameObject.SetActive(available);
                if (!available) collected++;
            }

            if (shotCamera == null)
            {
                RooftopCamera.Shot terrain = LegacyTerrainShot(restart.x);
                routeCamera.orthographicSize = Mathf.Max(legacyCameraSize, terrain.size);
                legacyZoomVelocity = 0f;
                verticalVelocity = 0f;
                float cameraY = stageIndex == 0 ? LegacyFollowY(restart.y, terrain) : CameraHeight + Mathf.Max(0f, restart.y - 0.8f);
                FrameRoute(restart.x + LegacyCameraLead, cameraY);
            }
            else
            {
                shotCamera.HoldStreetLineWide = false;
                shotCamera.StreetLineFocus = StreetLineCameraFocus();
                shotCamera.Warp(rider.transform.position - beforeReset);
                Vector3 position = routeCamera.transform.position;
                FrameParallax(position.x, position.y);
            }
            hud.ShowReady(pickups.Length);
            hud.TrickSummary = "未完成花式";
            hud.SetCollection(collected, pickups.Length);
            hud.SetScore(Score, 0);
            trackProgress = Mathf.InverseLerp(spawn.position.x, finish.position.x, restart.x);
            hud.SetRouteProgress(trackProgress);
        }

        private void CollectNearby(Vector2 riderCenter)
        {
            float left = riderCenter.x - PickupRadius;
            float right = riderCenter.x + PickupRadius;
            int first = 0;
            int end = pickupsByX.Length;
            while (first < end)
            {
                int middle = first + (end - first) / 2;
                if (pickupsByX[middle].position.x < left) first = middle + 1;
                else end = middle;
            }

            int previousCount = collected;
            for (int i = first; i < pickupsByX.Length && pickupsByX[i].position.x <= right; i++)
            {
                (Vector2 position, GameObject target) = pickupsByX[i];
                if ((position - riderCenter).sqrMagnitude > PickupRadiusSquared || !target.activeSelf) continue;

                target.SetActive(false);
                collected++;
                pickupStreak = elapsed - lastPickupAt <= PickupPraiseWindow ? pickupStreak + 1 : 1;
                lastPickupAt = elapsed;
                if (pickupStreak % PickupsPerPraise == 0) QueuePickupPraise();
                else audioFeedback?.PlayPickup();
            }

            if (collected != previousCount) hud.SetCollection(collected, pickups.Length);
        }

        private void PlayMenuAudio()
        {
            audioFeedback.StartMusic();
            audioFeedback.PlayMenuClick();
        }

        private void FrameRoute(float x, float y)
        {
            routeCamera.transform.position = new Vector3(x, y, -10f);
            RooftopCamera.ClampViewportBottom(routeCamera, LegacyViewportBottom);
            FrameParallax(x, routeCamera.transform.position.y);
        }

        public float LegacyViewportBottom => fallHeight - 9f;

        private void PauseMechanisms(bool paused)
        {
            PauseHazards(paused);
            foreach (RooftopLift lift in lifts)
            {
                lift.SetPaused(paused);
            }
            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                mechanism.SetPaused(paused);
            }
        }

        private float LegacyCameraLead => (0.5f - legacyRiderScreenX) *
            2f * routeCamera.orthographicSize * routeCamera.aspect;

        private RooftopCamera.Shot LegacyTerrainShot(float x)
        {
            for (int i = legacyTerrainShots.Length - 1; i >= 0; i--)
            {
                RooftopCamera.Shot shot = legacyTerrainShots[i];
                if (x >= shot.from && x < shot.to) return shot;
            }

            return default;
        }

        private float LegacyFollowY(float boardY, RooftopCamera.Shot terrain)
        {
            if (stageIndex == 0) return Mathf.Lerp(boardY + 1.8f, terrain.focusY, terrain.focusWeight);

            return CameraHeight + Mathf.Clamp(boardY - 0.8f, 0f, 4.3f);
        }

        private bool UsesSimpleCity => stageIndex >= 0 && stageIndex < 3 && distanceLayer != null &&
            distanceLayer.sprite != null && distanceLayer.drawMode == SpriteDrawMode.Tiled;

        private void InitializeParallax()
        {
            if (comicTheme != null) return;

            if (UsesSimpleCity)
            {
                cityHorizon = distanceLayer.bounds.max.y;
                return;
            }

            if (distanceLayer != null && distanceLayer.sprite != null && distanceLayer.drawMode == SpriteDrawMode.Tiled)
            {
                cityHorizon = distanceLayer.bounds.max.y;
                farCity = CreateCityLayer("Far skyline", 0.48f, 0.48f, distanceLayer.sortingOrder - 1);
                Sprite skylineArt = distanceLayer.sprite;
                Rect buildingRect = skylineArt.rect;
                // The upper third of the district art contains the clouds. Keep it on the far layer.
                buildingRect.height = Mathf.Floor(buildingRect.height * 0.67f);
                cityBuildings = Sprite.Create(skylineArt.texture, buildingRect, new Vector2(0.5f, 0.5f),
                    skylineArt.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                distanceLayer.sprite = cityBuildings;
                nearCity = CreateCityLayer("Near skyline", 0.78f, 0.9f, distanceLayer.sortingOrder + 1);
                distanceLayer.transform.localScale *= 0.62f;
                Color tint = distanceLayer.color;
                tint.a *= 0.7f;
                distanceLayer.color = tint;
            }

            Sprite[] props = Resources.LoadAll<Sprite>(RooftopDistrictArt.ArtFolder + "Rooftop Props");
            Sprite rail = Array.Find(props, sprite => sprite.name == "Safety rail");
            Sprite vent = Array.Find(props, sprite => sprite.name == "Tall exhaust");
            if (rail == null || vent == null) return;

            foreground = new SpriteRenderer[6];
            for (int index = 0; index < foreground.Length; index++)
            {
                SpriteRenderer prop = CreateParallaxRenderer("Passing roof edge", transform);
                prop.sprite = index % 3 == 0 ? vent : rail;
                prop.sortingOrder = 18;
                prop.sharedMaterial = skyline != null ? skyline.sharedMaterial : prop.sharedMaterial;
                prop.color = new Color(0.34f, 0.31f, 0.42f, foregroundOpacity);
                prop.transform.localScale = Vector3.one * (index % 3 == 0 ? 0.85f : 1.25f);
                foreground[index] = prop;
            }
        }

        private SpriteRenderer CreateCityLayer(string layerName, float scale, float opacity, int sortingOrder)
        {
            SpriteRenderer layer = CreateParallaxRenderer(layerName, distanceLayer.transform.parent);
            layer.sprite = distanceLayer.sprite;
            layer.drawMode = SpriteDrawMode.Tiled;
            layer.sharedMaterial = distanceLayer.sharedMaterial;
            layer.sortingLayerID = distanceLayer.sortingLayerID;
            layer.sortingOrder = sortingOrder;
            layer.transform.localScale = distanceLayer.transform.localScale * scale;
            Color tint = distanceLayer.color;
            tint.a *= opacity;
            layer.color = tint;
            return layer;
        }

        private SpriteRenderer CreateParallaxRenderer(string objectName, Transform parent)
        {
            var layer = new GameObject(objectName);
            if (layer.scene != gameObject.scene) SceneManager.MoveGameObjectToScene(layer, gameObject.scene);

            layer.transform.SetParent(parent, false);
            return layer.AddComponent<SpriteRenderer>();
        }

        private void FrameParallax(float x, float y)
        {
            if (comicTheme != null) return;

            float halfWidth = routeCamera.orthographicSize * routeCamera.aspect;
            float travel = x - spawn.position.x;

            if (UsesSimpleCity)
            {
                float roofline = y + Mathf.Clamp(cityHorizon - y, 0.8f, 3.8f);
                FrameCityLayer(distanceLayer, x, roofline, halfWidth, travel * middleCityScroll);
                return;
            }

            if (farCity != null)
            {
                // Keep the city in view through tall route sections, with stronger vertical travel up close.
                float skylineTop = Mathf.Clamp(cityHorizon - y, 2f, 6f);
                FrameCityLayer(farCity, x, y + skylineTop, halfWidth, travel * farCityScroll);
                FrameCityLayer(distanceLayer, x, y + skylineTop - 3f, halfWidth, travel * middleCityScroll + 8f);
                FrameCityLayer(nearCity, x, y + skylineTop - 4.7f, halfWidth, travel * nearCityScroll + 17f);
            }
            else
            {
                float scroll = Mathf.InverseLerp(cameraStart, cameraEnd, x);
                FrameBackground(skyline, x, y, halfWidth, scroll);
                FrameBackground(distanceLayer, x, y, halfWidth, Mathf.Lerp(0.1f, 0.9f, scroll));
            }

            const float spacing = 8.5f;
            float span = foreground.Length * spacing;
            float bottom = y - routeCamera.orthographicSize;
            for (int index = 0; index < foreground.Length; index++)
            {
                SpriteRenderer prop = foreground[index];
                float offset = Mathf.Repeat(index * spacing - travel * foregroundScroll + span * 0.5f, span) - span * 0.5f;
                prop.transform.position = new Vector3(x + offset, bottom - 0.05f, 0f);
            }
        }

        private static void FrameCityLayer(SpriteRenderer layer, float x, float top, float halfWidth, float travel)
        {
            Vector2 tile = layer.sprite.bounds.size;
            float period = tile.x * Mathf.Abs(layer.transform.lossyScale.x);
            int tiles = 2 * Mathf.CeilToInt(halfWidth / period + 1f) + 1;
            Vector2 size = new Vector2(tile.x * tiles, tile.y);
            if (layer.size != size) layer.size = size;

            float offset = Mathf.Repeat(travel + period * 0.5f, period) - period * 0.5f;
            float halfHeight = tile.y * Mathf.Abs(layer.transform.lossyScale.y) * 0.5f;
            layer.transform.position = new Vector3(x - offset, top - halfHeight, layer.transform.position.z);
        }

        private void FrameBackground(SpriteRenderer layer, float x, float y, float halfWidth, float scroll)
        {
            if (layer == null || layer.sprite == null) return;

            float visibleHeight = 2f * routeCamera.orthographicSize + 0.15f;
            float scale = Mathf.Max(visibleHeight / layer.sprite.bounds.size.y, (2f * halfWidth + 0.2f) / layer.sprite.bounds.size.x);
            layer.transform.localScale = new Vector3(scale, scale, 1f);
            float margin = layer.sprite.bounds.size.x * scale * 0.5f - halfWidth;
            layer.transform.position = new Vector3(x + Mathf.Lerp(margin, -margin, scroll), y, 0f);
        }

        private void ShowOllieInk() => surfaceFeedback.PlayMotionArc(rider.TrackPosition, rider.FacingDirection, false);

        private void ShowTrickInk(string trick, int points) =>
            surfaceFeedback.PlayMotionArc(rider.TrackPosition, rider.FacingDirection, true);

        private void ShowReleaseInk(bool boosted)
        {
            if (boosted) surfaceFeedback.PlayMotionArc(rider.TrackPosition, rider.FacingDirection, true);
        }
    }
}
