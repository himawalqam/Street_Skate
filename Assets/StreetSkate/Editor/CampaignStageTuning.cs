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

        // Spans come from the previous campaign's spawn and finish markers, so rebaking is idempotent.
        private static readonly Plan[] Stages =
        {
            new Plan(169.3000f, 0.00f,
                new[] { Beat.Stairs, Beat.HighGap, Beat.DoubleHurdle },
                Beat.Hurdle, Beat.ShortGap),
            new Plan(358.0984f, 0.12f,
                new[] { Beat.Rail, Beat.Stairs, Beat.TwoGaps, Beat.Loop, Beat.Bowl,
                    Beat.DoubleHurdle, Beat.HighGap, Beat.SplitRoof },
                Beat.Bowl, Beat.HighGap, Beat.Rollers),
            new Plan(262.1390f, 0.23f,
                new[] { Beat.Stairs, Beat.HighGap, Beat.Bowl, Beat.DoubleHurdle, Beat.TwoGaps,
                    Beat.StepDown },
                Beat.Stairs, Beat.ShortGap, Beat.SplitRoof),
            new Plan(224.2684f, 0.27f,
                new[] { Beat.CurveJump, Beat.ShortGap, Beat.Rollers, Beat.TwoGaps },
                Beat.Rollers, Beat.BowlExit),
            new Plan(291.8859f, 0.30f,
                new[] { Beat.DoubleHurdle, Beat.DeckTransfer, Beat.GateExit, Beat.HighGap, Beat.SplitRoof,
                    Beat.Stairs, Beat.DeckTransfer },
                Beat.Hurdle, Beat.CurveJump, Beat.SplitRoof),
            new Plan(247.6809f, 0.36f,
                new[] { Beat.Loop, Beat.DeckTransfer, Beat.HighGap, Beat.Rail, Beat.TwoGaps,
                    Beat.RailCut },
                Beat.Loop, Beat.Rail, Beat.ShortGap),
            new Plan(231.5697f, 0.43f,
                new[] { Beat.Rail, Beat.Stairs, Beat.TwoGaps, Beat.Lift,
                    Beat.RailCut },
                Beat.Stairs, Beat.Lift, Beat.HighGap),
            new Plan(298.0776f, 0.46f,
                new[] { Beat.Gate, Beat.SplitRoof, Beat.DoubleHurdle, Beat.Rollers, Beat.HighGap,
                    Beat.TwoGaps, Beat.GateExit },
                Beat.Gate, Beat.Bowl, Beat.ShortGap),
            new Plan(284.4600f, 0.48f,
                new[] { Beat.Bowl, Beat.DeckTransfer, Beat.SplitRoof, Beat.Loop, Beat.TwoGaps,
                    Beat.CurveJump },
                Beat.BowlExit, Beat.Rail, Beat.Loop),
            new Plan(260.6604f, 0.53f,
                new[] { Beat.Rollers, Beat.TwoGaps, Beat.DeckTransfer, Beat.HighGap, Beat.DoubleHurdle,
                    Beat.StepDown },
                Beat.CurveJump, Beat.TwoGaps, Beat.Rollers),
            new Plan(256.2086f, 0.59f,
                new[] { Beat.Stairs, Beat.HighGap, Beat.DoubleHurdle, Beat.Rail, Beat.TwoGaps,
                    Beat.RailCut },
                Beat.Stairs, Beat.SplitRoof, Beat.RailRelay),
            new Plan(277.8f, 0.61f,
                new[] { Beat.Bowl, Beat.Loop, Beat.DoubleHurdle, Beat.Lift, Beat.TwoGaps,
                    Beat.StepDown },
                Beat.BowlExit, Beat.Lift, Beat.SplitRoof),
            new Plan(266.9797f, 0.63f,
                new[] { Beat.DoubleHurdle, Beat.HighGap, Beat.Rail, Beat.DeckTransfer, Beat.TwoGaps,
                    Beat.RailBridge },
                Beat.HighGap, Beat.RailRelay, Beat.BowlExit),
            new Plan(274.5149f, 0.69f,
                new[] { Beat.Loop, Beat.DeckTransfer, Beat.TwoGaps, Beat.Gate, Beat.HighGap,
                    Beat.GateExit },
                Beat.CurveJump, Beat.Loop, Beat.TwoGaps),
            new Plan(325.5958f, 0.74f,
                new[] { Beat.DeckTransfer, Beat.HighGap, Beat.DoubleHurdle, Beat.GateExit, Beat.TwoGaps,
                    Beat.Stairs, Beat.StepDown },
                Beat.Hurdle, Beat.SplitRoof, Beat.Stairs, Beat.CurveJump),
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
