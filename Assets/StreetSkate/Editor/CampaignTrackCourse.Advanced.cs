using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void ShiftChange(float runoutStart)
        {
            Segment("过低栏后是两块裂板。落地当下准备短跳，板面闪橙就快塌了。", true,
                new Vector2(45f, 2f), checkpoint: false);
            Flat(28f - cursor.x);
            FinaleHurdle(0.74f);
            Flat(48f - cursor.x);
            RooftopStepsGap("Rideable deck - Shift warmup", new Vector2(56.7f, 0.4f), 72f, charged: true);
            Flat(79f - cursor.x);
            BreakawayCrossing(122f, 6.25f, 6.6f, 5.15f, 7.4f, 7.15f, 0.45f);

            CheckpointSection("三台吊舱交错升降。先看第一台的位置，再控制每一跳，把板落在吊舱前半段。", new Vector2(48f, 4f));
            Flat(156f - cursor.x);
            SuspendedLiftCrossing(6.6f, 5.15f, 6.9f, 220f,
                new LiftSpan(8.9f, 2.75f, 5.1f, 0.12f),
                new LiftSpan(9.25f, 2.95f, 5.8f, 0.51f),
                new LiftSpan(9.4f, 3.15f, 5.4f, 0.82f));

            CheckpointSection("看闸灯。等闸门打开再推板，沿深槽背坡积速，冲上圆环加速带。", new Vector2(64f, -9f));
            Flat(235f - cursor.x);
            TimingGate(cursor, 17f, 0.27f, covered: true);
            QuietFlat(264f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(306f, rim - 18.7f), new Vector2(346f, rim + 0.6f));
            QuietFlat(352f - cursor.x);
            BoostLoop(3.48f, false);
            QuietFlat(387f - cursor.x);

            CheckpointSection("弧形坡口后是更快塌落的裂板。保持滑行，板面发亮时及时跳离。", new Vector2(35f, 2f));
            Flat(406f - cursor.x);
            ArcLaunch(9f, 1.75f, 13.3f, 2f, 450f, 7.55f);
            Flat(462f - cursor.x);
            BreakawayCrossing(513f, 7.15f, 6.45f, 5.95f, 7.1f, 8.25f, 0.36f);
            FinaleHurdle(0.78f);
            QuietFlat(526f - cursor.x);

            CheckpointSection("沿三根斜杆逐段升高。速度快时轻蓄力上首杆，落杆后再蓄力。", new Vector2(44f, 3f));
            Flat(548f - cursor.x);
            RailCrossing(0.85f, 59.3f, 623f,
                new RailSpan(5.5f, 17.2f, 0.75f, 0.36f),
                new RailSpan(22.8f, 34.5f, 1.06f, 1.48f),
                new RailSpan(40.05f, 51.5f, 1.77f, 1.55f));
            Flat(641f - cursor.x);
            RooftopStepsGap("Rideable deck - Shift gantry exit", cursor + new Vector2(9.4f, -0.35f), 664f, charged: true);

            CheckpointSection("交班信号灯交替开合。闸门一开就过，裂板只撑半拍，落上去必须立刻再跳。", new Vector2(45f, 5f));
            QuietFlat(686f - cursor.x);
            TimingGate(cursor, 15f, 0.24f, covered: true);
            QuietFlat(706f - cursor.x);
            BreakawayCrossing(748f, 8.4f, 5.6f, 7.2f, 5.9f, 8.1f, 0.52f);
            FinaleHurdle(0.8f, cueLead: 3.35f);
            QuietFlat(775f - cursor.x);
            TimingGate(cursor, 13.5f, 0.62f, covered: true);
            QuietFlat(805f - cursor.x);

            CheckpointSection("穿过下沉的屋顶。先跳到斜面接住落点，再换成脊背短跨的节奏。", new Vector2(45f, -2f));
            QuietFlat(812f - cursor.x);
            ArcSlope(28f, -4f);
            ArcLaunch(9.5f, 1.8f, 13.45f, 2.2f, 884f, 7.55f);
            ArcSlope(12f, 1.42f);
            QuietFlat(0.85f);
            ArcSlope(11.15f, -0.95f);
            Flat(917f - cursor.x);
            RooftopStepsGap("Rideable deck - Shift spine", cursor + new Vector2(9.6f, 0.55f), 948f, charged: true);

            CheckpointSection("沿箭头持续推蹬。从助推坡自然飞越末端长断口，落回宽屋顶到达终点。", new Vector2(44f, 8f));
            QuietFlat(975f - cursor.x);
            AssistedCrossing(13.5f, 6.9f, 40f, 6.9f, runoutStart, 22.35f);
        }

        private void Waterfront(float runoutStart)
        {
            Segment("沿背坡跨沟。橙色巡检车会沿屋面往返，观察车头方向，等车靠近再抬板。", true,
                new Vector2(42f, -2f), checkpoint: false);
            Flat(25f - cursor.x);
            ArcSlope(21f, -3.5f);
            ArcLaunch(9f, 1.55f, 12.9f, 2.1f, 85f, 7.4f);
            Flat(106f - cursor.x);
            MaintenanceTrolley(cursor, 4.15f, 5.25f, 0.05f);
            QuietFlat(128f - cursor.x);

            CheckpointSection("长弧深槽后仍要持续推蹬。出槽看蓄力箭头，再跨过第一道排水口。", new Vector2(52f, -11f));
            QuietFlat(138f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(180f, rim - 19.5f), new Vector2(221f, rim + 0.65f));
            QuietFlat(229f - cursor.x);
            ArcLaunch(10f, 2.05f, 13.6f, 1.75f, 272f, 8f);

            CheckpointSection("短跳上窄台，落稳就接长跳。下一道断口的落点是向下倾斜的海堤。", new Vector2(41f, 3f));
            Flat(296f - cursor.x);
            MorningNarrowTransfer(2.5f, 0.64f, 6.8f, 12.4f, 2.75f, 347f, releaseLead: 0.5f);
            Flat(361f - cursor.x);
            MarkGapTakeoff(alternateTiming: true, charged: true);
            GapTo(cursor + new Vector2(10.4f, 0.52f), 20f, exitRise: -1.65f, slopedLanding: true,
                tagHeight: 2.15f, deckName: "Rideable deck - Seawall slope");
            QuietFlat(396f - cursor.x);

            CheckpointSection("三台巡检车反向巡线。看车头方向，贴地穿过第一台，再跳第二台。", new Vector2(58f, 5f));
            QuietFlat(414f - cursor.x);
            MaintenanceTrolley(cursor, 5.6f, 4.4f, 0.12f);
            Flat(446f - cursor.x);
            MaintenanceTrolley(cursor, 5.2f, 4.0f, 0.63f);
            QuietFlat(478f - cursor.x);
            ArcSlope(24f, -3.4f);
            QuietFlat(510f - cursor.x);
            MaintenanceTrolley(cursor, 6.1f, 4.9f, 0.34f);
            FinaleHurdle(0.85f, cueLead: 3.5f);
            QuietFlat(534f - cursor.x);

            CheckpointSection("潮位抬高，屋面只剩一条窄边。轻跳上窄台，落稳后立刻为长跳蓄力。", new Vector2(48f, 4f));
            Plate(cursor + Vector2.right * 1.3f);
            Plate(cursor + Vector2.right * 3f);
            QuietFlat(556f - cursor.x);
            MorningNarrowTransfer(2.44f, 0.66f, 7.2f, 12.6f, 2.7f, 610f, releaseLead: 0.44f);
            QuietFlat(620f - cursor.x);
            MaintenanceTrolley(cursor, 5.0f, 4.3f, 0.58f);
            QuietFlat(635f - cursor.x);

            CheckpointSection("潮站有两台巡检车，车速和起始方向不同。跨沟后先稳板，再判断第二台的位置。", new Vector2(38f, 2.5f));
            Flat(659f - cursor.x);
            MaintenanceTrolley(cursor, 5.35f, 4.95f, 0.3f);
            Flat(691f - cursor.x);
            RooftopStepsGap("Rideable deck - Trolley shed", cursor + new Vector2(10.85f, -0.65f), 726f, charged: true);
            MaintenanceTrolley(cursor, 5.6f, 4.45f, 0.71f);
            QuietFlat(752f - cursor.x);

            CheckpointSection("穿过第二道水槽，沿钢带进入大圆环。出环后保持速度跨过海风段。", new Vector2(48f, -7f));
            QuietFlat(760f - cursor.x);
            rim = cursor.y;
            RooftopStepsBowl(new Vector2(789f, rim - 12.8f), new Vector2(821f, rim + 0.65f));
            QuietFlat(829f - cursor.x);
            RooftopStepsGap("Rideable deck - Waterfront spillway", cursor + new Vector2(11.4f, -2.2f), 872f, charged: true);
            ArcSlope(878f - cursor.x, -2.8f);
            ArcLaunch(10f, 2f, 13.7f, 1.95f, 920f, 8f);

            CheckpointSection("瞄准向下的第一根杆，再跳向抬高的第二根，滑回检修屋顶。", new Vector2(48f, 3.5f));
            Flat(942f - cursor.x);
            RailCrossing(0.58f, 40f, 998f,
                new RailSpan(4.65f, 15.2f, 1.02f, 0.38f),
                new RailSpan(21.8f, 32.8f, 0.92f, 1.32f));

            CheckpointSection("沿最后一组箭头持续推蹬。借抬起的坡口一次飞过出海口。", new Vector2(57f, 8f));
            QuietFlat(1035f - cursor.x);
            AssistedCrossing(14.5f, 7.1f, 42.4f, 7.55f, runoutStart, 23.15f);
        }

        private void Breakwater(float runoutStart)
        {
            Segment("越过低栏再跨沟。到双标线按住跳跃低头穿管，出管后贴近屋檐松手。", true,
                new Vector2(53f, 2f), checkpoint: false);
            Flat(26f - cursor.x);
            FinaleHurdle(0.76f);
            Flat(51f - cursor.x);
            RooftopStepsGap("Rideable deck - Breakwater apron", new Vector2(60.4f, 0.5f), 81f, charged: true);
            CrouchDuct(cursor + Vector2.right * 3f, 14f);
            Flat(98.2f - cursor.x);
            Profile(3.3f, t => 0.8f * t * t, 0.12f);
            GapArrow(0.65f);
            RooftopStepsGap("Rideable deck - Duct exit", cursor + new Vector2(12.6f, -1.58f), 124f, charged: true);

            CheckpointSection("三台吊舱的升程不同。落台后先稳住板，再从边缘向下一台跳。", new Vector2(52f, 4.5f));
            Flat(151f - cursor.x);
            SuspendedLiftCrossing(7.05f, 5.45f, 7.3f, 224f,
                new LiftSpan(9.45f, 3.05f, 5.6f, 0.18f),
                new LiftSpan(10f, 3.25f, 6.1f, 0.57f),
                new LiftSpan(10.8f, 3.5f, 5.8f, 0.86f));

            CheckpointSection("红灯在警示条前刹车。过闸后看金色分线箭头，准备选走上层或下层。", new Vector2(31f, 2.5f));
            Flat(246f - cursor.x);
            TimingGate(cursor, 18f, 0.48f, covered: true);
            Flat(280f - cursor.x);

            CheckpointSection("精准起跳抓上层金杆。不起跳可沿下层深弧通行，两线在上坡尽头汇合。", new Vector2(47f, -5f), 13f);
            ArcSlope(10f, 0.72f);
            LayeredSeawall(405f);

            CheckpointSection("先沿下坡进入重力环，再踩钢带过加速环。第二环后提前轻跳护栏。", new Vector2(52f, 5f));
            QuietFlat(414f - cursor.x);
            GravityLoop(4.06f, false);
            QuietFlat(479f - cursor.x);
            BoostLoop(4.2f, false);
            QuietFlat(529f - cursor.x);
            FinaleHurdle(0.85f, cueLead: 3.6f);
            QuietFlat(555f - cursor.x);

            CheckpointSection("按住跳跃低头穿过长管，再松手跨沟。过双标线收速，为窄台后的下一跳留出距离。", new Vector2(44f, 2f));
            QuietFlat(577f - cursor.x);
            CrouchDuct(cursor, 15.25f);
            QuietFlat(592.4f - cursor.x);
            Profile(3.1f, t => 0.92f * t * t, 0.12f);
            GapArrow(0.68f);
            RooftopStepsGap("Rideable deck - Seawall duct exit", cursor + new Vector2(14.25f, -3.72f), 626f, charged: true);
            Flat(623f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.7f);
            Flat(634f - cursor.x);
            MorningNarrowTransfer(2.53f, 0.68f, 8.8f, 12.65f, 2.85f, 700f, releaseLead: 0.5f);

            CheckpointSection("穿过更深的海堤弧槽，连续通过大圆环，出环后沿标线收住速度。", new Vector2(50f, -12f));
            QuietFlat(708f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(747f, rim - 20.55f), new Vector2(790f, rim + 0.67f));
            QuietFlat(796f - cursor.x);
            BoostLoop(4.27f, false);
            QuietFlat(830f - cursor.x);
            GravityLoop(4.32f, false);
            QuietFlat(895f - cursor.x);

            CheckpointSection("经过双标线先收速度，再轻蓄力上首杆。每根杆尾单独接跳，第三根之后落回混凝土坪。", new Vector2(44f, 3.5f));
            Flat(905f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            Flat(921f - cursor.x);
            RailCrossing(0.75f, 60f, 1003f,
                new RailSpan(5.5f, 17.3f, 0.92f, 0.35f),
                new RailSpan(23.1f, 34.9f, 1.0f, 1.52f),
                new RailSpan(40.5f, 52.7f, 1.65f, 1.45f));
            Flat(1017f - cursor.x);
            RooftopStepsGap("Rideable deck - Breakwater exit", cursor + new Vector2(10.15f, -0.28f), 1052f, charged: true);

            CheckpointSection("踩上最后的加速坡，保持推蹬。飞过防波堤出口，宽斜坪接住落点。", new Vector2(59f, 9f));
            QuietFlat(1090f - cursor.x);
            AssistedCrossing(15f, 7.25f, 45f, 7.65f, runoutStart, 24.35f, releaseInset: 0.75f);
        }

        private void LayeredSeawall(float exitX)
        {
            Vector2 ridge = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            const float depth = 20.25f;
            RooftopStepsBowl(new Vector2(335f, ridge.y - depth), new Vector2(390f, ridge.y + 0.54f));
            Surface first = Rail("Seawall high rail entry", new Vector2(297f, ridge.y + 2.44f),
                new Vector2(316.5f, ridge.y + 1.88f), ridge.y - 0.8f, applyStageLift: false);
            Surface second = Rail("Seawall high rail exit", new Vector2(322.45f, ridge.y + 1.53f),
                new Vector2(344f, ridge.y + 1.22f), ridge.y - 2.8f, applyStageLift: false);
            UpperDeck("Seawall upper bank", new Vector2(349f, ridge.y + 0.88f), new Vector2(393f, ridge.y + 0.69f),
                new Color32(219, 204, 154, 255), track: true);
            Arrow(first.End - new Vector2(0.7f, 0.14f), RailPitch(first));
            Arrow(second.End - new Vector2(0.7f, 0.14f), RailPitch(second));
            FrameTerrain(ridge.x - 8f, exitX, ridge.y - depth, ridge.y + 8.5f, 13f, 0.23f);
            Flat(exitX - cursor.x);
        }


        private void ContainerRoofs(float runoutStart)
        {
            Segment("货柜屋面高低交错。沿坡蓄速，越过缺口后抬板过低栏。", true,
                new Vector2(50f, 3f), checkpoint: false);
            Flat(21f - cursor.x);
            ArcSlope(18f, -3.8f);
            ArcSlope(18f, 4.2f);
            RooftopStepsGap("Rideable deck - Container stack", cursor + new Vector2(10.3f, -1.4f), 94f, charged: true);
            FinaleHurdle(0.83f, cueLead: 3.25f);
            Flat(119f - cursor.x);

            CheckpointSection("先过两台吊舱。看顶部滑轮，末班吊舱贴近出口高度时再起跳。", new Vector2(48f, 8f));
            Flat(143f - cursor.x);
            SuspendedLiftCrossing(7.2f, 5.75f, 7.55f, 197f,
                new LiftSpan(9.9f, 3.2f, 5.75f, 0.14f),
                new LiftSpan(11.15f, 3.45f, 6.15f, 0.62f));
            ArcSlope(17f, 2.15f);
            Flat(224f - cursor.x);

            CheckpointSection("下坡过第一环，再踩钢带过第二环。双标线后降速，短跳接窄台。", new Vector2(51f, 5f));
            QuietFlat(239f - cursor.x);
            GravityLoop(4.28f, false);
            QuietFlat(306f - cursor.x);
            BoostLoop(4.38f, false);
            QuietFlat(337f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.65f);
            Flat(351f - cursor.x);
            MorningNarrowTransfer(2.6f, 0.67f, 8.3f, 12.95f, 3.05f, 409f, releaseLead: 0.51f);

            CheckpointSection("在橙色感应条上按住刹车直到绿灯亮。松开刹车，两跳赶过限时桥。", new Vector2(46f, 4f));
            Flat(446f - cursor.x);
            BrakeBridgeCrossing(490f, 7.2f, 13.45f, 8.65f, 6.3f);
            ArcSlope(21f, -4.17f);
            Flat(519f - cursor.x);

            CheckpointSection("从深弧槽底一路推蹬，出槽爬上更大的重力环。", new Vector2(53f, -13f));
            QuietFlat(528f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(570f, rim - 21.4f), new Vector2(617f, rim + 0.45f));
            QuietFlat(630f - cursor.x);
            GravityLoop(4.48f, false);
            QuietFlat(697f - cursor.x);

            CheckpointSection("第二组吊舱升得更高，离得更远。到双标线先刹车，等离台边缘再跳。", new Vector2(54f, 9f));
            Flat(705f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            Flat(729f - cursor.x);
            SuspendedLiftCrossing(7.65f, 5.85f, 7.75f, 784f,
                new LiftSpan(10.65f, 3.65f, 6.2f, 0.35f),
                new LiftSpan(12.1f, 3.85f, 6.65f, 0.65f));
            ArcSlope(19f, -2.5f);
            Flat(819f - cursor.x);

            CheckpointSection("三根杆先下后上。看每根末端的箭头，只蓄到刚好够下一根。", new Vector2(42f, 4f));
            Flat(846f - cursor.x);
            RailCrossing(0.55f, 61.7f, 927f,
                new RailSpan(5.65f, 18.1f, 0.94f, 0.22f),
                new RailSpan(23.85f, 36.1f, 0.38f, 0.97f),
                new RailSpan(42.02f, 54.4f, 1.1f, 1.4f));
            ArcSlope(17f, 3.21f);
            Flat(968f - cursor.x);

            CheckpointSection("出环见到双标线就提前刹车。第二座桥的开放时间更短，亮绿后立即推蹬、接两跳。", new Vector2(49f, 7f));
            QuietFlat(981f - cursor.x);
            BoostLoop(4.56f, false);
            QuietFlat(1022f - cursor.x);
            Plate(cursor);
            QuietFlat(1066f - cursor.x);
            BrakeBridgeCrossing(1112f, 8.05f, 13.15f, 9.15f, 5.35f);
            ArcSlope(15f, -2.31f);
            QuietFlat(1129f - cursor.x);

            CheckpointSection("沿货柜吊臂的坡面保持推蹬，飞过主通道，落到终点卸货坪。", new Vector2(62f, 11f));
            QuietFlat(1156f - cursor.x);
            AssistedCrossing(15.5f, 7.55f, 49f, 8.05f, runoutStart, 25.3f, releaseInset: 0.75f);
        }


        private void HarborCircuit(float runoutStart)
        {
            Segment("先顺着港区的三段起伏压低身位。快出坡时蓄力，落地后看黄栏。", true,
                new Vector2(57f, 4f), checkpoint: false);
            Flat(22f - cursor.x);
            ArcSlope(15f, 2.65f);
            ArcSlope(18f, -5.45f);
            ArcSlope(12f, 2.83f);
            RooftopStepsGap("Rideable deck - Harbor shed", cursor + new Vector2(10.9f, -1.05f), 104f, charged: true);
            Flat(109f - cursor.x);
            FinaleHurdle(0.81f, cueLead: 3.45f);
            Flat(132f - cursor.x);

            CheckpointSection("第一组吊舱斜向移动。盯住舱边，先落稳，再向正在靠近的下一台跳。", new Vector2(52f, 8f));
            Flat(158f - cursor.x);
            SuspendedLiftCrossing(7.35f, 5.8f, 7.55f, 214f,
                new LiftSpan(10.9f, 3.6f, 6.1f, 0.23f, 1.45f),
                new LiftSpan(12.95f, 3.85f, 6.35f, 0.66f, -1.6f));
            ArcSlope(16f, 2.55f);
            Flat(236f - cursor.x);

            CheckpointSection("低位重力环接加速环。出环收一点速度，贴坡起跳，让横沟里的第一口风井托高滑板。", new Vector2(51f, 7f));
            QuietFlat(249f - cursor.x);
            GravityLoop(4.55f, false);
            QuietFlat(317f - cursor.x);
            BoostLoop(4.64f, false);
            QuietFlat(344f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.8f);
            QuietFlat(364f - cursor.x);
            Profile(8.8f, t => 1.95f * t * t, 0.15f);
            WindCrossing(409f, 23.35f, 3.1f);

            CheckpointSection("落入第一道潮槽后持续推蹬。越过中间隆起时贴地，紧接着下第二道弧。", new Vector2(55f, -15f));
            QuietFlat(421f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(462f, rim - 22.15f), new Vector2(510f, rim + 0.62f));
            RooftopStepsBowl(new Vector2(539f, rim - 12.72f), new Vector2(572f, rim + 0.35f));
            QuietFlat(589f - cursor.x);

            CheckpointSection("先滑上斜杆，再下落抓第二杆。两根杆的尾端都留有跳到下一段的标记。", new Vector2(51f, 5f));
            QuietFlat(596f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            Flat(620f - cursor.x);
            RailCrossing(-0.95f, 42.8f, 684f,
                new RailSpan(5.8f, 19.55f, 0.65f, 1.31f),
                new RailSpan(25.65f, 36.2f, 0.66f, 0.2f));
            ArcSlope(16f, -1.9f);
            Flat(714f - cursor.x);

            CheckpointSection("第二组吊舱的斜移更大。双标线开始稳速度，末端等台面升高再跳回屋面。", new Vector2(53f, 9f));
            Flat(723f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.9f);
            Flat(744f - cursor.x);
            SuspendedLiftCrossing(7.35f, 6.15f, 8.15f, 802f,
                new LiftSpan(12.1f, 4f, 6.45f, 0.42f, 1.55f),
                new LiftSpan(12.2f, 4.2f, 6.85f, 0.78f, -1.9f));
            ArcSlope(19f, 2.7f);
            Flat(845f - cursor.x);

            CheckpointSection("过双环和矮栏后看风井。风箭亮青色再起跳，橙色时先停在屋面等待下一阵。", new Vector2(55f, 7f));
            QuietFlat(858f - cursor.x);
            GravityLoop(4.72f, false, extraDrop: 1.1f);
            QuietFlat(922f - cursor.x);
            BoostLoop(4.81f, false);
            QuietFlat(965f - cursor.x);
            FinaleHurdle(0.88f, cueLead: 3.7f);
            QuietFlat(986f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            QuietFlat(993f - cursor.x);
            Profile(7.65f, t => 1.5f * t * t, 0.15f);
            WindCrossing(1041f, 27.65f, 3.35f, calmCycle: 4.6f);

            CheckpointSection("最后一个环后有两条屋顶缝。斜落到长屋面后继续推蹬，下一跳靠近边缘再松手。", new Vector2(56f, 7f));
            QuietFlat(1056f - cursor.x);
            BoostLoop(4.88f, false);
            QuietFlat(1108f - cursor.x);
            RooftopStepsGap("Rideable deck - Harbor lower apron", cursor + new Vector2(11.4f, -0.72f), 1153f, charged: true);
            RooftopStepsGap("Rideable deck - Harbor signal approach", cursor + new Vector2(12.25f, 0.3f), 1200f, charged: true);

            CheckpointSection("保持推蹬冲上船坞斜坡，直接飞越港池入口，落到灯柱后方。", new Vector2(62f, 11f));
            QuietFlat(1242f - cursor.x);
            AssistedCrossing(16f, 7.75f, 53f, 8.2f, runoutStart, 26.35f, releaseInset: 0.75f);
        }


        private void AmberLine(float runoutStart)
        {
            Segment("从金色屋面起步。跨过长缝后先轻跳上窄台，再沿上挑坡跳过第二道缺口。", true,
                new Vector2(48f, 5f), checkpoint: false);
            Flat(23f - cursor.x);
            ArcSlope(23f, -4.35f);
            ArcSlope(23f, 4.95f);
            RooftopStepsGap("Rideable deck - Amber factory", cursor + new Vector2(11.2f, -0.65f), 103f, charged: true);
            Flat(113f - cursor.x);
            MorningNarrowTransfer(2.7f, 0.62f, 8.25f, 13.35f, 2.95f, 167f, releaseLead: 0.54f);

            CheckpointSection("先过两台错向斜移吊舱。末台接坡后贴着弧面滑下去。", new Vector2(54f, 9f));
            Flat(190f - cursor.x);
            SuspendedLiftCrossing(7.25f, 5.95f, 7.9f, 251f,
                new LiftSpan(11.4f, 3.8f, 6.25f, 0.16f, 1.15f),
                new LiftSpan(12.7f, 4.1f, 6.55f, 0.59f, -1.35f));
            ArcSlope(24f, -5.15f);
            ArcSlope(24f, 4.25f);
            Flat(319f - cursor.x);

            CheckpointSection("进重力环后继续推蹬，接仓顶加速环。过第二环后提前轻跳护栏。", new Vector2(55f, 7f));
            QuietFlat(331f - cursor.x);
            GravityLoop(4.76f, false, extraDrop: 0.75f);
            QuietFlat(397f - cursor.x);
            BoostLoop(4.84f, false);
            QuietFlat(443f - cursor.x);
            FinaleHurdle(0.88f, cueLead: 3.75f);
            QuietFlat(471f - cursor.x);

            CheckpointSection("三根磨杆依次给闸门供电。每根磨到感应灯变绿再离杆，短跳经过窄台接下一根。", new Vector2(45f, 4f));
            Flat(477f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.8f);
            Flat(490f - cursor.x);
            RailCrossing(-1.12f, 42.35f, 541.3f,
                new RailSpan(5.62f, 18.25f, 0.71f, 1.25f),
                new RailSpan(24.1f, 36.05f, 0.51f, -0.29f));
            RooftopStepsGap("Rideable deck - Amber narrow relay", cursor + new Vector2(2.7f, 0.68f), 559.65f, charged: false);
            RailCrossing(0.85f, 32.65f, 609f, new RailSpan(5.72f, 26.15f, 0.76f, 1.27f));
            GrindInterlock(cursor, 0.26f);
            Flat(618f - cursor.x);
            ArcSlope(9f, -1.95f);
            ArcLaunch(9.5f, 2.35f, 13.8f, 3.2f, 681f, 8.25f, releaseLead: 0.54f);

            CheckpointSection("弧槽把路线切到货场底部。沿长上坡出槽踩钢带，再爬上大圆环。", new Vector2(57f, -16f));
            QuietFlat(694f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(741f, rim - 22.9f), new Vector2(792f, rim + 0.48f));
            QuietFlat(802f - cursor.x);
            BoostLoop(4.95f, false);
            QuietFlat(841f - cursor.x);

            CheckpointSection("双标线开始收速度。三台斜移吊舱依次升降，等下一块台面接近再跳。", new Vector2(58f, 10f));
            Flat(849f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.8f);
            Flat(870f - cursor.x);
            SuspendedLiftCrossing(7.45f, 5.95f, 8.05f, 947f,
                new LiftSpan(11.8f, 4.05f, 6.85f, 0.37f, 1.1f),
                new LiftSpan(12.6f, 4.25f, 6.85f, 0.2f, -1.45f),
                new LiftSpan(13.15f, 4.45f, 6.85f, 0.03f, 1.3f));
            ArcSlope(20f, -2.9f);
            Flat(977f - cursor.x);

            CheckpointSection("下坡入环后沿轨道连续转第二圈。看清低栏，落稳再跳到对面仓房。", new Vector2(55f, 6f));
            QuietFlat(993f - cursor.x);
            GravityLoop(4.98f, false, extraDrop: 1.15f);
            QuietFlat(1058f - cursor.x);
            BoostLoop(5.03f, false);
            QuietFlat(1108f - cursor.x);
            FinaleHurdle(0.92f, cueLead: 5.15f);
            QuietFlat(1133f - cursor.x);
            RooftopStepsGap("Rideable deck - Amber lower deck", cursor + new Vector2(11.4f, -0.9f), 1182f, charged: true);

            CheckpointSection("先滑落一层跨沟，再逆上挑坡飞高一点。下一个检查点之后才是终点发射坡。", new Vector2(49f, 7f));
            ArcSlope(21f, -3.25f);
            RooftopStepsGap("Rideable deck - Amber switchback", cursor + new Vector2(11.3f, -0.42f), 1233f, charged: true);
            ArcLaunch(10.15f, 2.16f, 15.25f, 3f, 1287f, 8.55f, releaseLead: 0.56f);

            CheckpointSection("沿最后一段坡保持推蹬，飞过货场主线，落到对面宽平台。", new Vector2(66f, 12f));
            QuietFlat(1310f - cursor.x);
            AssistedCrossing(16.5f, 8.15f, 57f, 8.65f, runoutStart, 27.25f, releaseInset: 0.8f);
        }


        private void SunsetRelay(float runoutStart)
        {
            Segment("先跨卸货沟，再瞄准带弹簧的窄台。脚下压到弹板会自动弹向对岸。", true,
                new Vector2(52f, 5f), checkpoint: false);
            Flat(25f - cursor.x);
            ArcSlope(18f, 3.3f);
            ArcSlope(22f, -4.5f);
            RooftopStepsGap("Rideable deck - Sunset staging roof", cursor + new Vector2(11.7f, -0.8f), 101f, charged: true);
            Flat(106f - cursor.x);
            SpringCrossing(150f, 7.85f, new SpringSpan(6f, 21.4f, 0.95f, 18.8f, 16.3f));

            CheckpointSection("过双标线时先收速度。吊舱一升一降，台面接近时再换舱。", new Vector2(61f, 9f));
            Flat(156f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.9f);
            Flat(176f - cursor.x);
            SuspendedLiftCrossing(7.45f, 6f, 8.1f, 237f, 0.9f,
                new LiftSpan(11.65f, 4f, 6.4f, 0.26f, 1.25f),
                new LiftSpan(13.15f, 4.3f, 6.65f, 0.59f, -1.5f));
            ArcSlope(25f, 5.3f);
            ArcSlope(17f, -2.2f);
            Flat(292f - cursor.x);

            CheckpointSection("下坡入第一个环，出环保持推蹬，几步后就是第二环。离开钢带后准备跨沟。", new Vector2(57f, 7f));
            QuietFlat(306f - cursor.x);
            GravityLoop(4.94f, false, extraDrop: 1.2f);
            QuietFlat(3.8f);
            BoostLoop(5.05f, false);
            QuietFlat(416f - cursor.x);
            ArcSlope(13f, -1.45f);
            RooftopStepsGap("Rideable deck - Sunset inner span", cursor + new Vector2(12.2f, -0.52f), 486f, charged: true);

            CheckpointSection("连续两道深弧。第一次出弧贴地进入下一道槽，最后一段上坡持续推蹬。", new Vector2(58f, -17f));
            QuietFlat(501f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(549f, rim - 23.65f), new Vector2(602f, rim + 0.46f));
            RooftopStepsBowl(new Vector2(635f, rim - 18.2f), new Vector2(674f, rim + 0.78f));
            QuietFlat(692f - cursor.x);

            CheckpointSection("从双弧上来后，在双标线收速。越过三根错位的磨杆，弧坡落向吊舱区。", new Vector2(49f, 5f));
            Flat(701f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.8f);
            Flat(722f - cursor.x);
            RailCrossing(0.1f, 61.3f, 801f,
                new RailSpan(5.75f, 18.5f, 0.77f, 1.22f),
                new RailSpan(24.25f, 36.35f, 0.66f, 0.15f),
                new RailSpan(42.1f, 53.85f, 0.39f, 0.52f));
            ArcSlope(21f, -2.85f);
            Flat(833f - cursor.x);

            CheckpointSection("三台吊舱会斜向抬升。跨出去踩上钢带，顺势跑过安全坪前的圆环。", new Vector2(58f, 10f));
            Flat(854f - cursor.x);
            SuspendedLiftCrossing(7.45f, 6.05f, 8.3f, 929f,
                new LiftSpan(12.2f, 4.3f, 7.05f, 0.38f, 1.4f),
                new LiftSpan(12.9f, 4.55f, 7.05f, 0.22f, -1.6f),
                new LiftSpan(13.55f, 4.75f, 7.05f, 0.06f, 1.5f));
            QuietFlat(934f - cursor.x);
            BoostLoop(5.14f, false, stripLength: 22.5f);
            QuietFlat(973f - cursor.x);

            CheckpointSection("这里还有一组连环。第二环之后速度最高，看到前移的黄标就抬板过栏。", new Vector2(57f, 9f));
            QuietFlat(984f - cursor.x);
            GravityLoop(5.18f, false, extraDrop: 2.05f);
            QuietFlat(3.8f);
            BoostLoop(5.22f, false);
            QuietFlat(1102f - cursor.x);
            FinaleHurdle(0.94f, cueLead: 5.2f);
            QuietFlat(1142f - cursor.x);

            CheckpointSection("最后一环后收一点速度，落上第一块弹板。两块弹板连续抛送，落回屋面后再准备窄台短跳。", new Vector2(55f, 9f));
            QuietFlat(1153f - cursor.x);
            BoostLoop(5.27f, false);
            QuietFlat(1182f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            QuietFlat(1200f - cursor.x);
            SpringCrossing(1274f, 8.95f, new SpringSpan(6.25f, 17.9f, 0.65f, 17.65f, 14.6f),
                new SpringSpan(7.2f, 25f, 1.45f, 23.4f, 17.45f));
            ArcSlope(20f, -1.32f);
            Flat(1297f - cursor.x);
            Flat(1304f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.55f);
            Flat(1317f - cursor.x);
            MorningNarrowTransfer(2.8f, 0.69f, 8.1f, 13.7f, 3.25f, 1370f, releaseLead: 0.53f);

            CheckpointSection("冲上长坡抛过排水渠，空中沿灯点方向走，落在灯带内。", new Vector2(69f, 13f));
            QuietFlat(1386f - cursor.x);
            AssistedCrossing(17f, 8.4f, 60.5f, 8.85f, runoutStart, 28.2f, releaseInset: 0.85f);
        }


        private void LongShadows(float runoutStart)
        {
            Segment("终段从屋脊起步。先跨宽沟，再把短跳落在窄台前半段。", true,
                new Vector2(60f, 6f), checkpoint: false);
            Flat(25f - cursor.x);
            ArcSlope(18f, 3.35f);
            ArcSlope(19f, -4.75f);
            RooftopStepsGap("Rideable deck - Skyline staging", cursor + new Vector2(12f, -0.81f), 102f, charged: true);
            Flat(111f - cursor.x);
            MorningNarrowTransfer(2.83f, 0.68f, 8.25f, 13.65f, 3.15f, 152f, releaseLead: 0.52f);

            CheckpointSection("前组三台吊舱沿斜线交错升降。双标线减速，台面接近就准备换舱。", new Vector2(62f, 10f));
            Flat(159f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 1.85f);
            Flat(180f - cursor.x);
            SuspendedLiftCrossing(7.5f, 6.08f, 8.3f, 257f,
                new LiftSpan(12.35f, 4.2f, 7.05f, 0.36f, 1.45f),
                new LiftSpan(13f, 4.45f, 7.05f, 0.2f, -1.65f),
                new LiftSpan(13.5f, 4.65f, 7.05f, 0.04f, 1.55f));
            ArcSlope(21f, 4.05f);
            ArcSlope(18f, -2.75f);
            Flat(309f - cursor.x);

            CheckpointSection("重力环和加速环相连。出环仍然很快，看到提前的黄标就抬板。", new Vector2(56f, 7f));
            QuietFlat(323f - cursor.x);
            GravityLoop(5.2f, false, extraDrop: 1.9f);
            QuietFlat(3.75f);
            BoostLoop(5.28f, false, stripLength: 15.5f);
            QuietFlat(446f - cursor.x);
            FinaleHurdle(0.95f, cueLead: 5.35f);
            QuietFlat(478f - cursor.x);

            CheckpointSection("沿屋脊沉进最深的弧槽，再顺着紧接的第二槽进入钢环。", new Vector2(64f, -18f));
            QuietFlat(493f - cursor.x);
            float rim = cursor.y;
            RooftopStepsBowl(new Vector2(544f, rim - 24.6f), new Vector2(600f, rim + 0.35f));
            RooftopStepsBowl(new Vector2(631f, rim - 16.35f), new Vector2(666f, rim + 0.52f));
            QuietFlat(674f - cursor.x);
            BoostLoop(5.33f, false, stripLength: 17.5f);
            QuietFlat(711f - cursor.x);

            CheckpointSection("双标线后轻蓄力进四连杆。杆尾接跳，第三根转升，第四根下切到屋面。", new Vector2(53f, 5f));
            Flat(719f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2f);
            Flat(744f - cursor.x);
            RailCrossing(-0.42f, 82.6f, 847f,
                new RailSpan(5.7f, 18.65f, 0.73f, 1.05f),
                new RailSpan(24.48f, 37.3f, 0.56f, 0.22f),
                new RailSpan(43.12f, 56.15f, 0.43f, 0.93f),
                new RailSpan(61.8f, 75.55f, 0.55f, 0.44f));
            ArcSlope(17f, -2.15f);
            Flat(870f - cursor.x);

            CheckpointSection("后三台升得最高。等台面靠近时再跳，落回屋面后沿长钢带加速。", new Vector2(64f, 11f));
            Flat(893f - cursor.x);
            SuspendedLiftCrossing(7.7f, 6.28f, 8.45f, 971f, 0.95f,
                new LiftSpan(12.7f, 4.7f, 7.28f, 0.39f, 1.55f),
                new LiftSpan(13.3f, 4.95f, 7.28f, 0.23f, -1.75f),
                new LiftSpan(14.2f, 5.2f, 7.28f, 0.07f, 1.65f));
            QuietFlat(980f - cursor.x);
            BoostLoop(5.41f, false, stripLength: 23.5f);
            QuietFlat(1022f - cursor.x);

            CheckpointSection("三连环从这里开始。连续推蹬让三个环都进得去，出环再收速度准备跨屋顶。", new Vector2(63f, 9f));
            QuietFlat(1032f - cursor.x);
            GravityLoop(5.46f, false, extraDrop: 3.15f);
            QuietFlat(3.9f);
            BoostLoop(5.52f, false, stripLength: 16.5f);
            QuietFlat(4.5f);
            BoostLoop(5.59f, false, stripLength: 17.8f);
            QuietFlat(1171f - cursor.x);
            Plate(cursor);
            Plate(cursor + Vector2.right * 2.15f);
            QuietFlat(1191f - cursor.x);

            CheckpointSection("沿上挑坡跨过第一道屋顶沟。前方检查点之后是空翻验招台。", new Vector2(61f, 8f));
            QuietFlat(1206f - cursor.x);
            ArcLaunch(10f, 2.35f, 13.75f, 2.15f, 1248f, 8.9f,
                "Rideable deck - Skyline upper deck", releaseLead: 0.48f);

            CheckpointSection("从上挑坡蓄力跳出，空中点刹做后空翻。板稳稳落到对街，验招台会给发射坡供电。",
                new Vector2(49f, 7.5f));
            QuietFlat(1254f - cursor.x);
            ArcSlope(11.15f, -3.45f);
            ArcLaunch(9.55f, 2.65f, 15.65f, 3.9f, 1312f, 8.85f, releaseLead: 0.42f);

            RooftopStuntBeacon beacon = StuntBeacon(cursor - Vector2.right * 12f, new Vector2(1272.5f, 1275.4f),
                new Vector2(1289.7f, 1310.5f), 1323.5f);
            Segment("验招台亮绿后保持推蹬通过双标线。第一座发射坡去往接力屋顶。", true,
                new Vector2(70f, 12f), checkpoint: false);
            QuietFlat(1329f - cursor.x);
            AssistedCrossing(16.6f, 8.05f, 54.1f, 8.3f, 1410f, 26.8f, releaseInset: 0.8f, stuntBeacon: beacon);
            ArcSlope(19f, 3.45f);
            QuietFlat(1436f - cursor.x);

            CheckpointSection("顺着屋脊下滑再收上来，冲过最后一座发射坡，完成全线最长的一跳。", new Vector2(72f, 13f));
            QuietFlat(1446f - cursor.x);
            ArcSlope(20f, -3.2f);
            ArcSlope(18f, 2.2f);
            QuietFlat(1490f - cursor.x);
            AssistedCrossing(18.1f, 8.85f, 64.5f, 9.35f, runoutStart, 29.45f, releaseInset: 0.9f, cameraTop: 14.3f);
        }

        private int checkpointSections;

        /// <summary>
        /// 后半程只在奇数段给检查点：失败成本约为原来的两倍，玩家必须把一段连起来才算过。
        /// 偶数段仍保留提示与镜头，只是不再当作重生点。
        /// </summary>
        private void CheckpointSection(string cue, Vector2 landmark, float branchOffset = -1f)
        {
            checkpointSections++;
            Segment(cue, true, landmark, branchOffset, checkpoint: false);
            if (checkpointSections % 2 == 1)
            {
                AddCheckpoint(cursor);
            }
        }

        private int suspendedLiftCount;

        private readonly struct LiftSpan
        {
            public readonly float Width;
            public readonly float Travel;
            public readonly float Period;
            public readonly float Phase;
            public readonly float HorizontalTravel;

            public LiftSpan(float width, float travel, float period, float phase, float horizontalTravel = 0f)
            {
                Width = width;
                Travel = travel;
                Period = period;
                Phase = phase;
                HorizontalTravel = horizontalTravel;
            }
        }

        private void SuspendedLiftCrossing(float firstGap, float innerGap, float lastGap, float exitX, params LiftSpan[] spans)
        {
            SuspendedLiftCrossing(firstGap, innerGap, lastGap, exitX, 0.2f, spans);
        }

        private void SuspendedLiftCrossing(float firstGap, float innerGap, float lastGap, float exitX, float landingDrop,
            params LiftSpan[] spans)
        {
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            Sprite motor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StreetSkate/Art/Scaffold Hoist Motor.png");
            var finish = lip;
            for (int index = 0; index < spans.Length; index++)
            {
                LiftSpan span = spans[index];
                float startX = finish.x + (index == 0 ? firstGap : innerGap);
                float center = startX + span.Width * 0.5f;
                float dockY = lip.y - 0.55f - span.Travel * 0.5f;
                var lift = MovingPlatform(new Vector2(center, dockY), span.Width, span.Travel, span.Period, span.Phase,
                    oneWay: true, name: $"Suspended lift {++suspendedLiftCount}", horizontalTravel: span.HorizontalTravel);
                DrawLiftTowers(lift, span, motor);
                Vector2 start = new Vector2(startX, lip.y + 0.25f);
                AddCrossingTags(finish, start, 0.72f);
                finish = start + Vector2.right * span.Width;
            }

            Vector2 landing = new Vector2(finish.x + lastGap, lip.y - landingDrop);
            AddCrossingTags(finish, landing, 0.82f);
            FrameTerrain(lip.x - 12f, landing.x + 5f, lip.y - 4.7f, lip.y + 7.2f, 9.2f, 0.27f);
            FlushDeck("Rideable deck - Lift approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            RecordLanding(landing);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void DrawLiftTowers(RooftopLift lift, LiftSpan span, Sprite motor)
        {
            Vector2 dock = lift.transform.localPosition;
            float inset = span.Width * 0.36f;
            float top = span.Travel + 2.75f;
            var steel = new Color32(90, 129, 152, 255);
            float horizontalTravel = span.HorizontalTravel;
            Vector2 peak = dock + new Vector2(horizontalTravel, top);
            structure.Beam(dock + new Vector2(-inset, -4f), peak - Vector2.right * inset, 0.19f, steel);
            structure.Beam(dock + new Vector2(inset, -4f), peak + Vector2.right * inset, 0.19f, steel);
            structure.Beam(peak - Vector2.right * (inset + 0.45f), peak + Vector2.right * (inset + 0.45f), 0.27f, steel);
            if (motor == null) return;

            Transform mount = new GameObject("Lift motor").transform;
            mount.SetParent(lift.transform, false);
            mount.localPosition = Vector2.down * 1.14f;
            FitArtwork(mount, motor, new Vector2(span.Width + 0.25f, 2.8f), 3);
        }

        private readonly struct RailSpan
        {
            public readonly Vector2 Start;
            public readonly Vector2 End;

            public RailSpan(float x0, float x1, float y0, float y1)
            {
                Start = new Vector2(x0, y0);
                End = new Vector2(x1, y1);
            }
        }

        private int transferRailCount;

        private void RailCrossing(float landingRise, float length, float exitX, params RailSpan[] spans)
        {
            Vector2 lip = cursor;
            GapArrow(4.1f);
            GapArrow(0.8f);
            for (int index = 0; index < spans.Length; index++)
            {
                RailSpan span = spans[index];
                Surface rail = Rail($"Transfer rail {++transferRailCount}", lip + span.Start, lip + span.End, lip.y - 4.35f,
                    applyStageLift: false);
                TransferRails.Add(rail.Collider);
                Arrow(rail.End - new Vector2(0.75f, 0.13f), RailPitch(rail));
            }

            Vector2 landing = lip + new Vector2(length, landingRise);
            FrameTerrain(lip.x - 10f, landing.x + 7f, lip.y - 1.8f, lip.y + 6f, 9.25f, 0.27f);
            GapTo(landing, exitX - landing.x, tagHeight: 0.5f, deckName: "Rideable deck - Rail crossing approach");
        }

        private void AssistedCrossing(float width, float rise, float gap, float drop, float exitX, float horizontalSpeed,
            float releaseInset = 0f, float cameraTop = 11.5f, RooftopStuntBeacon stuntBeacon = null)
        {
            Vector2 start = cursor;
            const float slope = 0.87f;
            Profile(width, t => t * t * (rise * (3f - 2f * t) + width * slope * (t - 1f)), 0.15f);
            GapArrow(11f);
            GapArrow(7.5f);
            GapArrow(4f);
            GapArrow(1.1f);
            Vector2 lip = cursor;
            EdgeCollider2D surface = FlushDeck("Wallride run-in and lip - Long launch");
            Vector2 release = lip - new Vector2(releaseInset, releaseInset * slope);
            AddWallTrack(surface, start - Vector2.right * 7f, release, 19.5f,
                new Vector2(horizontalSpeed, horizontalSpeed * 0.91f), 12.5f, stuntBeacon);
            hazardEdges.Add(lip);
            Vector2 landing = lip + new Vector2(gap, -drop);
            RecordLanding(landing);
            Tags.Add(lip + new Vector2(gap * 0.27f, 6.85f));
            Tags.Add(lip + new Vector2(gap * 0.49f, 8.25f));
            Tags.Add(lip + new Vector2(gap * 0.74f, 3.8f));
            FrameTerrain(start.x - 9f, landing.x + 10f, landing.y - 0.75f, lip.y + cameraTop, 11.55f, 0.29f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }
    }
}
