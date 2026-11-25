using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        [SerializeField] private Collider2D gantryEntryRail;
        [SerializeField] private Collider2D gantryBridge;
        [SerializeField] private Collider2D gantryExitRail;
        [SerializeField] private Collider2D gantryLanding;

        private enum GantryProgress { None, Entry, Balance, Exit }

        private const int GantryChallengePoints = 360;
        private GantryProgress gantryProgress;
        private bool gantryComplete;
        private bool savedGantryComplete;

        internal bool HasGantryChallenge => gantryEntryRail != null && gantryBridge != null &&
            gantryExitRail != null && gantryLanding != null;

        private int GantryPendingPoints => gantryProgress >= GantryProgress.Balance ? GantryChallengePoints : 0;

        private string GantryResult => !HasGantryChallenge ? null :
            gantryComplete ? "吊梁接力   /   完成" : "吊梁接力   /   未完成";

        private void UpdateGantry(Vector2 position)
        {
            if (!HasGantryChallenge || gantryComplete) return;

            Bounds landing = gantryLanding.bounds;
            if (position.x > landing.max.x + 3f)
            {
                gantryProgress = GantryProgress.None;
                return;
            }

            if (rider.IsManual) combo.Sustain(elapsed);
            if (gantryProgress == GantryProgress.None && rider.GrindingRail == gantryEntryRail)
                gantryProgress = GantryProgress.Entry;
            if (gantryProgress == GantryProgress.Entry && rider.ManualQualified)
                gantryProgress = GantryProgress.Balance;
            if (gantryProgress == GantryProgress.Balance && rider.GrindingRail == gantryExitRail)
                gantryProgress = GantryProgress.Exit;
            if (gantryProgress != GantryProgress.Exit || position.x < landing.min.x || !rider.IsOnDeck) return;

            gantryComplete = true;
            gantryProgress = GantryProgress.None;
            comboScore += GantryChallengePoints;
            surfaceFeedback?.PlayGantryClear(position, rider.HorizontalSpeed);
            trickText = $"吊梁接力完成   +{GantryChallengePoints}";
            trickTimer = 2.4f;
            hud.TrickSummary = trickText;
        }
    }
}
