using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    internal enum HazardEvent { Armed, Started, Fired, PassedWindow, Busy, NoPlacement, Ineligible }

    public sealed partial class RooftopRun
    {
        [Header("Urban Physics Chaos")]
        [SerializeField] private HazardTrigger[] hazardTriggers = Array.Empty<HazardTrigger>();

        private readonly HashSet<HazardBase> runningHazards = new HashSet<HazardBase>();
        private readonly RaycastHit2D[] hazardRoofHits = new RaycastHit2D[12];
        private readonly int[] hazardTelemetry = new int[(int)HazardEvent.Ineligible + 1];
        private HazardScreenAlert hazardScreenAlert;
        private HazardTrigger[] routeWaves = Array.Empty<HazardTrigger>();
        private int nextRouteWave;
        private string hazardImpact;
        private int dodgeChain;
        private float lastDodgeTime = float.NegativeInfinity;

        internal Camera HazardCamera => routeCamera;
        internal Vector2 HazardPosition => rider.TrackPosition;
        internal float HazardHorizontalSpeed => rider.HorizontalSpeed;
        internal Rect HazardView
        {
            get
            {
                float halfHeight = routeCamera.orthographicSize;
                Vector2 halfSize = new Vector2(halfHeight * routeCamera.aspect, halfHeight);
                Vector2 center = routeCamera.transform.position;
                return new Rect(center - halfSize, halfSize * 2f);
            }
        }

        internal bool CanUseHazards => isActiveAndEnabled && state == RunState.Riding && !loading &&
            !hud.MapOpen && !rider.TutorialInputPaused && !rider.IsGuided && !rider.OnStreetLine &&
            stageIndex != 0 && hazardImpact == null && Time.timeScale > 0f;

        private void InitializeHazards()
        {
            if (stageIndex == 0 || hazardTriggers.Length == 0) return;

            hazardScreenAlert = HazardScreenAlert.Create(transform, hud.HazardFont);
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.Bind(this, rider);
            routeWaves = Array.FindAll(hazardTriggers, trigger => trigger != null && trigger.UsesRouteWindows);
            Array.Sort(routeWaves, (left, right) => left.ArmX.CompareTo(right.ArmX));
        }

        private void SampleHazardRoute(float x)
        {
            if (HazardHorizontalSpeed < 0.75f) return;

            while (nextRouteWave < routeWaves.Length && x >= routeWaves[nextRouteWave].ArmX)
                routeWaves[nextRouteWave++].ArmRouteWave(x);
        }

        internal void RecordHazard(HazardEvent value) => hazardTelemetry[(int)value]++;

        private void PauseHazards(bool paused)
        {
            if (hazardScreenAlert != null) hazardScreenAlert.SetPaused(paused);
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.SetPaused(paused);
        }

        private void CancelHazards(bool reset)
        {
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.Cancel(reset);
            runningHazards.Clear();
            if (hazardScreenAlert != null) hazardScreenAlert.Clear();
            hazardImpact = null;
            dodgeChain = 0;
            lastDodgeTime = float.NegativeInfinity;
            if (reset)
            {
                nextRouteWave = 0;
                Array.Clear(hazardTelemetry, 0, hazardTelemetry.Length);
            }
        }

        internal bool HasHazardSlot => runningHazards.Count < 2;
        internal void TrackHazard(HazardBase hazard) => runningHazards.Add(hazard);
        internal void UntrackHazard(HazardBase hazard) => runningHazards.Remove(hazard);
        internal void BeginHazardWave() => hazardScreenAlert?.BeginWave();
        internal void EndHazardWave() => hazardScreenAlert?.EndWave();
        internal void ShowHazardWarning(HazardWarning warning)
        {
            if (hazardScreenAlert == null) return;

            warning.UseSharedCanvas(hazardScreenAlert.Overlay);
            hazardScreenAlert.Show(warning);
        }
        internal void HideHazardWarning(HazardWarning warning) => hazardScreenAlert?.Hide(warning);

        internal bool TryFindHazardRoof(float targetX, out Vector2 roof,
            float minimumX = float.NegativeInfinity, float maximumX = float.PositiveInfinity)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            PhysicsScene2D physics = gameObject.scene.GetPhysicsScene2D();
            float referenceY = HazardPosition.y;
            minimumX = Mathf.Max(minimumX, spawn.position.x + 1f);
            maximumX = Mathf.Min(maximumX, finish.position.x - 2f);
            for (int attempt = 0; attempt < 7; attempt++)
            {
                float offset = ((attempt & 1) == 0 ? -1f : 1f) * ((attempt + 1) / 2) * 1.35f;
                float x = targetX + offset;
                if (x < minimumX || x > maximumX) continue;

                int count = physics.Raycast(new Vector2(x, referenceY + 6f), Vector2.down, 12f, filter, hazardRoofHits);
                for (int i = 0; i < count; i++)
                {
                    RaycastHit2D hit = hazardRoofHits[i];
                    if (hit.normal.y < 0.65f || hit.distance <= 0f || hit.rigidbody != null ||
                        !(hit.collider is EdgeCollider2D) && !(hit.collider is PolygonCollider2D)) continue;

                    roof = hit.point;
                    return true;
                }
            }

            roof = default;
            return false;
        }

        internal bool TryHitHazard(string reason)
        {
            if (!CanUseHazards) return false;

            hazardImpact = reason;
            return true;
        }

        internal void TryAwardHazardDodge()
        {
            if (!CanUseHazards) return;

            dodgeChain = elapsed - lastDodgeTime <= 6f ? Mathf.Min(dodgeChain + 1, 5) : 1;
            lastDodgeTime = elapsed;
            int points = 60 + (dodgeChain - 1) * 20;
            comboScore += points;
            trickText = dodgeChain == 1 ? $"PERFECT DODGE  +{points}" : $"PERFECT DODGE ×{dodgeChain}  +{points}";
            trickTimer = 1.4f;
            hud.TrickSummary = trickText;
            hazardScreenAlert?.PulseDodge();
            audioFeedback?.PlayMenuClick();
        }

        internal void PlayHazardAlarm(HazardWarning warning, AudioClip clip) => audioFeedback?.PlayHazardAlarm(warning, clip);
        internal void PauseHazardAlarm(HazardWarning warning, bool paused) => audioFeedback?.PauseHazardAlarm(warning, paused);
        internal void StopHazardAlarm(HazardWarning warning) => audioFeedback?.StopHazardAlarm(warning);
    }
}
