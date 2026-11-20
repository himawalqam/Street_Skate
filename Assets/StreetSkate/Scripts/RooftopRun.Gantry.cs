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
            gantryComplete ? "吊梁接力   /   完成" : "吊梁接力   /   磨杆、平衡、再磨杆";

        private string GantryHint(Vector2 position)
        {
            if (!HasGantryChallenge || gantryComplete || position.x < gantryEntryRail.bounds.min.x ||
                position.x > gantryLanding.bounds.max.x || position.y < gantryBridge.bounds.min.y - 0.7f) return null;

            if (position.x < gantryBridge.bounds.max.x - 2f && gantryProgress < GantryProgress.Balance)
                return rider.IsManual ? "平衡滑行 · 保持到分数亮起" : "金线 · 落上平桥时按住 E 或平衡键";
            if (position.x >= gantryExitRail.bounds.min.x) return "金线 · 杆尾轻跳，顺反坡回主线";
            if (gantryProgress == GantryProgress.Balance && position.x < gantryBridge.bounds.max.x)
                return $"连招 ×{Mathf.Max(1, combo.Count(elapsed))} · 松开平衡，从桥尾轻跳";
            return "金线 · 从边缘轻跳接上吊梁";
        }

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
