using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private static readonly SectionKind[][] RoutePlans =
        {
            // 01
            new[] { SectionKind.QuickOpener, SectionKind.TutorialRoofs, SectionKind.RailPractice,
                    SectionKind.BoostLoopBowl, SectionKind.TutorialRoofs, SectionKind.PracticeHook,
                    SectionKind.RailPractice, SectionKind.TutorialRoofs },
            // 02
            new[] { SectionKind.QuickOpener, SectionKind.SpringDraft, SectionKind.LiftRail,
                    SectionKind.BoostLoopBowl, SectionKind.ArcBuilding, SectionKind.SpringRail,
                    SectionKind.RailPractice, SectionKind.MovingSpan, SectionKind.SoloWind,
                    SectionKind.DuctLift, SectionKind.PatrolLane, SectionKind.WindLanding,
                    SectionKind.RailRelay },
            // 03
            new[] { SectionKind.SimpleJump, SectionKind.PracticeHook, SectionKind.ArcBuilding,
                    SectionKind.SpringLanding, SectionKind.CrackedWind, SectionKind.RailRelay,
                    SectionKind.WindSpring, SectionKind.WindRail, SectionKind.MovingSpan,
                    SectionKind.PatrolLane, SectionKind.RailPractice, SectionKind.LiftRail,
                    SectionKind.DuctLaunch },
            // 04
            new[] { SectionKind.QuickOpener, SectionKind.WindHook, SectionKind.BoostLoopBowl,
                    SectionKind.ArcBuilding, SectionKind.LiftRail, SectionKind.PatrolLane,
                    SectionKind.GravityLoopDrop, SectionKind.SpringTower, SectionKind.DuctLift,
                    SectionKind.MovingSpan, SectionKind.SpringRail, SectionKind.RailRelay },
            // 05
            new[] { SectionKind.PatrolLane, SectionKind.LiftRail, SectionKind.MovingSpan,
                    SectionKind.BrakeBridgeLane, SectionKind.ArcBuilding, SectionKind.WindRail,
                    SectionKind.SpringDraft, SectionKind.CrackedWind, SectionKind.DuctLaunch,
                    SectionKind.SpringRail, SectionKind.RailPractice, SectionKind.RailRelay,
                    SectionKind.LiftRail, SectionKind.SpringHook },
            // 06
            new[] { SectionKind.MovingSpan, SectionKind.RailPractice, SectionKind.SpringRail,
                    SectionKind.RailRelay, SectionKind.WindHook, SectionKind.WallKicker,
                    SectionKind.PatrolLane, SectionKind.LiftRail, SectionKind.WindSpring,
                    SectionKind.DuctLift, SectionKind.WindRail, SectionKind.BrakeBridgeLane,
                    SectionKind.SpringRail, SectionKind.ArcBuilding },
            // 07
            new[] { SectionKind.RailPractice, SectionKind.WindRail, SectionKind.RailRelay,
                    SectionKind.MovingSpan, SectionKind.PracticeInterlock, SectionKind.SpringHook,
                    SectionKind.SpringDraft, SectionKind.LiftRail, SectionKind.CrackedWind,
                    SectionKind.PatrolLane, SectionKind.SpringRail, SectionKind.GravityLoopDrop,
                    SectionKind.DuctLaunch },
            // 08
            new[] { SectionKind.CrackedRun, SectionKind.LiftRail, SectionKind.PatrolLane,
                    SectionKind.SimpleJump, SectionKind.MovingSpan, SectionKind.BoostLoopBowl,
                    SectionKind.DuctLaunch, SectionKind.WindSpring, SectionKind.RailPractice,
                    SectionKind.BrakeBridgeLane, SectionKind.SpringRail, SectionKind.WindHook,
                    SectionKind.RailRelay },
            // 09
            new[] { SectionKind.PatrolLane, SectionKind.WallKicker, SectionKind.WindRail,
                    SectionKind.RailPractice, SectionKind.RailRelay, SectionKind.SpringDraft,
                    SectionKind.SpringRail, SectionKind.WindHook, SectionKind.MovingSpan,
                    SectionKind.LiftRail, SectionKind.GravityLoopDrop, SectionKind.ArcBuilding,
                    SectionKind.WindRail, SectionKind.CrackedRun, SectionKind.DuctLift },
            // 10
            new[] { SectionKind.DuctLaunch, SectionKind.WindRail, SectionKind.WindSpring,
                    SectionKind.PatrolLane, SectionKind.LiftRail, SectionKind.ArcBuilding,
                    SectionKind.SpringHook, SectionKind.SpringRail, SectionKind.RailPractice,
                    SectionKind.RailRelay, SectionKind.WindRail, SectionKind.BrakeBridgeLane,
                    SectionKind.CrackedWind, SectionKind.LiftRail, SectionKind.GravityLoopDrop },
            // 11
            new[] { SectionKind.BrakeBridgeLane, SectionKind.MovingSpan, SectionKind.SpringRail,
                    SectionKind.WallKicker, SectionKind.RailRelay, SectionKind.CrackedRun,
                    SectionKind.SpringDraft, SectionKind.PracticeInterlock, SectionKind.PatrolLane,
                    SectionKind.WindHook, SectionKind.LiftRail, SectionKind.GravityLoopDrop,
                    SectionKind.DuctLift, SectionKind.ArcBuilding },
            // 12
            new[] { SectionKind.BoostLoopBowl, SectionKind.WindSpring, SectionKind.SpringRail,
                    SectionKind.ArcBuilding, SectionKind.SpringHook, SectionKind.WindRail,
                    SectionKind.RailPractice, SectionKind.RailRelay, SectionKind.LiftRail,
                    SectionKind.MovingSpan, SectionKind.PatrolLane, SectionKind.GravityLoopDrop,
                    SectionKind.WindRail, SectionKind.SimpleJump },
            // 13
            new[] { SectionKind.PracticeInterlock, SectionKind.RailRelay, SectionKind.LiftRail,
                    SectionKind.SpringTower, SectionKind.CrackedWind, SectionKind.WindRail,
                    SectionKind.PatrolLane, SectionKind.WindHook, SectionKind.BrakeBridgeLane,
                    SectionKind.SpringRail, SectionKind.SpringDraft, SectionKind.RailPractice,
                    SectionKind.LiftRail, SectionKind.GravityLoopDrop, SectionKind.DuctLaunch },
            // 14
            new[] { SectionKind.ArcBuilding, SectionKind.SpringDraft, SectionKind.RailRelay,
                    SectionKind.WindSpring, SectionKind.RailPractice, SectionKind.LiftRail,
                    SectionKind.CrackedRun, SectionKind.MovingSpan, SectionKind.SpringHook,
                    SectionKind.GravityLoopDrop, SectionKind.PracticeInterlock, SectionKind.PatrolLane,
                    SectionKind.SpringRail, SectionKind.WallKicker },
            // 15
            new[] { SectionKind.QuickOpener, SectionKind.GravityLoopDrop, SectionKind.WallKicker,
                    SectionKind.SpringDraft, SectionKind.SpringRail, SectionKind.RailRelay,
                    SectionKind.CrackedWind, SectionKind.PatrolLane, SectionKind.DuctLift,
                    SectionKind.BrakeBridgeLane, SectionKind.MovingSpan, SectionKind.PracticeInterlock,
                    SectionKind.RailPractice, SectionKind.WindHook, SectionKind.BoostLoopBowl,
                    SectionKind.WindRail, SectionKind.ArcBuilding }
        };

        // 上一版预制体的终点坐标减去出生点。组合段在这个距离内分配，保留每关的赛道总长。
        internal static readonly float[] PlannedSpans =
        {
            500f, 683.03335f, 668.36666f, 676.78335f, 753.03335f,
            761.03335f, 731.7f, 757.1f, 834.3666f, 848.36666f,
            843.03335f, 752.36666f, 893.725f, 837.03335f, 1015.7f
        };

        private static bool UsesFlexibleBudget(SectionKind kind) =>
            kind is SectionKind.TutorialRoofs or SectionKind.SpringRail or SectionKind.WindRail or SectionKind.LiftRail
                or SectionKind.SpringLanding or SectionKind.WindLanding;

        private float FlexibleSectionBudget(SectionKind[] sequence, float difficulty, float spawnX, float finishTail)
        {
            float freeLength = spawnX + PlannedSpans[stageIndex] - cursor.x - finishTail - streetLines.PlannedLength;
            int sections = 0;
            foreach (SectionKind kind in sequence)
            {
                if (UsesFlexibleBudget(kind)) sections++;
                else freeLength -= SectionBudget(kind, difficulty);
            }

            float budget = freeLength / sections;
            float minimum = stageIndex == 0 ? 59f : 35f;
            float maximum = stageIndex == 0 ? 105f : 54f;
            if (sections == 0 || budget < minimum || budget > maximum)
                throw new InvalidOperationException($"Stage {stageIndex + 1:00} has an invalid flexible section length ({budget:0.0} m each).");
            return budget;
        }

        /// <summary>模块真实核心区间（已含挂钩插入段），供预警长间隔判断「是否缺乏有效玩法」。</summary>
        private readonly List<(float from, float to)> gameplayWindows = new List<(float from, float to)>();
        internal IReadOnlyList<(float from, float to)> GameplayWindows => gameplayWindows;

        private readonly List<string> moduleKinds = new List<string>();
        internal IReadOnlyList<string> ModuleKinds => moduleKinds;

        /// <summary>显式路线入口：按计划的模块顺序逐个生成，中间不补长度、不重复环。</summary>
        private void BuildPlannedRoute(float spawnX, float finishTail)
        {
            CampaignStageTuning.Plan plan = CampaignStageTuning.For(stageIndex + 1);
            SectionKind[] sequence = RoutePlans[stageIndex];
            explicitRoutePlan = true;
            decorateAuthoredFlat = false;
            float flexibleBudget = FlexibleSectionBudget(sequence, plan.Difficulty, spawnX, finishTail);

            for (int index = 0; index < sequence.Length; index++)
            {
                SectionKind kind = sequence[index];
                float startX = cursor.x;
                float budget = UsesFlexibleBudget(kind) ? flexibleBudget : SectionBudget(kind, plan.Difficulty);
                float end = startX + budget;

                BuildSection(kind, plan, end, index);

                if (cursor.x > end + 0.02f)
                    throw new InvalidOperationException(
                        $"{stageIndex + 1:00} module {index + 1:00} {kind} overran by {cursor.x - end:F2} m.");

                float remaining = end - cursor.x;
                if (remaining > 0.02f) CloseSection(remaining);

                float consumed = cursor.x - startX;
                bool validLength = !float.IsNaN(consumed) && !float.IsInfinity(consumed);
                if (consumed <= 0f || !validLength)
                    throw new InvalidOperationException($"{stageIndex + 1:00} module {index + 1:00} {kind} has no length.");
                if (float.IsNaN(cursor.y) || float.IsInfinity(cursor.y))
                    throw new InvalidOperationException($"{stageIndex + 1:00} module {index + 1:00} {kind} has an invalid exit height.");

                SectionLog.Add($"M{index + 1:00} {kind} {startX:0.0}-{cursor.x:0.0} ({consumed:0.0}m)");
                moduleKinds.Add(kind.ToString());

                // 有效玩法窗口：扣除首尾必要助跑 / 落地区后的模块核心。
                float coreStart = startX + Mathf.Min(5f, consumed * 0.10f);
                float coreEnd = cursor.x - Mathf.Min(6f, consumed * 0.12f);
                if (coreEnd > coreStart && kind is not (SectionKind.PracticeHook or SectionKind.WindHook or SectionKind.SpringHook))
                    gameplayWindows.Add((coreStart, coreEnd));
            }

            AuthoredEndX = cursor.x;
        }

        /// <summary>
        /// 按各 BuildXxx 实现的真实最小几何需求给出长度预算（不是旧 NominalWidth 的拍脑袋值）。
        /// 依据：
        ///  - ArcBuilding: 助跑 6 + 弧坡 ≥11 + 断口 ArcSpan + 落地区 ≈13。
        ///  - WindBuilding: 助跑 + 6 进风 + 断口 WindSpan + 落地区 ≈14。
        ///  - SpringTower: 助跑 + 5 + entry 8.5 + plate 7.2 + 断口 SpringSpanFor + 落地跑道 12（避免 Clamp 上下限倒置）。
        ///  - BoostLoopBowl: 助跑 + 碗池 ≥26 + 加速带 strip + 圆环 radius + 4.7。
        ///  - GravityLoopDrop: 助跑 + GravityRunIn(20+25+1.6) + 圆环落台 + 出口断口 + 落地区。
        ///  - BrakeBridgeLane: 助跑 + 18 准备 + entry + bridge + exit + 落地（18 米准备段必须计入）。
        ///  - WallKicker: 47.6 重力助跑 + 弧墙 + gapExtra + 断口 + 落地区 ≥9。
        ///  - CrackedRun: 三块裂板 22.2 + 三段间距 + 进场跳 + 落地跑道 ≥7。
        ///  - DuctLaunch: 9 + 管道长度 + DuctExitRunway 9.5 + 出口断口 + 站立跑道。
        /// 预算刻意让落地区保持在 10–16 m，不产生「几十米空滑」。
        /// </summary>
        private static float SectionBudget(SectionKind kind, float difficulty) => kind switch
        {
            SectionKind.ArcBuilding => 30f + ArcSpan(difficulty),
            SectionKind.WindBuilding => 32f + WindSpan(difficulty),
            SectionKind.SpringTower => 44f + SpringSpanFor(difficulty),
            SectionKind.SpringDraft => 56f,
            SectionKind.BoostLoopBowl => 80f,
            SectionKind.GravityLoopDrop => 84f,
            SectionKind.RailRelay => 50f,
            SectionKind.RailPractice => 58f,
            SectionKind.MovingSpan => 34f,
            SectionKind.CrackedRun => 70f,
            SectionKind.PatrolLane => 52f,
            SectionKind.DuctLaunch => 50f,
            SectionKind.DuctLift => 54f,
            SectionKind.CrackedWind => 70f,
            SectionKind.BrakeBridgeLane => 77f,
            SectionKind.WallKicker => 78f,
            SectionKind.CrownedHookLoop => 158f,
            SectionKind.PracticeHook or SectionKind.WindHook or SectionKind.SpringHook => 8f,
            SectionKind.WindSpring => 66f,
            SectionKind.SoloWind => 62f,
            SectionKind.PracticeInterlock => 54f,
            SectionKind.SimpleJump => 40f,
            SectionKind.QuickOpener => 34f,
            _ => 60f
        };

        /// <summary>Q：低矮黄栏 + 短坡 + 一次宽容短跳。复用 RailSchoolBarrier / RoofJump。</summary>
        private void BuildQuickOpener(float end, float difficulty)
        {
            Segment("先越过矮黄栏，顺短坡带速，再跨一个宽容的短断口。", true, new Vector2(16f, 2.6f));
            float span = Mathf.Lerp(7.8f, 9.2f, difficulty / 9f);
            QuietFlat(4f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.84f, 0.48f);
            QuietFlat(7f);
            ArcSlope(5f, -0.6f);
            float runway = end - cursor.x - span;
            if (runway < 6f) throw new InvalidOperationException($"{stageIndex + 1:00} quick opener needs more room.");
            RoofJump(span, -0.35f, runway, charged: false);
            CloseSection(Mathf.Max(0f, end - cursor.x));
        }

        /// <summary>J：两处不同高度的屋顶短跳，落点宽、起跳不要求满蓄。</summary>
        private void BuildSimpleJump(float end, float difficulty)
        {
            Segment("两处不同高度的屋顶，连续短跳后落在宽屋面上。", true, new Vector2(20f, 3f));
            float budget = end - cursor.x;
            float span = Mathf.Clamp(PlainSpan(difficulty) * 0.82f, 8f, 10.5f);
            float runway = (budget - 2f * span) * 0.5f;
            if (runway < 6f)
            {
                span = Mathf.Max(5.4f, (budget - 12f) * 0.5f);
                runway = (budget - 2f * span) * 0.5f;
            }
            if (runway < 6f) throw new InvalidOperationException($"{stageIndex + 1:00} simple jump needs more room.");
            RoofJump(span, 0.65f, runway, charged: false);
            RoofJump(span, -0.9f, runway, charged: false);
            CloseSection(Mathf.Max(0f, end - cursor.x));
        }

        /// <summary>SD：复用 FinalDistrict.SpringDraftCrossing（弹簧出射 → 风扇 → 宽落台）。</summary>
        private void BuildSpringDraft(float end, float difficulty)
        {
            Segment("短跳踩中弹簧，顺着金标借风越过整条楼缝，远端宽屋面接住。", true, new Vector2(34f, 7f));
            QuietFlat(9f);
            float gap = Mathf.Lerp(30f, 32f, difficulty / 9f);
            float runway = end - cursor.x - gap;
            if (runway < 10f) throw new InvalidOperationException($"{stageIndex + 1:00} spring draft needs a wider landing.");
            SpringDraftCrossing(gap, runway);
            CloseSection(Mathf.Max(0f, end - cursor.x));
        }

        /// <summary>E：复用 FinalDistrict.BuildPracticeInterlock（磨栏供电 + 闸门）。</summary>
        private void BuildPracticeInterlockSection(float end, float difficulty)
        {
            Segment("先磨上供电杆，接触够时间闸门才抬起，杆尾落回主路。", true, new Vector2(22f, 3.4f));
            BuildPracticeInterlock();
            CloseSection(Mathf.Max(0f, end - cursor.x));
        }

        private void BuildWindSpring(float end)
        {
            Segment("在屋檐起跳，借风落到街心的弹板，再弹向远端屋顶。", true, new Vector2(27f, 4f));
            ArcSlope(8f, -0.7f);

            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(42f, -1.2f);
            Vector2 plate = lip + new Vector2(23.8f, -0.6f);
            Vector2 plateEnd = plate + Vector2.right * 12.7f;
            BuildUpdraft(lip + new Vector2(0.65f, -1.45f), 8.5f, 26f, 0f, 0f, height: 13f);
            SpringPlate(plate, plateEnd, new Vector2(19.4f, 13.4f));
            AddCrossingTags(lip, (plate + plateEnd) * 0.5f, 4.7f);
            Tags.Add((plate + plateEnd) * 0.5f + Vector2.up * 0.65f);
            Tags.Add(landing + new Vector2(3f, 0.65f));
            FrameTerrain(lip.x - 8f, landing.x + 8f, landing.y - 2f, lip.y + 10f, 9.5f, 0.26f);
            GapTo(landing, end - landing.x, addTagArc: false, deckName: "Rideable deck - Wind spring landing");
        }

        private void BuildTutorialRoofs(float end, int index)
        {
            Segment("留意屋檐和下一栋楼的高度，落稳后再准备下一跳。", false, new Vector2(21f, 2f));
            AddCheckpoint(cursor - Vector2.right * 4f);
            const int crossings = 2;
            float gap = 8.7f + index % 3 * 0.6f;
            float runway = (end - cursor.x - crossings * gap) / crossings;
            for (int hop = 0; hop < crossings; hop++)
            {
                float rise = (hop + index) % 2 == 0 ? -0.6f : 0.55f;
                RoofJump(gap, rise, runway, slope: (hop + index) % 3 == 0 ? 1.45f : -0.85f);
            }
        }

        private void BuildRailCombination(SectionKind kind, float end)
        {
            string cue = kind switch
            {
                SectionKind.SpringRail => "短跳落上楼缝前半段的弹板，借弹力接远端黄杆。",
                SectionKind.SpringLanding => "落到弹板前段，借弹力直接飞上对面宽屋顶。",
                SectionKind.WindRail => "在屋檐起跳借风，顺金标飞向远端黄杆，杆尾回屋顶。",
                SectionKind.WindLanding => "贴近屋檐起跳借风，落到对面宽屋顶。",
                _ => "先落在楼缝里的升降台，从平台再起跳接远端黄杆。"
            };
            Segment(cue, true, new Vector2(22f, 3f));
            ArcSlope(5f, -0.65f);
            QuietFlat(2f);

            Vector2 lip = cursor;
            float room = end - lip.x;
            float maximumGap = kind == SectionKind.SpringLanding ? 22f : kind == SectionKind.WindRail ? 29f : 27f;
            float gap = Mathf.Clamp(room - 10f, 18f, maximumGap);
            Vector2 landing = lip + new Vector2(gap, -1.35f);
            Vector2 firstCatch;
            float markerHeight;
            switch (kind)
            {
                case SectionKind.SpringRail:
                case SectionKind.SpringLanding:
                    Vector2 plate = lip + new Vector2(3.2f, -0.45f);
                    Vector2 launch = kind == SectionKind.SpringLanding ? new Vector2(18f, 14.2f) :
                        new Vector2(Mathf.Max(15f, gap * 0.62f), 13f);
                    SpringPlate(plate, plate + Vector2.right * 7f, launch);
                    firstCatch = plate + Vector2.right * 2.5f;
                    markerHeight = 1.25f;
                    break;
                case SectionKind.WindRail:
                case SectionKind.WindLanding:
                    BuildUpdraft(lip + new Vector2(0.65f, -1.45f), 8.5f, 26f, 0f, 0f, height: 13f);
                    firstCatch = landing + new Vector2(kind == SectionKind.WindLanding ? 0.5f : -3.5f, 1f);
                    markerHeight = 4.5f;
                    break;
                default:
                    Vector2 dock = lip + new Vector2(8.3f, -1.45f);
                    MovingPlatform(dock, 6.8f, 1.6f, 6.4f, 0.25f, true, "Crossing lift");
                    firstCatch = dock + Vector2.up * 0.7f;
                    markerHeight = 1.2f;
                    break;
            }

            float railLead = kind == SectionKind.SpringRail ? 6f : 4.8f;
            Vector2 railStart = landing + new Vector2(-railLead, 1.05f);
            Vector2 railEnd = landing + new Vector2(5.8f, 0.55f);
            if (kind is not (SectionKind.SpringLanding or SectionKind.WindLanding))
                Rail("Combination landing rail", railStart, railEnd, landing.y, applyStageLift: false, rooftopPosts: false);
            AddCrossingTags(lip, firstCatch, markerHeight);
            if (kind is not (SectionKind.WindRail or SectionKind.WindLanding))
                Tags.Add(Vector2.Lerp(firstCatch, kind == SectionKind.SpringLanding ? landing : railStart, 0.55f) + Vector2.up * 2f);
            FrameTerrain(lip.x - 7f, landing.x + 7f, landing.y - 2f, lip.y + 8f, 9f, 0.25f);
            float runway = Mathf.Min(12f, end - landing.x);
            GapTo(landing, runway, addTagArc: false, deckName: "Rideable deck - Combination landing");

            float exit = end - cursor.x;
            if (exit >= 4f) ArcSlope(exit, 0.55f);
            else QuietFlat(exit);
        }

        private void BuildSoloWind(float end)
        {
            Segment("屋檐前蓄力起跳，顺风跨街，直接落在低一点的宽屋顶。", true, new Vector2(27f, 7f));
            QuietFlat(10f);
            WindCrossing(end, 33.5f, 1.15f, 0f, 0f);
        }

        private void BuildDuctLift(float end, float difficulty)
        {
            Segment("蹲着滑出低顶管道，站起后跳向升降台，再跨最后一段楼缝。", true, new Vector2(29f, 2f));
            ArcSlope(6f, -0.65f);
            QuietFlat(3f);
            float ductLength = Mathf.Lerp(9f, 8f, difficulty / 9f);
            CrouchDuct(cursor, ductLength);
            QuietFlat(ductLength + DuctExitRunway);

            Vector2 lip = cursor;
            Vector2 dock = lip + new Vector2(9.2f, -1.55f);
            Vector2 landing = lip + new Vector2(20f, -0.85f);
            MovingPlatform(dock, 6.6f, 1.5f, 6.4f, 0.35f, true, "Crossing lift");
            AddCrossingTags(lip, dock + Vector2.up * 0.65f, 1.35f);
            Tags.Add(Vector2.Lerp(dock, landing, 0.55f) + Vector2.up * 1.8f);
            GapTo(landing, end - landing.x, addTagArc: false, deckName: "Rideable deck - Duct lift landing");
        }

        private void BuildCrackedWind(float end, float difficulty)
        {
            Segment("短跳踏上裂板，板尾蓄力起跳借风，越过后半段楼缝。", true, new Vector2(25f, 3f));
            ArcSlope(6f, -0.65f);
            const float entryGap = 8.5f;
            const float plateWidth = 11.5f;
            float lastGap = Mathf.Lerp(30.5f, 33f, difficulty / 9f);
            Vector2 plateEnd = cursor + new Vector2(entryGap + plateWidth, -0.45f);
            BuildUpdraft(plateEnd + new Vector2(0.6f, -1.35f), 9.5f, 29f, 0f, 0f, height: 13f);
            float runway = end - plateEnd.x - lastGap;
            CrackedRoofs(entryGap, runway, new CrackedSpan(plateWidth, lastGap, -0.85f, 0.95f, exitArc: 4.7f));
        }

        private void BuildPracticeHook(SectionKind kind, float end)
        {
            string cue = kind switch
            {
                SectionKind.WindHook => "起跳进入风口，靠近挂点再次按住跳跃，亮绿后松开。",
                SectionKind.SpringHook => "落上弹板后，靠近挂点再次按住跳跃，亮绿后松开。",
                _ => "在屋檐前起跳，靠近挂点再次按住跳跃，亮绿后松开。"
            };
            Segment(cue, true, new Vector2(28f, 5f), checkpoint: false);
            ArcSlope(6f, -0.55f);
            float priorOffset = AddedStreetLineLength;
            RooftopStreetLineCrossing anchor = HookCrossing(lip =>
            {
                Vector2 localLip = lip - Vector2.right * priorOffset;
                if (kind == SectionKind.WindHook)
                {
                    BuildUpdraft(localLip + new Vector2(-2.5f, -1.5f), 7.5f, 24f, 0f, 0f, height: 8f);
                }
                else if (kind == SectionKind.SpringHook)
                {
                    Vector2 plate = localLip + new Vector2(-7.2f, 0.65f);
                    SpringPlate(plate, plate + Vector2.right * 5.5f, new Vector2(15f, 11.5f));
                }
            });

            if (kind != SectionKind.PracticeHook)
            {
                var data = new SerializedObject(anchor);
                data.FindProperty("approachGuide").stringValue = cue;
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            float lead = kind == SectionKind.SpringHook ? 8f : 6f;
            streetLineGameplayWindows.Add((anchor.Takeoff.x - lead, anchor.Landing.x + 5f));
            ArcSlope(end - cursor.x, 0.25f);
        }
    }
}
