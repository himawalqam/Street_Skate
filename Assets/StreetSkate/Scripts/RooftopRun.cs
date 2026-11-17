using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate
{
    public sealed class RooftopRun : MonoBehaviour
    {
        [Serializable]
        private struct Cue
        {
            public float x;
            public string text;
        }

        [SerializeField] private RooftopSkater rider;
        [SerializeField] private Transform spawn;
        [SerializeField] private Transform finish;
        [SerializeField] private Transform[] pickups = Array.Empty<Transform>();
        [SerializeField] private Transform[] checkpoints = Array.Empty<Transform>();
        [SerializeField] private Cue[] cues = Array.Empty<Cue>();
        [SerializeField] private Camera routeCamera;
        [SerializeField] private RooftopCamera shotCamera;
        [SerializeField] private RooftopGate[] gates = Array.Empty<RooftopGate>();
        [SerializeField] private RooftopLift[] lifts = Array.Empty<RooftopLift>();
        [SerializeField] private SpriteRenderer skyline;
        [SerializeField] private SpriteRenderer distanceLayer;
        [SerializeField] private RooftopDistrictArt districtArt;
        [SerializeField] private RooftopHud hud;
        [SerializeField] private RooftopCampaign campaign;
        [SerializeField] private int stageIndex;
        [SerializeField] private float fallHeight = -4f;

        private enum RunState { Ready, Riding, Fell, Finished }

        private const float CameraHeight = 1.55f;
        private const int TagPoints = 100;
        private const float ShakeDuration = 0.28f;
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
        private int checkpointIndex = -1;
        private bool[] savedPickups;
        private bool loading;
        private float elapsed;
        private float cameraVelocity;
        private float verticalVelocity;
        private float cameraStart;
        private float cameraEnd;
        private float trackProgress;
        private RooftopAudio audioFeedback;
        private string trickText;
        private float trickTimer;
        private float shakeTime;
        private float shakeStrength;
        private Vector3 cameraShakeOffset;

        private int RatingScore => collected * TagPoints + trickScore;
        private int Score => RatingScore + comboScore;
        private int ChainPoints => chainRails.Count * (100 + 25 * (chainRails.Count - 1));

        private void Start()
        {
            if (districtArt != null && rider.UsesTrackControls)
            {
                rider.DistrictArt = districtArt;
                surfaceFeedback = districtArt.gameObject.AddComponent<RooftopSurfaceFeedback>();
                surfaceFeedback.Initialize();
            }
            savedPickups = new bool[pickups.Length];
            cameraStart = spawn.position.x + 3.5f;
            cameraEnd = finish.position.x - 2f;
            if (hud.TryGetComponent(out audioFeedback))
            {
                audioFeedback.Bind(stageIndex);
                foreach (var button in hud.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    button.onClick.AddListener(PlayMenuAudio);
                rider.OllieLaunched += audioFeedback.PlayOllie;
                rider.BoardLanded += audioFeedback.PlayLanding;
            }
            hud.Bind(this, rider, campaign, stageIndex);
            rider.BoardTrickLanded += OnBoardTrickLanded;
            rider.BoardTrickCaught += OnBoardTrickCaught;
            rider.Impact += ShakeCamera;
            rider.RouteSampled += SampleRoute;
            Restart();
        }

        private void OnDestroy()
        {
            if (rider == null) return;

            rider.BoardTrickLanded -= OnBoardTrickLanded;
            rider.BoardTrickCaught -= OnBoardTrickCaught;
            if (audioFeedback != null)
            {
                rider.OllieLaunched -= audioFeedback.PlayOllie;
                rider.BoardLanded -= audioFeedback.PlayLanding;
            }
            rider.Impact -= ShakeCamera;
            rider.RouteSampled -= SampleRoute;
        }

        private void OnBoardTrickLanded(string trick, int points)
        {
            trickScore += points;
            ShowCombo(trick, points, rail: false);
        }

        private void OnBoardTrickCaught(string trick, int points)
        {
            ShowCombo(trick, points, rail: false, includeBasePoints: false);
        }

        private void ShowCombo(string label, int points, bool rail, bool includeBasePoints = true)
        {
            int bonus = combo.Register(points, rider.TrackPosition.x, elapsed, rail);
            comboScore += bonus;
            string action = includeBasePoints ? $"{label}   +{points}" : label;
            trickText = bonus > 0
                ? $"{action}   连招 ×{combo.Count(elapsed)} +{bonus}"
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
            if (rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed || position.y < fallHeight)
            {
                FailRun();
                return;
            }

            float progress = Mathf.InverseLerp(spawn.position.x, finish.position.x, position.x);
            if (rider.UsesTrackControls)
            {
                trackProgress = Mathf.Max(trackProgress, progress);
                progress = trackProgress;
            }
            hud.SetTelemetry(rider.Speed, progress, rider.IsGrinding, rider.IsCharging, rider.JumpCharge,
                RouteHint(position.x), trickTimer > 0f ? trickText : SurfaceHint(rider.CurrentSurface));
            hud.SetScore(Score, ChainPoints);
        }

        private static string SurfaceHint(RooftopSurface surface)
        {
            return surface switch
            {
                RooftopSurface.Ice => "冰面 · 刹车距离更长",
                RooftopSurface.Water => "浅水 · 滑行减速",
                _ => null
            };
        }

        private void SampleRoute(Vector2 position)
        {
            if (state != RunState.Riding || hud.MapOpen) return;

            elapsed += Time.fixedDeltaTime;
            if (rider.HitBarrier || rider.FlipBailed || rider.LoopFallImpact || position.y < fallHeight) return;

            surfaceFeedback?.Tick(rider.CurrentSurface, position, rider.HorizontalSpeed, Time.fixedDeltaTime);
            CollectRailChain();
            CollectNearby(rider.PickupCenter);
            if (rider.IsGuided) return;

            CaptureCheckpoints(position.x);
            if (ReachedFinish(position)) CompleteLevel();
        }

        private void FailRun()
        {
            state = RunState.Fell;
            audioFeedback?.PlayCrash();
            rider.StopRide(true);
            surfaceFeedback?.Clear();
            combo.Reset();
            PauseMechanisms(true);
            chainRails.Clear();
            hud.SetScore(Score, 0);
            hud.ShowResult(false, collected, pickups.Length, elapsed, Score, 0, rider.HitBarrier, checkpointIndex >= 0,
                rider.LoopFallImpact, flipBailed: rider.FlipBailed);
        }

        private bool ReachedFinish(Vector2 position)
        {
            return position.x >= finish.position.x && position.y > finish.position.y - 0.55f;
        }

        private void CollectRailChain()
        {
            Collider2D rail = rider.GrindingRail;
            if (rail != null && !scoredRails.Contains(rail)) chainRails.Add(rail);
            if (rider.IsOnDeck && chainRails.Count > 0) BankChain();
        }

        private void BankChain()
        {
            if (chainRails.Count == 0) return;

            int points = ChainPoints + 40;
            trickScore += points;
            ShowCombo("磨杆", points, rail: true);
            scoredRails.UnionWith(chainRails);
            chainRails.Clear();
        }

        private void CaptureCheckpoints(float x)
        {
            int previous = checkpointIndex;
            while (checkpointIndex + 1 < checkpoints.Length && x >= checkpoints[checkpointIndex + 1].position.x)
                checkpointIndex++;
            if (checkpointIndex == previous) return;

            savedTrickScore = trickScore;
            savedComboScore = comboScore;
            savedRails.Clear();
            savedRails.UnionWith(scoredRails);
            for (int i = 0; i < pickups.Length; i++)
                savedPickups[i] = pickups[i].gameObject.activeSelf;
        }

        private void CompleteLevel()
        {
            state = RunState.Finished;
            audioFeedback?.PlayClear();
            PauseMechanisms(true);
            BankChain();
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
                bestScore: bestScore, bestTime: bestTime, newRecord: newRecord);
        }

        public void Restart()
        {
            checkpointIndex = -1;
            elapsed = 0f;
            ResetRun();
        }

        public void Retry()
        {
            if (state != RunState.Fell)
            {
                Restart();
                return;
            }

            ResetRun();
        }

        public void OpenMap()
        {
            if (campaign == null || loading) return;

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
            if (loading || campaign == null || !campaign.IsUnlocked(index)) return;

            string sceneName = campaign.GetLevel(index).SceneName;
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) return;

            loading = true;
            rider.SetPaused(true);
            PauseMechanisms(true);
            SceneManager.LoadScene(sceneName);
        }

        private void LateUpdate()
        {
            bool moving = state == RunState.Riding && !loading && !hud.MapOpen;
            audioFeedback?.UpdateBoard(moving && (rider.IsOnDeck || rider.IsGuided), moving && rider.IsGrinding, rider.Speed);
            routeCamera.transform.position -= cameraShakeOffset;
            if (shotCamera != null)
            {
                shotCamera.Tick();
                Vector3 position = routeCamera.transform.position;
                FrameParallax(position.x, position.y);
            }
            else
            {
                float lookAhead = rider.FacingDirection > 0f ? 3.5f : -2.7f;
                float target = Mathf.Clamp(rider.transform.position.x + lookAhead, cameraStart - 14f, cameraEnd);
                float x = Mathf.SmoothDamp(routeCamera.transform.position.x, target, ref cameraVelocity, 0.18f);
                float targetY = CameraHeight + Mathf.Clamp(rider.TrackPosition.y - 0.8f, 0f, 4.3f);
                float y = Mathf.SmoothDamp(routeCamera.transform.position.y, targetY, ref verticalVelocity, 0.24f);
                FrameRoute(x, y);
            }

            shakeTime = Mathf.Max(0f, shakeTime - Time.unscaledDeltaTime);
            float envelope = shakeTime / ShakeDuration;
            float phase = (ShakeDuration - shakeTime) * 72f;
            cameraShakeOffset = new Vector3(Mathf.Sin(phase), -Mathf.Sin(phase * 1.31f) * 0.85f) *
                (0.13f * shakeStrength * envelope * envelope);
            routeCamera.transform.position += cameraShakeOffset;
        }

        private void ShakeCamera(float strength)
        {
            if (strength < shakeStrength * shakeTime / ShakeDuration) return;

            shakeStrength = Mathf.Clamp01(strength);
            shakeTime = ShakeDuration;
        }

        private string RouteHint(float x)
        {
            for (int i = cues.Length - 1; i >= 0; i--)
            {
                if (x >= cues[i].x) return cues[i].text;
            }

            return "按住再松开跳跃键起跳，起跳时自动选择花式";
        }

        private void ResetRun()
        {
            state = RunState.Ready;
            Vector3 restart = checkpointIndex >= 0 ? checkpoints[checkpointIndex].position : spawn.position;
            collected = 0;
            trickScore = checkpointIndex >= 0 ? savedTrickScore : 0;
            comboScore = checkpointIndex >= 0 ? savedComboScore : 0;
            combo.Reset();
            surfaceFeedback?.Clear();
            scoredRails.Clear();
            if (checkpointIndex >= 0) scoredRails.UnionWith(savedRails);
            chainRails.Clear();
            cameraVelocity = 0f;
            verticalVelocity = 0f;
            shakeTime = 0f;
            cameraShakeOffset = Vector3.zero;
            trickTimer = 0f;
            Vector3 beforeReset = rider.transform.position;
            rider.ResetRider(restart);
            foreach (RooftopGate gate in gates)
            {
                gate.SetPaused(true);
                gate.ResetCycle();
            }
            foreach (RooftopLift lift in lifts)
            {
                lift.SetPaused(true);
                lift.ResetCycle();
            }
            for (int i = 0; i < pickups.Length; i++)
            {
                bool available = checkpointIndex < 0 || savedPickups[i];
                pickups[i].gameObject.SetActive(available);
                if (!available) collected++;
            }

            if (shotCamera == null)
            {
                FrameRoute(restart.x + 3.5f, CameraHeight + Mathf.Max(0f, restart.y - 0.8f));
            }
            else
            {
                shotCamera.Warp(rider.transform.position - beforeReset);
                Vector3 position = routeCamera.transform.position;
                FrameParallax(position.x, position.y);
            }
            string readyHint = campaign != null && stageIndex == 0 && checkpointIndex < 0
                ? "黄昏出发，沿屋顶穿过全城"
                : RouteHint(restart.x);
            hud.ShowReady(pickups.Length, readyHint);
            hud.TrickSummary = "未完成花式";
            hud.SetCollection(collected, pickups.Length);
            hud.SetScore(Score, 0);
            trackProgress = Mathf.InverseLerp(spawn.position.x, finish.position.x, restart.x);
            hud.SetRouteProgress(trackProgress);
        }

        private void CollectNearby(Vector2 riderCenter)
        {
            foreach (Transform pickup in pickups)
            {
                if (!pickup.gameObject.activeSelf || ((Vector2)pickup.position - riderCenter).sqrMagnitude > 0.65f) continue;

                pickup.gameObject.SetActive(false);
                collected++;
                hud.SetCollection(collected, pickups.Length);
            }
        }

        private void PlayMenuAudio()
        {
            audioFeedback.StartMusic();
            audioFeedback.PlayMenuClick();
        }

        private void FrameRoute(float x, float y)
        {
            routeCamera.transform.position = new Vector3(x, y, -10f);
            FrameParallax(x, y);
        }

        private void PauseMechanisms(bool paused)
        {
            foreach (RooftopGate gate in gates)
            {
                gate.SetPaused(paused);
            }
            foreach (RooftopLift lift in lifts)
            {
                lift.SetPaused(paused);
            }
        }

        private void FrameParallax(float x, float y)
        {
            if (districtArt != null) return;

            float halfWidth = routeCamera.orthographicSize * routeCamera.aspect;
            float scroll = Mathf.InverseLerp(cameraStart, cameraEnd, x);
            FrameBackground(skyline, x, y, halfWidth, scroll);
            if (distanceLayer != null) FrameBackground(distanceLayer, x, y, halfWidth, Mathf.Lerp(0.1f, 0.9f, scroll));
        }

        private void FrameBackground(SpriteRenderer layer, float x, float y, float halfWidth, float scroll)
        {
            float visibleHeight = 2f * routeCamera.orthographicSize + 0.15f;
            float scale = Mathf.Max(visibleHeight / layer.sprite.bounds.size.y, (2f * halfWidth + 0.2f) / layer.sprite.bounds.size.x);
            layer.transform.localScale = new Vector3(scale, scale, 1f);
            float margin = layer.sprite.bounds.size.x * scale * 0.5f - halfWidth;
            layer.transform.position = new Vector3(x + Mathf.Lerp(margin, -margin, scroll), y, 0f);
        }
    }
}
