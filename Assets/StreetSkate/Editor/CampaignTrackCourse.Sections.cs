using System;
using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 赛道扩展段的「路段合成器」。
    ///
    /// 旧实现（RhythmRoutes）用 16 种符号把剩余长度切成固定宽度的小块，块内几何做完后
    /// 用 Roller + QuietFlat 把余量补平 —— 于是每一段都退化成「几米断口 + 长平路」。
    /// 现在改为：每个路段先定「进入区 / 核心地形 / 机关 / 运动过程 / 落地区 / 衔接」，
    /// 再让落地区吃掉该段的全部余量。落地区变宽是容错，不是填充。
    ///
    /// 断口宽度不再按关卡序号拍脑袋，而是按玩家实际运动包络取值。包络用 RooftopSkater
    /// 的参数离线复算（g = 9.81 × 2.5 = 24.525，满蓄 11.8 加速度转移 ≤1.4，顶点重力 0.8×，
    /// 下落 1.2×，巡航顶速 14.66 m/s）：
    ///   满蓄跳跃 @14.66 平跳 15.3 m；@12 为 12.4 m；@10 为 10.2 m；短跳 @14.66 只有 9.3 m。
    ///   弧形跳台坡口红跳（助坡抬升 ≤2.3）可到 18.8–20.3 m；只顺坡滚出 8.5 m。
    ///   弹簧 (19.7, 24.8) 平飞 39.6–40.8 m；风扇（12→17.4 m/s，升力 30）50–61 m。
    /// 因此：普通断口取满蓄包络的 56%–88%，弧形跳台取 14.6–18.6 m（必须坡口起跳），
    /// 弹簧取 29.5–35 m，风扇取 38–50 m。任何超过普通包络的断口都必须有机关在场。
    /// </summary>
    internal sealed partial class CampaignTrackCourse
    {
        private enum SectionKind
        {
            ArcBuilding,        // 下坡蓄速 → 大型弧形跳台 → 跨楼
            WindBuilding,       // 短坡进风区 → 风扇跨楼 → 宽落台
            SpringTower,        // 屋脊弹簧 → 高空抛射 → 下层屋顶 / 磨栏
            BoostLoopBowl,      // 大碗池 → 加速带 → 大半径圆环
            GravityLoopDrop,    // 高位落差 → 重力环 → 下坡出环
            RailRelay,          // 两到三段转杆跨越大断口
            RailPractice,
            MovingSpan,         // 移动平台承担跨楼连接
            CrackedRun,         // 连续裂板，读塌陷节奏
            PatrolLane,         // 巡检车预警 + 窄落点
            DuctLaunch,         // 低顶通道出口立刻起跳
            BrakeBridgeLane,    // 刹停开桥的限时窗口
            WallKicker,          // 弧墙弹射跨楼
            CrownedHookLoop,     // 拱形屋面 → 挂钩 → 大环 → 拱形屋面（旧 20 关版本的招牌组合）

            // 以下五种只是「已有机关方法」的编排入口，不是新运行时机关。
            QuickOpener,         // Q：低矮黄栏 + 短坡 + 短跳
            SimpleJump,          // J：RoofJump / GapTo 构成的两三段错层跳跃
            SpringDraft,         // SD：SpringDraftCrossing（弹簧 → 风扇 → 宽落台）
            PracticeInterlock,   // E：BuildPracticeInterlock（磨栏供电）
            PracticeHook,
            WindSpring,
            WindHook,
            SpringHook,
            SpringRail,
            WindRail,
            LiftRail,
            TutorialRoofs,
            DuctLift,
            CrackedWind,
            SoloWind,
            SpringLanding,
            WindLanding
        }

        /// <summary>本关是否使用显式模块编排（02–15）。显式路线禁止一切隐式替换与尾部扩展。</summary>
        private bool explicitRoutePlan;

        /// <summary>单段名义宽度。只用于切分剩余长度，落地区会吃掉全部余量。</summary>
        private static float NominalWidth(SectionKind kind) => kind switch
        {
            SectionKind.CrownedHookLoop => 158f,
            SectionKind.PracticeHook => 68f,
            SectionKind.WallKicker => 92f,
            SectionKind.BoostLoopBowl => 92f,
            SectionKind.BrakeBridgeLane => 84f,
            SectionKind.GravityLoopDrop => 84f,
            SectionKind.SpringTower => 78f,
            SectionKind.CrackedRun => 78f,
            SectionKind.WindBuilding => 74f,
            SectionKind.ArcBuilding => 72f,
            SectionKind.RailRelay => 70f,
            SectionKind.DuctLaunch => 66f,
            SectionKind.PatrolLane => 66f,
            SectionKind.RailPractice => 64f,
            SectionKind.MovingSpan => 64f,
            SectionKind.PracticeInterlock => 58f,
            SectionKind.SpringDraft => 62f,
            SectionKind.SimpleJump => 40f,
            SectionKind.QuickOpener => 34f,
            _ => 60f
        };

        /// <summary>每关的路段环。同一关连续两个路段不会重复，避免成片的同型机关。</summary>
        private static readonly SectionKind[][] SectionRings =
        {
            // 01 教学关：只上看得懂的机关，断口保持在包络 60% 左右。
            new[] { SectionKind.ArcBuilding, SectionKind.CrackedRun, SectionKind.RailRelay,
                    SectionKind.RailPractice, SectionKind.SpringTower },
            // 02 滑板公园：碗池圆环与弧形跨楼交替，机关密度最高、落地区最宽。
            new[] { SectionKind.BoostLoopBowl, SectionKind.ArcBuilding, SectionKind.WindBuilding,
                    SectionKind.SpringTower, SectionKind.RailPractice, SectionKind.MovingSpan },
            // 03 屋顶台阶：连续沟槽 + 风扇跨楼。
            new[] { SectionKind.CrackedRun, SectionKind.WindBuilding, SectionKind.RailRelay,
                    SectionKind.WallKicker, SectionKind.PatrolLane },
            // 04 清晨环线：圆环与弧跳交替，落地区收窄。
            new[] { SectionKind.BoostLoopBowl, SectionKind.ArcBuilding, SectionKind.GravityLoopDrop,
                    SectionKind.SpringTower, SectionKind.MovingSpan },
            // 05 装卸码头：弧墙 + 刹车桥 + 风扇。
            new[] { SectionKind.WallKicker, SectionKind.BrakeBridgeLane, SectionKind.WindBuilding,
                    SectionKind.CrackedRun, SectionKind.ArcBuilding },
            // 06 起重机区：移动吊舱与配重分流。
            new[] { SectionKind.MovingSpan, SectionKind.RailPractice, SectionKind.WallKicker,
                    SectionKind.SpringTower, SectionKind.RailRelay },
            // 07 脚手架：高低线 + 转杆接力。
            new[] { SectionKind.RailRelay, SectionKind.MovingSpan, SectionKind.CrackedRun,
                    SectionKind.ArcBuilding, SectionKind.SpringTower },
            // 08 交接班：裂板为主，机关负责救场。
            new[] { SectionKind.CrackedRun, SectionKind.PatrolLane, SectionKind.MovingSpan,
                    SectionKind.BoostLoopBowl, SectionKind.ArcBuilding },
            // 09 海滨：巡检车 + 高低线。
            new[] { SectionKind.PatrolLane, SectionKind.RailPractice, SectionKind.WallKicker,
                    SectionKind.SpringTower, SectionKind.RailRelay },
            // 10 防波堤：低顶通道与风扇。
            new[] { SectionKind.DuctLaunch, SectionKind.WindBuilding, SectionKind.CrackedRun,
                    SectionKind.PatrolLane, SectionKind.ArcBuilding },
            // 11 集装箱顶：刹车桥密集。
            new[] { SectionKind.BrakeBridgeLane, SectionKind.MovingSpan, SectionKind.WallKicker,
                    SectionKind.GravityLoopDrop, SectionKind.RailRelay },
            // 12 海港环线（呼吸关）：风扇跨楼为主，断口放宽但落点宽容。
            new[] { SectionKind.WindBuilding, SectionKind.ArcBuilding, SectionKind.RailPractice,
                    SectionKind.BoostLoopBowl, SectionKind.SpringTower },
            // 13 琥珀线：通电磨栏与弹簧。
            new[] { SectionKind.SpringTower, SectionKind.RailRelay, SectionKind.PatrolLane,
                    SectionKind.ArcBuilding, SectionKind.BrakeBridgeLane, SectionKind.CrownedHookLoop },
            // 14 落日接力：弹簧接力 + 风扇。
            new[] { SectionKind.SpringTower, SectionKind.WindBuilding, SectionKind.RailPractice,
                    SectionKind.CrackedRun, SectionKind.GravityLoopDrop, SectionKind.CrownedHookLoop },
            // 15 长影：全部机关进入组合，断口逼近包络。
            new[] { SectionKind.GravityLoopDrop, SectionKind.WallKicker, SectionKind.SpringTower,
                    SectionKind.WindBuilding, SectionKind.ArcBuilding, SectionKind.BoostLoopBowl,
                    SectionKind.CrownedHookLoop }
        };

        /// <summary>普通断口宽度：满蓄包络 15.3 m 的 56%–88%。</summary>
        private static float PlainSpan(float difficulty)
        {
            return Mathf.Lerp(8.6f, 13.4f, Mathf.InverseLerp(3f, 9f, difficulty));
        }

        /// <summary>弧形跳台断口：必须贴坡口红跳（包络 18.8–20.3 m），顺坡滚出只有 8.5 m。</summary>
        private static float ArcSpan(float difficulty)
        {
            return Mathf.Lerp(14.6f, 18.6f, Mathf.InverseLerp(3f, 9f, difficulty));
        }

        private static float WindSpan(float difficulty)
        {
            return Mathf.Lerp(38f, 50f, Mathf.InverseLerp(3f, 9f, difficulty));
        }

        private static float SpringSpanFor(float difficulty)
        {
            return Mathf.Lerp(29.5f, 35f, Mathf.InverseLerp(3f, 9f, difficulty));
        }

        private static float BrokenSpan(float difficulty)
        {
            return Mathf.Lerp(7.4f, 10.4f, Mathf.InverseLerp(3f, 9f, difficulty));
        }

        /// <summary>
        /// 圆环可行速度校验：入环门槛 sqrt(6.1·g·R_eff)，加速带目标 sqrt(6.5·g·R_eff)。
        /// 把速度从巡航顶速 14.66 推到目标值所需加速度必须低于脚本上限 22 m/s²。
        /// </summary>
        private void AssertLoopFeasible(float radius, float stripLength, string owner)
        {
            const float loopHullRadius = 0.64f;
            const float entryFactor = 6.1f;
            const float boostFactor = 6.5f;
            const float cruise = 14.66f;
            float effective = radius - loopHullRadius;
            if (effective <= 0.5f)
                throw new InvalidOperationException($"{stageIndex + 1:00} {owner}: radius {radius:F2} leaves no orbit.");

            float entry = Mathf.Sqrt(entryFactor * AirGravity * effective);
            float target = Mathf.Sqrt(boostFactor * AirGravity * effective);
            float needed = stripLength > 0.01f
                ? (target * target - cruise * cruise) / (2f * stripLength)
                : float.PositiveInfinity;
            if (needed > 21.5f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} {owner}: radius {radius:F2} needs {needed:F1} m/s² over {stripLength:F1} m " +
                    $"(entry {entry:F1}, target {target:F1}), above the 22 m/s² boost cap.");
        }

        /// <summary>审计用：记录每个合成路段的起止与类型，便于离线核对关卡结构（不参与烘焙）。</summary>
        internal readonly System.Collections.Generic.List<string> SectionLog =
            new System.Collections.Generic.List<string>();

        /// <summary>审计用：手工路由结束、合成路段开始的位置。</summary>
        internal float AuthoredEndX { get; private set; }
        private bool usedSpringDraftSection;

        private void ExtendChaosRoute(float length, CampaignStageTuning.Plan plan)
        {
            AuthoredEndX = cursor.x;
            // 手工路由到此结束：长平路改造只作用于手工段，合成段有自己完整的路段结构。
            decorateAuthoredFlat = false;
            if (length <= 0f) return;

            SectionKind[] ring = SectionRings[stageIndex];
            int count = Mathf.Max(1, Mathf.RoundToInt(length / AverageNominal(ring)));
            while (count > 1 && length / count < 44f) count--;

            float sum = NominalSum(ring, count);
            while (count > 1 && sum > length)
            {
                count--;
                sum = NominalSum(ring, count);
            }

            // 名义宽度之和与剩余长度之间的差额，按段数平均分给落地区。
            float extra = (length - sum) / count;
            float start = cursor.x;
            for (int index = 0; index < count; index++)
            {
                SectionKind kind = KindAt(ring, index);
                float end = index == count - 1 ? start + length : cursor.x + NominalWidth(kind) + extra;
                float before = cursor.x;
                BuildSection(kind, plan, end, index);
                SectionLog.Add($"{before:0.0}-{end:0.0} {kind}");
                if (cursor.x > end + 0.005f)
                    throw new InvalidOperationException(
                        $"{stageIndex + 1:00} {kind} overran its section by {cursor.x - end:F2} m.");

                float remaining = end - cursor.x;
                if (remaining > 0.02f) CloseSection(remaining);
            }
        }

        /// <summary>
        /// 第 index 个路段的类型。每跑完一轮环就把起点旋转一格，避免「同一串路段原样重复
        /// 两三遍」的模板感（S02/S11/S12 的段数都是环长的两倍以上）。
        /// 内部仍保证相邻两段不同型。
        /// </summary>
        private static SectionKind KindAt(SectionKind[] ring, int index)
        {
            int cycle = index / ring.Length;
            return ring[(index + cycle) % ring.Length];
        }

        private static float NominalSum(SectionKind[] ring, int count)
        {
            float total = 0f;
            for (int i = 0; i < count; i++) total += NominalWidth(KindAt(ring, i));
            return total;
        }

        private static float AverageNominal(SectionKind[] ring)
        {
            float total = 0f;
            foreach (SectionKind kind in ring) total += NominalWidth(kind);
            return total / ring.Length;
        }

        /// <summary>
        /// 落地区余量收口。宽落台优先（容错）；超过 12 m 时给一段缓下坡保住速度，
        /// 不再用「Roller + 平路」把长度摊平。
        /// 显式模块路线仍要求吃掉全部余量，但只是为了让每个模块的边界与预算一致，
        /// 不再是为了命中任何固定关卡总长。
        /// </summary>
        private void CloseSection(float remaining)
        {
            if (remaining <= 0.001f) return;

            if (remaining >= 12f)
            {
                float slope = remaining * 0.42f;
                ArcSlope(slope, -slope * 0.055f);
                QuietFlat(remaining - slope);
                return;
            }

            QuietFlat(remaining);
        }

        private void BuildSection(SectionKind kind, CampaignStageTuning.Plan plan, float end, int index)
        {
            float difficulty = plan.Difficulty;
            // 隐式「弹簧 + 风扇」替换只属于旧的按长度填充路线；显式编排的关卡
            // 必须严格按计划的模块顺序生成，不能被替身打乱。
            if (!explicitRoutePlan && stageIndex is > 0 and < 15 && !usedSpringDraftSection &&
                (kind is SectionKind.WindBuilding or SectionKind.SpringTower) && end - cursor.x >= 60f)
            {
                usedSpringDraftSection = true;
                Segment("短跳踩中弹簧，再顺着金标借风越过楼缝。落稳后继续推板。", true, new Vector2(34f, 6f));
                QuietFlat(12f);
                float gap = Mathf.Lerp(30f, 32f, difficulty / 9f);
                SpringDraftCrossing(gap, end - cursor.x - gap);
                return;
            }

            switch (kind)
            {
                case SectionKind.ArcBuilding: BuildArcBuilding(end, difficulty, index); break;
                case SectionKind.WindBuilding: BuildWindBuilding(end, difficulty); break;
                case SectionKind.SpringTower: BuildSpringTower(end, difficulty); break;
                case SectionKind.BoostLoopBowl: BuildBoostLoopBowl(end, difficulty, index); break;
                case SectionKind.GravityLoopDrop: BuildGravityLoopDrop(end, difficulty, index); break;
                case SectionKind.RailRelay: BuildRailRelaySection(end, difficulty); break;
                case SectionKind.RailPractice: BuildRailPractice(end, difficulty); break;
                case SectionKind.MovingSpan: BuildMovingSpan(end, difficulty); break;
                case SectionKind.CrackedRun: BuildCrackedRun(end, difficulty); break;
                case SectionKind.PatrolLane: BuildPatrolLane(end, difficulty); break;
                case SectionKind.DuctLaunch: BuildDuctLaunch(end, difficulty); break;
                case SectionKind.BrakeBridgeLane: BuildBrakeBridgeLane(end, difficulty); break;
                case SectionKind.WallKicker: BuildWallKicker(end, difficulty); break;
                case SectionKind.CrownedHookLoop: BuildCrownedHookLoop(end, plan, index); break;
                case SectionKind.QuickOpener: BuildQuickOpener(end, difficulty); break;
                case SectionKind.SimpleJump: BuildSimpleJump(end, difficulty); break;
                case SectionKind.SpringDraft: BuildSpringDraft(end, difficulty); break;
                case SectionKind.PracticeInterlock: BuildPracticeInterlockSection(end, difficulty); break;
                case SectionKind.WindSpring: BuildWindSpring(end); break;
                case SectionKind.TutorialRoofs: BuildTutorialRoofs(end, index); break;
                case SectionKind.DuctLift: BuildDuctLift(end, difficulty); break;
                case SectionKind.CrackedWind: BuildCrackedWind(end, difficulty); break;
                case SectionKind.SoloWind: BuildSoloWind(end); break;
                case SectionKind.SpringRail:
                case SectionKind.WindRail:
                case SectionKind.LiftRail:
                case SectionKind.SpringLanding:
                case SectionKind.WindLanding:
                    BuildRailCombination(kind, end);
                    break;
                case SectionKind.PracticeHook:
                case SectionKind.WindHook:
                case SectionKind.SpringHook:
                    BuildPracticeHook(kind, end);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// 旧 20 关版本的招牌组合：拱形屋面起飞 → 挂钩跨楼 → 加速圆环 → 拱形屋面落地。
        /// 直接复用 CampaignTrackCourse.FinalDistrict 里已验证的 BuildEndgameSection(GrabLoop)，
        /// 不复制一套新的机关拼装代码。
        /// </summary>
        private void BuildCrownedHookLoop(float end, CampaignStageTuning.Plan plan, int index)
        {
            float before = cursor.x;
            BuildEndgameSection(EndgameSection.GrabLoop, plan.Demand, index % 3);
            float consumed = cursor.x - before;
            if (consumed > end - before)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} crowned hook loop needs {consumed:F1} m, section only has {end - before:F1} m.");
        }

        /// <summary>进入区：一段下坡蓄速 + 一小段回坡，保证核心地形起点有足够速度。</summary>
        private float SectionRunIn(float budget, bool flat = false)
        {
            float run = Mathf.Clamp(budget * 0.24f, 6f, 15f);
            float dip = run * 0.115f;
            float recovery = dip * 0.55f;
            if (flat)
            {
                QuietFlat(run);
                return recovery - dip;
            }

            ArcSlope(run * 0.6f, -dip);
            ArcSlope(run * 0.4f, recovery);
            return 0f;
        }

        private void BuildArcBuilding(float end, float difficulty, int index)
        {
            float remain = end - cursor.x;
            if (stageIndex is 1 or 2) QuietFlat(6f);
            else SectionRunIn(remain * 0.4f);
            // 助跑已经吃掉一段长度，预算必须按「当前」游标重算，否则落地区会被算成负值。
            float room = end - cursor.x;
            float arcWidth = Mathf.Clamp(room * 0.24f, 11f, 15.5f);
            float span = ArcSpan(difficulty) - (stageIndex == 2 ? 1.6f : 0f);
            if (room - arcWidth - span < 9f)
            {
                // 预算不足时优先保落地区（容错），先缩弧坡再缩断口。
                arcWidth = Mathf.Max(10f, room - span - 9f);
                span = Mathf.Max(9f, room - arcWidth - 9f);
            }

            float arcRise = arcWidth * Mathf.Lerp(0.19f, 0.23f, difficulty / 9f);
            float drop = index % 2 == 0 ? 1.15f : 2.35f;
            Segment("贴着弧坡口起跳，越过楼缝，落稳后再继续推板。", true, new Vector2(24f, 4.5f));
            Crossing landing = ArcLaunch(arcWidth, arcRise, span, drop, end, 8.6f,
                "Rideable deck - Arc building landing", 0.62f);
            if (stageIndex != 1) AddLandingRail(landing, end);
        }

        /// <summary>
        /// 弧形跳台的落地区末端补一根可选磨杆，落地就能接着带速。
        /// 必须用 GapTo 返回的真实落点算余量：ArcLaunch 结束时游标已经在段末，
        /// 旧实现用 cursor 取余量永远是 0，磨栏一次都没生成过。
        /// </summary>
        private void AddLandingRail(Crossing landing, float end)
        {
            float room = end - landing.Landing.x;
            if (room < 7f) return;

            float length = Mathf.Min(9f, room - 3.2f);
            Vector2 start = landing.Landing + new Vector2(1.6f, 0.94f);
            Rail("Arc landing service rail", start, start + Vector2.right * length,
                landing.Landing.y, applyStageLift: false);
        }

        private void BuildWindBuilding(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.7f);
            Segment("在青色风口前抬板，气流把板顶过楼缝，远端斜屋面接住。", true, new Vector2(30f, 9f));
            QuietFlat(6f);
            float room = end - cursor.x;
            float span = Mathf.Clamp(WindSpan(difficulty), 34f, Mathf.Max(34f, room - 14f));
            VentRoof(span, Mathf.Lerp(0f, 2.2f, difficulty / 9f), Mathf.Max(0f, room - span));
        }

        private void BuildSpringTower(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.6f);
            Segment("落到屋脊弹板正中，板面自动发射，落到低一层再接磨栏。", true, new Vector2(30f, 11f));
            QuietFlat(5f);
            const float entry = 8.5f;
            const float plate = 7.2f;
            float span = Mathf.Clamp(SpringSpanFor(difficulty), 24f, end - cursor.x - entry - plate - 12f);
            float runout = end - cursor.x - entry - plate - span;
            float landingY = cursor.y;
            SpringRelay(entry, runout,
                new SpringSpan(plate, span, Mathf.Lerp(0.8f, 2.6f, difficulty / 9f),
                    Mathf.Lerp(19.6f, 20.5f, difficulty / 9f), Mathf.Lerp(24.4f, 25.2f, difficulty / 9f)));
            Vector2 landing = new Vector2(cursor.x - runout, landingY);
            Rail("Spring tower high rail", landing + new Vector2(1.4f, 3.15f),
                landing + new Vector2(Mathf.Min(11f, runout), 2.9f), landing.y - 3.2f, applyStageLift: false);
        }

        private void BuildBoostLoopBowl(float end, float difficulty, int index)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.45f);
            Segment("顺着碗壁下到池底，推板出碗，加速带把速度顶进圆环。", true, new Vector2(34f, -8f));
            // 关键修正：碗池预算必须用助跑之后的游标算。之前用助跑前的 remain，
            // 等于把助跑那段长度重复分配了一次，整段必然超长（S02/S04/S12 各超 8–9 m）。
            float budget = end - cursor.x;
            float radius = LoopRadiusFor(difficulty, index);
            float strip = 16f + (index % 2) * 1.5f;
            float loopCost = strip + 2f + LoopRadius(radius) + 4.7f;
            float bowlBudget = budget - loopCost - 1.2f;
            if (bowlBudget < 26f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} bowl+loop needs {loopCost + 26f:F1} m, section only has {budget:F1} m.");

            // 按预算反推最大可行深度，避免「深度写死 + 预算不足」导致段落超长。
            // 留 0.9 m 余量：深度上限反解出来时两侧弧长恰好等于预算，浮点比较会卡在边界上。
            float extra = stageIndex == 1 ? 0.12f : Mathf.Lerp(0.43f, 0.75f, stageIndex / 19f);
            float depthMax = (bowlBudget - BowlFloorWidth - 0.9f) / (2f * BowlArcFactor) / (1f + extra);
            float depth = Mathf.Clamp(Mathf.Lerp(6.2f, 8.6f, difficulty / 9f), 5.2f, Mathf.Max(5.2f, depthMax));
            float bowlStart = cursor.x;
            BowlWithin(bowlBudget, depth);
            if (stageIndex == 1) stageTwoSteamFreeBowl = (bowlStart, cursor.x);
            RooftopLoopTrack loop = BoostLoop(radius, false, strip);
            if (stageIndex == 0)
                FrameTerrain(loop.Center.x - 13f, loop.Center.x + radius + 5f,
                    loop.Center.y - radius, loop.Center.y + radius + 1.2f, 7.1f, 0.27f);
            if (stageIndex == 1) AddCheckpoint(cursor - Vector2.right * 2f);
            QuietFlat(1f);
        }

        private const float BowlFloorWidth = 5.5f;
        private const float BowlArcFactor = 2.06f;
        private (float start, float end)? stageTwoSteamFreeBowl;

        internal bool SuppressesSteamAt(float x) => stageTwoSteamFreeBowl is { } bowl &&
            x >= RouteX(bowl.start) && x <= RouteX(bowl.end);

        /// <summary>按预算生成碗池：两侧弧长自适应，深度与预算同时成立。</summary>
        private void BowlWithin(float budget, float depth)
        {
            Vector2 entry = cursor;
            float extraDepth = depth * (stageIndex == 1 ? 0.12f : Mathf.Lerp(0.43f, 0.75f, stageIndex / 19f));
            float real = depth + extraDepth;
            float side = (budget - BowlFloorWidth) * 0.5f;
            if (side + 0.002f < real * BowlArcFactor)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} bowl depth {real:F2} needs {real * BowlArcFactor * 2f + BowlFloorWidth:F1} m, budget {budget:F1} m.");

            ArcSlope(side, -real);
            Flat(BowlFloorWidth, track: true);
            ArcSlope(budget - BowlFloorWidth - side, real);
            Plate(cursor - Vector2.right * 0.5f);
            FrameTerrain(entry.x - 12f, cursor.x, entry.y - real, Mathf.Max(entry.y, cursor.y) + 1.4f, 7.55f, 0.23f);
        }

        private float LoopRadiusFor(float difficulty, int index)
        {
            // 同一关里的圆环必须能读出大小差别。这里按「本关已生成的圆环数」交替，
            // 而不是按路段序号：同一关的两个碗池段常常落在同一个奇偶位上，
            // 按序号取会永远给出同一个半径（S02 曾两次都取到 3.5，4.05 一次没用上）。
            int variant = Loops.Count;
            // 02 关按要求落在 3.5–4.05 世界单位；其余关卡按难度分两档，同一关内大小不同。
            if (stageIndex == 1) return 3.5f + (variant % 2) * 0.55f;
            float low = Mathf.Lerp(2.6f, 3.2f, Mathf.InverseLerp(3f, 9f, difficulty));
            float high = Mathf.Lerp(3.1f, 4.4f, Mathf.InverseLerp(3f, 9f, difficulty));
            return variant % 2 == 0 ? high : low;
        }

        private void BuildGravityLoopDrop(float end, float difficulty, int index)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.3f);
            Segment("从高位落差直冲重力环，出环沿背坡走，末端再补一次起跳。", true, new Vector2(40f, 6f));
            float radius = LoopRadiusFor(difficulty, index + 1);
            GravityLoop(radius, false, 0.35f);
            float room = end - cursor.x;
            if (room < 12f) return;

            float span = Mathf.Clamp(PlainSpan(difficulty) * 0.85f, 6.5f, room - 10f);
            Vector2 landing = cursor + new Vector2(span, -0.75f);
            GapTo(landing, end - landing.x, tagHeight: 1.6f, deckName: "Rideable deck - Gravity loop exit");
        }

        private void BuildRailRelaySection(float end, float difficulty)
        {
            float remain = end - cursor.x;
            bool flatApproach = stageIndex == 2;
            float originalLipOffset = SectionRunIn(remain * 0.5f, flat: flatApproach);
            if (flatApproach)
            {
                // The marker is beyond the cable and leaves a short run-up to the first rail.
                const float railRunUp = 5f;
                AddCheckpoint(cursor - Vector2.right * railRunUp, railRunUp);
            }

            Segment("两段转杆接力跨过整条街，杆尾跳到对面屋顶。", true, new Vector2(26f, 3.5f));
            float room = end - cursor.x;
            float gap = Mathf.Clamp(Mathf.Lerp(24f, 33f, difficulty / 9f), 20f, Mathf.Max(20f, room - 14f));
            const float firstRun = 5.4f;
            float firstLength = gap * 0.42f;
            float between = Mathf.Lerp(6.4f, 7.6f, difficulty / 9f);
            float secondStart = firstRun + firstLength + between;
            float secondLength = Mathf.Max(8f, gap - secondStart - 1.5f);
            // Keep the rails and landing at their original heights when the approach is raised.
            RailCrossing(Mathf.Lerp(0.6f, 1.2f, difficulty / 9f) + originalLipOffset, gap, end,
                new RailSpan(firstRun, firstRun + firstLength, 1.05f + originalLipOffset, 0.72f + originalLipOffset),
                new RailSpan(secondStart, secondStart + secondLength, 0.62f + originalLipOffset, 1.35f + originalLipOffset));
        }

        private void BuildRailPractice(float end, float difficulty)
        {
            Segment("短跳上黄杆，杆尾落回连续的屋面。", false, new Vector2(19f, 1.8f));
            Vector2 entry = cursor;
            if (stageIndex == 0) AddCheckpoint(entry + Vector2.right * 3f);
            float high = Mathf.Lerp(0.85f, 1.45f, difficulty / 9f);
            Rail("Practice rail entry", entry + new Vector2(6f, 0.75f),
                entry + new Vector2(17f, 0.7f), entry.y, applyStageLift: false);
            QuietFlat(19f);
            ArcSlope(9f, -0.85f);
            Rail("Practice rail exit", cursor + new Vector2(3f, high),
                cursor + new Vector2(16f, high - 0.12f), cursor.y, applyStageLift: false);
            QuietFlat(18f);
            ArcSlope(end - cursor.x, 0.85f);
        }

        private void BuildMovingSpan(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.45f);
            Segment("平台在楼缝里上下换层，等它靠近落脚高度再过去。", true, new Vector2(26f, 4f));
            float room = end - cursor.x;
            float gap = Mathf.Clamp(PlainSpan(difficulty) + 4.5f, 11f, Mathf.Max(11f, room - 14f));
            Vector2 lip = cursor;
            float width = Mathf.Lerp(6f, 5f, difficulty / 9f);
            Vector2 floor = lip + new Vector2(gap * 0.5f, -Mathf.Lerp(0.9f, 1.6f, difficulty / 9f));
            MovingPlatform(floor, width, Mathf.Lerp(1.4f, 2.1f, difficulty / 9f), 6.4f, 0.35f, true,
                "Crossing lift", Mathf.Lerp(0.5f, 1.1f, difficulty / 9f));
            Vector2 landing = lip + new Vector2(gap, -0.35f);
            GapTo(landing, end - landing.x, tagHeight: 1.5f, deckName: "Rideable deck - Lift landing");
        }

        private void BuildCrackedRun(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.34f);
            Segment("裂板踩上就开始计时，三块之间不能停，最后一块塌前飞上安全屋顶。", true,
                new Vector2(30f, 2.5f));
            const float panels = 7.6f + 7.2f + 7.4f;
            const float gapSlack = 0.35f - 0.2f;
            const float runwayTarget = 9f;
            float budget = end - cursor.x;

            // 三块裂板 + 两个板间断口 + 落地跑道，必须严格等于本段预算。
            // 先按「落地跑道 9 m」反解裂板间距（进场跳与间距联动，进场 ≈ 0.95 倍间距），
            // 再把间距夹进设计区间 [7.4, BrokenSpan]；余量全部给落地跑道。
            float span = (budget - panels - gapSlack - runwayTarget) / 3.95f;
            span = Mathf.Clamp(span, 7.4f, BrokenSpan(difficulty));
            float entry = Mathf.Clamp(span * 0.95f, 6.6f, 9.5f);
            float runway = budget - entry - panels - 3f * span - gapSlack;
            if (runway < 7f)
            {
                // 仍不够就压间距（不低于 6.8 m，短跳包络之内），把跑道保到 7 m。
                span = Mathf.Max(6.8f, (budget - entry - panels - gapSlack - 7f) / 3f);
                runway = budget - entry - panels - 3f * span - gapSlack;
            }

            if (runway < 6.5f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} cracked run needs {entry + panels + 3f * span + gapSlack + 6.5f:F1} m, " +
                    $"section has {budget:F1} m.");

            CrackedRoofs(entry, runway,
                new CrackedSpan(7.6f, span, -0.35f, Mathf.Lerp(0.68f, 0.52f, difficulty / 9f)),
                new CrackedSpan(7.2f, span + 0.35f, 0.55f, Mathf.Lerp(0.62f, 0.48f, difficulty / 9f)),
                new CrackedSpan(7.4f, span - 0.2f, -0.55f, Mathf.Lerp(0.58f, 0.46f, difficulty / 9f)));
        }

        private void BuildPatrolLane(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.42f);
            Segment("巡检车会掉头，等它贴近再抬板越过去，落点就在车后方。", true, new Vector2(22f, 2.2f));
            float travel = Mathf.Lerp(4.6f, 6.4f, difficulty / 9f);
            QuietFlat(8f);
            MaintenanceTrolley(cursor, travel, Mathf.Lerp(8.6f, 4.6f, difficulty / 9f), 0.4f);
            QuietFlat(travel + 7f);
            float room = end - cursor.x;
            float span = Mathf.Clamp(PlainSpan(difficulty) * 0.9f, 7f, Mathf.Max(7f, room - 11f));
            Vector2 landing = cursor + new Vector2(span, -0.55f);
            GapTo(landing, end - landing.x, tagHeight: 1.35f, deckName: "Rideable deck - Patrol exit");
        }

        private void BuildDuctLaunch(float end, float difficulty)
        {
            Segment("压低穿过低顶通道，出管就贴檐起跳，落点在对街屋面。", true, new Vector2(26f, 2f));
            float length = Mathf.Lerp(11f, 9.5f, difficulty / 9f);
            float span = PlainSpan(difficulty);
            float fixedCost = 9f + length + DuctExitRunway;
            float runway = end - cursor.x - fixedCost - span;
            if (runway < 9f)
            {
                length = Mathf.Max(7.5f, length - 1.5f);
                fixedCost = 9f + length + DuctExitRunway;
                span = Mathf.Max(7f, end - cursor.x - fixedCost - 9f);
                runway = 9f;
            }

            DuctExit(length, span, Mathf.Lerp(-0.35f, 0.75f, difficulty / 9f), runway);
        }

        private void BuildBrakeBridgeLane(float end, float difficulty)
        {
            float remain = end - cursor.x;
            SectionRunIn(remain * 0.3f);
            Segment("在橙条刹停等绿灯，桥扣合后一次跨过去，桥后留整段落地。", true, new Vector2(30f, 1.8f));
            float entry = Mathf.Lerp(9.2f, 8.4f, difficulty / 9f);
            float bridge = Mathf.Lerp(16.5f, 18.5f, difficulty / 9f);
            float exit = Mathf.Clamp(PlainSpan(difficulty) - 2.5f, 6.5f, 10.5f);
            float minimum = entry + bridge + exit + 9f;
            if (end - cursor.x < minimum)
            {
                bridge = Mathf.Max(12f, end - cursor.x - entry - exit - 9f);
            }

            QuietFlat(18f);
            BrakeBridgeCrossing(end, entry, bridge, exit, Mathf.Lerp(9.6f, 5.4f, difficulty / 9f));
        }

        private void BuildWallKicker(float end, float difficulty)
        {
            float remain = end - cursor.x;
            Segment("沿助跑坡上弧墙，离墙后直接飞向对面宽屋面。", true, new Vector2(34f, 4.5f));
            // WallTransfer 的实际消耗 = GravityRunIn(爬升 20 + 下坡 25 + 平台 2.6)
            //   + 弧墙 Profile(5.4 × 弧长系数 1.07–1.13)
            //   + 跨越（gap 会在内部再加 Lerp(1.15, 2.05) 的阶段放宽，而 Add(landing) 会推进游标）
            //   + ResumeDeck(width)。三项都必须计入 fixedCost，否则整段必然超出（S03/S05/S06/S09/S11/S15）。
            float arcScale = Mathf.Lerp(1.07f, 1.13f, stageIndex / 19f);
            float gapExtra = Mathf.Lerp(1.15f, 2.05f, stageIndex / 19f);
            float fixedCost = 47.6f + 5.4f * arcScale + gapExtra + 0.45f;
            float span = Mathf.Lerp(6.5f, 10.5f, difficulty / 9f);
            span = Mathf.Clamp(span, 5.5f, Mathf.Max(5.5f, remain - fixedCost - 9.6f));
            float width = remain - fixedCost - span;
            if (width < 9f)
            {
                // 落地区优先：压断口到 5.5 m（弧墙起跳仍远高于普通断口），把着陆屋面保到 9 m。
                span = 5.5f;
                width = remain - fixedCost - span;
            }

            if (width < 8.5f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} wall kicker needs {fixedCost + span + 8.5f:F1} m, section has {remain:F1} m.");

            WallTransfer(Mathf.Lerp(1.7f, 2.4f, difficulty / 9f), span, width, 0.6f, 0f,
                Mathf.Lerp(0.6f, 1.1f, difficulty / 9f), 20f, 0f, new Vector2(11f, 5.4f));
        }
    }
}
