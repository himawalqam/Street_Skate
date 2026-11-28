using System;

namespace StreetSkate.Editor
{
    internal static class CampaignStageTuning
    {
        private const float LengthMultiplier = 2.3f;
        private const float ChaosRouteMultiplier = 1.4f;

        // Start-to-finish distances from faab558. Rebaking always uses the same baseline.
        private static readonly float[] OriginalSpans =
        {
            527.390f, 1004.926f, 1000.180f, 1045.880f, 1087.180f,
            1003.130f, 1386.250f, 1321.850f, 1523.950f, 1650.762f,
            1791.600f, 1824.824f, 1642.700f, 2087.900f, 2004.600f,
            3893.714f, 3830.037f, 3928.536f, 3899.010f, 3893.273f
        };

        internal static float ChaosTargetSpan(int index) => OriginalSpans[index] * ChaosRouteMultiplier;

        internal readonly struct Plan
        {
            public readonly float TargetSpan;
            public readonly float Demand;

            public Plan(float priorSpan, float demand)
            {
                TargetSpan = priorSpan * LengthMultiplier;
                Demand = demand;
            }
        }

        // Early courses fit these spans exactly. Later authored courses use them as floors.
        private static readonly Plan[] Stages =
        {
            new Plan(169.3000f + 42f / LengthMultiplier, 0.00f),
            new Plan(358.0984f, 0.12f),
            new Plan(262.1390f * 1.5f, 0.46f),
            new Plan(262.1390f * 1.5f, 0.92f),
            new Plan(262.1390f * 1.5f, 0.92f),
            new Plan(262.1390f * 1.5f, 0.98f),
            new Plan(393.2085f, 1.0f),
            new Plan(1050f / LengthMultiplier, 1.0f),
            new Plan(1120f / LengthMultiplier, 1.0f),
            new Plan(1190f / LengthMultiplier, 1.0f),
            new Plan(1260f / LengthMultiplier, 1.0f),
            new Plan(1340f / LengthMultiplier, 1.0f),
            new Plan(1420f / LengthMultiplier, 1.0f),
            new Plan(1500f / LengthMultiplier, 1.0f),
            new Plan(1600f / LengthMultiplier, 1.0f),
            new Plan(3115.86f / LengthMultiplier, 0.77f),
            new Plan(3272.52f / LengthMultiplier, 0.79f),
            new Plan(3160.53f / LengthMultiplier, 0.85f),
            new Plan(3308.87f / LengthMultiplier, 0.92f),
            new Plan(3178.96f / LengthMultiplier, 1.00f)
        };

        public static Plan For(int stage)
        {
            if (stage < 1 || stage > Stages.Length) throw new ArgumentOutOfRangeException(nameof(stage));

            return Stages[stage - 1];
        }
    }
}
