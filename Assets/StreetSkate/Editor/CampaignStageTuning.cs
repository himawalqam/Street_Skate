using System;

namespace StreetSkate.Editor
{
    internal static class CampaignStageTuning
    {
        // 第一关教学路线的固定终点：保持原始教学长度，不做任何缩放。
        // 旧版本的 2.3f / 1.4f 长度放大只服务于「把关卡撑到固定长度」，
        // 第 2–15 关重构后一律按显式玩法模块序列决定长度，不再有强制目标。
        private const float FirstPushTargetSpan = 431.39f;
        private const float ChaosRouteMultiplier = 1.4f; // 仅第一关的尾部教学扩展沿用

        // 旧 Prefab 的实测基线，仅用于第一关的 ChaosTargetSpan 与报告里的「原长度」。
        private static readonly float[] OriginalSpans =
        {
            527.390f, 1004.926f, 1000.180f, 1045.880f, 1087.180f,
            1003.130f, 1386.250f, 1321.850f, 1523.950f, 1650.762f,
            1791.600f, 1824.824f, 1642.700f, 2087.900f, 2004.600f
        };

        internal static float ChaosTargetSpan(int index) => OriginalSpans[index] * ChaosRouteMultiplier;

        /// <summary>旧 Prefab 长度，仅用于静态审计的「原长度」列。</summary>
        internal static float OriginalSpan(int index) => OriginalSpans[index];

        internal readonly struct Plan
        {
            /// <summary>仅第一关用作教学路线终点；第 2–15 关只是设计参考区间，不参与任何校验。</summary>
            public readonly float TargetSpan;
            public readonly float Demand;
            public readonly float Difficulty;
            public readonly float RhythmGap;
            public readonly float WarningSeconds;
            public readonly float WaveSpacing;
            public readonly float ThreeStarTagShare;

            public Plan(float targetSpan, float demand, float difficulty, float rhythmGap, float warningSeconds,
                float waveSpacing, float threeStarTagShare)
            {
                TargetSpan = targetSpan;
                Demand = demand;
                Difficulty = difficulty;
                RhythmGap = rhythmGap;
                WarningSeconds = warningSeconds;
                WaveSpacing = waveSpacing;
                ThreeStarTagShare = threeStarTagShare;
            }
        }

        // 难度曲线固定 [3, 3.5, 4, 4, 5, 5, 6, 6, 7, 7, 8, 7, 7.5, 8, 9]。
        // WaveSpacing 按关卡分组下调；它只是攻击选址的初始间隔，最终以真实安全窗口为准。
        private static readonly Plan[] Stages =
        {
            new Plan(FirstPushTargetSpan, 0f,   3f,   2.5f, 1.65f, 190f, 0.50f),
            new Plan(800f,  0.12f, 3.5f, 3f,   1.78f,  58f, 0.52f),
            new Plan(775f,  0.29f, 4f,   3.4f, 1.72f,  70f, 0.55f),
            new Plan(800f,  0.49f, 4f,   3.4f, 1.68f,  68f, 0.55f),
            new Plan(850f,  0.64f, 5f,   4f,   1.55f,  66f, 0.58f),
            new Plan(875f,  0.73f, 5f,   4f,   1.52f,  64f, 0.58f),
            new Plan(900f,  0.78f, 6f,   4.5f, 1.46f,  62f, 0.61f),
            new Plan(900f,  0.82f, 6f,   4.5f, 1.44f,  60f, 0.61f),
            new Plan(950f,  0.89f, 7f,   5f,   1.38f,  58f, 0.64f),
            new Plan(950f,  0.91f, 7f,   5f,   1.36f,  56f, 0.64f),
            new Plan(1025f, 0.95f, 8f,   5.8f, 1.30f,  54f, 0.69f),
            new Plan(900f,  0.87f, 7f,   4.7f, 1.46f,  60f, 0.63f),
            new Plan(975f,  0.92f, 7.5f, 5.3f, 1.34f,  52f, 0.67f),
            new Plan(1025f, 0.96f, 8f,   5.8f, 1.28f,  48f, 0.69f),
            new Plan(1150f, 1f,    9f,   6.35f,1.22f,  45f, 0.72f)
        };

        public static Plan For(int stage)
        {
            if (stage < 1 || stage > Stages.Length) throw new ArgumentOutOfRangeException(nameof(stage));

            return Stages[stage - 1];
        }
    }
}
