using System;

namespace StreetSkate.Editor
{
    internal static class CampaignStageTuning
    {
        private const float LengthMultiplier = 2.3f;

        internal enum Beat
        {
            Rollers, Bowl, Stairs, Hurdle, Rail, ShortGap, HighGap, Loop, CurveJump,
            SplitRoof, Gate, Lift, TwoGaps, RailRelay, BowlExit, DeckTransfer, DoubleHurdle, RailCut, GateExit, StepDown,
            RailBridge
        }

        internal readonly struct Plan
        {
            public readonly float TargetSpan;
            public readonly float Demand;
            public readonly Beat[] Extension;
            public readonly Beat[] Finale;

            public Plan(float priorSpan, float demand, Beat[] extension, params Beat[] finale)
            {
                TargetSpan = priorSpan * LengthMultiplier;
                Demand = demand;
                Extension = extension;
                Finale = finale;
            }
        }

        // Keep the baked spawn-to-finish spans as the minimum for the authored rooftop courses (7–15).
        // The other stages fit their plans to an exact span.
        private static readonly Plan[] Stages =
        {
            new Plan(169.3000f, 0.00f,
                new[] { Beat.Stairs, Beat.HighGap, Beat.DoubleHurdle },
                Beat.Hurdle, Beat.ShortGap),
            new Plan(358.0984f, 0.12f,
                new[] { Beat.Rail, Beat.Stairs, Beat.TwoGaps, Beat.Loop, Beat.Bowl,
                    Beat.DoubleHurdle, Beat.HighGap, Beat.SplitRoof },
                Beat.Bowl, Beat.HighGap, Beat.Rollers),
            new Plan(262.1390f * 1.5f, 0.46f, Array.Empty<Beat>()),
            new Plan(262.1390f * 1.5f, 0.92f, Array.Empty<Beat>()),
            new Plan(262.1390f * 1.5f, 0.92f, Array.Empty<Beat>()),
            new Plan(262.1390f * 1.5f, 0.98f, Array.Empty<Beat>()),
            new Plan(393.2085f, 1.0f, Array.Empty<Beat>(), Array.Empty<Beat>()),
            new Plan(1050f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1120f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1190f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1260f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1340f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1420f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1500f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(1600f / LengthMultiplier, 1.0f, Array.Empty<Beat>()),
            new Plan(281.5f, 0.77f,
                new[] { Beat.Bowl, Beat.SplitRoof, Beat.DoubleHurdle, Beat.GateExit, Beat.Loop,
                    Beat.TwoGaps },
                Beat.BowlExit, Beat.RailCut, Beat.DeckTransfer),
            new Plan(303.0f, 0.79f,
                new[] { Beat.Stairs, Beat.Rail, Beat.TwoGaps, Beat.DeckTransfer, Beat.DoubleHurdle,
                    Beat.GateExit, Beat.RailBridge },
                Beat.Stairs, Beat.RailRelay, Beat.Lift, Beat.TwoGaps),
            new Plan(356.4810f, 0.85f,
                new[] { Beat.Gate, Beat.DeckTransfer, Beat.DoubleHurdle, Beat.HighGap, Beat.TwoGaps,
                    Beat.SplitRoof, Beat.Rail, Beat.GateExit },
                Beat.Gate, Beat.DeckTransfer, Beat.HighGap, Beat.RailRelay),
            new Plan(400.7062f, 0.92f,
                new[] { Beat.Loop, Beat.SplitRoof, Beat.DeckTransfer, Beat.TwoGaps, Beat.Stairs,
                    Beat.GateExit, Beat.HighGap, Beat.Loop, Beat.StepDown },
                Beat.BowlExit, Beat.SplitRoof, Beat.Loop, Beat.TwoGaps),
            new Plan(432.3701f, 1.00f,
                new[] { Beat.StepDown, Beat.DeckTransfer, Beat.GateExit, Beat.Loop, Beat.TwoGaps,
                    Beat.Gate, Beat.DeckTransfer, Beat.SplitRoof, Beat.HighGap, Beat.RailBridge },
                Beat.Stairs, Beat.BowlExit, Beat.RailRelay, Beat.Loop, Beat.TwoGaps)
        };

        public static Plan For(int stage)
        {
            if (stage < 1 || stage > Stages.Length) throw new ArgumentOutOfRangeException(nameof(stage));

            return Stages[stage - 1];
        }
    }
}
