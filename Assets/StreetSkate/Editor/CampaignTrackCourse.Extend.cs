using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 关卡长度扩展（v4）。在每关既有招牌路线之后追加若干「考核段」，把单关拉长到
    /// CampaignStageTuning 的目标跨度，同时补足检查点、镜头段与路线提示。
    ///
    /// 设计约束：
    /// - 扩展段放在 buildRoute() 之后，因此不会平移任何既有 Step / 地标 / 招牌路线坐标；
    /// - 单元形态按「章节 + 段序」轮换，难度参数随关序收紧，避免 20 关后段雷同；
    /// - 用 QuietFlat 替代 Flat 铺长直段，避免每 4.7 单位生成一个金标 GameObject；
    /// - 每个单元生成一个检查点，落在 spawn 与 finish 之间且严格递增（ValidateCourse 约束）。
    ///
    /// @trace LEV-002, LEV-003, LEV-004, LEV-006, NUM-005
    /// </summary>
    internal sealed partial class CampaignTrackCourse
    {
        private void ExtendCourse()
        {
            int stage = stageIndex + 1;
            if (stage == 2) return;

            var tuning = CampaignStageTuning.For(stage);

            // span = Finish.x - Spawn.x = (cursor.x + 3.5f) - 2.4f = cursor.x + 1.1f
            float targetCursorX = tuning.TargetSpan - 1.1f;
            float extend = targetCursorX - cursor.x;
            if (extend < 60f) return;

            // 检查点总数精确对齐目标表：既有检查点 + 新增考核段。
            int units = Mathf.Clamp(tuning.Checkpoints - Checkpoints.Count, 3, 40);
            float unitWidth = extend / units;
            float difficulty = (stage - 1) / 19f;

            for (int i = 0; i < units; i++)
            {
                string cue = ExtensionCue(i, units, stage);
                bool tall = i % 3 == 2;
                float branch = i % 4 == 3 ? 9f : -1f;
                Segment(cue, tall, new Vector2(6f, 1.3f), branch, true);
                BuildExtensionUnit(unitWidth, i, difficulty);
            }
        }

        private static string ExtensionCue(int index, int units, int stage)
        {
            int chapter = (stage - 1) / 4;
            string[] focus =
            {
                "READ THE CREST, CLEAR THE GAP, LAND WIDE",
                "CARRY SPEED THROUGH THE DIP BEFORE THE JUMP",
                "HOLD THE HIGH LINE OR KEEP THE LOW LINE",
                "LINK THE RAIL EXIT INTO THE NEXT LANDING",
                "KEEP THE RUN CLEAN TO THE LAST ROOF"
            };
            return string.Format("SECTION {0:00}/{1:00}   /   {2}", index + 1, units, focus[chapter]);
        }

        private void BuildExtensionUnit(float width, int index, float difficulty)
        {
            float startX = cursor.x;
            int shape = (stageIndex + index) % 3;
            float hump = Mathf.Lerp(0.55f, 1.2f, difficulty);
            float gap = Mathf.Lerp(3.0f, 4.2f, difficulty);

            QuietFlat(Mathf.Min(9f, width * 0.16f));
            Support(cursor + Vector2.left * 1.2f, cursor.y - 2.4f);

            if (shape == 0)
            {
                Roller(13f, hump);
                QuietFlat(4f);
            }
            else if (shape == 1)
            {
                Slope(9f, -0.8f);
                QuietFlat(3f);
                Slope(9f, 0.8f);
            }
            else
            {
                Bowl(2.0f, 9f, 5f, 8f);
                QuietFlat(3f);
            }

            Gap(gap, 0.05f, 9f);

            float remaining = width - (cursor.x - startX);
            if (remaining > 0f) QuietFlat(remaining);
            Support(cursor + Vector2.left * 2f, cursor.y - 2.4f);
            Tags.Add(cursor + new Vector2(-2.5f, 0.64f));
        }

        /// <summary>只推进地形折线，不生成金标 GameObject；支撑仍写入程序化 Mesh。</summary>
        private void QuietFlat(float width)
        {
            if (width <= 0f) return;
            Vector2 start = cursor;
            Add(cursor + Vector2.right * width);
            if (width > 16f) Support(start + Vector2.right * (width * 0.5f), start.y - 2.4f);
        }
    }
}
