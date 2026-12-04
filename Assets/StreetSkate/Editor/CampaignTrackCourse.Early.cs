using System;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private Vector2? earlyCombinationCheckpoint;

        private void FirstPush(float end)
        {
            EarlyLandingSwitch(71f);
            EarlyHurdle(94f);
            EarlyRoofChain(151f, "顺下坡带速，看到屋檐边再起跳。", (5.2f, -0.8f, -0.25f), (6.4f, 0.65f, -0.2f));
            EarlyStreetSeam(159.6f, 168f);
            EarlyRoofChain(226f, "出挂钩后落稳，越过前面的错层屋顶。",
                (5.1f, -0.7f, -0.35f), (6.8f, 0.95f, 0.15f));
            EarlyBowlExit(285f, 5.8f, 4.3f);
            EarlyLandingSwitch(350f);
            EarlyRoofChain(end, "接住翻桥后的速度，跨过最后几栋屋顶。",
                (6.2f, -0.5f, -0.55f), (7.5f, 1f, -0.1f), (5.4f, -0.6f, -0.25f));
        }

        private void ExtendRailSchool()
        {
            Segment("出环后顺着弧面下到低屋顶。接近粉色锚点时短跳，再按住跳跃挂线。", true,
                new Vector2(23f, -3f));
            ArcSlope(17f, -2.1f);
            BuildUpdraft(cursor + new Vector2(2.3f, -0.35f), 8.2f, 12f, 0f, 0f);
            ArcSlope(21f, 2.1f);
            PlaceKineticStrip(cursor + Vector2.right * 1.3f, false);
            QuietFlat(259f - cursor.x);
            EarlyStreetSeam(265.1f, 272f);

            EarlyRoofChain(337f, "落回屋顶后顺坡滑行，越过两条低落差短巷。",
                (3.3f, -0.8f, -0.35f), (3.6f, 0.7f, -0.2f));
            Segment("上方长杆可以磨过去。低处可以顺坡滑行。", false, new Vector2(24f, 1.1f));
            QuietFlat(355f - cursor.x);
            Rail("Rooftop grind rail", new Vector2(360.142761f, cursor.y + 0.95f),
                new Vector2(384.508453f, cursor.y + 1.05f), cursor.y, applyStageLift: false);
            QuietFlat(389f - cursor.x);
            BuildUpdraft(cursor + new Vector2(3f, -0.38f), 7.4f, 12.5f, 0f, 0f);

            EarlyRoofChain(470f, "沿下坡接低屋顶。落稳后再准备下一次起跳。",
                (3.6f, -1.1f, -0.35f), (3.8f, 0.7f, -0.2f));
            Segment("短跳跨过低檐。落稳后看粉色锚点，再练一次挂线。", false, new Vector2(21f, 1f));
            QuietFlat(479.88f - cursor.x);
            GapTo(cursor + new Vector2(3.8f, -0.35f), 16f, addTagArc: false);
            EarlyStreetSeam(510.4f, 520f);

            EarlyRoofChain(552f, "出挂钩后跨上加速带前的屋顶。", (3.6f, -0.55f, -0.25f));
            Segment("松开刹车，顺着加速带进环。出环后沿弧面滑下。", true, new Vector2(19f, 3.8f));
            BoostLoop(2.45f, false, 15.5f);
            QuietFlat(589.55f - cursor.x);
            RailSchoolBowl(new Vector2(604.75f, cursor.y - 5.4f), 4f, 619.95f);
            EarlyRoofChain(691f, "顺着碗壁出碗，落稳后再跨下一条短巷。",
                (3.6f, -0.75f, -0.4f), (4f, 0.65f, -0.2f));
            Segment("沿加速带滑过弧形坡，前方是宽屋顶。", true, new Vector2(19f, 1.8f));
            Vector2 strip = cursor;
            QuietFlat(15f);
            BoostStrip(strip, 15f);
            Roller(25f, 1.6f);
        }

        private void EarlyStreetSeam(float splice, float end)
        {
            Segment("看清挂钩锚点的位置。起跳靠近后再次按住跳跃，越过断口时松开。", true,
                new Vector2(splice - cursor.x + 17f, 3.5f), checkpoint: false);
            FillEarlyRoof(end);
        }

        private void EarlyLandingSwitch(float end)
        {
            Vector2 entry = cursor;
            Segment("滑下去走蓝色低桥。在箭头处短跳，落到金段会抬起高坡。", true,
                new Vector2(19f, 1.9f), checkpoint: false);
            ArcSlope(9f, 1.2f);
            QuietFlat(1.6f);
            Vector2 lip = cursor;
            FlushDeck("Rideable deck - Switch entrance");

            Vector2 start = lip + new Vector2(0.65f, -1.2f);
            Vector2 pivot = start + Vector2.right * 12f;
            Vector2 center = Vector2.Lerp(start, pivot, 0.5f);
            EdgeCollider2D pad = OneWayEdge("Rideable deck - Landing switch", new[] { start, pivot }, 0.034f);
            Vector2 tileSize = new Vector2(center.x - start.x, 0.38f);
            SpriteRenderer lowTiles = FitArtwork(pad.transform, platformPanel, tileSize, 5, tileX: true);
            lowTiles.transform.localPosition = Vector2.Lerp(start, center, 0.5f) - Vector2.up * 0.17f;
            lowTiles.color = new Color32(106, 181, 223, 255);
            SpriteRenderer highTiles = FitArtwork(pad.transform, platformPanel, tileSize, 5, tileX: true);
            highTiles.transform.localPosition = Vector2.Lerp(center, pivot, 0.5f) - Vector2.up * 0.17f;
            highTiles.color = new Color32(248, 189, 87, 255);
            markings.Beam(start + Vector2.up * 0.05f, center + Vector2.up * 0.05f, 0.16f,
                new Color32(113, 184, 225, 255));
            markings.Beam(center + Vector2.up * 0.05f, pivot + Vector2.up * 0.05f, 0.16f,
                new Color32(243, 179, 84, 255));

            const float hingeLength = 9.6f;
            EdgeCollider2D hinge = OneWayEdge("Rideable deck - Hinged roof",
                new[] { Vector2.zero, Vector2.right * hingeLength }, 0.032f);
            hinge.transform.localPosition = pivot;
            hinge.transform.localRotation = Quaternion.Euler(0f, 0f, -5f);
            SpriteRenderer art = FitArtwork(hinge.transform, platformPanel, new Vector2(hingeLength, 0.40f), 5, tileX: true);
            art.transform.localPosition = new Vector2(hingeLength * 0.5f, -0.18f);
            var data = new SerializedObject(pad.gameObject.AddComponent<RooftopLandingSwitch>());
            data.FindProperty("landingPad").objectReferenceValue = pad;
            data.FindProperty("hingedRoof").objectReferenceValue = hinge;
            data.FindProperty("hingeArt").objectReferenceValue = art;
            data.ApplyModifiedPropertiesWithoutUndo();

            Rail("Hinged roof high rail", pivot + new Vector2(8.4f, 2.62f), pivot + new Vector2(19.05f, 2.13f),
                pivot.y - 1.1f, applyStageLift: false);
            UpperDeck("Hinged roof upper landing", pivot + new Vector2(18.9f, 2.08f),
                pivot + new Vector2(25.8f, 0.87f));

            Vector2 recovery = lip + new Vector2(0.16f, -2.35f);
            RecordLanding(recovery);
            Add(recovery);
            QuietFlat(pivot.x + 11f - recovery.x);
            Tags.Add(cursor + new Vector2(-1.4f, 0.62f));
            Segment("高坡可以顺势接杆，低桥沿下层屋顶走。前面两条线会合流。", false,
                new Vector2(12f, 1.2f), checkpoint: false);
            ArcSlope(end - cursor.x - 4.6f, entry.y - cursor.y);
            QuietFlat(4.6f);
            FrameTerrain(entry.x, end, recovery.y, pivot.y + 4.1f, 6.4f, 0.28f);
        }

        private void EarlyHurdle(float end)
        {
            Segment("黄栏前短蓄力，滑到箭头松手。", false, new Vector2(10.5f, 1.2f));
            QuietFlat(10.5f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.95f, 0.52f);
            FillEarlyRoof(end);
        }

        private void EarlyRoofChain(float end, string cue, params (float gap, float slope, float landingRise)[] hops)
        {
            float landingRun = stageIndex == 1 ? 9f : 7f;
            const float takeoffRun = 4f;
            Vector2 start = cursor;
            Segment(cue, false, new Vector2(15f, 1f));
            float roofWidth = end - start.x;
            float gapLimit = stageIndex == 0 ? 4.4f : 4.2f;
            foreach (var hop in hops) roofWidth -= Mathf.Min(gapLimit, hop.gap);
            roofWidth /= hops.Length + 1;
            if (roofWidth <= landingRun + takeoffRun)
                throw new InvalidOperationException($"Stage {stageIndex + 1:00} needs a wider run-up at {start.x:0.0}.");

            for (int i = 0; i < hops.Length; i++)
            {
                var hop = hops[i];
                float approach = roofWidth - takeoffRun - (i == 0 ? 0f : landingRun);
                ArcSlope(approach, hop.slope);
                QuietFlat(takeoffRun);
                GapTo(cursor + new Vector2(Mathf.Min(gapLimit, hop.gap), Mathf.Min(0f, hop.landingRise)), landingRun, addTagArc: false);
            }

            ArcSlope(end - cursor.x, start.y - cursor.y);
        }

        private void EarlyBowlExit(float end, float depth, float gap)
        {
            Segment("沿碗池下坡提速。出碗后到边缘再松手，跨到对面的屋顶。", true, new Vector2(16f, -2f));
            Vector2 entry = cursor;
            float slopeRun = end - cursor.x - gap - 14f;
            ArcSlope(slopeRun * 0.53f, -depth);
            QuietFlat(2f);
            ArcSlope(slopeRun * 0.47f, depth);
            QuietFlat(6f);
            Vector2 landing = cursor + new Vector2(gap, -0.35f);
            GapTo(landing, end - landing.x, addTagArc: false);
            FrameTerrain(entry.x, end, entry.y - depth, entry.y + 1.7f, 6.6f, 0.25f);
        }

        private void FillEarlyRoof(float end)
        {
            if (end < cursor.x - 0.01f)
                throw new InvalidOperationException($"Stage {stageIndex + 1:00} section passed its end at {end:0.00}.");

            QuietFlat(end - cursor.x);
        }
    }
}
