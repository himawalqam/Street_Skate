using System;
using UnityEngine;
using UnityEditor;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 20 关难度 / 时长 / 判定容错的统一目标表（v5）。
    /// 公式与逐关数值见 Docs/Street-Skate-Systemic-Redesign-Plan.md 第 13、14 节。
    /// v5：前 5 关时长保持现状；第 6 关起按 LengthScale 逐关加长，后期更长。
    /// @trace NUM-001, NUM-002, NUM-005, LEV-002, LEV-003, LEV-006
    ///
    /// 注意：TopSpeed 同时存在于 RooftopSkater.TopSpeed（private const）。
    /// 物理补偿阶段若调整速度，必须两处同步，否则目标跨度会与实际速度失配。
    /// </summary>
    internal static class CampaignStageTuning
    {
        public const int StageCount = 20;
        public const float TopSpeed = 9.4f;
        public const float CheckpointSpacing = 55f;

        public struct Tuning
        {
            public int Stage;               // 1..20
            public int TargetDI;            // 诊断用相对指数 [0,100]
            public int TargetPlaySeconds;   // 首次通关总时长（含重试、观察）
            public int TargetRunSeconds;    // 一趟无失误熟练滑行
            public float RetryFactor;       // R(n)，由难度驱动
            public float Tolerance;         // Step halfSize 系数
            public int TargetSpan;          // 目标赛道跨度（世界单位）
            public int Checkpoints;         // 按 55 单位一个检查点

            public override string ToString()
            {
                return string.Format(
                    "{0:00}  DI={1:00}  play={2:000}s  run={3:000}s  R={4:0.00}  tol={5:0.00}  span={6:0000}  cp={7:00}",
                    Stage, TargetDI, TargetPlaySeconds, TargetRunSeconds, RetryFactor, Tolerance, TargetSpan, Checkpoints);
            }
        }

        /// <summary>目标 DI：28 + 3.1(n-1) + 三关周期 [0,5,10]；回落关为 04/07/10/13/16/19。</summary>
        public static int TargetDI(int stage)
        {
            Check(stage);
            int n = stage - 1;
            return Mathf.RoundToInt(28f + 3.1f * n + new[] { 0f, 5f, 10f }[n % 3]);
        }

        /// <summary>目标首通时长：120 + 9(n-1) + 三关周期 [0,15,30]，再乘关卡时长曲线。</summary>
        public static int TargetPlaySeconds(int stage)
        {
            Check(stage);
            int n = stage - 1;
            int baseSeconds = stage == StageCount ? 300 : Mathf.RoundToInt(120f + 9f * n + new[] { 0f, 15f, 30f }[n % 3]);
            return Mathf.RoundToInt(baseSeconds * LengthScale(stage));
        }

        /// <summary>
        /// 关卡时长曲线：前 5 关保持现状，从第 6 关起逐关加长，第 20 关约 1.24 倍。
        /// 公式：n<=5 → 1；否则 1 + 0.24*(n-5)/15。
        /// @trace LEV-006
        /// </summary>
        public static float LengthScale(int stage)
        {
            Check(stage);
            return stage <= 5 ? 1f : 1f + 0.24f * (stage - 5) / 15f;
        }

        /// <summary>重试系数：R(n) = 0.55 + 0.75 * DI/100。难度越高，首通中重试占比越大。</summary>
        public static float RetryFactor(int stage)
        {
            return 0.55f + 0.75f * TargetDI(stage) / 100f;
        }

        /// <summary>单趟熟练滑行：T_run = T_play / (1 + R)。</summary>
        public static int TargetRunSeconds(int stage)
        {
            return Mathf.RoundToInt(TargetPlaySeconds(stage) / (1f + RetryFactor(stage)));
        }

        /// <summary>判定容错：tol(n) = clamp(1.35 - 0.70(n-1)/19, 0.65, 1.35)。</summary>
        public static float Tolerance(int stage)
        {
            Check(stage);
            return Mathf.Clamp(1.35f - 0.70f * (stage - 1) / 19f, 0.65f, 1.35f);
        }

        /// <summary>目标跨度（世界单位）：T_run * TopSpeed。</summary>
        public static int TargetSpan(int stage)
        {
            return Mathf.RoundToInt(TargetRunSeconds(stage) * TopSpeed);
        }

        public static Tuning For(int stage)
        {
            Check(stage);
            int span = TargetSpan(stage);
            return new Tuning
            {
                Stage = stage,
                TargetDI = TargetDI(stage),
                TargetPlaySeconds = TargetPlaySeconds(stage),
                TargetRunSeconds = TargetRunSeconds(stage),
                RetryFactor = RetryFactor(stage),
                Tolerance = Tolerance(stage),
                TargetSpan = span,
                Checkpoints = Mathf.CeilToInt(span / CheckpointSpacing),
            };
        }

        private static void Check(int stage)
        {
            if (stage < 1 || stage > StageCount) throw new ArgumentOutOfRangeException(nameof(stage));
        }

        [MenuItem("Street Skate/Print Stage Tuning")]
        private static void PrintTable()
        {
            var lines = new System.Text.StringBuilder();
            int totalSpan = 0, totalCp = 0;
            for (int i = 1; i <= StageCount; i++)
            {
                Tuning t = For(i);
                totalSpan += t.TargetSpan;
                totalCp += t.Checkpoints;
                lines.AppendLine(t.ToString());
            }

            lines.AppendLine(string.Format("TOTAL span={0}  checkpoints={1}", totalSpan, totalCp));
            Debug.Log("[StageTuning] v4 target table\n" + lines);
        }
    }
}
