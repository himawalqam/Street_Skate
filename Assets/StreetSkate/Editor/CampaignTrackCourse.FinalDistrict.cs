using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private enum EndgameSection { GrabLoop, WindRamp, BrakeRoofConnection }

        private static readonly float[] LoopRadii = { 2.48f, 3.16f, 2.77f, 3.48f, 2.62f, 3.32f };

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
