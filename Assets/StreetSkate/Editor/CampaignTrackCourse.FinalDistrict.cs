using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private enum EndgameSection { GrabLoop, WindRamp, BrakeRoofConnection }

        private static readonly float[] LoopRadii = { 2.48f, 3.16f, 2.77f, 3.48f, 2.62f, 3.32f };

        private void DraftRelay()
        {
            RooftopAct("先短跳踩中弹簧。被弹起后顺着金标进入气流，落在宽屋顶上。", 35f, 5f);
            QuietFlat(26f);
            SpringDraftCrossing(30f, 25f);

            RooftopAct("下一座楼后接一组高低栏。先落稳，再用短跳接栏。", 37f, 3f, checkpoint: true);
            ArcSlope(14f, -1.2f);
            RailRelay(0.1f, 7.5f, 23f, new RailSpan(4f, 16f, 0.65f, 1.15f));

            RooftopAct("下坡后短跳踩弹簧，再借风掠过更宽的楼缝。", 38f, 6f, checkpoint: true);
            ArcSlope(13f, -0.85f);
            QuietFlat(12f);
            SpringDraftCrossing(32f, 24f);
        }

        private void HoistCircuit()
        {
            RooftopAct("顺坡滑到吊台前。等第一台升近，再逐台跳到下层屋顶。", 36f, 3f);
            ArcSlope(18f, -1.15f);
            QuietFlat(12f);
            HoistRelay(7.8f, 5.6f, 8f, -0.75f, 24f,
                new LiftSpan(7.2f, 2.3f, 5.4f, 0.12f, 0.45f, 0.2f),
                new LiftSpan(7.6f, 2.9f, 6.2f, 0.44f, -0.6f, -0.2f));

            RooftopAct("在开关上刹停，桥合拢后跨过去，沿下坡找下一座吊台。", 32f, 2f, checkpoint: true);
            TightBrakeBridge(0);
            ArcSlope(14f, -1f);
            QuietFlat(12f);

            RooftopAct("跟着三台吊台从低到高换层，最后落在宽屋顶上。", 44f, 4f, checkpoint: true);
            HoistRelay(8.2f, 5.9f, 8.6f, 1.15f, 25f,
                new LiftSpan(7f, 2.5f, 5.6f, 0.16f, 0.4f, -0.4f),
                new LiftSpan(7.8f, 3.1f, 6.4f, 0.37f, -0.45f, 0.4f),
                new LiftSpan(8f, 3.4f, 6.8f, 0.56f, 0.55f, 1.1f));
        }

        private void SkylineTransfer()
        {
            RooftopAct("两根斜杆接力过街。离开第二根杆时起跳，落进宽屋顶。", 34f, 3f);
            QuietFlat(28f);
            RailRelay(0.6f, 8f, 23f,
                new RailSpan(4.8f, 16.4f, 0.9f, 1.6f), new RailSpan(22.8f, 34.7f, 1.95f, 1.4f));

            RooftopAct("短跳踩弹簧，借风落到对屋。空中贴着金标走，就能接上高处磨杆。", 38f, 5f, checkpoint: true);
            QuietFlat(26f);
            Vector2 landing = SpringDraftCrossing(31f, 33f);
            Rail("Skyline wind exit rail", landing + new Vector2(2.5f, 1.8f),
                landing + new Vector2(15f, 1.1f), landing.y - 0.4f, applyStageLift: false);

            RooftopAct("从短拱挂线，松手落板后沿加速带穿过圆环。", 42f, 5f, checkpoint: true);
            BuildEndgameSection(EndgameSection.GrabLoop, 0.78f, 0);
        }

        private Vector2 SpringDraftCrossing(float gap, float runway)
        {
            Vector2 lip = cursor;
            Vector2 plate = lip + new Vector2(3.8f, -0.5f);
            Vector2 landing = lip + new Vector2(gap, -1.1f);
            Vector2 plateEnd = plate + Vector2.right * 5.2f;
            Vector2 draft = plateEnd + new Vector2(9f, -0.9f);
            SpringPlate(plate, plateEnd, new Vector2(19f, 13.6f));
            BuildUpdraft(draft, 10.8f, 28f, 0f, 0f, height: 10f);
            AddCrossingTags(lip, plate, 0.85f);
            Tags.Add(draft + new Vector2(-4.5f, 4.3f));
            Tags.Add(draft + new Vector2(1.2f, 4.1f));
            Tags.Add(draft + new Vector2(7.8f, 3.9f));
            FrameTerrain(lip.x - 12f, landing.x + 7f, landing.y - 2f, lip.y + 10f, 9.5f, 0.26f);
            GapTo(landing, runway, deckName: "Rideable deck - Spring updraft approach", addTagArc: false);
            return landing;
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

        /// <summary>
        /// 「固定屋面连接」段：同一栋连续建筑的一段缓降屋面。
        /// 旧实现先 GapTo 挖一个 9 m 断口（登记了跳跃金标、HazardEdge、Landing），
        /// 再用 AddRoofConnection 架一条桥把断口填回去 —— 结果是碰撞体连续、
        /// 金标悬空、建筑立面缺一块。现在直接生成连续坡屋面，端点 X/Y 与长度都不变。
        /// </summary>
        private void BuildFinalDistrictRoofConnection(float width, float runway)
        {
            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(width, -0.41f);
            Slope(width, landing.y - lip.y);
            Flat(runway);
        }
    }
}
