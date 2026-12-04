using System;

namespace StreetSkate.Editor
{
    internal static class CampaignStageTuning
    {
        private const float LengthMultiplier = 2.3f;
        private const float ChaosRouteMultiplier = 1.4f;

        // Start-to-finish distances from faab558. Rebaking always uses the same baseline. The original 01–15 prefabs were measured before rebaking.
        private static readonly float[] OriginalSpans =
        {
            527.390f, 1004.926f, 1000.180f, 1045.880f, 1087.180f,
            1003.130f, 1386.250f, 1321.850f, 1523.950f, 1650.762f,
            1791.600f, 1824.824f, 1642.700f, 2087.900f, 2004.600f,
            420f, 445f, 490f
        };

        internal static float ChaosTargetSpan(int index) => OriginalSpans[index] * ChaosRouteMultiplier;

        internal readonly struct Plan
        {
            public readonly float TargetSpan;
            public readonly float Demand;
            public readonly float Difficulty;
            public readonly float RhythmGap;
            public readonly float WarningSeconds;
            public readonly float WaveSpacing;
            public readonly float ThreeStarTagShare;

            public Plan(float priorSpan, float demand, float difficulty, float rhythmGap, float warningSeconds,
                float waveSpacing, float threeStarTagShare)
            {
                TargetSpan = priorSpan * LengthMultiplier;
                Demand = demand;
                Difficulty = difficulty;
                RhythmGap = rhythmGap;
                WarningSeconds = warningSeconds;
                WaveSpacing = waveSpacing;
                ThreeStarTagShare = threeStarTagShare;
            }
        }

        // Early courses fit these spans exactly. Later authored courses use them as floors.
        private static readonly Plan[] Stages =
        {
            new Plan(169.3f + 42f / LengthMultiplier, 0f, 3f, 2.5f, 1.65f, 190f, 0.5f),
            new Plan(358.0984f, 0.12f, 3.5f, 3f, 1.6f, 128f, 0.52f),
            new Plan(262.139f * 1.5f, 0.29f, 4f, 3.4f, 1.5f, 168f, 0.55f),
            new Plan(262.139f * 1.5f, 0.49f, 4f, 3.4f, 1.5f, 165f, 0.55f),
            new Plan(262.139f * 1.5f, 0.64f, 5f, 4f, 1.37f, 153f, 0.58f),
            new Plan(262.139f * 1.5f, 0.73f, 5f, 4f, 1.37f, 150f, 0.58f),
            new Plan(393.2085f, 0.78f, 6f, 4.5f, 1.28f, 142f, 0.61f),
            new Plan(1050f / LengthMultiplier, 0.82f, 6f, 4.5f, 1.28f, 140f, 0.61f),
            new Plan(1120f / LengthMultiplier, 0.89f, 7f, 5f, 1.18f, 129f, 0.64f),
            new Plan(1190f / LengthMultiplier, 0.91f, 7f, 5f, 1.18f, 127f, 0.64f),
            new Plan(1260f / LengthMultiplier, 0.95f, 8f, 5.8f, 1.08f, 118f, 0.69f),
            new Plan(1340f / LengthMultiplier, 0.87f, 7f, 4.7f, 1.22f, 151f, 0.63f),
            new Plan(1420f / LengthMultiplier, 0.92f, 7.5f, 5.3f, 1.14f, 125f, 0.67f),
            new Plan(1500f / LengthMultiplier, 0.96f, 8f, 5.8f, 1.08f, 119f, 0.69f),
            new Plan(1600f / LengthMultiplier, 1f, 9f, 6.35f, 1.02f, 114f, 0.72f),
            new Plan(420f, 0.74f, 5.5f, 4f, 1.45f, 145f, 0.58f),
            new Plan(445f, 0.8f, 6f, 4.5f, 1.35f, 140f, 0.60f),
            new Plan(490f, 0.85f, 6.5f, 4.7f, 1.3f, 135f, 0.62f)
        };

        public static Plan For(int stage)
        {
            if (stage < 1 || stage > Stages.Length) throw new ArgumentOutOfRangeException(nameof(stage));

            return Stages[stage - 1];
        }
    }
}
