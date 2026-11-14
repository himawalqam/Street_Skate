using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 关卡长度扩展（v5）。在每关既有招牌路线之后追加若干「考核段」，把单关拉长到
    /// CampaignStageTuning 的目标跨度，同时补足检查点、镜头段与路线提示。
    ///
    /// v5 改造重点：
    /// - 前 5 关保持现有长度；第 6 关起按 LengthScale 逐关加长，后期更长；
    /// - 扩展段不再只有 3 种形态循环，而是按关序解锁 8 种「布局家族」，
    ///   难度来自场景布局 / 路线 / 障碍组合，而不是单纯数值提升；
    /// - 从第 5 关起逐步引入栏、滑道、节奏闸门与移动平台，后期关组合使用；
    /// - 第 9 关起部分段落出现高低分岔，鼓励读路线而不是一条直线到底。
    ///
    /// @trace LEV-002, LEV-003, LEV-004, LEV-006, NUM-005
    /// </summary>
    internal sealed partial class CampaignTrackCourse
    {
        private void ExtendCourse()
        {
            int stage = stageIndex + 1;

            var tuning = CampaignStageTuning.For(stage);

            // span = Finish.x - Spawn.x = (cursor.x + 3.5f) - 2.4f = cursor.x + 1.1f
            float targetCursorX = tuning.TargetSpan - 1.1f;
            float extend = targetCursorX - cursor.x;
            if (extend < 60f) return;

            // 检查点总数精确对齐目标表：既有检查点 + 新增考核段。
            int units = Mathf.Clamp(tuning.Checkpoints - Checkpoints.Count, 3, 40);
            float unitWidth = extend / units;
            float difficulty = (stage - 1) / 19f;
            int familyCount = stage <= 4 ? 3 : stage <= 8 ? 5 : stage <= 12 ? 6 : stage <= 16 ? 7 : 8;

            for (int i = 0; i < units; i++)
            {
                int shape = i == 0 && (stage == 4 || stage == 9 || stage == 13 || stage == 17) ? 8
                    : i == 1 && stage >= 5 ? 9 : (stageIndex + i) % familyCount;
                string cue = ExtensionCue(shape);
                bool tall = shape == 2 || shape == 4 || shape == 6 || shape >= 8;
                float branch = stage >= 9 && (shape == 2 || shape == 4) ? 6f : -1f;
                Segment(cue, tall, new Vector2(6f, 1.3f), branch, true);
                BuildExtensionUnit(unitWidth, i, shape, difficulty, stage);
            }
        }

        private static string ExtensionCue(int shape)
        {
            switch (shape)
            {
                case 0: return "滑过连续坡丘，再越过断口";
                case 1: return "沿坡加速后起跳";
                case 2: return "保持速度通过碗池";
                case 3: return "跳过路障";
                case 4: return "沿滑杆滑行，稳稳落地";
                case 5: return "红灯刹车，绿灯加速通过";
                case 6: return "看准平台时机起跳";
                case 7: return "连接滑杆、路障与断口";
                case 8: return "沿加速带滑过圆环，再跳过断口";
                default: return "沿圆弧上坡，在坡顶起跳";
            }
        }

        private void BuildExtensionUnit(float width, int index, int shape, float difficulty, int stage)
        {
            float startX = cursor.x;
            float gapWidth = Mathf.Lerp(2.8f, 6.2f, difficulty);
            float landingWidth = Mathf.Lerp(9f, 8f, difficulty);

            QuietFlat(Mathf.Min(10f, width * 0.14f));
            Support(cursor + Vector2.left * 1.2f, cursor.y - 2.4f);

            switch (shape)
            {
                case 0:
                {
                    float rollerWidth = Mathf.Max(9f, width * 0.32f);
                    Roller(rollerWidth, Mathf.Lerp(0.55f, 1.2f, difficulty));
                    QuietFlat(3f);
                    break;
                }
                case 1:
                {
                    float slopeWidth = Mathf.Max(8f, width * 0.28f);
                    Slope(slopeWidth, -Mathf.Lerp(0.7f, 1.4f, difficulty));
                    QuietFlat(3f);
                    Slope(slopeWidth, Mathf.Lerp(0.7f, 1.4f, difficulty));
                    break;
                }
                case 2:
                {
                    float bowlWidth = Mathf.Max(9f, width * 0.3f);
                    Bowl(Mathf.Lerp(1.8f, 2.8f, difficulty), bowlWidth * 0.5f, bowlWidth * 0.3f, bowlWidth * 0.5f);
                    QuietFlat(3f);
                    if (stage >= 9)
                    {
                        Vector2 highStart = cursor + new Vector2(2.5f, 1.7f);
                        Vector2 highEnd = cursor + new Vector2(Mathf.Max(6f, width * 0.35f), 1.5f);
                        UpperDeck("Extension high branch", highStart, highEnd);
                    }
                    break;
                }
                case 3:
                {
                    RailSchoolBarrier("Low yellow hurdle", cursor, 0.9f, Mathf.Lerp(0.55f, 1.05f, difficulty));
                    RailSchoolTakeoff(cursor - Vector2.right * 1.0f);
                    QuietFlat(Mathf.Max(4f, width * 0.18f));
                    break;
                }
                case 4:
                {
                    float railLength = Mathf.Max(6f, width * 0.38f);
                    Vector2 railStart = cursor + new Vector2(3.5f, 0.9f);
                    Vector2 railEnd = railStart + new Vector2(railLength, Mathf.Lerp(0.05f, 0.75f, difficulty));
                    Surface rail = Rail("Extension rail", railStart, railEnd, cursor.y);
                    RailSchoolTakeoff(rail.Start + Vector2.right * 0.5f);
                    QuietFlat(Mathf.Max(3f, width * 0.12f));
                    if (stage >= 9)
                    {
                        Vector2 highStart = cursor + new Vector2(2.5f, 1.6f);
                        Vector2 highEnd = cursor + new Vector2(Mathf.Max(6f, width * 0.3f), 1.4f);
                        UpperDeck("Extension rail branch", highStart, highEnd);
                    }
                    break;
                }
                case 5:
                {
                    float phase = Mathf.Repeat(index * 0.17f + stage * 0.07f, 1f);
                    TimingGate(cursor, Mathf.Lerp(8.5f, 5.5f, difficulty), phase);
                    QuietFlat(Mathf.Max(4f, width * 0.2f));
                    break;
                }
                case 6:
                {
                    float platformWidth = Mathf.Max(3f, width * 0.22f);
                    Vector2 floor = cursor + new Vector2(width * 0.2f, 0f);
                    MovingPlatform(floor, platformWidth, Mathf.Lerp(0.8f, 1.5f, difficulty),
                        Mathf.Lerp(5.2f, 3.4f, difficulty));
                    QuietFlat(Mathf.Max(3f, width * 0.1f));
                    break;
                }
                case 7:
                {
                    float railLength = Mathf.Max(5f, width * 0.28f);
                    Vector2 railStart = cursor + new Vector2(3f, 0.9f);
                    Vector2 railEnd = railStart + new Vector2(railLength, Mathf.Lerp(0.1f, 0.7f, difficulty));
                    Rail("Combo rail", railStart, railEnd, cursor.y);
                    RailSchoolTakeoff(railStart + Vector2.right * 0.4f);
                    QuietFlat(Mathf.Max(3f, width * 0.1f));
                    RailSchoolBarrier("High red hurdle", cursor, 0.92f, Mathf.Lerp(0.75f, 1.2f, difficulty));
                    RailSchoolTakeoff(cursor - Vector2.right * 1.1f);
                    QuietFlat(Mathf.Max(3f, width * 0.1f));
                    break;
                }
                case 8:
                    BoostLoop(Mathf.Lerp(2.45f, 3.05f, difficulty), false);
                    QuietFlat(5f);
                    break;
                case 9:
                    CircularRamp(Mathf.Lerp(8f, 9.4f, difficulty), Mathf.Lerp(28f, 38f, difficulty));
                    break;
            }

            Crossing unitGap = Gap(gapWidth, 0.05f, landingWidth);
            RailSchoolTakeoff(unitGap.Lip - Vector2.right * (shape == 9 ? 0.35f : 0.65f));
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(unitGap.Lip), Land(unitGap) },
                "在赛道边缘起跳", "落到断口另一侧", "本段考核通过"));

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
