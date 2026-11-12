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
            var tuning = CampaignStageTuning.For(stage);
            if (stage == 2)
            {
                ExtendRailSchool(tuning.Checkpoints - Checkpoints.Count);
                return;
            }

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

        private void ExtendRailSchool(int sections)
        {
            const float targetCursorX = 890.9f; // 892 units from spawn to finish.
            float sectionWidth = (targetCursorX - cursor.x) / sections;
            for (int index = 0; index < sections; index++)
            {
                float sectionEnd = cursor.x + sectionWidth;
                if (index == sections - 1)
                {
                    Segment("Clear the first gap, then recharge for the higher final roof.", true, new Vector2(19f, 0.8f));
                    Roller(13f, 0.5f);
                    Flat(6f);
                    Gap(6.55f, 0.08f, 13.5f);
                    Gap(7.05f, -0.28f, 13f);
                }
                else if (index == 3)
                {
                    RailSchoolTransfer();
                }
                else if (index == 7)
                {
                    RailSchoolShortLanding();
                }
                else if (index == 10)
                {
                    RailSchoolStepUp();
                }
                else if (index % 4 == 0)
                {
                    Segment("Build speed down the bank. Charge on the straight before the gap.", false, new Vector2(12f, 0.6f));
                    Flat(8f);
                    Slope(16f, -0.9f);
                    Flat(9f);
                    Gap(index < sections / 2 ? 5.9f : 6.45f, 0.05f, 12f);
                }
                else if (index % 4 == 1)
                {
                    Segment("Ride out the dip. Try an ollie over the crest if you have room to land.", false, new Vector2(17f, 0.6f));
                    Flat(8f);
                    Bowl(1.45f, 12f, 6f, 14f);
                    Roller(12f, 0.55f);
                }
                else if (index % 4 == 2)
                {
                    Segment("Settle after the crest. Charge again on the roof before the edge.", true, new Vector2(22f, 0.9f));
                    QuietFlat(7f);
                    Roller(18f, 0.78f);
                    Flat(9f);
                    Gap(index < sections / 2 ? 6.15f : 6.6f, 0.05f, 13f);
                }
                else
                {
                    Segment("Use the steps to build speed. Let the board settle before the climb.", false, new Vector2(13f, 0.7f));
                    Flat(10f);
                    Stairs(5, 0.22f, 1.1f, 0.32f);
                    Flat(8f);
                    Slope(16f, 1.1f);
                    Roller(12f, 0.55f);
                }

                QuietFlat(sectionEnd - cursor.x);
            }
        }

        private void RailSchoolTransfer()
        {
            Segment("Ollie onto the first rail. Jump from its tip to reach the upper deck.", true, new Vector2(20f, 1.4f), 11f);
            QuietFlat(8f);
            Slope(11f, 0.72f);
            Vector2 crest = cursor;
            Rail("Transfer entry rail", crest + new Vector2(-4.8f, 1.15f), crest + new Vector2(4.5f, 1.25f), crest.y - 0.72f);
            UpperDeck("Transfer landing deck", crest + new Vector2(8.3f, 1.55f), crest + new Vector2(15.6f, 1.55f),
                new Color32(249, 226, 167, 255));
            Rail("Transfer exit rail", crest + new Vector2(18.15f, 1.16f), crest + new Vector2(25f, 0.93f), crest.y - 0.12f);
            Flat(6f);
            Gap(6.35f, 0.12f, 16f);
        }

        private void RailSchoolShortLanding()
        {
            Segment("Use a short ollie to land early on the middle roof. Charge again as soon as you land.", true,
                new Vector2(23f, 0.45f));
            QuietFlat(8f);
            Slope(10f, -0.62f);
            Flat(3.4f);
            Gap(4.25f, 0.4f, 7.5f);
            Gap(5.65f, 0.12f, 13f);
            Slope(10f, 1.14f);
        }

        private void RailSchoolStepUp()
        {
            Segment("Keep pushing up the bank. Charge for the higher roof and release near the edge.", true,
                new Vector2(35f, 1.25f));
            QuietFlat(8f);
            Roller(15f, 0.8f);
            Slope(12f, 1f);
            Flat(2.2f);
            Gap(6.65f, -0.44f, 14f);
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
