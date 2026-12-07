using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    internal enum RooftopHighlight
    {
        FlipOne = 1,
        FlipTwo = 2,
        FlipThree = 3,
        FlipFour = 4,
        FlipFive = 5,
        Loop,
        LongGap,
        PerfectJump,
        PickupLetsDoThis,
        PickupNotAfraid
    }

    public sealed partial class RooftopRun
    {
        [Header("Highlight rules")]
        [SerializeField, Min(0.1f)] private float flipStreakWindow = 3.25f;
        [SerializeField, Min(1f)] private float longGapWidth = 8f;
        [SerializeField, Range(1f, 30f)] private float perfectLandingAngle = 18f;

        private const float GapEdgeTolerance = 0.45f;
        private const float HurdleEdgeTolerance = 0.2f;
        private const float HurdleHeightTolerance = 1f;
        private const float PerfectJumpChargeTolerance = 0.15f;
        private const float PerfectJumpMinSpeed = 3f;
        private const float SilentHighlightSpacing = 0.5f;
        private const float LongGapCooldown = 8f;
        private readonly List<Vector2> courseGaps = new List<Vector2>();
        private readonly List<Bounds> jumpObstacles = new List<Bounds>();
        private readonly Queue<RooftopHighlight> highlights = new Queue<RooftopHighlight>();
        private int flipStreak;
        private bool useSecondPickupPraise;
        private float lastFlipLandedAt = float.NegativeInfinity;
        private float nextSilentHighlightAt;
        private float nextLongGapAt;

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
                        child.name.StartsWith("Wallride run-in and lip", System.StringComparison.Ordinal)))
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

            if (elapsed - lastFlipLandedAt > flipStreakWindow) flipStreak = 0;
            lastFlipLandedAt = elapsed;
            flipStreak = Mathf.Min(flipStreak + 1, (int)RooftopHighlight.FlipFive);
            QueueHighlight((RooftopHighlight)flipStreak);
        }

        private void OnLoopCompleted()
        {
            if (!CanRegisterHighlight) return;

            QueueHighlight(RooftopHighlight.Loop);
            RegisterRelayMove(RelayMove.Loop);
        }

        private void OnFlightLanded(RooftopSkater.FlightLanding landing)
        {
            if (CanRegisterHighlight) ResolveStreetLineLanding(landing.End);
            if (!CanRegisterHighlight || !landing.OnRoof) return;

            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                if (mechanism is not RooftopCounterweightRamp counterweight || !counterweight.TryPress(landing)) continue;

                trickText = "配重坡抬起";
                trickTimer = 1.1f;
                if (pendingFlightMove == RelayMove.None) pendingFlightMove = RelayMove.Precision;
                surfaceFeedback?.PlayStampBurst(landing.End, landing.HorizontalSpeed);
                break;
            }

            float gap = CrossedGapWidth(landing.Start.x, landing.End.x);
            bool stable = landing.AlignmentError <= perfectLandingAngle && landing.HorizontalSpeed >= PerfectJumpMinSpeed;
            bool perfect = stable && landing.Charge >= RooftopSkater.ChargePeak - PerfectJumpChargeTolerance &&
                landing.Charge <= RooftopSkater.ChargePeak + PerfectJumpChargeTolerance &&
                (gap > 0f || CrossedHurdle(landing));
            if (perfect) QueueHighlight(RooftopHighlight.PerfectJump);

            if (gap >= longGapWidth && elapsed >= nextLongGapAt && QueueHighlight(RooftopHighlight.LongGap))
                nextLongGapAt = elapsed + LongGapCooldown;

            // A single landing can supply one relay move, even if it triggers multiple highlights.
            if (relayEnabled && pendingFlightMove == RelayMove.None && (perfect || stable && gap >= longGapWidth))
                pendingFlightMove = RelayMove.Precision;
        }

        private bool QueueHighlight(RooftopHighlight highlight)
        {
            if (highlights.Contains(highlight)) return false;

            highlights.Enqueue(highlight);
            return true;
        }

        private void QueuePickupPraise()
        {
            RooftopHighlight highlight = useSecondPickupPraise ? RooftopHighlight.PickupNotAfraid : RooftopHighlight.PickupLetsDoThis;
            if (QueueHighlight(highlight)) useSecondPickupPraise = !useSecondPickupPraise;
        }

        private float CrossedGapWidth(float start, float end)
        {
            float width = 0f;
            foreach (Vector2 gap in courseGaps)
            {
                if (gap.x > end) break;
                if (start <= gap.x + GapEdgeTolerance && end >= gap.y - GapEdgeTolerance)
                    width = Mathf.Max(width, gap.y - gap.x);
            }
            return width;
        }

        private bool CrossedHurdle(RooftopSkater.FlightLanding landing)
        {
            foreach (Bounds hurdle in jumpObstacles)
            {
                if (landing.Start.x <= Mathf.Min(hurdle.min.x + HurdleEdgeTolerance, hurdle.center.x) &&
                    landing.End.x >= Mathf.Max(hurdle.max.x - HurdleEdgeTolerance, hurdle.center.x) &&
                    Mathf.Abs(landing.Start.y - hurdle.min.y) <= HurdleHeightTolerance &&
                    Mathf.Abs(landing.End.y - hurdle.min.y) <= HurdleHeightTolerance) return true;
            }
            return false;
        }

        private void ResetHighlightRules()
        {
            nextLongGapAt = 0f;
            flipStreak = 0;
            lastFlipLandedAt = float.NegativeInfinity;
        }

        private void PresentHighlight()
        {
            if (highlights.Count == 0 || AudioListener.pause || Time.unscaledTime < nextSilentHighlightAt ||
                (audioFeedback != null && !audioFeedback.CanAdvanceHighlight)) return;

            RooftopHighlight highlight = highlights.Dequeue();
            hud.ShowHighlight(highlight, state == RunState.Finished);
            if (audioFeedback == null || !audioFeedback.TryPlayHighlight(highlight))
                nextSilentHighlightAt = Time.unscaledTime + SilentHighlightSpacing;
        }

        private void StopHighlight()
        {
            highlights.Clear();
            nextSilentHighlightAt = 0f;
            hud.HideHighlight();
            audioFeedback?.StopHighlight();
        }
    }
}
