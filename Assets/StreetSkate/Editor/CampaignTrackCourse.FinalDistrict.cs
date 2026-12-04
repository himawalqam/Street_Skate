using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private enum EndgameSection { GrabLoop, WindRamp, BrakeRoofConnection }

        private static readonly float[] LoopRadii = { 2.48f, 3.16f, 2.77f, 3.48f, 2.62f, 3.32f };

        private void BuildRebalancedSections(CampaignStageTuning.Plan plan)
        {
            switch (stageIndex)
            {
                case 0:
                    Segment("落上橙色弹簧板会自动弹起。下方屋顶一直通向前方。", false, new Vector2(15f, 1.2f));
                    ArcSlope(10f, -0.55f);
                    Vector2 spring = cursor;
                    SpringPlate(spring + new Vector2(2f, 0.38f), spring + new Vector2(11f, 0.38f),
                        new Vector2(12f, 8f));
                    QuietFlat(28f);
                    Roller(16f, 0.7f);
                    break;
                case 1:
                    Segment("矮升降台始终在短巷内。落上平台再跳，或直接短跳到宽屋顶。", true,
                        new Vector2(24f, 2f));
                    Roller(16f, 0.72f);
                    MovingPlatform(cursor + new Vector2(1.05f, -0.85f), 4.8f, 0.6f, 7f);
                    GapTo(cursor + new Vector2(6.9f, -0.55f), 25f, tagHeight: 0.72f);
                    break;
                case 2:
                    Segment("裂板落脚后才会松动。滑过板面，再跨一条短缝。", true, new Vector2(19f, 1.6f));
                    QuietFlat(13f);
                    CrackedRoofs(3.4f, 20f, new CrackedSpan(11f, 3.6f, -0.35f, 1.6f));
                    Segment("看清巡检车的行进方向。它到一侧时再短跳，落地后沿缓坡前进。", false,
                        new Vector2(22f, 1f));
                    PatrolBay(3.5f, 7f, 0.3f, 15f);
                    break;
                case 3:
                    Segment("在橙色条上刹住，看到绿灯再上桥。桥面宽，桥两端只是短缝。", false,
                        new Vector2(36f, 1.5f));
                    SwitchBridge(2.6f, 16f, 2.9f, 9f, 22f);
                    Segment("磨过金色电轨可打开上层闸门。也可以直接从下层通过。", true, new Vector2(23f, 3f), 6f);
                    BuildPracticeInterlock();
                    break;
                case 4:
                    Segment("坡顶起跳可以试做空翻。宽屋顶能接住普通跳和空翻。", true, new Vector2(30f, 5f));
                    TrickLanding(13f, 10f, 1.8f, 8.6f, 1.95f, 4.7f, 16f);
                    Segment("保持推蹬沿弧墙滑到坡顶。离墙后前方是宽落地区。", true, new Vector2(38f, 4f));
                    WallTransfer(1.8f, 4.5f, 25f, 0.6f, takeoffVelocity: new Vector2(11f, 5.4f));
                    break;
                case 12:
                    Segment("从坡顶压低越过巡检车。落稳后再过两块裂板。", true, new Vector2(37f, 3f));
                    CrownedRoof(7.4f, 28f);
                    PatrolBay(3.8f, 5.7f, 0.32f, 13f);
                    CrackedRoofs(4.5f, 17f, new CrackedSpan(10f, 4.8f, -0.23f, 0.96f),
                        new CrackedSpan(9.5f, 4.5f, -0.42f, 0.85f));
                    break;
                case 13:
                    BuildEndgameSection(EndgameSection.WindRamp, plan.Demand, 1);
                    break;
                case 14:
                    BuildEndgameSection(EndgameSection.GrabLoop, plan.Demand, 0);
                    BuildEndgameSection(EndgameSection.BrakeRoofConnection, plan.Demand, 2);
                    break;
            }
        }

        private void BuildPracticeInterlock()
        {
            Vector2 start = cursor;
            int firstContact = TransferRails.Count;
            Surface contactRail = Rail("Practice power rail", start + new Vector2(11f, 1.6f),
                start + new Vector2(27f, 2.8f), start.y, applyStageLift: false);
            TransferRails.Add(contactRail.Collider);
            UpperDeck("Practice interlock upper route", contactRail.End, start + new Vector2(43f, 2.8f));
            GrindInterlock(start + new Vector2(33f, 2.8f), 0.10f, firstContact);
            ArcSlope(16f, -0.55f);
            ArcSlope(16f, 0.55f);
            QuietFlat(16f);
        }

        private void BuildEndgameSection(EndgameSection section, float demand, int variant)
        {
            float step = variant * 0.13f;
            float landing = Mathf.Lerp(12f, 9.3f, demand);
            switch (section)
            {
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
                case EndgameSection.BrakeRoofConnection:
                    Segment("刹住让短桥扣合。转过弧坡后沿固定屋面滑向对面的屋檐。", true,
                        new Vector2(27f, 4.5f));
                    TightBrakeBridge(variant);
                    RoundLaunch(8.6f + variant * 1.05f, 13f + variant * 1.1f);
                    BuildFinalDistrictRoofConnection(9.15f + step, landing + 2f);
                    EndgameGap(8.3f + step, -0.3f, landing, true);
                    break;
            }
        }

        private void JoinEndgameStreetLine(int variant, bool relay)
        {
            FlushDeck("Rideable deck - Street line approach");
            Vector2 offset = Vector2.right * AddedStreetLineLength;
            cursor = streetLines.BuildEndgameCrossing(cursor + offset, lastDuctExitX, variant, relay) - offset;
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
            Vector2 landing = cursor + new Vector2(width, rise);
            GapTo(landing, runway, tagHeight: charged ? 1.75f : 0.82f);
        }

        private void TightBrakeBridge(int variant)
        {
            float entry = 9.25f + variant * 0.14f;
            float deck = 15.75f + variant * 0.4f;
            float exit = 8.85f + variant * 0.16f;
            QuietFlat(19f);
            BrakeBridgeCrossing(cursor.x + entry + deck + exit + 10.4f, entry, deck, exit, 5.35f + variant * 0.12f);
        }

        private void BuildFinalDistrictRoofConnection(float width, float runway)
        {
            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(width, -0.41f);
            GapTo(landing, runway, tagHeight: 1.52f, deckName: "Rideable deck - Roof connection approach");
            AddRoofConnection(lip, landing);
        }
    }
}
