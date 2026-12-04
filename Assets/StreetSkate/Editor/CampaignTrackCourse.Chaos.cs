using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private enum RhythmSection
        {
            SpringRail, WindDeck, BoostLoopSlope, CounterweightFork, LiftSpring, CrackedDeck,
            PoweredBranch, BrakeBridge, RollRail, VentTransfer, PatrolRecovery, Stunt, WallLaunch,
            GrabLoop, WindRamp, BrakeRoof
        }

        // Progression is authored per route. Each symbol selects a reusable section, not a difficulty.
        private static readonly string[] RhythmRoutes =
        {
            "SROFWMSRF",
            "FMSOWRSMWFRSOW",
            "BTFRSMOBWRSPF",
            "EPOSMRFEPWRS",
            "KAFSMRBWOVS",
            "MROFWBMSAOP",
            "BMSFWROPSMVB",
            "TMBSWFRMPOS",
            "VRMBTPOSWVBF",
            "BTFMPORSWBV",
            "MPETWBVSRFOP",
            "FWRVSMOFRTS",
            "PTBMSOVFWRAP",
            "YVSWGMRPFBA",
            "GZVMSOYPWBTR"
        };

        private void AddDensityRoof(Vector2 end, bool track)
        {
            // Long roofs are eligible for distributed strips. Keep the original support beneath them.
            Add(end);
        }

        private void ExtendChaosRoute(float length, CampaignStageTuning.Plan plan)
        {
            if (length <= 0f) return;

            string route = RhythmRoutes[stageIndex];
            var sections = new List<(RhythmSection kind, float width)>();
            float used = 0f;
            int index = 0;
            while (length - used >= 44f)
            {
                int pass = index / route.Length;
                int position = index % route.Length;
                RhythmSection kind = DecodeRhythm(route[pass % 2 == 0 ? position : route.Length - 1 - position]);
                index++;
                float width = RhythmWidth(kind);
                if (width > length - used)
                {
                    if (index <= route.Length || length - used >= 64f) continue;
                    break;
                }

                sections.Add((kind, width));
                used += width;
            }

            if (sections.Count == 0)
            {
                Roller(length, Mathf.Min(0.55f, length * 0.08f));
                return;
            }

            float start = cursor.x;
            float breathingRoom = (length - used) / sections.Count;
            float boundary = start;
            for (int section = 0; section < sections.Count; section++)
            {
                var entry = sections[section];
                boundary += entry.width + breathingRoom;
                float end = section == sections.Count - 1 ? start + length : boundary;
                BuildRhythmSection(entry.kind, plan, section);
                if (cursor.x > end + 0.005f)
                    throw new InvalidOperationException($"{stageIndex + 1:00} {entry.kind} overran its roof by {cursor.x - end:F2} m.");

                float remaining = end - cursor.x;
                if (remaining >= 19f) Roller(remaining - 7f, 0.62f);
                QuietFlat(end - cursor.x);
            }
        }

        private static RhythmSection DecodeRhythm(char symbol) => symbol switch
        {
            'S' => RhythmSection.SpringRail,
            'F' => RhythmSection.WindDeck,
            'O' => RhythmSection.BoostLoopSlope,
            'W' => RhythmSection.CounterweightFork,
            'M' => RhythmSection.LiftSpring,
            'B' => RhythmSection.CrackedDeck,
            'E' => RhythmSection.BrakeBridge,
            'P' => RhythmSection.PoweredBranch,
            'R' => RhythmSection.RollRail,
            'V' => RhythmSection.VentTransfer,
            'T' => RhythmSection.PatrolRecovery,
            'K' => RhythmSection.Stunt,
            'A' => RhythmSection.WallLaunch,
            'G' => RhythmSection.GrabLoop,
            'Y' => RhythmSection.WindRamp,
            'Z' => RhythmSection.BrakeRoof,
            _ => throw new ArgumentOutOfRangeException(nameof(symbol))
        };

        private static float RhythmWidth(RhythmSection kind) => kind switch
        {
            RhythmSection.GrabLoop => 118f,
            RhythmSection.WindRamp => 104f,
            RhythmSection.BrakeRoof => 126f,
            RhythmSection.Stunt or RhythmSection.VentTransfer => 82f,
            RhythmSection.WallLaunch => 106f,
            RhythmSection.BrakeBridge => 66f,
            RhythmSection.BoostLoopSlope or RhythmSection.LiftSpring => 58f,
            RhythmSection.PoweredBranch or RhythmSection.PatrolRecovery => 58f,
            RhythmSection.WindDeck or RhythmSection.CrackedDeck => 53f,
            _ => 49f
        };

        private void BuildRhythmSection(RhythmSection kind, CampaignStageTuning.Plan plan, int index)
        {
            Vector2 start = cursor;
            float variation = (index % 3 - 1) * 0.2f;
            bool introductory = plan.Difficulty <= 4f;
            switch (kind)
            {
                case RhythmSection.SpringRail:
                    Segment("短跳落在弹簧板上，再试着接高处磨栏。低线可以滑过。", true, new Vector2(19f, 2f), 8f);
                    SpringRoof(start + new Vector2(8f, 0.33f), true, variation);
                    Flat(38f, track: true);
                    Roller(8f, 0.55f);
                    break;
                case RhythmSection.WindDeck:
                    Segment("在风扇前轻跳可以借风摸到高台，屋顶低线仍然连通。", true, new Vector2(23f, 2f), 9f);
                    BuildUpdraft(start + new Vector2(10f, -0.35f), 8.4f, 12f + variation, 0f, 0f);
                    UpperDeck("Exhaust roof bonus landing", start + new Vector2(24f, 1.85f), start + new Vector2(39f, 1.75f));
                    Flat(38f, track: true);
                    ArcSlope(12f, 0.6f);
                    break;
                case RhythmSection.BoostLoopSlope:
                    Segment("保持推蹬，顺加速带进入圆环，出环顺着下坡走。", true, new Vector2(25f, 3.5f));
                    Roller(9f, 0.55f);
                    BoostLoop((introductory ? 2.36f : 2.68f) + variation * 0.2f, false, 15.5f);
                    ArcSlope(15f, -0.85f);
                    break;
                case RhythmSection.CounterweightFork:
                    Segment("踩过配重可抬高坡板接磨栏，低路线可直接通过。", true, new Vector2(21f, 2.6f), 8f);
                    BuildCounterweight(start + new Vector2(8f, 0f), start + new Vector2(17.5f, 0.025f), 5.8f, 7f);
                    Rail("Counterweight choice rail", start + new Vector2(25.7f, 1.55f),
                        start + new Vector2(38f, 1.55f + variation), start.y, applyStageLift: false);
                    Flat(39f, track: true);
                    ArcSlope(8f, 0.48f);
                    break;
                case RhythmSection.LiftSpring:
                    Segment("可以踏上升降台接弹簧。直接从下面滑过也能落稳。", true, new Vector2(19f, 2f), 10f);
                    MovingPlatform(start + new Vector2(11.25f, -0.25f), 5.7f, 0.63f, 6.5f, oneWay: true);
                    SpringRoof(start + new Vector2(20f, 1.2f), false, variation);
                    Flat(42f, track: true);
                    Roller(12f, 0.72f);
                    break;
                case RhythmSection.CrackedDeck:
                    Segment("滑过裂板后越过短缝，前面是整个屋顶的落地缓冲。", true, new Vector2(22f, 1.8f));
                    QuietFlat(11f);
                    CrackedRoofs(introductory ? 3.35f : 4.2f, 22f,
                        new CrackedSpan(11f, introductory ? 3.4f : 4.5f, -0.3f, introductory ? 1.55f : 1.05f));
                    break;
                case RhythmSection.PoweredBranch:
                    Segment("上金杆给闸门供电，或保留低线继续滑行。", true, new Vector2(24f, 3f), 6f);
                    BuildPracticeInterlock();
                    break;
                case RhythmSection.BrakeBridge:
                    Segment("在橙条刹停，看到绿灯再跨上桥，桥后留出整段落地。", true, new Vector2(30f, 1.8f));
                    SwitchBridge(2.6f, 14f, 2.9f, 9f, 20f);
                    break;
                case RhythmSection.RollRail:
                    Segment("沿滚轮带速，上方是可选磨栏。沿低坡也能保持速度。", false, new Vector2(20f, 1.7f), 7f);
                    PlaceKineticStrip(start + Vector2.right * (AddedStreetLineLength + 4f + variation), index % 3 == 2);
                    Rail("Roller service rail", start + new Vector2(17f, 1.05f), start + new Vector2(34f, 1.14f),
                        start.y, applyStageLift: false);
                    Flat(16f, track: true);
                    Roller(22f, 0.68f);
                    break;
                case RhythmSection.VentTransfer:
                    Segment("短坡起跳进风井。风把滑板带过楼缝，先在宽屋顶落稳。", true, new Vector2(26f, 6f));
                    RoundLaunch(12f, 14f);
                    VentRoof(32.5f + variation * 2f, -0.7f, 23f);
                    Rail("Wind landing handrail", cursor + new Vector2(-16f, 1.23f),
                        cursor + new Vector2(-3f, 1.44f), cursor.y, applyStageLift: false);
                    break;
                case RhythmSection.PatrolRecovery:
                    Segment("等检修车向一侧移动，短跳过后再选磨栏或屋面。", false, new Vector2(23f, 1.8f), 16f);
                    PatrolBay(3.5f, introductory ? 7f : 5.9f, 0.3f, 16f);
                    Rail("Patrol exit rail", cursor + new Vector2(-8f, 1f), cursor + new Vector2(9f, 1.2f),
                        cursor.y, applyStageLift: false);
                    Roller(13f, 0.68f);
                    break;
                case RhythmSection.Stunt:
                    Segment("坡顶试做空翻，宽屋顶可以接住普通跳和空翻。", true, new Vector2(30f, 5f));
                    TrickLanding(13f, 10f, 1.8f, 8.6f, 1.95f, 4.7f, 16f);
                    break;
                case RhythmSection.WallLaunch:
                    Segment("推蹬上弧墙，离墙后接前方宽屋面。", true, new Vector2(38f, 4f));
                    WallTransfer(1.8f, 4.5f, 25f, 0.6f, takeoffVelocity: new Vector2(11f, 5.4f));
                    break;
                case RhythmSection.GrabLoop:
                    BuildEndgameSection(EndgameSection.GrabLoop, plan.Demand, 0);
                    break;
                case RhythmSection.WindRamp:
                    BuildEndgameSection(EndgameSection.WindRamp, plan.Demand, 1);
                    break;
                case RhythmSection.BrakeRoof:
                    BuildEndgameSection(EndgameSection.BrakeRoofConnection, plan.Demand, 2);
                    break;
            }
        }

        private void SpringRoof(Vector2 point, bool rail, float variation)
        {
            SpringPlate(point, point + Vector2.right * 8f, new Vector2(11.4f, 7f + variation));
            if (!rail) return;

            Rail("Spring exit rail", point + new Vector2(11.5f, 1.55f), point + new Vector2(26f, 1.25f),
                point.y - 0.4f, applyStageLift: false);
        }
    }
}
