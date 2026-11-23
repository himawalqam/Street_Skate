using System;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private enum EndgameSection
        {
            SpringBreakaway, GrabLoop, WindRamp, PatrolDuct, PoweredHoists, BrakeStamp,
            StuntWall, GravityVent, SpringsToRails, MovingCargo, BreakawayBridge, DuctStunt
        }

        private static readonly float[] LoopRadii = { 2.48f, 3.16f, 2.77f, 3.48f, 2.62f, 3.32f };

        private static readonly EndgameSection[][] EndgameRoutes =
        {
            // Each row is an authored route. A section joins two or more mechanics on the main line.
            new[]
            {
                EndgameSection.SpringBreakaway, EndgameSection.GrabLoop, EndgameSection.WindRamp, EndgameSection.PatrolDuct,
                EndgameSection.PoweredHoists, EndgameSection.BrakeStamp, EndgameSection.StuntWall, EndgameSection.SpringsToRails,
                EndgameSection.MovingCargo, EndgameSection.BreakawayBridge, EndgameSection.GravityVent, EndgameSection.DuctStunt,
                EndgameSection.SpringBreakaway, EndgameSection.WindRamp, EndgameSection.GrabLoop, EndgameSection.MovingCargo,
                EndgameSection.PoweredHoists, EndgameSection.StuntWall, EndgameSection.BrakeStamp, EndgameSection.SpringsToRails,
                EndgameSection.PatrolDuct, EndgameSection.GravityVent, EndgameSection.BreakawayBridge, EndgameSection.WindRamp,
                EndgameSection.SpringsToRails, EndgameSection.MovingCargo, EndgameSection.DuctStunt, EndgameSection.GrabLoop,
                EndgameSection.PoweredHoists, EndgameSection.SpringBreakaway, EndgameSection.StuntWall, EndgameSection.GravityVent
            },
            new[]
            {
                EndgameSection.WindRamp, EndgameSection.GrabLoop, EndgameSection.PoweredHoists, EndgameSection.PatrolDuct,
                EndgameSection.BreakawayBridge, EndgameSection.SpringsToRails, EndgameSection.GravityVent, EndgameSection.BrakeStamp,
                EndgameSection.StuntWall, EndgameSection.MovingCargo, EndgameSection.SpringBreakaway, EndgameSection.DuctStunt,
                EndgameSection.GrabLoop, EndgameSection.GravityVent, EndgameSection.PoweredHoists, EndgameSection.WindRamp,
                EndgameSection.PatrolDuct, EndgameSection.StuntWall, EndgameSection.BreakawayBridge, EndgameSection.MovingCargo,
                EndgameSection.BrakeStamp, EndgameSection.SpringBreakaway, EndgameSection.GrabLoop, EndgameSection.SpringsToRails,
                EndgameSection.WindRamp, EndgameSection.DuctStunt, EndgameSection.MovingCargo, EndgameSection.PoweredHoists,
                EndgameSection.SpringBreakaway, EndgameSection.StuntWall, EndgameSection.GravityVent, EndgameSection.GrabLoop
            },
            new[]
            {
                EndgameSection.MovingCargo, EndgameSection.PatrolDuct, EndgameSection.SpringsToRails, EndgameSection.BrakeStamp,
                EndgameSection.GrabLoop, EndgameSection.BreakawayBridge, EndgameSection.WindRamp, EndgameSection.PoweredHoists,
                EndgameSection.StuntWall, EndgameSection.GravityVent, EndgameSection.SpringBreakaway, EndgameSection.DuctStunt,
                EndgameSection.MovingCargo, EndgameSection.SpringsToRails, EndgameSection.GrabLoop, EndgameSection.BrakeStamp,
                EndgameSection.PatrolDuct, EndgameSection.PoweredHoists, EndgameSection.WindRamp, EndgameSection.BreakawayBridge,
                EndgameSection.GravityVent, EndgameSection.StuntWall, EndgameSection.MovingCargo, EndgameSection.SpringBreakaway,
                EndgameSection.DuctStunt, EndgameSection.GrabLoop, EndgameSection.SpringsToRails, EndgameSection.WindRamp,
                EndgameSection.BrakeStamp, EndgameSection.PoweredHoists, EndgameSection.BreakawayBridge, EndgameSection.StuntWall
            },
            new[]
            {
                EndgameSection.GravityVent, EndgameSection.GrabLoop, EndgameSection.StuntWall, EndgameSection.SpringsToRails,
                EndgameSection.WindRamp, EndgameSection.BreakawayBridge, EndgameSection.BrakeStamp, EndgameSection.PoweredHoists,
                EndgameSection.PatrolDuct, EndgameSection.SpringBreakaway, EndgameSection.DuctStunt, EndgameSection.MovingCargo,
                EndgameSection.StuntWall, EndgameSection.GravityVent, EndgameSection.GrabLoop, EndgameSection.BreakawayBridge,
                EndgameSection.PoweredHoists, EndgameSection.SpringsToRails, EndgameSection.WindRamp, EndgameSection.BrakeStamp,
                EndgameSection.PatrolDuct, EndgameSection.MovingCargo, EndgameSection.GrabLoop, EndgameSection.SpringBreakaway,
                EndgameSection.GravityVent, EndgameSection.DuctStunt, EndgameSection.WindRamp, EndgameSection.StuntWall,
                EndgameSection.SpringsToRails, EndgameSection.GrabLoop, EndgameSection.MovingCargo, EndgameSection.GravityVent
            },
            new[]
            {
                EndgameSection.StuntWall, EndgameSection.SpringBreakaway, EndgameSection.GrabLoop, EndgameSection.PoweredHoists,
                EndgameSection.BrakeStamp, EndgameSection.WindRamp, EndgameSection.GravityVent, EndgameSection.PatrolDuct,
                EndgameSection.MovingCargo, EndgameSection.DuctStunt, EndgameSection.SpringsToRails, EndgameSection.BreakawayBridge,
                EndgameSection.StuntWall, EndgameSection.GrabLoop, EndgameSection.SpringBreakaway, EndgameSection.BrakeStamp,
                EndgameSection.PoweredHoists, EndgameSection.MovingCargo, EndgameSection.GravityVent, EndgameSection.WindRamp,
                EndgameSection.BreakawayBridge, EndgameSection.PatrolDuct, EndgameSection.SpringsToRails, EndgameSection.DuctStunt,
                EndgameSection.GrabLoop, EndgameSection.StuntWall, EndgameSection.PoweredHoists, EndgameSection.SpringsToRails,
                EndgameSection.WindRamp, EndgameSection.SpringBreakaway, EndgameSection.GravityVent, EndgameSection.GrabLoop
            }
        };

        private void BuildFinalDistrict(float spawnX, float remainingRunout)
        {
            int districtStage = stageIndex - 15;
            EndgameSection[] route = EndgameRoutes[districtStage];
            for (int index = 0; index < route.Length; index++)
            {
                float demand = Mathf.Clamp01(0.67f + 0.045f * districtStage + index * 0.004f);
                int variant = (index + districtStage * 2) % LoopRadii.Length;
                if (cursor.y > 10f) ArcSlope(18f, -4.5f);
                if (cursor.y < -8f) ArcSlope(16f, 3.3f);
                BuildEndgameSection(route[index], demand, variant);
            }

            float span = cursor.x + remainingRunout - spawnX;
            if (span + 0.01f < CampaignStageTuning.For(stageIndex + 1).TargetSpan)
                throw new InvalidOperationException($"Stage {stageIndex + 1} endgame route only covers {span:0.00} m.");
        }

        private void BuildEndgameSection(EndgameSection section, float demand, int variant)
        {
            float step = variant * 0.13f;
            float landing = Mathf.Lerp(12f, 9.3f, demand);
            switch (section)
            {
                case EndgameSection.SpringBreakaway:
                    Segment("顺弧坡攒速，起跳落上弹板。回到裂板区域就继续跳，别等板塌。", true,
                        new Vector2(48f, 7f));
                    ArcSlope(12.5f + step, -2.05f - step);
                    SpringRelay(10.05f + step, 9.6f,
                        new SpringSpan(6.9f, 30.4f + step * 2f, -0.65f, 19.7f, 24.8f));
                    CrackedRoofs(8.25f + step, 7f,
                        new CrackedSpan(7.7f, 7.8f + step, 0.15f, Mathf.Lerp(0.73f, 0.51f, demand)),
                        new CrackedSpan(6.9f, 8.35f + step, -0.65f, 0.53f));
                    break;
                case EndgameSection.GrabLoop:
                    Segment("从短拱探出屋檐再挂线。松手落板后，直接借加速带入环。", true,
                        new Vector2(38f, 8f), checkpoint: false);
                    CrownedRoof(7.2f + variant * 0.85f, 28f + variant * 1.1f);
                    JoinEndgameStreetLine(variant % 5, variant % 3 == 2);
                    BoostLoop(LoopRadii[variant], false, 10.5f + step);
                    CrownedRoof(7.9f + variant * 0.6f, 24f);
                    EndgameGap(7.1f + step, -0.7f, landing, false);
                    break;
                case EndgameSection.WindRamp:
                    Segment("沿挑坡进风区。顺着落点向下踩中配重踏板，借坡接上高栏。", true,
                        new Vector2(33f, 8f), branchOffset: 49f);
                    RoundLaunch(10.5f + variant * 1.15f, 17f + variant * 1.05f);
                    VentRoof(37.7f + variant * 0.86f, 0.1f + step, 11f);
                    BuildCounterweightLane(0.62f + step * 0.16f, 0.73f + step * 0.2f, Mathf.Lerp(3.75f, 3.05f, demand));
                    break;
                case EndgameSection.PatrolDuct:
                    Segment("越过巡逻机器人。看闸门抬高再滑过去，压低钻棚后马上接下一跳。", false,
                        new Vector2(25f, 1f));
                    PatrolBay(7.3f + step * 2f, 4.2f - step * 0.55f, 0.23f + step * 0.42f, 5f);
                    TimingGate(cursor + Vector2.right * 4.4f, 17f, 0.63f + step * 0.84f);
                    QuietFlat(8f);
                    DuctExit(11f + step * 3f, 7.9f + step, -0.35f, landing);
                    CrownedRoof(6.8f + variant * 0.67f, 29f);
                    EndgameGap(8.6f + step, -0.95f, 10f, true);
                    break;
                case EndgameSection.PoweredHoists:
                    Segment("磨过两根供电栏，在闸后贴唇跳到升降台。换舱前看准高低差。", true,
                        new Vector2(40f, 5.3f));
                    QuietFlat(8f);
                    PoweredRelay(0.5f, 8.45f, Mathf.Lerp(0.15f, 0.2f, demand),
                        new RailSpan(5.6f, 17.9f + step, 0.92f, 1.4f),
                        new RailSpan(24.2f + step, 37.6f + step * 2f, 1.05f, 1.76f));
                    TightHoists(landing, variant);
                    break;
                case EndgameSection.BrakeStamp:
                    Segment("刹住让短桥扣合。转过弧坡后盖街贴，借伸出的板端跨到远屋檐。", true,
                        new Vector2(27f, 4.5f));
                    TightBrakeBridge(variant);
                    RoundLaunch(8.6f + variant * 1.05f, 13f + variant * 1.1f);
                    BuildFinalDistrictStamp(9.15f + step, landing + 2f, 1.85f - step * 0.42f);
                    EndgameGap(8.3f + step, -0.3f, landing, true);
                    break;
                case EndgameSection.StuntWall:
                    Segment("翻板落在验招线内，顺势滑到墙面助跑坡，从墙顶飞过下一座屋顶。", true,
                        new Vector2(53f, 7f));
                    TrickLanding(10.9f + step * 1.6f, 9.9f + step, 2.53f, 13.45f + step, 2.25f,
                        Mathf.Lerp(2.9f, 2.3f, demand), Mathf.Lerp(8.4f, 7.15f, demand));
                    WallTransfer(3.64f + step, 4.2f + step, 12.1f, 1.17f, 0.95f, -0.48f, 16f + step);
                    EndgameGap(8.4f + step, 0.27f, landing, true);
                    break;
                case EndgameSection.GravityVent:
                    Segment("沿落差冲入重力环。出环弧坡就接风井，保持朝远落点滑行。", true,
                        new Vector2(55f, 8f));
                    GravityLoop(LoopRadii[(variant + 2) % LoopRadii.Length], false, 0.35f + step);
                    RoundLaunch(10.2f + variant * 0.74f, 14f + variant * 1.2f);
                    VentRoof(38.3f + variant * 0.77f, 0.55f + step, landing);
                    break;
                case EndgameSection.SpringsToRails:
                    Segment("进场落在弹板前半，第二次高抛后准备接低杆，再跳到后面的斜杆。", true,
                        new Vector2(65f, 12f));
                    CrownedRoof(7.4f + variant * 0.83f, 25f);
                    SpringRelay(10.2f + step, 11f,
                        new SpringSpan(7.15f, 30.9f + step * 2f, -1.05f, 19.8f, 25f),
                        new SpringSpan(7.2f, 33.2f + step * 2f, 0.25f, 20.7f, 25.4f));
                    RailRelay(0.6f, 8.2f + step, landing,
                        new RailSpan(5.8f, 19.5f, 0.82f, 1.38f),
                        new RailSpan(26.4f + step, 39.65f + step, 0.99f, 1.82f));
                    break;
                case EndgameSection.MovingCargo:
                    Segment("从拱顶看清机器人行进方向。越过后立刻对准正在移动的货舱。", true,
                        new Vector2(45f, 4.5f));
                    CrownedRoof(9.2f + variant * 0.9f, 31f);
                    PatrolBay(6.2f + step, 4.3f, 0.6f - step * 0.36f, 4f);
                    TightHoists(landing, variant);
                    CrownedRoof(7.1f + variant * 0.77f, 25f);
                    EndgameGap(7.3f + step, -0.62f, landing, false);
                    break;
                case EndgameSection.BreakawayBridge:
                    Segment("两块裂板之间不能停。过裂板再刹停开桥，抓住桥闭合前的起跳窗口。", true,
                        new Vector2(30f, 3.5f));
                    RoundLaunch(9.3f + variant * 0.75f, 14f);
                    CrackedRoofs(8.2f + step, 8f, new CrackedSpan(7.4f, 8.1f + step, -0.1f, 0.61f),
                        new CrackedSpan(6.9f, 8.15f + step, -0.63f, 0.55f));
                    TightBrakeBridge((variant + 2) % LoopRadii.Length);
                    break;
                case EndgameSection.DuctStunt:
                    Segment("压低穿棚，出棚就越断口。摆正板头再进验招坡。", true, new Vector2(48f, 4.5f));
                    CrownedRoof(9f + variant * 0.64f, 25f);
                    DuctExit(10.4f + step * 2f, 8.15f + step, 0.05f, 10f);
                    TrickLanding(9.8f + step, 10.35f, 2.58f, 13.4f + step, 2.25f, 2.6f,
                        Mathf.Lerp(8.5f, 7.1f, demand));
                    EndgameGap(8.3f + step, -1.1f, landing, true);
                    break;
            }
        }

        private void JoinEndgameStreetLine(int variant, bool relay)
        {
            FlushDeck("Rideable deck - Street line approach");
            cursor = streetLines.BuildEndgameCrossing(cursor, lastDuctExitX, variant, relay);
            Add(cursor);
        }

        private void CrownedRoof(float radius, float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            float halfRun = radius * Mathf.Sin(radians);
            float baseHeight = radius * Mathf.Cos(radians);
            Profile(halfRun * 2f, t =>
            {
                float x = halfRun * (2f * t - 1f);
                return Mathf.Sqrt(radius * radius - x * x) - baseHeight;
            }, 0.13f);
            Plate(cursor - Vector2.right * 0.9f);
        }

        private void RoundLaunch(float radius, float angle)
        {
            float run = radius * Mathf.Sin(angle * Mathf.Deg2Rad);
            Profile(run, t =>
            {
                float x = run * t;
                return radius - Mathf.Sqrt(radius * radius - x * x);
            }, 0.13f);
        }

        private void EndgameGap(float width, float rise, float runway, bool charged)
        {
            MarkGapTakeoff(alternateTiming: true, charged: charged);
            Vector2 landing = cursor + new Vector2(width, rise);
            GapTo(landing, runway, tagHeight: charged ? 1.75f : 0.82f);
        }

        private void TightHoists(float runway, int variant)
        {
            float step = variant * 0.14f;
            HoistRelay(9.05f + step, 6.15f + step, 8.75f + step, 0.42f, runway,
                new LiftSpan(8.85f - step, 3.1f + step, 4.9f, 0.25f + step * 0.35f, 0.75f, 0.35f),
                new LiftSpan(9.1f - step, 3.55f + step, 5.15f, 0.79f, -1.03f, 0.81f));
        }

        private void TightBrakeBridge(int variant)
        {
            float entry = 9.25f + variant * 0.14f;
            float deck = 15.75f + variant * 0.4f;
            float exit = 8.85f + variant * 0.16f;
            QuietFlat(19f);
            BrakeBridgeCrossing(cursor.x + entry + deck + exit + 10.4f, entry, deck, exit, 5.35f + variant * 0.12f);
        }

        private void BuildFinalDistrictStamp(float width, float runway, float hold)
        {
            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(width, -0.41f);
            MarkGapTakeoff(alternateTiming: true, charged: true);
            GapTo(landing, runway, tagHeight: 1.52f, deckName: "Rideable deck - Street stamp approach");
            Transform holder = Child("Street stamp crossing").transform;
            holder.localPosition = lip;
            CampaignStampBridges.CreateCrossing(holder, landing - lip, contact, 2.5f, 0.55f, hold);
        }
    }
}
