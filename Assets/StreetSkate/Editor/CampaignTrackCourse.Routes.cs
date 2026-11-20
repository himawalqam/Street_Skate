using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void FirstPush()
        {
            Segment("按住加速。先在矮台试跳，看到三支箭头就准备越过黄栏。", false, new Vector2(8f, 1.3f));
            UpperDeck("Practice curb", cursor + new Vector2(6f, 0.42f), cursor + new Vector2(9.4f, 0.42f));
            Flat(18f);
            FinaleHurdle(0.45f);
            Roller(15f, 0.85f);
            Flat(8f);

            Segment("低滑杆是练习支线。到断口前保持速度，按住跳跃键蓄力，在条纹前松手。", false, new Vector2(13f, 1.15f), 6f);
            Rail("Low practice rail", cursor + new Vector2(6f, 0.7f), cursor + new Vector2(20f, 0.72f), cursor.y);
            Flat(21.15f);
            Gap(2.1f, 0.32f, 17f);
        }

        private void RailSchool()
        {
            Segment("短跳越过黄色路障，沿坡道滑上屋顶。", false, new Vector2(10f, 0.5f), checkpoint: false);
            Flat(10f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.88f, 0.57f);
            RailSchoolTakeoff(cursor - Vector2.right * 2.2f);
            QuietFlat(3.4f);
            ArcSlope(24.5f - cursor.x, -0.55f);
            ArcSlope(38.212f - cursor.x, 2.65f);
            Slope(44.66f - cursor.x, 1.973f - cursor.y);

            Segment("可以滑下等高楼梯，也可以上金色滑杆。过巷道前先蓄力。", true,
                new Vector2(22f, 1.2f), 6f);
            Flat(51.166f - cursor.x);
            Vector2 crest = cursor;
            Vector2 railTakeoff = crest + new Vector2(-4.9f, 0f);
            RailSchoolTakeoff(railTakeoff + Vector2.right * 0.9f);
            const float stairFloor = -0.2803f;
            const int steps = 3;
            Stairs(steps, (crest.y - stairFloor) / steps, 1.384f);
            Surface rail = Rail("Gold stair rail", crest + new Vector2(-1.5f, 0.96f),
                new Vector2(60.62f, stairFloor + 0.96f), stairFloor);
            RailSchoolTakeoff(rail.End, -10f);
            Flat(66.70786f - cursor.x);
            MarkGapTakeoff(true, true);
            Crossing alley = GapTo(new Vector2(73.209465f, -0.65f), 18f);
            Surface awning = UpperDeck("Gold awning", alley.Landing + new Vector2(-0.4f, 1.42f),
                alley.Landing + new Vector2(7.1f, 1.42f), new Color32(249, 226, 167, 255));
            Rail("Bonus rooftop rail", awning.End + new Vector2(2.55f, -0.29f),
                awning.End + new Vector2(10.25f, -0.38f), alley.Landing.y);
            Flat(13f);

            Segment("黄灯减速。过闸后持续推板过深碗，再沿加速带进入圆环。", true, new Vector2(26f, -7f));
            Flat(107.6f - cursor.x);
            RailSchoolGate(cursor);
            QuietFlat(110.0f - cursor.x);
            RailSchoolBowl(new Vector2(128.882324f, -9.593859f), 1.2f, 147.72f);
            BoostLoop(2.65f, false);

            Segment("出环后沿缓坡落到低屋顶，蓄力跳上对面。", false, new Vector2(14f, 0.65f));
            QuietFlat(177.92627f - cursor.x);
            ArcSlope(182.238037f - cursor.x, -2.02907944f - cursor.y);
            Slope(188.02739f - cursor.x, -1.94810855f - cursor.y);
            MarkGapTakeoff(true, true);
            GapTo(new Vector2(195.37813f, -1.3700001f), 16f);
        }

        private void RailSchoolBowl(Vector2 bottom, float floorWidth, float exitX)
        {
            float rim = cursor.y;
            ArcSlope(bottom.x - floorWidth * 0.5f - cursor.x, bottom.y - rim);
            Flat(floorWidth, track: true);
            ArcSlope(exitX - cursor.x, rim - bottom.y);
            Plate(cursor);
        }

        private void RooftopSteps()
        {
            Segment("沿长坡加速。看到第一组箭头就蓄力，到断口前松手。", true, new Vector2(19f, -1.1f));
            ArcSlope(20.85f - cursor.x, -1.657f);
            Flat(24.348f - cursor.x);
            RooftopStepsGap("Rideable deck1", new Vector2(33.729f, -2f), 42.9f, charged: true);

            Segment("沿凹坡滑到坡底，再持续推蹬上坡。下坡后朝屋檐起跳。", true, new Vector2(23f, 1f));
            ArcSlope(49.695f - cursor.x, -2.894f - cursor.y);
            ArcSlope(69.355f - cursor.x, 3.123f - cursor.y);
            ArcSlope(81.9f - cursor.x, 0.88f - cursor.y);
            Flat(84.8f - cursor.x);
            Vector2 eaveStart = new Vector2(89.942f, 0.260f);
            UpperDeck("Upper eave5", eaveStart, new Vector2(102.237f, -0.720f));
            RecordLanding(eaveStart);
            RooftopStepsGap("Rideable deck2", new Vector2(95.037f, -1.940f), 111.537f, charged: true);

            Segment("沿深碗的圆弧下滑，持续推板到出口。到下一组箭头准备跨过巷道。", true,
                new Vector2(24f, -7f), checkpoint: false);
            RooftopStepsGap("Rideable deck - Lower eave runway", new Vector2(117.716f, -2.060f), 119.3f);
            RooftopStepsBowl(new Vector2(145.7f, -13.862f), new Vector2(174.9f, -1.232f));
            ArcSlope(183.8f - cursor.x, -2.496f - cursor.y);
            Flat(186.813f - cursor.x);
            RooftopStepsGap("Rideable deck6", new Vector2(195.972f, -2.819f), 196.1f, charged: true);

            Segment("踩住加速，沿金色加速带进入钢制圆环。", true, new Vector2(16f, 3.7f), checkpoint: false);
            BoostLoop(2.65f, false);
            QuietFlat(219.231f - cursor.x);
            Segment("出环后沿低层屋顶滑行。右前方有一座可选的高位桥。", false, new Vector2(19f, 0.75f), 22f);
            Flat(232.297f - cursor.x);
            Flat(244.4f - cursor.x);
            Vector2 bridgeStart = new Vector2(241.541f, -1.789f);
            UpperDeck("Optional rooftop bridge8", bridgeStart, new Vector2(250.541f, -1.659f));
            RecordLanding(bridgeStart);
            RooftopStepsGap("Rideable deck7", new Vector2(252.793f, -3.039f), 260.0f, charged: true);

            Segment("保持推蹬登上高屋顶，沿背坡滑到边缘后跳向低处屋顶。", true,
                new Vector2(31f, 11f), checkpoint: false);
            ArcSlope(292.240f - cursor.x, 8.689f - cursor.y);
            ArcSlope(335.9f - cursor.x, 3.734f - cursor.y);
            Flat(338.433f - cursor.x);
            FrameTerrain(328f, 351f, -2.553f, 5.7f, 7.25f, 0.24f);
            RooftopStepsGap("Rideable deck9", new Vector2(346.982f, -2.553f), 349.2f);

            Segment("滑过双向圆弧深碗，出弯后留意两道低栏。", true, new Vector2(45f, -8f), checkpoint: false);
            ArcSlope(361.147f - cursor.x, -1.709f - cursor.y);
            ArcSlope(369.160f - cursor.x, -2.437f - cursor.y);
            RooftopStepsBowl(new Vector2(396.624f, -14.619f), new Vector2(425.8f, -2.437f));
            Flat(431.080f - cursor.x);
            Segment("短跳越过两道黄栏，再蓄力跨上下一座屋顶。", true, new Vector2(16f, 1f));
            Flat(441.2f - cursor.x);
            FinaleHurdle(0.60f);
            Flat(457.2f - cursor.x);
            FinaleHurdle(0.82f);
            Flat(496.018f - cursor.x);
            Flat(507.0f - cursor.x);
            RooftopStepsGap("Rideable deck10", new Vector2(515.208f, -2.333f), 521.5f, charged: true);

            Segment("跨上短屋顶后尽快准备下一跳，落到低屋顶后继续向前。", true,
                new Vector2(32f, 1f), checkpoint: false);
            ArcSlope(540.905f - cursor.x, -2.183f - cursor.y);
            Flat(550.839f - cursor.x);
            RooftopStepsGap("Rideable deck12", new Vector2(558.467f, -1.443f), 560.4f, charged: true);
            ArcSlope(566.081f - cursor.x, -1.509f - cursor.y);
            Flat(567.55f - cursor.x);
            RooftopStepsGap("Rideable deck13", new Vector2(577.029f, -2.289f), 590.373f, charged: true);
            Flat(595.820f - cursor.x);
        }

        private void ExtendRooftopSteps(float runoutStart, float demand)
        {
            Segment("红灯先刹车，闸门抬起后再全速通过。出闸准备跳上高屋顶。", true,
                new Vector2(16f, 2.5f));
            QuietFlat(601.820f - cursor.x);
            Flat(611.820f - cursor.x);
            TimingGate(cursor, 17.5f, 0.25f, covered: true);
            Flat(625f - cursor.x);
            RooftopStepsGap("Rideable deck14", new Vector2(633.2f, -1.739f), 635.8f, charged: true);
            Segment("先落稳，再沿上坡推板进入下一跳。过断口后缩短蓄力，落到金杆上。", true,
                new Vector2(14f, 1.1f), checkpoint: false);
            ArcSlope(642.8f - cursor.x, 0.65f);
            QuietFlat(645f - cursor.x);
            RooftopStepsGap("Rideable deck - Precision roof", new Vector2(653.9f, -2.139f), 665f, charged: true);

            Segment("蓄到约三分之一，贴近最后一支箭头时跳上金杆。落杆后立即蓄力，从杆尾跳上右侧屋顶。", true,
                new Vector2(24f, 1.4f), checkpoint: false);
            Flat(675f - cursor.x);
            BuildRailBridge(demand, releaseOffset: 0.8f);
            Segment("先跳上窄屋顶。落地后立即蓄力，贴近边缘时再跳。", true, new Vector2(18f, 1.1f));
            Flat(715f - cursor.x);
            RooftopStepsGap("Rideable deck - Rail bridge exit", new Vector2(722.7f, 0.053f), 732.5f, charged: true);
            RooftopStepsGap("Rideable deck - Narrow rooftop", new Vector2(741.6f, -0.847f), 752f, charged: true);

            Segment("中等蓄力上第一根滑杆。到杆尾跳向第二根，再从第二根杆尾跳上屋顶。", true,
                new Vector2(27f, 2f));
            Flat(761f - cursor.x);
            BuildRooftopStepsRailRelay();
            Segment("先用短跳越过黄栏。落地马上蓄力，贴边长跳上高台。", true,
                new Vector2(14f, 1.4f), checkpoint: false);
            Flat(811.8f - cursor.x);
            FinaleHurdle(0.76f);
            Flat(824f - cursor.x);

            Segment("最后三跳。坡口的落点有高有低，落稳后再准备下一跳。", true, new Vector2(20f, 1.2f),
                checkpoint: false);
            RooftopStepsGap("Rideable deck - Rail relay exit", new Vector2(833.15f, 1.603f), 841.3f, charged: true);
            ArcSlope(848.6f - cursor.x, -0.60f);
            QuietFlat(851f - cursor.x);
            RooftopStepsGap("Rideable deck - High parapet", new Vector2(859.45f, 0.903f), 866.5f, charged: true);
            ArcSlope(877.4f - cursor.x, 0.48f);
            QuietFlat(880f - cursor.x);
            RooftopStepsGap("Rideable deck - Final crossing", new Vector2(889.45f, 1.053f), runoutStart, charged: true);
        }

        private void BuildRooftopStepsRailRelay()
        {
            Vector2 lip = cursor;
            Surface first = Rail("Rooftop relay - first rail", lip + new Vector2(2.7f, 0.96f),
                lip + new Vector2(13.4f, 0.38f), lip.y - 4.5f);
            Surface second = Rail("Rooftop relay - second rail", lip + new Vector2(20.3f, 1.64f),
                lip + new Vector2(28.9f, 1.43f), lip.y - 4.5f);
            TransferRails.Add(first.Collider);
            TransferRails.Add(second.Collider);
            GapArrow(4.35f);
            GapArrow(0.8f);
            Arrow(first.End - new Vector2(0.85f, 0.14f), -3f);
            Arrow(second.End - new Vector2(0.78f, 0.14f), -1.5f);
            Vector2 landing = lip + new Vector2(36.3f, 1.85f);
            FrameTerrain(lip.x - 12f, landing.x + 4f, lip.y - 1f, landing.y + 2.7f, 8.6f, 0.28f);
            GapTo(landing, 13.2f, tagHeight: 0.6f, deckName: "Rideable deck - Rail relay approach");
        }

        private void RooftopStepsGap(string deckName, Vector2 landing, float runwayEnd, bool charged = false)
        {
            MarkGapTakeoff(alternateTiming: charged, charged: charged);
            GapTo(landing, runwayEnd - landing.x, tagHeight: charged ? 2.1f : 1.25f, deckName: deckName);
        }

        private void RooftopStepsBowl(Vector2 bottom, Vector2 exit)
        {
            Vector2 entry = cursor;
            const float floorWidth = 1.2f;
            ArcSlope(bottom.x - floorWidth * 0.5f - cursor.x, bottom.y - cursor.y);
            Flat(floorWidth, track: true);
            ArcSlope(exit.x - cursor.x, exit.y - cursor.y);
            Plate(cursor);
            FrameTerrain(entry.x - 5f, exit.x + 2f, bottom.y, Mathf.Max(entry.y, exit.y) + 1.4f, 7.55f, 0.23f);
        }

        private void MorningCircuit(float runoutStart)
        {
            Segment("持续推蹬通过深碗。出碗后开始蓄力，在钢制跳台边缘松手。", true, new Vector2(47f, -9f));
            QuietFlat(20f - cursor.x);
            RooftopStepsBowl(new Vector2(53f, -13.5f), new Vector2(86.6f, 0.25f));
            QuietFlat(91f - cursor.x);
            ArcLaunch(8.4f, 1.45f, 12.1f, 2.10f, 124f, 8.7f);

            Segment("加速过第一环，看到闸门红灯就提前刹车。闸门打开后再加速。", true, new Vector2(21f, 4f));
            QuietFlat(129.5f - cursor.x);
            BoostLoop(2.8f, false);
            QuietFlat(174f - cursor.x);
            TimingGate(cursor, 22f, 0.25f, covered: true);
            QuietFlat(180f - cursor.x);
            Segment("先轻点跳过小缝，落到窄台就开始蓄力，贴边跳过下一道宽断口。", true,
                new Vector2(14f, 1.5f), checkpoint: false);
            // Preserve the hand-edited target's start and horizontal span with a clean collider.
            Flat(188.6f - cursor.x);
            MorningNarrowTransfer(2.25f, 0.55f, 6.794f, 11.9f, 2.20f, 220f, "Rideable deck1", "Rideable deck2");

            Segment("第二环靠下坡速度。全程推蹬，出环后保持速度冲上跳台。", true, new Vector2(54f, 4f));
            QuietFlat(229f - cursor.x);
            GravityLoop(3.1f, false);
            QuietFlat(300.5f - cursor.x);
            ArcLaunch(11.5f, 2f, 13.8f, 1.4f, 331f, 9.6f);

            Segment("进窄台前点刹。小缝用轻跳，落稳后立刻蓄力跨过第二道。", true, new Vector2(25f, 1.3f));
            Flat(354f - cursor.x);
            MorningNarrowTransfer(2.5f, 0.65f, 6.35f, 12.3f, 2.6f, 382f);

            ExtendMorningCircuit();

            Segment("最后两环连在深碗底。出环后借背坡提速，到终段跳台边缘松手。", true, new Vector2(51f, -9f));
            QuietFlat(runoutStart - 123.717f - cursor.x);
            Vector2 rim = cursor;
            ArcSlope(32f, -14.25f);
            Flat(1.5f, track: true);
            float radius = LoopRadius(3.2f);
            SteelLoop(cursor, rim.x + 5f, radius, 0f);
            Flat(radius + 4.7f, track: true);
            QuietFlat(1.4f);
            BoostLoop(3.35f, false);
            ArcSlope(rim.x + 84.2f - cursor.x, 8.4f);
            ArcSlope(13.5f, -3.8f);
            FrameTerrain(rim.x - 6f, rim.x + 104f, rim.y - 14.25f, rim.y + 1.8f, 9.2f, 0.22f);
            ArcLaunch(8.5f, 1.8f, 14.8f, 2.35f, runoutStart, 10.7f);
        }

        private void ExtendMorningCircuit()
        {
            Segment("短跳过两道黄栏。第二道落地后沿背坡加速，在跳台末端蓄力跨过去。", true, new Vector2(30f, 2f));
            Flat(396f - cursor.x);
            FinaleHurdle(0.68f);
            Flat(411f - cursor.x);
            FinaleHurdle(0.84f);
            ArcSlope(13f, -3.5f);
            ArcLaunch(9f, 1.6f, 13.3f, 0.85f, 468f, 8.7f);

            BuildMorningRailTransfer();
            Segment("落回屋顶后再蓄力，跨过高台断口。", true, new Vector2(19f, 2f), checkpoint: false);
            RooftopStepsGap("Rideable deck - Raised roof", cursor + new Vector2(9.6f, 0.65f), 560f, charged: true);

            Segment("压住下坡的速度，出碗再点刹。下一座窄台更短，落地就蓄力。", true, new Vector2(44f, -10f));
            QuietFlat(570f - cursor.x);
            RooftopStepsBowl(new Vector2(600f, cursor.y - 15.8f), new Vector2(632f, cursor.y + 1.5f));
            QuietFlat(651f - cursor.x);
            MorningNarrowTransfer(2.1f, 0.52f, 5.95f, 12.1f, 2.8f, 683f);

            Segment("红灯先刹车。出闸后提速，蓄到约一半跳上金杆，再从杆尾跳进高屋顶。", true, new Vector2(31f, 2f));
            QuietFlat(701f - cursor.x);
            TimingGate(cursor, 20f, 0.25f, covered: true);
            Flat(721f - cursor.x);
            BuildRailBridge(0.92f, releaseOffset: 0.8f);
            RooftopStepsGap("Rideable deck - Final bowl approach", cursor + new Vector2(10.9f, -0.85f), 770f, charged: true);
        }

        private void BuildMorningRailTransfer()
        {
            Segment("在屋顶边缘蓄力跳上长滑杆，落杆后再蓄力，从杆尾跳回右侧屋顶。", true, new Vector2(34f, 2.5f));
            Flat(489.68982f - cursor.x);
            Vector2 lip = cursor;
            Vector2 railStart = new Vector2(499.8187f, -2.8382f);
            Vector2 railEnd = new Vector2(513.9f, -3.1835f);
            Surface rail = Rail("Rooftop relay - second rail4", railStart, railEnd, lip.y - 4.5f, applyStageLift: false);
            TransferRails.Add(rail.Collider);
            GapArrow(5.5f);
            GapArrow(0.8f);
            Arrow(rail.End - new Vector2(0.78f, 0.14f), -1.5f);
            Vector2 landing = new Vector2(521.3f, -3f);
            FrameTerrain(lip.x - 13f, landing.x + 4f, lip.y - 1f, landing.y + 2.7f, 8.6f, 0.28f);
            GapTo(landing, 13.2f, tagHeight: 0.6f, deckName: "Rideable deck - Rail relay approach");
        }

        private void MorningNarrowTransfer(float shortGap, float stepUp, float platform, float longGap, float drop, float exitX,
            string approachDeck = "Rideable deck", string platformDeck = "Rideable deck - Precision landing", float releaseLead = 0.8f,
            float platformShiftX = 0f)
        {
            GapArrow(2.7f);
            GapArrow(1.5f);
            const float lipWidth = 3.3f;
            Vector2 shortLanding = cursor + new Vector2(shortGap + platformShiftX, stepUp);
            GapTo(shortLanding, platform - lipWidth, tagHeight: 0.45f, deckName: approachDeck);
            ArcLaunch(lipWidth, 0.65f, longGap, drop, exitX, platform - 0.6f, platformDeck, releaseLead);
        }

        private void ArcLaunch(float width, float rise, float gap, float drop, float exitX, float chargeLead,
            string deckName = "Rideable deck", float releaseLead = 0.8f)
        {
            Vector2 start = cursor;
            float radius = (width * width + rise * rise) / (2f * rise);
            Profile(width, t =>
            {
                float x = width * t;
                return radius - Mathf.Sqrt(radius * radius - x * x);
            }, 0.15f);
            GapArrow(chargeLead);
            GapArrow(chargeLead - 0.55f);
            GapArrow(releaseLead);
            Vector2 landing = cursor + new Vector2(gap, -drop);
            FrameTerrain(start.x - 5f, landing.x + 4f, landing.y - 0.7f, cursor.y + 4.9f, 8.35f, 0.26f);
            GapTo(landing, exitX - landing.x, tagHeight: 2.2f, deckName: deckName);
        }

        private void LoadingDocks(float runoutStart)
        {
            Segment("沿货场背坡攒速度。压到钢坡边缘再松手，跳向对面的货棚。", true, new Vector2(52f, -5f));
            Flat(20f - cursor.x);
            ArcSlope(25f, -4.2f);
            ArcSlope(25f, 3f);
            ArcSlope(26f, -6f);
            ArcLaunch(8.5f, 1.6f, 12.4f, 1.6f, 132f, 10.7f);

            Segment("轻蓄力上斜轨，从杆尾跳向窄货台。落台立即准备下一跳。", true, new Vector2(33f, 2f));
            Flat(150f - cursor.x);
            LoadingRailToCargo(-0.52f, 0.35f, 7.2f, 11.5f, 204f);

            Segment("保持推蹬穿过深弧。出弯贴近跳台边缘，再向对面卸货棚起跳。", true, new Vector2(47f, -9f));
            QuietFlat(216f - cursor.x);
            float entryY = cursor.y;
            RooftopStepsBowl(new Vector2(248f, entryY - 14.6f), new Vector2(281.5f, entryY + 0.6f));
            QuietFlat(283f - cursor.x);
            ArcLaunch(9f, 1.7f, 13.3f, 1.8f, 318f, 8.8f);

            LoadingSplitRoof();

            Segment("红灯点刹，等闸门升起。短跳过黄栏，再贴边跨过货运巷。", true, new Vector2(30f, 2f));
            Flat(403f - cursor.x);
            TimingGate(cursor, 19f, 0.25f, covered: true);
            Flat(421f - cursor.x);
            FinaleHurdle(0.76f);
            Flat(437f - cursor.x);
            RooftopStepsGap("Rideable deck - Freight lane", new Vector2(448.3f, cursor.y - 0.65f), 468f, charged: true);

            Segment("先落到斜轨前半段，再跳向微微上翘的第二根。到杆尾跳回卸货棚。", true, new Vector2(38f, 2.5f));
            Flat(486f - cursor.x);
            LoadingRailRelay();
            RooftopStepsGap("Rideable deck - Warehouse bank", new Vector2(550.5f, cursor.y - 0.4f), 569f, charged: true);

            Segment("下沉货场用长弧提速。出弯看到箭头开始蓄力，在峰值区贴坡口松手。", true, new Vector2(59f, -9f));
            QuietFlat(577f - cursor.x);
            entryY = cursor.y;
            RooftopStepsBowl(new Vector2(605.5f, entryY - 14.85f), new Vector2(637f, entryY + 1.1f));
            ArcSlope(7f, -2.3f);
            ArcLaunch(9.5f, 1.75f, 14.25f, 2.25f, 682f, 7.4f);

            Segment("先跳上左侧货柜，再跳到较低的装卸坪。落下后准备短跳越栏。", true, new Vector2(28f, 2f));
            Flat(697f - cursor.x);
            RooftopStepsGap("Rideable deck - Cargo approach", new Vector2(705.5f, cursor.y + 0.55f), 714f, charged: true);
            RooftopStepsGap("Rideable deck - Stacked cargo", new Vector2(722.85f, cursor.y - 0.95f), 739.5f, charged: true);
            FinaleHurdle(0.63f);
            QuietFlat(760f - cursor.x);

            Segment("背坡攒速后落上斜轨，接窄货台再跳。最后借下坡速度跳过货场出口。", true, new Vector2(47f, -2f));
            Flat(766f - cursor.x);
            ArcSlope(23f, -4f);
            QuietFlat(804f - cursor.x);
            LoadingRailToCargo(0.44f, 0.95f, 7.4f, 11.75f, 851f);
            ArcSlope(runoutStart - 24.6f - cursor.x, -3.65f);
            ArcLaunch(8f, 1.6f, 14.1f, 1.85f, runoutStart, 9.7f);
        }

        private void LoadingSplitRoof()
        {
            Segment("蓄力跳上货桥。落地后再蓄力，从桥尾跳到闸门前的屋顶。", true, new Vector2(34f, 2.3f));
            Flat(340f - cursor.x);
            Vector2 lip = cursor;
            Vector2 upperStart = new Vector2(347.9572f, -5.63508368f);
            Vector2 upperEnd = new Vector2(361.246521f, -5.995189f);
            UpperDeck("Upper loading bridge2", upperStart, upperEnd, track: true);
            MarkGapTakeoff(alternateTiming: true, charged: true);
            FlushDeck("Rideable deck - Split loading approach");
            RemovedLoadingApronIndex = mainDecks.Count;

            hazardEdges.Add(lip);
            hazardEdges.Add(upperEnd);
            RecordLanding(upperStart);
            Arrow(upperEnd - new Vector2(0.85f, 0.24f), -2f);
            float formerApronHeight = lip.y - 1.65f;
            Vector2 landing = new Vector2(373.4f, formerApronHeight + 0.45f);
            AddRoofFace(landing, formerApronHeight - 0.65f);
            RecordLanding(landing);
            AddCrossingTags(lip, upperStart, 0.8f);
            // Move the apron pickups onto the rebuilt bridge so the rest of the stage keeps its pickup order.
            Tags.Add(Vector2.Lerp(upperStart, upperEnd, 0.14f) + Vector2.up * 0.64f);
            Tags.Add(Vector2.Lerp(upperStart, upperEnd, 0.52f) + Vector2.up * 0.64f);
            Tags.Add(Vector2.Lerp(upperStart, upperEnd, 0.9f) + Vector2.up * 0.64f);
            AddCrossingTags(upperEnd, landing, 2.1f);
            ResumeDeck(landing, 388f - landing.x, 0f);
        }

        private void LoadingRailRelay()
        {
            Vector2 lip = cursor;
            Surface first = Rail("Loading relay - down rail", lip + new Vector2(2.65f, 0.84f),
                lip + new Vector2(13.65f, 0.33f), lip.y - 4.4f);
            Surface second = Rail("Loading relay - up rail", lip + new Vector2(20.05f, 0.98f),
                lip + new Vector2(30.55f, 1.53f), lip.y - 4.4f);
            TransferRails.Add(first.Collider);
            TransferRails.Add(second.Collider);
            GapArrow(3.1f);
            GapArrow(0.85f);
            Arrow(first.End - new Vector2(0.72f, 0.14f), -3f);
            Arrow(second.End - new Vector2(0.77f, 0.14f), 3f);
            Vector2 landing = lip + new Vector2(38.4f, 0.9f);
            FrameTerrain(lip.x - 11f, landing.x + 5f, lip.y - 1.4f, landing.y + 4.5f, 9.5f, 0.27f);
            GapTo(landing, 540f - landing.x, tagHeight: 0.5f, deckName: "Rideable deck - Loading relay approach");
        }

        private void LoadingRailToCargo(float railRise, float cargoRise, float cargoWidth, float exitGap, float exitX)
        {
            Vector2 lip = cursor;
            Surface rail = Rail("Loading track - diagonal transfer", lip + new Vector2(3.2f, 0.88f),
                lip + new Vector2(12.8f, 0.88f + railRise), lip.y - 4.2f);
            TransferRails.Add(rail.Collider);
            GapArrow(4.05f);
            GapArrow(0.8f);
            Arrow(rail.End - new Vector2(0.78f, 0.14f), Mathf.Atan2(railRise, 9.6f) * Mathf.Rad2Deg);
            Vector2 cargo = lip + new Vector2(19.6f, cargoRise);
            FrameTerrain(lip.x - 8f, cargo.x + cargoWidth + exitGap + 3f, lip.y - 1.4f, cargo.y + 4.3f, 9.1f, 0.26f);
            const float rampWidth = 3.5f;
            GapTo(cargo, cargoWidth - rampWidth, tagHeight: 0.45f, deckName: "Rideable deck - Cargo rail approach");
            ArcLaunch(rampWidth, 0.65f, exitGap, 1.95f, exitX, cargoWidth - 0.6f, "Rideable deck - Narrow cargo");
        }

        private void CraneYard(float runoutStart)
        {
            Segment("持续推蹬穿过深弧。出槽后开始蓄力，贴着钢坡边缘松手。", true, new Vector2(50f, -10f));
            QuietFlat(20f - cursor.x);
            RooftopStepsBowl(new Vector2(52f, -16f), new Vector2(86f, 0.55f));
            QuietFlat(94f - cursor.x);
            ArcLaunch(9f, 1.75f, 12.55f, 1.65f, 139f, 7.4f);

            Segment("红灯提前刹车。过闸加速，轻跳上窄台，落稳后马上蓄力贴边跳。", true, new Vector2(41f, 2f));
            QuietFlat(155f - cursor.x);
            TimingGate(cursor, 20f, 0.15f, covered: true);
            Flat(179f - cursor.x);
            MorningNarrowTransfer(2.3f, 0.62f, 6.95f, 11.65f, 2.75f, 219f, releaseLead: 0.5f);

            Segment("沿加速带入环，出环后保持速度。看到跳台箭头开始蓄力。", true, new Vector2(26f, 4f));
            QuietFlat(229f - cursor.x);
            BoostLoop(3f, false);
            ArcSlope(286f - cursor.x, -3.5f);
            ArcLaunch(10f, 2.1f, 14.2f, 1.25f, 320f, 8.2f);

            CraneGantrySplit();

            Segment("轻蓄力上第一根斜杆。每次落杆后重新蓄力，从杆尾向下一段跳。", true, new Vector2(35f, 3f));
            Flat(421f - cursor.x);
            CraneRailRelay();
            RooftopStepsGap("Rideable deck - Hoist exit", cursor + new Vector2(10f, 0.4f), 492f, charged: true);
            Segment("看短跳箭头落进窄台。上弧以后保住速度，从外缘跳向对面。", true,
                new Vector2(23f, 1f), checkpoint: false);
            Flat(503f - cursor.x);
            MorningNarrowTransfer(2.4f, 0.65f, 6.9f, 11.7f, 2.8f, 538f, releaseLead: 0.5f);

            Segment("保持推蹬冲上加速坡。沿箭头直接飞到信号闸前的检查点，落地看灯刹车。", true,
                new Vector2(47f, -11f));
            QuietFlat(544f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(576f, rim - 16.8f), new Vector2(611f, rim + 0.85f));
            QuietFlat(623f - cursor.x);
            CraneSignalLaunch();
            RooftopStepsGap("Rideable deck - Signal approach8", cursor + new Vector2(8.75f, 0.35f), 675f, charged: true);

            Segment("红灯刹车，出闸后先短跳过黄栏，再轻跳上窄台连续起跳。", true, new Vector2(30f, 2f));
            QuietFlat(692f - cursor.x);
            TimingGate(cursor, 19f, 0.48f, covered: true);
            Flat(710f - cursor.x);
            FinaleHurdle(0.76f);
            Flat(729f - cursor.x);
            MorningNarrowTransfer(2.35f, 0.68f, 6.9f, 11.85f, 2.85f, 764f, releaseLead: 0.5f);
            RooftopStepsGap("Rideable deck - Final bowl approach", cursor + new Vector2(10.1f, 0.45f), 783f, charged: true);

            Segment("靠下坡速度入环。出环后沿背坡爬升，在最后一道钢坡边缘蓄力跳过出口。", true, new Vector2(45f, -12f));
            QuietFlat(790f - cursor.x);
            const float finalDepth = 17.2f;
            rim = cursor.y;
            ArcSlope(34f, -finalDepth);
            Flat(1.5f, track: true);
            float radius = LoopRadius(3.2f);
            SteelLoop(cursor, 795f, radius, 0f);
            Flat(radius + 4.7f, track: true);
            ArcSlope(866.5f - cursor.x, 12f);
            FrameTerrain(784f, 873f, rim - finalDepth, rim + 1.5f, 9.25f, 0.22f);
            ArcLaunch(10.5f, 2.05f, 12.15f, 2.35f, runoutStart, 8.25f, releaseLead: 0.65f);
        }

        private void CraneSignalLaunch()
        {
            Vector2 start = cursor;
            const float lipX = 635.5819f;
            const float lipY = 3.6846364f;
            const float exitSlope = 0.9f;
            float width = lipX - start.x;
            float rise = lipY - start.y;
            Profile(width, t => t * t * (rise * (3f - 2f * t) + width * exitSlope * (t - 1f)), 0.15f);
            GapArrow(10.3f);
            GapArrow(7.5f);
            GapArrow(4f);
            GapArrow(2.1f);
            GapArrow(0.65f);
            Vector2 lip = cursor;
            EdgeCollider2D surface = FlushDeck("Rideable deck7");
            AddWallTrack(surface, new Vector2(615f, start.y), lip, 19.5f, new Vector2(21.15f, 19.458f), 12.5f);
            hazardEdges.Add(lip);
            Tags.Add(new Vector2(645f, 9.8f));
            Tags.Add(new Vector2(654f, 10.8f));
            Tags.Add(new Vector2(664f, 6.8f));

            var landing = new Vector2(646.7f, -3.0300012f);
            RecordLanding(landing);
            FrameTerrain(618f, 683f, landing.y - 0.7f, 13.5f, 10.6f, 0.3f);
            ResumeDeck(landing, 662f - landing.x, 0f);
        }

        private void CraneGantrySplit()
        {
            Segment("金色箭头指向吊梁。蓄到绿色贴边跳上高线，短蓄力走青色检修道。", true,
                new Vector2(31f, 4f), branchOffset: 17f);
            float floor = cursor.y;
            Flat(331f - cursor.x);
            ArcSlope(8f, 0.85f);
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            GapTo(new Vector2(346f, floor - 0.55f), 7f, tagHeight: 1.15f, deckName: "Rideable deck - Gantry launch");
            ArcSlope(7f, 1.4f);
            QuietFlat(0.85f);
            ArcSlope(11.15f, -1f);
            ArcSlope(17f, 0.55f);
            RooftopStepsGap("Rideable deck - Gantry service line", cursor + new Vector2(10.4f, -0.45f), 404f, charged: true);

            Surface entry = Rail("Gantry entry rail4", new Vector2(348.03314f, -2.1134565f),
                new Vector2(360.814f, -0.791947f), floor - 0.4f, applyStageLift: false);
            Surface exit = Rail("Gantry exit rail2", new Vector2(377.4f, -0.66000056f),
                new Vector2(388.75424f, -0.6277478f), floor - 0.2f, applyStageLift: false);
            GantryEntryRail = entry.Collider;
            GantryExitRail = exit.Collider;
            Arrow(entry.End - new Vector2(0.75f, 0.14f), RailPitch(entry));
            Arrow(exit.End - new Vector2(0.7f, 0.14f), RailPitch(exit));
            jumpCues.Add((351f, "顺着青色检修灯越过脊背，出坡后蓄力跨过出口断口。"));
            FrameTerrain(330f, 402f, floor - 2f, lip.y + 7.8f, 8.9f, 0.26f);
            BuildGantrySilhouette(entry, exit, floor);
        }

        private static float RailPitch(Surface rail)
        {
            Vector2 direction = rail.End - rail.Start;
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        private void BuildGantrySilhouette(Surface entry, Surface exit, float floor)
        {
            var darkSteel = new Color32(57, 76, 94, 255);
            var edgeSteel = new Color32(108, 144, 164, 255);
            var amber = new Color32(255, 196, 94, 255);
            var cyan = new Color32(113, 231, 218, 255);
            Sprite lens = Resources.Load<Sprite>("Rooftop District/IceSpark");
            float top = floor + 7.37f;
            var beamStart = new Vector2(348.3f, top);
            var beamEnd = new Vector2(388.25f, top);
            structure.Beam(beamStart, beamEnd, 0.33f, darkSteel);
            structure.Beam(beamStart + Vector2.up * 1.12f, beamEnd + Vector2.up * 1.12f, 0.25f, edgeSteel);
            for (int panel = 0; panel < 10; panel++)
            {
                Vector2 foot = Vector2.Lerp(beamStart, beamEnd, panel / 10f);
                Vector2 next = Vector2.Lerp(beamStart, beamEnd, (panel + 1f) / 10f);
                Vector2 peak = (foot + next) * 0.5f + Vector2.up * 1.12f;
                structure.Beam(foot, peak, 0.14f, edgeSteel);
                structure.Beam(peak, next, 0.14f, edgeSteel);
            }

            foreach (Vector2 tower in new[] { beamStart, beamEnd })
            {
                Vector2 foot = new Vector2(tower.x, floor - 1.7f);
                structure.Beam(foot, tower + Vector2.up * 0.55f, 0.36f, darkSteel);
                structure.Beam(foot + Vector2.left * 0.9f, tower - Vector2.up * 1.3f, 0.15f, edgeSteel);
                structure.Beam(foot + Vector2.right * 1.05f, tower - Vector2.up * 1.3f, 0.15f, edgeSteel);
                Plate(tower + Vector2.up * 0.36f);
            }

            foreach (Vector2 anchor in new[] { entry.Start + Vector2.right * 1.4f, exit.Start })
            {
                Vector2 overhead = new Vector2(anchor.x, top);
                structure.Beam(overhead, anchor + Vector2.up * 0.35f, 0.11f, darkSteel);
                markings.Beam(overhead - Vector2.right * 0.32f, overhead + Vector2.right * 0.32f, 0.15f, amber, true);
            }

            foreach (float x in new[] { 350f, 355f, 360f, 365f, 372f, 381f, 386f })
            {
                Vector2 point = new Vector2(x, DeckHeightAt(x, floor) - 0.25f);
                structure.Beam(point - Vector2.right * 0.42f, point + Vector2.right * 0.42f, 0.15f, darkSteel);
                if (lens == null) continue;

                GameObject lamp = Child("Cyan service marker");
                lamp.transform.localPosition = point;
                FitArtwork(lamp.transform, lens, new Vector2(1.15f, 0.42f), 5);
                lamp.GetComponentInChildren<SpriteRenderer>().color = cyan;
            }
        }

        private void CraneRailRelay()
        {
            Vector2 lip = cursor;
            Surface first = Rail("Crane relay - descending rail5", new Vector2(427.69684f, -2.4464395f),
                new Vector2(434.85f, -2.510589f), lip.y - 4.4f, applyStageLift: false);
            Surface second = Rail("Crane relay - rising rail6", new Vector2(441.8627f, -2.5064554f),
                new Vector2(451.35f, -2.240589f), lip.y - 4.4f, applyStageLift: false);
            TransferRails.Add(first.Collider);
            TransferRails.Add(second.Collider);
            GapArrow(4.1f);
            GapArrow(0.8f);
            Arrow(first.End - new Vector2(0.75f, 0.14f), RailPitch(first));
            Arrow(second.End - new Vector2(0.75f, 0.14f), RailPitch(second));
            Vector2 landing = lip + new Vector2(37.9f, 0.9f);
            FrameTerrain(lip.x - 11f, landing.x + 5f, lip.y - 1.4f, landing.y + 4.5f, 9.5f, 0.27f);
            GapTo(landing, 477f - landing.x, tagHeight: 0.55f, deckName: "Rideable deck - Crane relay approach");
        }

        private void ScaffoldLine(float runoutStart)
        {
            Segment("热身：短跳越过黄栏，再贴近边缘跳上加高的脚手架。", false,
                new Vector2(21f, 1.5f), checkpoint: false);
            Flat(22f - cursor.x);
            FinaleHurdle(0.67f);
            Flat(41f - cursor.x);
            RooftopStepsGap("Rideable deck - Hoist staging", new Vector2(48.8f, 0.25f), 56f, charged: true);

            Segment("连过两台吊舱。观察它们的高低，落稳立刻蓄力，跳向下一台。", true,
                new Vector2(32f, 3.8f), checkpoint: false);
            AddCheckpoint(cursor);
            Flat(76f - cursor.x);
            ScaffoldHoistCrossing();

            Segment("两道闸门相位不同，分别读灯。第二道上方的金色栈道可走高线。", true,
                new Vector2(45f, 2.5f), 35f, checkpoint: false);
            AddCheckpoint(cursor);
            Flat(129f - cursor.x);
            TimingGate(cursor, 18f, 0.20f, covered: true);
            Flat(158f - cursor.x);
            TimingGate(cursor, 16f, 0.85f, covered: false);
            UpperDeck("Gate bypass", new Vector2(146f, 2.48f), new Vector2(166f, 2.63f));
            QuietFlat(176f - cursor.x);

            // S3 176 -> 254：长弧提速 + 13.4 m 大跨，CP1。
            Segment("沿长下坡攒速，贴坡口松手越过大跨；上方检修栏保速直入跳台。", true,
                new Vector2(34f, -5f), checkpoint: false);
            AddCheckpoint(new Vector2(176f, cursor.y));
            QuietFlat(8f);
            float s3Rim = cursor.y;
            ArcSlope(26f, -8f);
            Rail("Catwalk launch rail", new Vector2(196f, s3Rim + 2.8f),
                new Vector2(224f, s3Rim + 2.25f), s3Rim - 1f);
            ArcLaunch(9.5f, 1.85f, 13.4f, 2.15f, 254f, 8.4f);

            // S4 254 -> 332：三层脚手架分叉 + 13.8 m 蓄力跨。
            Segment("越过脚手架宽沟，落地短跳过黄栏。上方检修杆可作为高线。", true,
                new Vector2(22f, 2.4f), 17f, checkpoint: false);
            Flat(21f);
            float s4Y = cursor.y;
            float s4LipX = cursor.x + 13.8f;
            GapTo(new Vector2(s4LipX, cursor.y - 0.55f), 315f - s4LipX,
                tagHeight: 2.1f, deckName: "Rideable deck - Scaffold lower lane");
            FinaleHurdle(0.7f);
            // Tier-2 catwalk 已按需求移除。
            Rail("Tier-3 rail", new Vector2(296f, s4Y + 4.85f), new Vector2(319f, s4Y + 4.6f), s4Y);
            QuietFlat(332f - cursor.x);

            // S5 332 -> 415：墙抛接力，上层落台 + 出口高杆，CP2。
            Segment("保持推蹬飞上墙坡，落进检修台后准备下一组窄台。", true,
                new Vector2(30f, 3f), 11f, checkpoint: false);
            AddCheckpoint(new Vector2(332f, cursor.y));
            Flat(7f);
            // 首点左延伸至 283.51（保留你对 Wallride 甲板首部的碰撞体调整）；
            // 墙抛坡面重新设计：提高墙高并给出向上起跳速度，确保能飞出并落进检修台。
            // Upper transfer landing 与 Wall-exit rail 已按需求移除。
            WallTransfer(4.85f, 3.55f, 14.2f, 1.62f,
                upperHeight: 0f, exitRise: -0.42f, climb: 21f,
                takeoffVelocity: new Vector2(0f, 6.2f));
            QuietFlat(415f - cursor.x);

            // S6 415 -> 493：断桥窄台，短跳 2.45 + 窄台 6.95 + 长跳 11.8。
            Segment("轻点短跳落进窄台，落地立即蓄力，贴最后一支箭头跳断桥。", true,
                new Vector2(20f, 2.2f), 10f, checkpoint: false);
            Flat(15f);
            float s6Y = cursor.y;
            MorningNarrowTransfer(2.45f, 0.66f, 6.95f, 11.8f, 2.82f, 475f, releaseLead: 0.5f);
            // 断桥栈道按碰撞体调整：首部 434→436.18、尾部 463→445.88。
            UpperDeck("Broken scaffold bridge", new Vector2(436.18f, s6Y + 2.15f),
                new Vector2(445.88f, s6Y + 2.10f), tint: new Color32(232, 214, 178, 255), track: true);
            // Narrow platform rail 已按需求移除。
            QuietFlat(493f - cursor.x);

            // S7 493 -> 573：波形磨杆 + 升降 + 窄台复合，CP3。
            // Signal gate6（x≈506）已移除，空档改为波形磨杆高线。
            Segment("上层可磨波形杆。走下层时先越黄栏，落稳后准备下一组窄台。", true,
                new Vector2(24f, 2.6f), 12f, checkpoint: false);
            AddCheckpoint(new Vector2(493f, cursor.y));
            Flat(13f);
            float s7Y = cursor.y;
            WaveRail("Wave grind rail", 470f, 530f, s7Y + 1.15f, 0.55f, 2, s7Y);
            Flat(513f - cursor.x);
            FinaleHurdle(0.76f);
            Flat(537f - cursor.x);
            // Precision landing 窄台按碰撞体整体右移 4.41m（用户粗调，跳跃参数不变）。
            MorningNarrowTransfer(2.4f, 0.65f, 6.9f, 11.75f, 2.85f, 573f, releaseLead: 0.5f, platformShiftX: 4.41f);
            jumpCues.Add((530f, "向窄台用中段蓄力，落稳后立即为长跳蓄力。"));
            QuietFlat(573f - cursor.x);

            // S8 573 -> 653：唯一一次 16.6 m 深碗（绝对坐标，不用 Bowl）。
            Segment("推板过弧，出碗保留速度；入碗前与出碗后各有一根检修栏。", true,
                new Vector2(46f, -10.5f), checkpoint: false);
            QuietFlat(10f);
            float s8Rim = cursor.y;
            RooftopStepsBowl(new Vector2(617f, s8Rim - 16.6f), new Vector2(647f, s8Rim + 0.75f));
            FrameTerrain(568f, 660f, s8Rim - 16.6f, s8Rim + 2f, 9.2f, 0.23f);
            Rail("Bowl approach rail", new Vector2(586f, s8Rim + 2.1f),
                new Vector2(600f, s8Rim + 1.8f), s8Rim);
            Rail("Bowl exit rim rail", new Vector2(649f, s8Rim + 1.9f),
                new Vector2(665f, s8Rim + 1.7f), s8Rim);
            QuietFlat(653f - cursor.x);

            // S9 653 -> 731：三杆接力 + 跨沟，CP4。
            Segment("每落一杆重新蓄力，从 C 杆尾跳回主屋顶。", true,
                new Vector2(24f, 2.4f), 12f, checkpoint: false);
            AddCheckpoint(new Vector2(653f, cursor.y));
            // Scaffold relay 落台尾部按碰撞体由 662 收至 659.63：S9 入场平段 9f → 6.63f。
            Flat(6.63f);
            ScaffoldRelay();
            QuietFlat(731f - cursor.x);

            // S10 731 -> 812：重力环 + 加速环。
            // 两个固定长度圆环共占 77.06 m，81 m 段落仅剩 3.94 m 缓冲，
            // 因此把方案的 7/6/6 m 前序平段收为各 1 m，避免 QuietFlat 负宽度。
            // S10 原节奏闸门（Signal gate1，x≈787）已按需求移除。
            Segment("下坡入环，出环后直接加速进入第二环。", true,
                new Vector2(26f, 3.5f), 8f, checkpoint: false);
            QuietFlat(1f);
            GravityLoop(3.2f, false);
            QuietFlat(1f);
            QuietFlat(1f);
            BoostLoop(3.35f, false);
            QuietFlat(812f - cursor.x);

            Segment("越过脊背，蓄力跳上检修屋顶。顺着长下坡攒速，再贴坡口飞越终点前的缺口。", true,
                new Vector2(30f, 2.5f), checkpoint: false);
            AddCheckpoint(new Vector2(812f, cursor.y));
            QuietFlat(6f);
            ArcSlope(7f, 1.3f);
            QuietFlat(0.85f);
            ArcSlope(7.15f, -1.85f);
            RooftopStepsGap("Rideable deck - Scaffold spine", new Vector2(840.55f, cursor.y + 0.55f), 854f, charged: true);
            ArcSlope(13f, -5f);
            ArcLaunch(9.5f, 1.85f, 13.1f, 2.2f, runoutStart, 8.2f, releaseLead: 0.65f);
        }

        private void ScaffoldHoistCrossing()
        {
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            RooftopLift first = MovingPlatform(new Vector2(86.55f, -1.2f), 8.4f, 2f, 4.6f,
                phaseOffset: 0.12f, oneWay: true, name: "Scaffold hoist A");
            RooftopLift second = MovingPlatform(new Vector2(99.3f, -1.1f), 7.8f, 1.65f, 5.3f,
                phaseOffset: 0.54f, oneWay: true, name: "Scaffold hoist B");
            Sprite motor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StreetSkate/Art/Scaffold Hoist Motor.png");
            foreach (RooftopLift lift in new[] { first, second })
            {
                Vector2 dock = lift.transform.localPosition;
                var steel = new Color32(91, 126, 148, 255);
                structure.Beam(dock + new Vector2(-2.6f, -4f), dock + new Vector2(-2.6f, 4.8f), 0.21f, steel);
                structure.Beam(dock + new Vector2(2.6f, -4f), dock + new Vector2(2.6f, 4.8f), 0.21f, steel);
                structure.Beam(dock + new Vector2(-3.02f, 4.65f), dock + new Vector2(3.02f, 4.65f), 0.24f, steel);
                if (motor != null)
                {
                    Transform motorMount = new GameObject("Hoist motor carriage").transform;
                    motorMount.SetParent(lift.transform, false);
                    motorMount.localPosition = Vector2.down * 1.18f;
                    FitArtwork(motorMount, motor, new Vector2(8.1f, 2.82f), 3);
                }
            }

            Vector2 landing = new Vector2(108.2f, 0f);
            FrameTerrain(lip.x - 11f, landing.x + 6f, lip.y - 4.5f, lip.y + 5.2f, 8.4f, 0.26f);
            AddCrossingTags(lip, new Vector2(82.35f, 0.65f), 0.75f);
            AddCrossingTags(new Vector2(90.75f, 0.8f), new Vector2(95.4f, 0.45f), 0.8f);
            AddCrossingTags(new Vector2(103.2f, 0.45f), landing, 0.85f);
            FlushDeck("Rideable deck - Scaffold hoist approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            RecordLanding(landing);
            ResumeDeck(landing, 116f - landing.x, 0f);
        }

        private void ScaffoldRelay()
        {
            Vector2 lip = cursor;
            float floor = lip.y - 4.2f;
            Surface first = Rail("Scaffold relay A", new Vector2(666.4f, lip.y + 0.86f),
                new Vector2(677.2f, lip.y + 0.32f), floor, applyStageLift: false);
            Surface second = Rail("Scaffold relay B", new Vector2(683.55f, lip.y + 1.12f),
                new Vector2(694.6f, lip.y + 1.66f), floor, applyStageLift: false);
            Surface third = Rail("Scaffold relay C", new Vector2(701f, lip.y + 2f),
                new Vector2(709.25f, lip.y + 2.1f), floor, applyStageLift: false);
            TransferRails.Add(first.Collider);
            TransferRails.Add(second.Collider);
            TransferRails.Add(third.Collider);
            GapArrow(4.1f);
            GapArrow(0.8f);
            Arrow(first.End - new Vector2(0.75f, 0.14f), RailPitch(first));
            Arrow(second.End - new Vector2(0.75f, 0.14f), RailPitch(second));
            Arrow(third.End - new Vector2(0.75f, 0.14f), RailPitch(third));
            Vector2 landing = new Vector2(716f, lip.y + 1.9f);
            FrameTerrain(lip.x - 11f, landing.x + 18.5f, lip.y - 1f, landing.y + 2.7f, 9.5f, 0.27f);
            GapTo(landing, 14.5f, tagHeight: 0.5f, deckName: "Rideable deck - Scaffold relay");
        }

        private void ShiftChange()
        {
            Segment("从墙顶飞向第一座货台。", true, new Vector2(55f, 1f), 50f);
            Flat(7f);
            WallTransfer(3.9f, 3.15f, 13.8f, 1.64f, 1.04f, -0.42f);

            Segment("在货台前段落地，保持速度冲向下一面墙。", true,
                new Vector2(47f, 1f), checkpoint: false);
            Flat(3.5f);
            WallTransfer(3.8f, 3.4f, 16f, 1.63f, 0.9f, -0.3f, 18f);

            Segment("从最后一座货台跳过装卸沟。", false, new Vector2(6f, 0.8f), checkpoint: false);
            Flat(3.7f);
            Gap(3.55f, 0.37f, 13f);
        }

        private void Waterfront()
        {
            Segment("从外侧海堤滑入宽阔的排水碗池。", true, new Vector2(24f, -3.3f));
            Slope(13f, -1.65f);
            Bowl(2.7f, 13f, 7f, 12f);
            Flat(5f);

            Segment("从碗池出口跳上海堤，下方还有栈道。", true,
                new Vector2(29f, 0.2f), 24f);
            Bowl(2.8f, 11f, 5f, 10.8f);
            UpperDeck("Seawall cap", cursor + new Vector2(3.2f, 1.42f),
                cursor + new Vector2(15.2f, 1.26f));
            Slope(9f, -0.8f);
            Flat(6.7f);

            Segment("越过水面，沿斜堤回到岸上。", true, new Vector2(8f, 0.7f), checkpoint: false);
            Gap(4f, 0.2f, 15f, 1.21f, slopedLanding: true);
            Flat(5f);
        }

        private void Breakwater()
        {
            Segment("抓住波峰时机，跳上宽防波堤。", false, new Vector2(22f, 0.9f));
            Roller(16f, 1.35f);
            Flat(4.5f);
            Gap(3.55f, 0.1f, 12f);
            Slope(9f, 0.62f);

            Segment("在坡丘跳上高桥。走低处时，第一跳落稳后立即准备第二跳。", true,
                new Vector2(18f, 1.7f), 7f);
            Roller(14f, 1.32f);
            Crossing bridge = Gap(3.25f, 0.7f, 8.15f);
            UpperDeck("Broken bridge upper deck", bridge.Lip + new Vector2(-3.4f, 2.17f),
                new Vector2(bridge.Landing.x + 6.9f, bridge.Lip.y + 1.81f));

            Segment("从断桥跳到岸边滑杆，也可以走最后一块低平台。", true,
                new Vector2(10f, 1.15f), checkpoint: false);
            Crossing shore = Gap(3.72f, 0.05f, 16.5f);
            Rail("Shore coping", shore.Landing + new Vector2(-0.22f, 1.32f),
                shore.Landing + new Vector2(8.9f, 1.1f), shore.Landing.y);
            Flat(5f);
        }

        private void ContainerRoofs()
        {
            Segment("跳过第一摞集装箱。", true, new Vector2(19f, 1f));
            Slope(15f, 1.45f);
            Flat(4.5f);
            Gap(3.7f, 0.13f, 13f);

            Segment("高箱连接两根滑杆，低箱留有调整空间。", true,
                new Vector2(18f, 0.25f), 7f);
            Flat(7f);
            Vector2 edge = cursor;
            Surface first = Rail("High container connector", edge + new Vector2(2.3f, 0.90f),
                edge + new Vector2(10.55f, 0.48f), edge.y - 2.6f);
            Slope(9f, -2.45f);
            Flat(4.2f);
            Surface second = Rail("Low container connector", first.End + new Vector2(2.45f, -0.55f),
                first.End + new Vector2(10.5f, -0.74f), cursor.y);
            Gap(3.25f, 0.27f, 10f);

            Segment("跳上红色集装箱，或从低箱之间越过最后一道断口。", true,
                new Vector2(6f, 0.8f), checkpoint: false);
            UpperDeck("Red container roof", second.End + new Vector2(2.6f, 0.14f),
                second.End + new Vector2(11.6f, -0.17f), new Color32(230, 107, 95, 255));
            Gap(3.75f, 0.12f, 14f);
        }

        private void HarborCircuit()
        {
            Segment("沿港口坡道下滑，跳过第一道检修水道。", true, new Vector2(26f, -1.2f));
            Slope(19f, -1.45f);
            Flat(6f);
            Gap(3.55f, 0.25f, 17f);

            Segment("高速离开碗池，跳上圆环助跑道。", true, new Vector2(49f, 4.3f), 30f);
            Bowl(3.2f, 13f, 5f, 10.8f);
            BoostLoop(2.97f, true);

            Segment("越过港口入口，高处出口在对岸海堤。", true,
                new Vector2(11f, 1.5f), checkpoint: false);
            Crossing water = Gap(4.25f, 0.07f, 15.5f);
            UpperDeck("High harbor exit", water.Landing + new Vector2(0.2f, 1.35f),
                water.Landing + new Vector2(12.5f, 1.6f));
            Slope(10f, 0.55f);
        }
        private void AmberLine()
        {
            Segment("先用短滑杆热身，再进入高速屋顶区。", false, new Vector2(16f, 1.3f));
            Slope(12f, 1.35f);
            Rail("Warm-up coping", cursor + new Vector2(3.3f, 0.66f), cursor + new Vector2(11.4f, 0.62f), cursor.y);
            Flat(15f);

            Segment("在下坡前段跳上滑杆，也可沿低处检修道通过。", true,
                new Vector2(18f, 0.65f), 8f);
            Vector2 roof = cursor;
            Slope(15f, -2.2f);
            Flat(5.1f);
            Rail("Amber skylight rail", roof + new Vector2(9f, 0.05f),
                roof + new Vector2(19.2f, -0.26f), cursor.y);

            Segment("跳过庭院，落到倾斜的屋顶。", true, new Vector2(7f, 0.1f), checkpoint: false);
            Crossing court = Gap(4.25f, 0.18f, 18f, 0.8f, slopedLanding: true);
            UpperDeck("Courtyard sloping roof", court.Landing + new Vector2(-0.26f, 1.65f),
                court.Landing + new Vector2(11.2f, 1.07f));
            Flat(6f);
        }

        private void SunsetRelay()
        {
            Segment("跳上加速道进入第一个圆环，下方也有道路。", true,
                new Vector2(21f, 4.3f), 6f);
            BoostLoop(2.93f, true);
            Flat(6.5f);

            Segment("登上坡脊，跳上高处下坡道进入第二个圆环。", true,
                new Vector2(24f, 8.5f), 21f, checkpoint: false);
            GravityLoop(3.04f, true);

            Segment("跨向有标记的高处出口，低屋顶也能通过。", true, new Vector2(9f, 1.5f), checkpoint: false);
            Crossing roof = Gap(4.3f, 0.25f, 15.5f);
            UpperDeck("High sunset exit", roof.Landing + new Vector2(0.6f, 1.57f),
                roof.Landing + new Vector2(12.8f, 1.31f));
            Flat(5.5f);
        }

        private void LongShadows()
        {
            Segment("从墙面飞出，近处屋顶较宽，远处滑杆需要跳得更远。", true,
                new Vector2(55f, 1f), 49f);
            Flat(6f);
            Crossing first = WallTransfer(4.25f, 3.45f, 14f, 1.68f, exitRise: -0.53f);
            Rail("Far angled roof rail", first.Landing + new Vector2(3.1f, 1.19f),
                first.Landing + new Vector2(13.9f, 1.62f), first.Landing.y);

            Segment("从远端滑杆起跳，落到下段高台。", true, new Vector2(7f, 1.7f), checkpoint: false);
            Vector2 transition = cursor;
            UpperDeck("Raised approach ramp", transition + new Vector2(3.15f, 2.3f),
                transition + new Vector2(13.7f, 3.12f));
            Slope(12f, 1.1f);

            Segment("沿助跑道下滑加速，越过最后一道屋顶断口。", true,
                new Vector2(52f, 0.8f), checkpoint: false);
            WallTransfer(4.32f, 4.65f, 17f, 1.8f, exitRise: -0.74f, climb: 17f);
        }

        private void LastLight()
        {
            Segment("滑过深碗池，保持速度驶上宽屋顶。", true, new Vector2(22f, -4.5f));
            Bowl(4.55f, 17f, 7.5f, 16.8f);
            Flat(9f);

            Segment("坡道通向圆环助跑道，下方是主赛道。", true, new Vector2(28f, 4.75f), 9f);
            Slope(7f, 0.7f);
            BoostLoop(3.1f, true);

            Segment("两条路线都能越过下一道屋顶断口。", true, new Vector2(9f, 1.55f), checkpoint: false);
            Crossing roof = Gap(4.45f, 0.2f, 16f, 0.62f);
            UpperDeck("High roof after the loop", roof.Landing + new Vector2(-0.1f, 1.37f),
                roof.Landing + new Vector2(12.5f, 1.48f));
            Flat(6f);
        }

        private void NeonEntry()
        {
            Segment("滑下宽楼梯，试试上方的短滑杆。", false, new Vector2(11f, 0.55f));
            Flat(8f);
            Vector2 stair = cursor;
            Stairs(10, 0.19f, 0.97f);
            Rail("Neon stair rail", stair + new Vector2(-1.65f, 0.72f),
                cursor + new Vector2(1.2f, 0.68f), cursor.y);
            Flat(10.4f);

            Segment("两根滑杆交错排列，从低杆跳到高杆。", true, new Vector2(19f, 1.45f), 7f);
            Vector2 start = cursor;
            Surface first = Rail("Neon lower rail", start + new Vector2(6.4f, 0.74f),
                start + new Vector2(15.6f, 0.88f), start.y);
            Flat(16.35f);
            Crossing lane = Gap(3.35f, 0.18f, 12.6f);
            Rail("Neon upper rail", first.End + new Vector2(3.35f, 0.63f),
                first.End + new Vector2(15.9f, 0.41f), lane.Landing.y);

            Segment("沿第二根滑杆前进，落稳后跳向人行桥。", true, new Vector2(9f, 1.45f));
            Flat(6.5f);
            Crossing street = Gap(3.7f, 0.17f, 17f);
            UpperDeck("Sloped footbridge", street.Landing + new Vector2(-0.18f, 1.95f),
                street.Landing + new Vector2(11.8f, 1.05f));
        }

        private void NightFreight()
        {
            Segment("下坡加速，从墙顶看准两座货台。", true,
                new Vector2(54f, 1.1f), 50f);
            Flat(8f);
            WallTransfer(4.18f, 3.25f, 11.7f, 1.75f, 0.92f, -0.62f);

            Segment("上层货台较短，落地后继续冲向第二面墙。", true,
                new Vector2(16f, 3.5f), checkpoint: false);
            Slope(8f, 0.82f);
            WallTransfer(4.35f, 5.4f, 14.5f, 1.58f, 0.74f, -0.53f, 13f, 16.5f);

            Segment("上层平台跨过沟渠，走低处坡道时需要起跳。", true,
                new Vector2(10f, 0.35f), checkpoint: false);
            Slope(6f, -0.32f);
            Gap(3.3f, 0.15f, 13.3f, -0.18f);
        }

        private void SkylineRelay()
        {
            Segment("走高架圆环，或从下方检修道通过。", true, new Vector2(21f, 4.6f), 6f);
            BoostLoop(3.13f, true);
            Flat(4.8f);

            Segment("保持速度，飞离墙顶到另一座屋顶。", true, new Vector2(49f, 1.15f), checkpoint: false);
            WallTransfer(3.92f, 3.52f, 14.1f, 1.67f, 0.83f, -0.3f, 17f);

            Segment("从坡脊跳上高处下坡道，进入最后一个钢制圆环。", true,
                new Vector2(51f, 5.7f), 22f, checkpoint: false);
            GravityLoop(3.12f, true);
            // The high lane drops back to the main deck before the last Ollie.
            Flat(10f);
            Gap(3.95f, 0.29f, 15.2f);
        }

        private void MidnightRun()
        {
            Segment("持续推板滑入深碗池，保持出池速度。", true, new Vector2(19f, -5.9f));
            Bowl(5.25f, 17f, 7f, 15.8f);

            Segment("出碗池后跳上圆环，或滑向墙面助跑道。", true,
                new Vector2(21f, 4.7f), 6f);
            BoostLoop(3.23f, true);
            Flat(5f);

            Segment("上墙时保持速度，可选下层货台或有标记的高屋顶。", true,
                new Vector2(50f, 2f), checkpoint: false);
            Crossing wall = WallTransfer(4.45f, 5.0f, 13.4f, 1.85f, exitRise: -0.42f, climb: 17f);
            Vector2 highStart = wall.Landing + new Vector2(0.8f, 0.97f);
            Vector2 highEnd = cursor + new Vector2(10.7f, 0.78f);
            UpperDeck("Final high roof", highStart, highEnd);
            landings.Add(highStart);
            Gap(3.65f, 0.05f, 16.2f, 0.4f, slopedLanding: true);
        }
    }
}
