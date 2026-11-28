using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        [Header("Urban Physics Chaos")]
        [SerializeField] private HazardTrigger[] hazardTriggers = Array.Empty<HazardTrigger>();

        private string hazardImpact;

        internal Camera HazardCamera => routeCamera;
        internal bool CanUseHazards => isActiveAndEnabled && state == RunState.Riding && !loading &&
            !hud.MapOpen && !rider.TutorialInputPaused && !rider.IsGuided && !rider.OnStreetLine &&
            !rider.IsGrinding && hazardImpact == null && Time.timeScale > 0f;

        private void InitializeHazards()
        {
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.Bind(this, rider);
        }

        private void PauseHazards(bool paused)
        {
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.SetPaused(paused);
        }

        private void CancelHazards(bool reset)
        {
            foreach (HazardTrigger trigger in hazardTriggers)
                if (trigger != null) trigger.Cancel(reset);
            hazardImpact = null;
        }

        internal bool TryHitHazard(string reason)
        {
            if (!CanUseHazards) return false;

            hazardImpact = reason;
            return true;
        }

        internal void PlayHazardAlarm(HazardWarning warning, AudioClip clip) => audioFeedback?.PlayHazardAlarm(warning, clip);
        internal void PauseHazardAlarm(HazardWarning warning, bool paused) => audioFeedback?.PauseHazardAlarm(warning, paused);
        internal void StopHazardAlarm(HazardWarning warning) => audioFeedback?.StopHazardAlarm(warning);
    }
}
