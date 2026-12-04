using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void AddDensityRoof(Vector2 end, bool track)
        {
            CampaignStageTuning.Plan plan = CampaignStageTuning.For(stageIndex + 1);
            float limit = plan.Difficulty <= 4f ? 51f : plan.Difficulty <= 7f ? 45f : 40f;
            float from = cursor.x;
            float width = end.x - from;
            if (track || width < limit || from < (stageIndex < 2 ? 148f : 26f))
            {
                Add(end);
                return;
            }

            // Keep the ends clear for authored run-ups, landings and street-line entries.
            int crossings = Mathf.Max(1, Mathf.CeilToInt(width / limit) - 1);
            float gap = Mathf.Min(plan.RhythmGap, 5.05f);
            for (int i = 1; i <= crossings; i++)
            {
                float lip = from + width * i / (crossings + 1) - gap * 0.5f;
                Add(new Vector2(lip, end.y));
                GapTo(cursor + Vector2.right * gap, 7f, tagHeight: 0.52f,
                    deckName: "Rideable deck - Density takeoff");
            }
            Add(end);
        }

        private void ExtendChaosRoute(float length)
        {
            if (length <= 0f) return;

            CampaignStageTuning.Plan plan = CampaignStageTuning.For(stageIndex + 1);
            bool introductory = plan.Difficulty <= 4f;
            if (length < 34f)
            {
                Roller(length, Mathf.Min(0.55f, length * 0.08f));
                return;
            }

            int sections = Mathf.Max(1, Mathf.FloorToInt(length / (introductory ? 46f : 44f)));
            float segmentWidth = length / sections;
            for (int index = 0; index < sections; index++)
            {
                float end = cursor.x + (index == sections - 1 ? length - segmentWidth * index : segmentWidth);
                int pattern = (stageIndex * 3 + index * (1 + stageIndex % 4) + index / 3) % 6;
                switch (pattern)
                {
                    case 0:
                        Segment("压低过弧坡，越过错层再落回屋顶。", false, new Vector2(19f, 2.3f));
                        ArcSlope(8f, -1.4f);
                        ArcSlope(9f, 1.9f);
                        GapTo(cursor + new Vector2(plan.RhythmGap, -0.45f), introductory ? 13f : 8f, tagHeight: 0.8f);
                        break;
                    case 1:
                        Segment("可以上栏杆，也可以沿下方屋顶穿行。", true, new Vector2(19f, 3.9f), 8f);
                        QuietFlat(6f);
                        Vector2 railStart = cursor + new Vector2(2f, 1.65f);
                        Rail("Upper maintenance rail", railStart, railStart + new Vector2(15f, -0.3f),
                            cursor.y - 1.7f, applyStageLift: false);
                        ArcSlope(7f, -0.75f);
                        float underRailGap = Mathf.Min(plan.RhythmGap, 3.7f);
                        GapTo(cursor + Vector2.right * underRailGap, introductory ? 10f : 8f - underRailGap, tagHeight: 0.55f);
                        ArcSlope(7f, 0.75f);
                        break;
                    case 2:
                        Segment("利用两段坡面的惯性，选好下一次起跳时机。", false, new Vector2(17f, 2.5f));
                        Roller(12f, stageIndex < 3 ? 0.65f : 1.1f);
                        ArcSlope(8f, -0.95f);
                        ArcSlope(6f, 1f);
                        if (end - cursor.x >= 18f)
                        {
                            GapTo(cursor + new Vector2(Mathf.Min(plan.RhythmGap, 4.4f), -0.15f), introductory ? 12f : 7f,
                                tagHeight: 0.65f);
                        }
                        break;
                    case 3:
                        Segment("留意短平台与下一块屋顶的落差。", true, new Vector2(20f, 3.5f));
                        ArcSlope(8f, 0.78f);
                        GapTo(cursor + new Vector2(plan.RhythmGap, -0.65f), introductory ? 15f : 9f, tagHeight: 0.7f);
                        if (!introductory && stageIndex != 11)
                        {
                            GapTo(cursor + new Vector2(plan.RhythmGap - 0.5f, 0.42f), 9f, tagHeight: 0.95f);
                        }
                        break;
                    case 4:
                        Segment("高线有更多标记，下线要处理坡折。", true, new Vector2(17f, 3.5f), 10f);
                        ArcSlope(8f, -0.65f);
                        Vector2 entry = cursor + new Vector2(2.2f, 1.65f);
                        Rail("High service line", entry, entry + new Vector2(14f, 0.35f),
                            cursor.y - 1.5f, applyStageLift: false);
                        Roller(7f, 0.62f);
                        float serviceGap = Mathf.Min(plan.RhythmGap, 4.2f);
                        GapTo(cursor + Vector2.right * serviceGap, introductory ? 10f : 7f - serviceGap, tagHeight: 0.65f);
                        ArcSlope(7f, 0.6f);
                        break;
                    default:
                        Segment("稳住板身通过屋脊，再跨过低位断口。", false, new Vector2(18f, 3f));
                        Roller(11f, stageIndex < 3 ? 0.62f : 1f);
                        GapTo(cursor + new Vector2(plan.RhythmGap, -0.75f), introductory ? 14f : 9f, exitRise: -0.5f,
                            slopedLanding: true, tagHeight: 0.8f);
                        ArcSlope(6f, 0.65f);
                        break;
                }

                float runout = end - cursor.x;
                if (runout > 26f) Roller(runout - 10f, 0.6f);
                QuietFlat(end - cursor.x);
            }
        }
    }
}
