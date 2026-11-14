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
        [SerializeField] private RooftopHud hud;
        [SerializeField] private RooftopCampaign campaign;
        [SerializeField] private int stageIndex;
        [SerializeField] private float fallHeight = -4f;
        [SerializeField, Tooltip("勾选后恢复旧行为：漏做分段考核仍判定失败。默认关闭——检查点只负责存档与重生。")]
        private bool examFailureIsFatal = false;

        private enum RunState { Ready, Riding, Fell, Finished }

        private const float CameraHeight = 1.55f;
        private const int TagPoints = 100;
        private const float ShakeDuration = 0.28f;
        private readonly HashSet<Collider2D> scoredRails = new HashSet<Collider2D>();
        private readonly HashSet<Collider2D> chainRails = new HashSet<Collider2D>();
        private readonly HashSet<Collider2D> savedRails = new HashSet<Collider2D>();
        private RunState state;
        private int collected;
        private int trickScore;
        private int savedTrickScore;
        private int checkpointIndex = -1;
        private bool[] savedPickups;
        private bool loading;
        private float elapsed;
        private float cameraVelocity;
        private float verticalVelocity;
        private float cameraStart;
        private float cameraEnd;
        private float trackProgress;
        private RooftopRouteChallenge routeChallenge;
        private string trickText;
        private float trickTimer;
        private string skippedExamHint;
        private float skippedExamTimer;
        private float shakeTime;
        private float shakeStrength;
        private Vector3 cameraShakeOffset;

        private int Score => collected * TagPoints + trickScore;
        private int ChainPoints => chainRails.Count * (100 + 25 * (chainRails.Count - 1));

        private void Start()
        {
            savedPickups = new bool[pickups.Length];
            cameraStart = spawn.position.x + 3.5f;
            cameraEnd = finish.position.x - 2f;
            if (TryGetComponent(out RooftopRouteChallenge challenge) && challenge.isActiveAndEnabled && challenge.IsConfigured)
            {
                routeChallenge = challenge;
                rider.ObserveRoute(challenge);
                rider.RouteSampled += SampleRoute;
            }
            hud.Bind(this, rider, campaign, stageIndex, routeChallenge != null);
            rider.FlipResolved += OnFlipResolved;
            rider.BoardTrickLanded += OnBoardTrickLanded;
            rider.Impact += ShakeCamera;
            // 切后台 / 来电后回到本关时，从已保存的检查点继续。@trace LEV-007
            RestartInternal(true);
        }

        private void OnDestroy()
        {
            if (rider == null) return;

            rider.FlipResolved -= OnFlipResolved;
            rider.BoardTrickLanded -= OnBoardTrickLanded;
            rider.Impact -= ShakeCamera;
            rider.RouteSampled -= SampleRoute;
            rider.ObserveRoute(null);
        }

        private void OnFlipResolved(int flips, string grade)
        {
            int bonus = grade == "CLEAN" ? flips * 300 : 0;
            if (bonus > 0) trickScore += bonus;
            string landing = grade == "CLEAN" ? "稳稳落地" : grade == "SLIPPERY" ? "落地打滑" : "落地失败";
            trickText = bonus > 0 ? $"翻滚 {flips} 圈   /   {landing}   +{bonus}" : landing;
            trickTimer = 1.4f;
            hud.TrickSummary = $"翻滚 {flips} 圈   /   {landing}";
        }

        private void OnBoardTrickLanded(string trick, int points)
        {
            trickScore += points;
            trickText = $"{trick}   +{points}";
            trickTimer = 1.4f;
            hud.TrickSummary = trickText;
        }

        private void Update()
        {
            if (loading) return;
            trickTimer = Mathf.Max(0f, trickTimer - Time.deltaTime);
            skippedExamTimer = Mathf.Max(0f, skippedExamTimer - Time.deltaTime);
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
            if (routeChallenge == null) elapsed += Time.deltaTime;
            if (rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed || position.y < fallHeight)
            {
                FailRun();
                return;
            }

            if (routeChallenge == null)
            {
                CollectNearby(rider.PickupCenter);
                if (!rider.IsGuided) SaveReachedCheckpoints(position.x);
            }
            float progress = Mathf.InverseLerp(spawn.position.x, finish.position.x, position.x);
            if (rider.UsesTrackControls)
            {
                trackProgress = Mathf.Max(trackProgress, progress);
                progress = trackProgress;
            }
            hud.SetTelemetry(rider.Speed, progress, rider.IsGrinding, rider.IsCharging, rider.JumpCharge,
                RouteHint(position.x), trickTimer > 0f ? trickText : skippedExamTimer > 0f ? skippedExamHint :
                CurrentExamHint(position.x));
            hud.SetScore(Score, ChainPoints);

            if (routeChallenge == null && ReachedFinish(position)) CompleteLevel();
        }

        private void FixedUpdate()
        {
            if (routeChallenge != null || state != RunState.Riding || rider.HitBarrier || hud.MapOpen) return;

            CollectRailChain();
        }

        private void SampleRoute(Vector2 position)
        {
            if (state != RunState.Riding || hud.MapOpen) return;

            // This sample follows the rider's contact and action checks for the same physics step.
            elapsed += Time.fixedDeltaTime;
            if (rider.LoopFallImpact || position.y < fallHeight) return;

            CollectRailChain();
            CollectNearby(rider.PickupCenter);
            if (rider.IsGuided) return;

            SaveReachedCheckpoints(position.x);
            if (state == RunState.Riding && ReachedFinish(position) && SettleExam(checkpoints.Length))
            {
                CompleteLevel();
            }
        }

        /// <summary>
        /// 结算一段考核。漏考只提示并把本关星级封顶 1 星，不再判定死亡；
        /// 返回 false 表示已按旧规则进入失败结算（examFailureIsFatal）。
        /// </summary>
        private bool SettleExam(int index)
        {
            if (routeChallenge == null) return true;

            string hint = routeChallenge.ExamHint;
            if (routeChallenge.TryPassExam(index)) return true;

            if (examFailureIsFatal)
            {
                FailRun(hint);
                return false;
            }

            skippedExamHint = hint == null
                ? "跳过考核，最多得一星"
                : $"跳过考核   /   {hint}";
            skippedExamTimer = 2.6f;
            return true;
        }

        private void FailRun(string missedExam = null)
        {
            state = RunState.Fell;
            rider.StopRide(missedExam == null);
            PauseMechanisms(true);
            chainRails.Clear();
            routeChallenge?.ResetAttempt(checkpointIndex >= 0);
            routeChallenge?.ResetExam(checkpointIndex);
            hud.SetScore(Score, 0);
            hud.ShowResult(false, collected, pickups.Length, elapsed, Score, 0, rider.HitBarrier, checkpointIndex >= 0,
                rider.LoopFallImpact, flipBailed: rider.FlipBailed, missedExam: missedExam);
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

            trickScore += ChainPoints + 40;
            scoredRails.UnionWith(chainRails);
            chainRails.Clear();
        }

        private void SaveReachedCheckpoints(float x)
        {
            while (checkpointIndex + 1 < checkpoints.Length && x >= checkpoints[checkpointIndex + 1].position.x)
            {
                // 检查点只做存档与重生：没完成本段动作不再判死。
                if (!SettleExam(checkpointIndex + 1)) return;

                checkpointIndex++;
                // @trace LEV-007
                // 每到达一个检查点即落盘，切后台可恢复。
                if (campaign != null) campaign.SetSavedCheckpoint(stageIndex, checkpointIndex, routeChallenge?.HasExams == true);
                savedTrickScore = trickScore;
                savedRails.Clear();
                savedRails.UnionWith(scoredRails);
                if (routeChallenge != null) routeChallenge.SaveCheckpoint();
                for (int i = 0; i < pickups.Length; i++)
                {
                    savedPickups[i] = pickups[i].gameObject.activeSelf;
                }
            }
        }

        private void CompleteLevel()
        {
            state = RunState.Finished;
            PauseMechanisms(true);
            BankChain();
            int stars = routeChallenge != null ? routeChallenge.EarnedStars : campaign == null ? 1 : campaign.EarnedStars(stageIndex, Score);
            float previousBest = campaign != null ? campaign.GetBestTime(stageIndex) : float.PositiveInfinity;
            bool newRecord = elapsed < previousBest;
            if (campaign != null)
            {
                campaign.RecordClear(stageIndex, stars, elapsed, Score, routeChallenge != null);
                campaign.SetSavedCheckpoint(stageIndex, -1, routeChallenge?.HasExams == true);
            }
            rider.StopRide(false);
            hud.SetScore(Score, 0);
            int bestScore = campaign != null && routeChallenge != null ? campaign.GetBestScore(stageIndex) : -1;
            float bestTime = campaign != null ? campaign.GetBestTime(stageIndex) : -1f;
            hud.ShowResult(true, collected, pickups.Length, elapsed, Score, stars, false, false,
                nextGoal: RouteGoal(stars), bestScore: bestScore, bestTime: bestTime, newRecord: newRecord);
            if (routeChallenge != null && routeChallenge.MissedExams > 0)
            {
                hud.AppendResultNote($"跳过 {routeChallenge.MissedExams} 项考核，最多得一星");
            }
        }

        public void Restart()
        {
            RestartInternal(false);
        }

        private void RestartInternal(bool resume)
        {
            // @trace LEV-007
            // REPLAY 按钮走 Restart() 从头开始；Start() 走 resume=true 恢复进度。
            checkpointIndex = resume && campaign != null
                ? Mathf.Clamp(campaign.GetSavedCheckpoint(stageIndex, routeChallenge?.HasExams == true), -1, checkpoints.Length - 1)
                : -1;
            if (checkpointIndex >= 0)
            {
                for (int i = 0; i < savedPickups.Length; i++) savedPickups[i] = true;
            }
            elapsed = 0f;
            if (routeChallenge != null) routeChallenge.ResetAttempt(checkpointIndex >= 0);
            routeChallenge?.ResetExam(checkpointIndex);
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

            return "按住再松开跳跃键起跳，腾空后再次按住跳跃键可前空翻";
        }

        private string RouteGoal(int stars)
        {
            if (routeChallenge == null) return null;

            if (campaign != null) stars = Mathf.Max(stars, campaign.GetRouteStars(stageIndex));
            return routeChallenge.NextGoal(stars);
        }

        private string CurrentExamHint(float x)
        {
            // The first cue covers the warm-up hurdle before the first scored action.
            return cues.Length > 1 && x < cues[1].x ? null : routeChallenge?.ExamHint;
        }

        private void ResetRun()
        {
            state = RunState.Ready;
            Vector3 restart = checkpointIndex >= 0 ? checkpoints[checkpointIndex].position : spawn.position;
            collected = 0;
            trickScore = checkpointIndex >= 0 ? savedTrickScore : 0;
            scoredRails.Clear();
            if (checkpointIndex >= 0) scoredRails.UnionWith(savedRails);
            chainRails.Clear();
            cameraVelocity = 0f;
            verticalVelocity = 0f;
            shakeTime = 0f;
            cameraShakeOffset = Vector3.zero;
            skippedExamHint = null;
            skippedExamTimer = 0f;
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
            string goal = routeChallenge == null ? null : RouteGoal(routeChallenge.EarnedStars) ?? routeChallenge.NextGoal(2);
            string readyHint = routeChallenge?.HasExams == true ? CurrentExamHint(restart.x) : goal;
            hud.ShowReady(pickups.Length, readyHint ?? RouteHint(restart.x));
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
