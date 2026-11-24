using System;
using UnityEngine;
using Beat = StreetSkate.Editor.CampaignStageTuning.Beat;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private const float RailSchoolBoostStartX = 730.705f;

        private void BuildFinale(CampaignStageTuning.Plan plan)
        {
            float demand = stageIndex == 1 ? plan.Demand : Mathf.Lerp(0.12f, 1f, plan.Demand);
            foreach (Beat beat in plan.Finale)
            {
                BuildChallenge(beat, demand, Mathf.Lerp(15f, 9f, demand));
                QuietFlat(Mathf.Lerp(10f, 6f, demand));
            }
        }

        private void BuildExtension(CampaignStageTuning.Plan plan, float endX)
        {
            float startX = cursor.x;
            int sections = plan.Extension.Length;
            for (int section = 0; section < sections; section++)
            {
                Beat beat = plan.Extension[section];
                float progress = (section + 1f) / sections;
                float demand = Mathf.Clamp01(Mathf.Lerp(0.26f, 1f, plan.Demand) + progress * 0.16f);
                float sectionEnd = Mathf.Lerp(startX, endX, progress);
                if (stageIndex == 1 && beat == Beat.HighGap) sectionEnd = RailSchoolBoostStartX;

                float approach = beat == Beat.Gate || beat == Beat.GateExit ? 19f : Mathf.Lerp(12f, 8.5f, demand);
                BuildChallenge(beat, demand, approach, extension: true);

                float recovery = sectionEnd - cursor.x;
                if (recovery < -0.01f)
                    throw new InvalidOperationException($"Stage {stageIndex + 1:00} challenge {beat} exceeds its route segment.");

                if (stageIndex == 0 && recovery >= 38f &&
                    (streetLines.NextSplice <= cursor.x || streetLines.NextSplice >= sectionEnd))
                {
                    float banks = recovery - 7f;
                    Roller(banks * 0.44f, 0.76f);
                    ArcSlope(banks * 0.28f, -1.15f);
                    ArcSlope(banks * 0.28f, 1.15f);
                }
                else if (recovery >= 20f && beat != Beat.Rollers && beat != Beat.Bowl)
                    Roller(recovery - 7f, Mathf.Lerp(0.42f, 0.88f, demand));

                QuietFlat(sectionEnd - cursor.x);
            }
        }

        private void BuildChallenge(Beat beat, float demand, float approach, bool extension = false)
        {
            bool railSchoolExtension = stageIndex == 1 && extension;
            bool tall = beat == Beat.Bowl || beat == Beat.BowlExit || beat == Beat.Loop ||
                beat == Beat.CurveJump || beat == Beat.DeckTransfer || beat == Beat.Lift || beat == Beat.Stairs ||
                beat == Beat.RailBridge || beat == Beat.GateExit;
            bool fork = beat == Beat.SplitRoof || beat == Beat.RailRelay || beat == Beat.RailCut;
            if (railSchoolExtension && beat == Beat.SplitRoof)
            {
                Segment("沿黄箭头持续推板，顺着坡口飞到对面。", true, new Vector2(26.5f, 4.4f), checkpoint: false);
                BuildRailSchoolLaunch();
                return;
            }

            string cue = railSchoolExtension && beat == Beat.Rail
                ? "提前蓄力跳上高滑杆，沿屋顶也能通过。"
                : FinaleCue(beat);
            Segment(cue, tall, new Vector2(18f, 0.9f), fork ? 12f : -1f);
            if (railSchoolExtension && BuildRailSchoolSection(beat, approach)) return;

            QuietFlat(approach);
            BuildFinaleBeat(beat, demand);
        }

        private bool BuildRailSchoolSection(Beat beat, float approach)
        {
            switch (beat)
            {
                case Beat.Rail:
                    QuietFlat(approach);
                    Rail("Rooftop grind rail", new Vector2(360.142761f, 1.39120352f),
                        new Vector2(384.508453f, 1.53456461f), cursor.y);
                    RailSchoolTakeoff(new Vector2(358.6f, cursor.y));
                    Flat(19.5f);
                    return true;
                case Beat.TwoGaps:
                    QuietFlat(479.8817f - cursor.x);
                    MarkGapTakeoff(true, true);
                    GapTo(new Vector2(487.6711f, -1.0066359f), 498.049225f - 487.6711f, 0.0266358f, slopedLanding: true);
                    MarkGapTakeoff(false, false);
                    GapTo(new Vector2(502.3063f, -0.424656153f), 16.16f);
                    return true;
                case Beat.Bowl:
                    QuietFlat(589.55f - cursor.x);
                    RailSchoolBowl(new Vector2(604.7495f, -6.579395f), 2.4f, 619.95f);
                    return true;
                case Beat.HighGap:
                    QuietFlat(708.6569f - cursor.x);
                    MarkGapTakeoff(true, true);
                    GapTo(new Vector2(715.404663f, 0.325343847f), RailSchoolBoostStartX - 715.404663f);
                    return true;
                default:
                    return false;
            }
        }

        private void BuildRailSchoolLaunch()
        {
            Vector2 boostStart = cursor;
            const float rampX = 746.727844f;
            Vector2 lip = new Vector2(757.1921f, 4.766188f);
            Slope(rampX - cursor.x, 0.249538f - cursor.y);
            BoostStrip(boostStart, rampX - boostStart.x);
            float width = lip.x - cursor.x;
            float rise = lip.y - cursor.y;
            float radius = (width * width + rise * rise) / (2f * rise);
            Profile(width, t =>
            {
                float x = t * width;
                return radius - Mathf.Sqrt(radius * radius - x * x);
            }, 0.12f);
            GapTo(new Vector2(781.502441f, -0.0293567f), 791.794f - 781.502441f, 0.13470055f,
                slopedLanding: true, boostStart: boostStart, boostSpeed: 23.75f);
        }

        private static string FinaleCue(Beat beat)
        {
            return beat switch
            {
                Beat.Rollers => "连续坡丘。保持滑行，过坡顶后让板头随坡面下压。",
                Beat.Bowl => "沿弧面滑到碗底，保持速度驶上另一侧。",
                Beat.Stairs => "滑下阶梯，落到底层屋顶后再加速。",
                Beat.Hurdle => "看到箭头就准备，松开跳跃键越过低路障。",
                Beat.Rail => "短跳上滑杆收集金标，也可以从屋顶下线通过。",
                Beat.ShortGap => "沿箭头加速，在边缘前越过屋顶断口。",
                Beat.HighGap => "右侧屋顶较高，在边缘前蓄力跳上去。",
                Beat.Loop => "沿黄色助跑带持续加速，保持贴住圆环。",
                Beat.CurveJump => "沿圆弧上坡，在坡顶前释放跳跃。",
                Beat.SplitRoof => "选择上层连廊收集金标，或走下层宽屋顶。",
                Beat.Gate => "黄灯减速，等闸门升起后加速通过。",
                Beat.Lift => "升降平台有额外金标，下层屋顶也能通过。",
                Beat.TwoGaps => "先越过低落点，落稳后再跳上高屋顶。",
                Beat.RailRelay => "从短杆转到高杆，或沿下线跳过路障和断口。",
                Beat.BowlExit => "出碗池后留出蓄力距离，再跳上右侧高屋顶。",
                Beat.DeckTransfer => "保持速度滑上圆弧，在坡顶前松开跳跃，落上高处货台。",
                Beat.DoubleHurdle => "依次跳过两道路障，落稳后再准备第二跳。",
                Beat.RailCut => "提前跳上斜杆滑过第一道沟。走下层要连跳两次，落稳后再准备第二跳。",
                Beat.GateExit => "看灯过闸，出口留有助跑距离。重新推板，在箭头处跳上高台。",
                Beat.StepDown => "先蓄力上高台，收住第一跳的距离。落稳后越过远端断口。",
                Beat.RailBridge => "中等蓄力跳上跨崖滑杆。落上滑杆后马上准备，在杆尾再跳上屋顶。",
                _ => string.Empty
            };
        }

        private void BuildFinaleBeat(Beat beat, float demand)
        {
            float landing = Mathf.Lerp(16f, 11.5f, demand);
            float span = Mathf.Lerp(2.25f, 4.25f, demand);
            switch (beat)
            {
                case Beat.Rollers:
                    Roller(13f, Mathf.Lerp(0.55f, 1.12f, demand));
                    QuietFlat(4f);
                    Roller(10.5f, Mathf.Lerp(0.42f, 0.93f, demand));
                    break;
                case Beat.Bowl:
                    Bowl(Mathf.Lerp(1.72f, 2.45f, demand), 9.7f, 3f, 9.7f);
                    Plate(cursor);
                    break;
                case Beat.Stairs:
                    float step = Mathf.Lerp(0.16f, 0.23f, demand);
                    float tread = Mathf.Lerp(1.15f, 0.88f, demand);
                    Slope(12f, 7f * step);
                    QuietFlat(4.2f);
                    if (stageIndex == 1)
                        Stairs(4, 7f * step / 4f, 7f * tread / 4f, bevel: 0.32f);
                    else
                        Stairs(7, step, tread, bevel: step);

                    break;
                case Beat.Hurdle:
                    FinaleHurdle(Mathf.Lerp(0.39f, 0.87f, demand));
                    break;
                case Beat.DoubleHurdle:
                    FinaleHurdle(Mathf.Lerp(0.45f, 0.71f, demand));
                    QuietFlat(5f);
                    FinaleHurdle(Mathf.Lerp(0.63f, 0.98f, demand));
                    break;
                case Beat.Rail:
                    FinaleRail(14f, Mathf.Lerp(0.54f, 1.12f, demand));
                    break;
                case Beat.ShortGap:
                    Gap(span, Mathf.Lerp(0.38f, 0.16f, demand), landing);
                    break;
                case Beat.HighGap:
                    Gap(span + 0.16f, stageIndex == 1 ? -0.75f : Mathf.Lerp(-0.38f, -0.84f, demand),
                        landing + 1.5f);
                    break;
                case Beat.Loop:
                    BoostLoop(Mathf.Lerp(2.45f, 3.03f, demand), false);
                    break;
                case Beat.CurveJump:
                case Beat.DeckTransfer:
                    float approachHeight = cursor.y;
                    bool transfer = beat == Beat.DeckTransfer;
                    CircularRamp(Mathf.Lerp(8f, transfer ? 11f : 10f, demand), Mathf.Lerp(24f, transfer ? 30f : 34f, demand));
                    float drop = transfer ? 0.18f : cursor.y - approachHeight + 0.1f;
                    Gap(span + 0.6f, drop, landing + 3f);
                    break;
                case Beat.SplitRoof:
                    Crossing crossing = Gap(span, 0.22f, landing + 5f);
                    float bridgeEndHeight = stageIndex == 1 ? 0.12f : 1.38f;
                    UpperDeck("Optional rooftop bridge", crossing.Landing + new Vector2(-0.5f, 1.25f),
                        crossing.Landing + new Vector2(8.5f, bridgeEndHeight), new Color32(231, 216, 188, 255));
                    break;
                case Beat.Gate:
                    Plate(cursor - Vector2.right * 5.4f);
                    TimingGate(cursor, Mathf.Lerp(21f, 17f, demand), 1.3f);
                    QuietFlat(9f);
                    break;
                case Beat.Lift:
                    MovingPlatform(cursor + new Vector2(6f, 0.62f), 4.3f, Mathf.Lerp(0.7f, 1.2f, demand),
                        Mathf.Lerp(5.7f, 4.4f, demand));
                    Flat(16f);
                    break;
                case Beat.TwoGaps:
                    Gap(span, 0.36f, landing);
                    // Shift Change leads into a gate, so give the second roof a smooth rolling exit.
                    float exitSlope = stageIndex == 7 ? -0.42f : 0f;
                    Gap(span + 0.25f, Mathf.Lerp(-0.4f, -0.78f, demand), landing + 2f, exitSlope, slopedLanding: true);
                    break;
                case Beat.StepDown:
                    Gap(span, -Mathf.Lerp(0.42f, 0.85f, demand), Mathf.Lerp(13f, 10.8f, demand));
                    float exitSpan = stageIndex == 2 ? 1.87f : 0.75f;
                    Gap(span + exitSpan, 0.78f, landing);
                    break;
                case Beat.GateExit:
                    TimingGate(cursor, 17f, 0.45f, covered: stageIndex >= 12);
                    QuietFlat(11f);
                    Gap(span + (stageIndex == 7 ? 0.65f : 0f), -0.55f, landing);
                    break;
                case Beat.RailBridge:
                    BuildRailBridge(demand);
                    break;
                case Beat.RailCut:
                    Crossing cut = Gap(span, 0.45f, Mathf.Lerp(15f, 12.8f, demand));
                    Vector2 lip = cut.Lip;
                    Rail("Crossing rail", lip + new Vector2(-3.5f, 0.82f),
                        cut.Landing + new Vector2(1.2f, 0.8f), lip.y - 2f);
                    RailSchoolTakeoff(lip - Vector2.right * (stageIndex >= 12 ? 7.5f : 5.5f));
                    Gap(span + 0.2f, -0.38f, landing);
                    break;
                case Beat.RailRelay:
                    FinaleRail(11f, Mathf.Lerp(0.58f, 0.78f, demand));
                    Rail("Relay exit rail", cursor + new Vector2(-5.4f, 1.24f), cursor + new Vector2(4.3f, 1.42f), cursor.y);
                    FinaleHurdle(Mathf.Lerp(0.6f, 0.87f, demand));
                    QuietFlat(5.5f);
                    Gap(span, 0.33f, landing);
                    break;
                case Beat.BowlExit:
                    Bowl(Mathf.Lerp(1.9f, 2.65f, demand), 10.8f, 2.6f, 10.8f);
                    QuietFlat(7.5f);
                    Gap(span + 0.25f, Mathf.Lerp(-0.32f, -0.67f, demand), landing + 2.5f);
                    break;
            }
        }

        private void FinaleHurdle(float height, float cueLead = 2.35f)
        {
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.84f, height);
            RailSchoolTakeoff(cursor - Vector2.right * cueLead);
            Flat(11f);
        }

        private void FinaleRail(float width, float rise)
        {
            if (stageIndex >= 2) rise = Mathf.Max(rise, Mathf.Lerp(0.94f, 1.44f, (stageIndex - 2) / 17f));
            Vector2 start = cursor + new Vector2(3.4f, rise);
            Rail("Rooftop grind rail", start, start + new Vector2(width, 0.16f), cursor.y);
            RailSchoolTakeoff(cursor + Vector2.right * 2f);
            Flat(width + 5.5f);
        }

        private void BuildRailBridge(float demand, float releaseOffset = 1.15f)
        {
            Vector2 lip = cursor;
            float span = Mathf.Lerp(18.1f, 19.1f, demand);
            Vector2 landing = lip + new Vector2(span, Mathf.Lerp(1.37f, 1.57f, demand));
            Surface rail = Rail("Cross-gap transfer rail", lip + new Vector2(3.25f, 1.05f),
                lip + new Vector2(12.75f, 0.74f), lip.y - 5f);
            TransferRails.Add(rail.Collider);
            GapArrow(4.35f);
            GapArrow(releaseOffset);
            Arrow(rail.End - new Vector2(0.72f, 0.14f), -2f);
            FrameTerrain(lip.x - 13f, landing.x + 3f, lip.y - 0.65f, landing.y + 2.2f, 8.9f, 0.29f);
            GapTo(landing, 12.4f, tagHeight: 0.8f);
        }

        private void QuietFlat(float width)
        {
            if (width <= 0f) return;

            AddFlat(width, false);
        }
    }
}
