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

        // Authored courses use these spans as floors. The early plans fit their extension to the authored span.
        private static readonly Plan[] Stages =
        {
            new Plan(169.3000f + 42f / LengthMultiplier, 0.00f,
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
            new Plan(3115.86f / LengthMultiplier, 0.77f, Array.Empty<Beat>()),
            new Plan(3272.52f / LengthMultiplier, 0.79f, Array.Empty<Beat>()),
            new Plan(3160.53f / LengthMultiplier, 0.85f, Array.Empty<Beat>()),
            new Plan(3308.87f / LengthMultiplier, 0.92f, Array.Empty<Beat>()),
            new Plan(3178.96f / LengthMultiplier, 1.00f, Array.Empty<Beat>())
        };

        public static Plan For(int stage)
        {
            if (stage < 1 || stage > Stages.Length) throw new ArgumentOutOfRangeException(nameof(stage));

            return Stages[stage - 1];
        }
    }
}
