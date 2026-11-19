using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    internal enum RooftopHighlight { FlipTwo, FlipThree, FlipFour, FlipFive, Loop, LongGap, PerfectJump }

    public sealed partial class RooftopRun
    {
        [Header("Highlight rules")]
        [SerializeField, Min(0.1f)] private float flipStreakWindow = 2.25f;
        [SerializeField, Min(1f)] private float longGapWidth = 8f;
        [SerializeField, Range(1f, 30f)] private float perfectLandingAngle = 12f;

        private const float EdgeTolerance = 0.32f;
        private const int MaxFlipStreak = 5;
        private const float MinimumHighlightSpacing = 0.5f;
        private readonly List<Vector2> courseGaps = new List<Vector2>();
        private readonly List<Bounds> jumpObstacles = new List<Bounds>();
        private readonly Queue<RooftopHighlight> highlights = new Queue<RooftopHighlight>();
        private int flipStreak;
        private float lastFlipLandedAt;
        private bool flippedThisFlight;
        private float nextHighlightAt;

        private bool CanRegisterHighlight => state == RunState.Riding && !loading && !hud.MapOpen;

        private void FindHighlightCrossings()
        {
            Transform course = spawn.parent;
            if (course == null) return;

            var roofs = new List<Vector2>();
            foreach (Transform child in course)
            {
                if (child.TryGetComponent(out EdgeCollider2D edge) && !edge.usedByEffector &&
                    (child.name.StartsWith("Rideable deck", System.StringComparison.Ordinal) ||
                        child.name == "Wallride run-in and lip"))
                {
                    roofs.Add(new Vector2(edge.bounds.min.x + edge.edgeRadius, edge.bounds.max.x - edge.edgeRadius));
                }
                if (child.name == "Low yellow hurdle" && child.TryGetComponent(out BoxCollider2D hurdle))
                    jumpObstacles.Add(hurdle.bounds);
            }
            roofs.Sort((first, second) => first.x.CompareTo(second.x));
            float end = float.NegativeInfinity;
            foreach (Vector2 roof in roofs)
            {
                if (!float.IsNegativeInfinity(end) && roof.x - end > 0.8f)
                    courseGaps.Add(new Vector2(end, roof.x));
                end = Mathf.Max(end, roof.y);
            }
        }

        private void OnSomersaultLanded()
        {
            if (!CanRegisterHighlight) return;

            flippedThisFlight = true;
            if (elapsed - lastFlipLandedAt > flipStreakWindow) flipStreak = 0;
            lastFlipLandedAt = elapsed;
            flipStreak = Mathf.Min(flipStreak + 1, MaxFlipStreak);
            if (flipStreak >= 2) highlights.Enqueue((RooftopHighlight)(flipStreak - 2));
        }

        private void OnLoopCompleted()
        {
            if (CanRegisterHighlight) highlights.Enqueue(RooftopHighlight.Loop);
        }

        private void OnFlightLanded(RooftopSkater.FlightLanding landing)
        {
            if (!CanRegisterHighlight) return;

            if (landing.Charge >= 0f && !flippedThisFlight) ResetFlipStreak();
            flippedThisFlight = false;
            if (!landing.OnRoof) return;

            float gap = CrossedGapWidth(landing.Start.x, landing.End.x);
            if (gap >= longGapWidth) highlights.Enqueue(RooftopHighlight.LongGap);

            bool perfect = RooftopSkater.IsPeakCharge(landing.Charge) && landing.AlignmentError <= perfectLandingAngle &&
                landing.HorizontalSpeed >= 4f && (gap > 0f || CrossedHurdle(landing));
            if (perfect) highlights.Enqueue(RooftopHighlight.PerfectJump);
        }

        private float CrossedGapWidth(float start, float end)
        {
            float width = 0f;
            foreach (Vector2 gap in courseGaps)
            {
                if (gap.x > end) break;
                if (start <= gap.x + EdgeTolerance && end >= gap.y - EdgeTolerance)
                    width = Mathf.Max(width, gap.y - gap.x);
            }
            return width;
        }

        private bool CrossedHurdle(RooftopSkater.FlightLanding landing)
        {
            foreach (Bounds hurdle in jumpObstacles)
            {
                if (landing.Start.x <= hurdle.min.x && landing.End.x >= hurdle.max.x &&
                    Mathf.Abs(landing.Start.y - hurdle.min.y) <= 0.7f &&
                    Mathf.Abs(landing.End.y - hurdle.min.y) <= 0.7f) return true;
            }
            return false;
        }

        private void ResetFlipStreak()
        {
            flipStreak = 0;
            lastFlipLandedAt = float.NegativeInfinity;
            flippedThisFlight = false;
        }

        private void PresentHighlight()
        {
            if (highlights.Count == 0 || Time.unscaledTime < nextHighlightAt ||
                (audioFeedback != null && audioFeedback.IsHighlightPlaying)) return;

            RooftopHighlight highlight = highlights.Dequeue();
            nextHighlightAt = Time.unscaledTime + MinimumHighlightSpacing;
            hud.ShowHighlight(highlight, state == RunState.Finished);
            audioFeedback?.PlayHighlight(highlight);
        }

        private void StopHighlight()
        {
            highlights.Clear();
            nextHighlightAt = 0f;
            hud.HideHighlight();
            audioFeedback?.StopHighlight();
        }
    }
}
