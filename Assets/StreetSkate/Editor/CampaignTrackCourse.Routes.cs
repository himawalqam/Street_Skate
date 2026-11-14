using UnityEngine;
using RouteAction = StreetSkate.RooftopRouteChallenge.Action;
using Step = StreetSkate.RooftopRouteChallenge.Step;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void FirstPush()
        {
            Segment("按住加速滑行，到黄色平台时按住再松开跳跃键。", false, new Vector2(8f, 1.3f));
            UpperDeck("Practice curb", cursor + new Vector2(6f, 0.42f), cursor + new Vector2(9.4f, 0.42f));
            Flat(13f);
            Roller(15f, 0.85f);
            Flat(8f);

            Segment("跳上低滑杆，在屋顶断口前再次起跳。", false, new Vector2(13f, 1.15f), 6f);
            Surface rail = Rail("Low practice rail", cursor + new Vector2(6f, 0.7f), cursor + new Vector2(20f, 0.72f), cursor.y);
            Flat(21.15f);
            Crossing roof = Gap(3.15f, 0.15f, 14f);
            Goals("滑过低滑杆并落到最后一座屋顶。",
                new[] { SurfaceStep(RouteAction.Grind, rail), Land(roof) },
                "从低滑杆起跳，一次越过屋顶断口。",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), Air(roof), Land(roof));
        }

        private void RailSchool()
        {
            Segment("短跳越过黄色路障。", false, new Vector2(10f, 0.5f), checkpoint: false);
            Flat(10f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.88f, 0.57f);
            RailSchoolTakeoff(cursor - Vector2.right * 0.85f);
            Flat(10f);
            Slope(12f, 1.3f);
            Flat(6.55f);

            Segment("跳上金色楼梯滑杆，再从杆端跳上雨棚。", true,
                new Vector2(22f, 1.2f), 6f, checkpoint: false);
            Flat(7f);
            Vector2 crest = cursor;
            Vector2 railTakeoff = crest + new Vector2(-4.9f, 0f);
            RailSchoolTakeoff(railTakeoff + Vector2.right * 0.9f);
            Stairs(8, 0.23f, 0.94f, bevel: 0.45f, treadDropShare: 0.39f);
            Surface rail = Rail("Exam stair rail", crest + new Vector2(-1.5f, 0.96f),
                cursor + new Vector2(1.55f, 0.96f), cursor.y);
            RailSchoolTakeoff(rail.End, -10f);
            Flat(1.8f);
            Crossing alley = Gap(6.1f, 0.2f, 16f);
            Surface awning = UpperDeck("Exam awning", alley.Landing + new Vector2(-0.65f, 1.9f),
                alley.Landing + new Vector2(7.1f, 1.9f), new Color32(249, 226, 167, 255));
            Surface bonusRail = Rail("Bonus rooftop rail", awning.End + new Vector2(2.55f, -0.29f),
                awning.End + new Vector2(10.25f, -0.38f), alley.Landing.y);
            Step roofLand = LandZone(bonusRail.End + new Vector2(2.5f, -1.52f), 3.2f, 0.7f);
            Flat(13f);
            var railOllie = OllieAt(railTakeoff, 2.3f);
            var grind = SurfaceStep(RouteAction.Grind, rail);
            var exit = RailExit(rail);
            var awningLand = SurfaceStep(RouteAction.Land, awning);
            var bonusGrind = SurfaceStep(RouteAction.Grind, bonusRail);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { railOllie, grind, exit, awningLand },
                "在箭头处起跳上杆", "落到金色楼梯滑杆上", "从滑杆末端起跳",
                "落到金色雨棚上", "滑杆考核通过"));
            Goals("离开雨棚后滑过奖励滑杆。", new[] { railOllie, grind, exit, awningLand, bonusGrind },
                "从雨棚跳上奖励滑杆，再落到屋顶。",
                railOllie, grind, exit, awningLand, OllieAt(awning.End, 1.65f), bonusGrind, roofLand);

            Segment("闸门前刹车，沿箭头加速通过钢制圆环。", true, new Vector2(45f, 2.6f));
            Flat(10f);
            RailSchoolGate(cursor);
            Flat(5f);
            Vector2 bowl = cursor;
            Bowl(2.1f, 8f, 3f, 8f);
            RailSchoolIndustrialProp("Up arrow", bowl + new Vector2(15.1f, -0.95f), 0.72f);
            RailSchoolIndustrialProp("Steel grate", bowl + new Vector2(9.45f, -2.28f), 1.22f);
            RooftopLoopTrack loop = BoostLoop(2.65f, false);
            Flat(9f);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { LoopStep(loop) },
                "在警示线刹车，绿灯时加速通过圆环", "圆环考核通过"));

            Segment("出环后刹车，短跳到中层平台，再蓄力跳上高屋顶。", true,
                new Vector2(28f, 0.6f));
            Plate(cursor + Vector2.right * 1.4f);
            Slope(10f, -0.62f);
            Flat(8f);
            Crossing middle = Gap(4.15f, 0.38f, 8.5f);
            Crossing final = Gap(6.55f, -0.40f, 14f);
            RailSchoolTakeoff(middle.Lip);
            RailSchoolTakeoff(final.Lip);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(middle.Lip), Land(middle), OllieAt(final.Lip), Land(final) },
                "刹车后短跳到中层平台", "落到中层平台上", "蓄力跳向高屋顶",
                "落到高屋顶上", "着陆考核通过"));

            RailSchoolWorkshop();
            RailSchoolRailBridge();
            RailSchoolFinalRun();
        }

        private void RailSchoolWorkshop()
        {
            Segment("越过车间的两道路障，再跳上高处的检修屋顶。", true, new Vector2(37f, 0.6f));
            Vector2 workshop = cursor;
            Slope(10f, 0.95f);
            Stairs(7, 0.14f, 1.3f, bevel: 0.48f, treadDropShare: 0.24f);
            Slope(4.9f, 0.03f);
            RailSchoolIndustrialProp("Ladder", workshop + new Vector2(10f, -0.6f), 1.65f);
            RailSchoolIndustrialProp("Control panel", workshop + new Vector2(19.8f, 0.22f), 0.78f);
            Flat(8f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.88f, 0.57f);
            RailSchoolTakeoff(cursor - Vector2.right * 0.85f);
            Flat(13f);
            RailSchoolBarrier("High red hurdle", cursor, 0.92f, 1.08f);
            RailSchoolTakeoff(cursor - Vector2.right * 1.1f);
            Flat(12f);
            Crossing roof = Gap(5.2f, -0.48f, 15f);
            RailSchoolTakeoff(roof.Lip);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(roof.Lip), Land(roof) },
                "越过两道路障，再跳向高屋顶", "落到高屋顶上", "车间考核通过"));
        }

        private void RailSchoolRailBridge()
        {
            Segment("沿上坡滑杆转移到桥面。", true, new Vector2(43f, 1.4f));
            Roller(14f, 0.52f);
            Flat(11f);
            Vector2 takeoff = cursor;
            RailSchoolTakeoff(takeoff + Vector2.right);
            Surface rail = Rail("Bridge approach rail", takeoff + new Vector2(4.2f, 1.0f),
                takeoff + new Vector2(18f, 1.8f), takeoff.y);
            Flat(18.5f);
            Crossing bridge = Gap(4.95f, -0.28f, 17f);
            Surface bridgeDeck = UpperDeck("Rail bridge landing", bridge.Landing + new Vector2(-0.2f, 1.12f),
                bridge.Landing + new Vector2(8.8f, 1.12f), new Color32(249, 226, 167, 255));
            RailSchoolTakeoff(rail.End, 3f);
            RailSchoolIndustrialProp("Caution stripe", rail.End + new Vector2(-0.75f, -0.12f), 1.1f);
            Flat(10f);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(takeoff), SurfaceStep(RouteAction.Grind, rail),
                RailExit(rail), SurfaceStep(RouteAction.Land, bridgeDeck) },
                "跳上上坡滑杆", "落到桥头滑杆上", "从滑杆末端跳出",
                "落到金色桥面上", "桥面考核通过"));
        }

        private void RailSchoolFinalRun()
        {
            Segment("连续三跳：长跳过沟、短跳上屋顶，再跳向终点。", true,
                new Vector2(34f, 1.2f));
            Slope(18f, -1f);
            Flat(9f);
            Crossing trench = Gap(6.7f, 0.15f, 19f);
            Roller(12f, 0.54f);
            Flat(4f);
            Crossing landing = Gap(4.35f, 0.25f, 9.2f);
            Crossing finish = Gap(6.8f, -0.45f, 16f);
            RailSchoolTakeoff(trench.Lip);
            RailSchoolTakeoff(landing.Lip);
            RailSchoolTakeoff(finish.Lip);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(trench.Lip), Land(trench), OllieAt(landing.Lip),
                Land(landing), OllieAt(finish.Lip), Land(finish) },
                "蓄力越过第一条沟", "落在沟的另一侧", "短跳到狭窄屋顶",
                "落到狭窄屋顶上", "蓄力跳向最后一座屋顶", "在终点着陆", "最终考核通过"));
        }

        private void RooftopSteps()
        {
            Segment("沿长坡加速，越过浅沟。", true, new Vector2(19f, -1.1f));
            Slope(18f, -1.65f);
            Flat(4f);
            Gap(3.2f, 0.2f, 11f, 0.85f);
            Flat(5f);

            Segment("在坡顶起跳上高屋顶，低处还有一条平台路线。", true, new Vector2(18f, 1.2f), 9f);
            Slope(11f, 1.22f);
            Crossing near = Gap(3.6f, 0.7f, 16.3f);
            Surface high = UpperDeck("Upper roof", near.Landing + new Vector2(0.7f, 1.75f),
                near.Landing + new Vector2(11.25f, 1.54f));

            Segment("从上层屋檐跨过下一道断口，低层也有起跳边缘。", true, new Vector2(8f, 1.35f), checkpoint: false);
            Gap(3.65f, 0.46f, 10f);
            Vector2 secondStart = cursor - Vector2.right * 10f;
            Surface eave = UpperDeck("Upper eave", secondStart + new Vector2(-2.68f, 1.46f),
                secondStart + new Vector2(7.2f, 1.22f));
            Flat(6.5f);
            Crossing exit = Gap(3.3f, 0.12f, 14f, -0.45f);
            Goals("从坡顶跳上高屋顶。",
                new[] { OllieAt(near.Lip), SurfaceStep(RouteAction.Land, high) },
                "连接高屋顶和屋檐，再越过最后一道断口。",
                OllieAt(near.Lip), SurfaceStep(RouteAction.Land, high), SurfaceStep(RouteAction.Land, eave), Air(exit), Land(exit));
        }

        private void MorningCircuit()
        {
            Segment("保持速度穿过 U 形碗池，滑向宽屋顶。", true, new Vector2(18f, -2f));
            Bowl(2.8f, 14f, 7f, 13f);
            Flat(11f);

            Segment("冲向碗池出口上方的金色滑杆，或沿下层弯道通过。", true, new Vector2(27f, 0.55f), 22f);
            Bowl(2.6f, 11f, 5f, 9.6f);
            Vector2 lip = cursor;
            Surface rail = Rail("Bowl exit coping rail", lip + new Vector2(2.65f, 1.15f),
                lip + new Vector2(13.7f, 1.03f), lip.y - 1.1f);
            Slope(9f, -1.15f);
            Flat(4f);

            Segment("从滑杆跳到背坡，也可以沿下层绕过弯道。", true, new Vector2(7f, 0.6f), checkpoint: false);
            Surface back = UpperDeck("Reverse slope landing", cursor + new Vector2(3.1f, 2.37f),
                cursor + new Vector2(12.9f, 0.85f));
            Slope(12.5f, 0.58f);
            Flat(3.6f);
            Gap(3.4f, 0.35f, 14f, -0.52f);
            Goals("从碗池出口跳上高处滑杆。", new[] { OllieAt(lip), SurfaceStep(RouteAction.Grind, rail) },
                "从碗池跳上滑杆，再转移到背坡。",
                OllieAt(lip), SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, back),
                new Step(RouteAction.Traverse, back.End + new Vector2(-1f, 0.32f), new Vector2(1.1f, 0.62f)));
        }

        private void LoadingDocks()
        {
            Segment("沿装卸坡道滑行，在标记处短跳。", false, new Vector2(22f, -0.75f));
            Slope(16f, -1.45f);
            Flat(6f);
            Gap(3.25f, 0.24f, 11f);
            Slope(9f, 1.1f);

            Segment("在上墙前保持加速，坡顶会把你送过断口。", true, new Vector2(52f, 1.2f), 48f);
            Crossing wall = WallTransfer(4.1f, 3.05f, 15f, 1.82f, 1.02f, -0.66f);
            Slope(9f, -0.65f);

            Segment("从货台沿坡道下滑，在条纹边缘起跳。", false,
                new Vector2(9f, 0.7f), checkpoint: false);
            Slope(8f, 0.63f);
            Crossing dock = Gap(3.95f, 0.28f, 15f);
            Goals("飞离墙面，落到有标记的货台。",
                new[] { Air(wall), SurfaceStep(RouteAction.Land, wall.Upper) },
                "落到货台，滑下坡道并跳过装卸沟。",
                Air(wall), SurfaceStep(RouteAction.Land, wall.Upper), Air(dock), Land(dock));
        }

        private void CraneYard()
        {
            Segment("沿起重机路线下滑，留意短缺口后的落点。", true, new Vector2(18f, -0.8f));
            Slope(18f, -1.3f);
            Gap(3.15f, 0.26f, 12f);
            Roller(15f, 0.7f);

            Segment("跳上钢制平台进入圆环，或走下方道路。", true, new Vector2(23f, 4.15f), 5f);
            RooftopLoopTrack loop = BoostLoop(2.78f, true);

            Segment("保持速度滑向龙门架，高处路线以金色标出。", true,
                new Vector2(8f, 1.3f), checkpoint: false);
            Crossing bridge = Gap(3.9f, 0.13f, 15f);
            Surface upper = UpperDeck("Upper gantry span", bridge.Landing + new Vector2(-0.35f, 1.31f),
                bridge.Landing + new Vector2(13f, 0.89f));
            Slope(13f, 0.7f);
            Goals("完整通过钢制圆环。", new[] { LoopStep(loop) },
                "出圆环后转移到上层龙门架。",
                LoopStep(loop), Air(bridge), SurfaceStep(RouteAction.Land, upper));
        }

        private void ScaffoldLine()
        {
            Segment("跳上宽脚手架，落地时留出滑行空间。", true, new Vector2(18f, 0.65f));
            Slope(11f, 0.75f);
            Flat(5f);
            Gap(3.75f, 0.12f, 14f);

            Segment("斜滑杆高于脚手架，从它的起点起跳。", true, new Vector2(17f, 2f), 5f);
            Vector2 start = cursor;
            Surface rail = Rail("Inclined scaffold rail", start + new Vector2(6.1f, 0.83f),
                start + new Vector2(17f, 1.61f), start.y - 0.6f);
            Slope(17f, -0.68f);
            Flat(1.4f);
            Crossing scaffold = Gap(3.3f, 0.12f, 13f, 0.7f);
            Surface angled = UpperDeck("Angled scaffold exit", scaffold.Landing + new Vector2(0f, 1.66f),
                scaffold.Landing + new Vector2(11.1f, 0.92f));

            Segment("下脚手架后跳过巷道。", false, new Vector2(9f, 0.65f), checkpoint: false);
            Flat(5.8f);
            Crossing alley = Gap(3.5f, 0.65f, 14f, -0.52f);
            Goals("滑过斜杆并跳回脚手架。",
                new[] { SurfaceStep(RouteAction.Grind, rail), RailExit(rail), LandAlternatives(scaffold, angled) },
                "离开滑杆后落在斜坡，再跳过巷道。",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, angled), Air(alley), Land(alley));
        }

        private void ShiftChange()
        {
            Segment("从墙顶飞向第一座货台。", true, new Vector2(55f, 1f), 50f);
            Flat(7f);
            Crossing first = WallTransfer(3.9f, 3.15f, 13.8f, 1.64f, 1.04f, -0.42f);

            Segment("在货台前段落地，保持速度冲向下一面墙。", true,
                new Vector2(47f, 1f), checkpoint: false);
            Flat(3.5f);
            Crossing second = WallTransfer(4.15f, 3.85f, 12.2f, 1.57f, 1.05f, -0.3f, 15f);

            Segment("从最后一座货台跳过装卸沟。", false, new Vector2(6f, 0.8f), checkpoint: false);
            Flat(3.7f);
            Crossing trench = Gap(3.55f, 0.37f, 13f);
            Goals("完成两次墙面转移并落地。",
                new[] { Air(first), LandAlternatives(first, first.Upper), Air(second), LandAlternatives(second, second.Upper) },
                "两次都落到上层平台，再跳过装卸沟。",
                Air(first), SurfaceStep(RouteAction.Land, first.Upper), Air(second), SurfaceStep(RouteAction.Land, second.Upper),
                Air(trench), Land(trench));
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
            Vector2 bowlExit = cursor;
            Surface top = UpperDeck("Seawall cap", cursor + new Vector2(3.2f, 1.42f),
                cursor + new Vector2(15.2f, 1.26f));
            Slope(9f, -0.8f);
            Flat(6.7f);

            Segment("越过水面，沿斜堤回到岸上。", true, new Vector2(8f, 0.7f), checkpoint: false);
            Crossing water = Gap(4f, 0.2f, 15f, 1.21f);
            Flat(5f);
            Goals("从碗池跳到有标记的海堤。", new[] { OllieAt(bowlExit), SurfaceStep(RouteAction.Land, top) },
                "从碗池经海堤转移到斜堤。",
                OllieAt(bowlExit), SurfaceStep(RouteAction.Land, top), OllieAt(top.End), Air(water), Land(water));
        }

        private void Breakwater()
        {
            Segment("抓住波峰时机，跳上宽防波堤。", false, new Vector2(22f, 0.9f));
            Roller(16f, 1.35f);
            Flat(4.5f);
            Gap(3.55f, 0.1f, 12f);
            Slope(9f, 0.62f);

            Segment("在最高点跳上高桥，低处需要连续两次短跳。", true,
                new Vector2(18f, 1.7f), 7f);
            Vector2 wavePeak = cursor + new Vector2(7f, 1.32f);
            Roller(14f, 1.32f);
            Vector2 lowLip = cursor;
            Surface bridge = UpperDeck("Broken bridge upper deck", lowLip + new Vector2(-3.4f, 2.17f),
                lowLip + new Vector2(11.9f, 1.81f));
            Gap(3.25f, 0.7f, 8.15f);

            Segment("从断桥跳到岸边滑杆，也可以走最后一块低平台。", true,
                new Vector2(10f, 1.15f), checkpoint: false);
            Crossing shore = Gap(3.72f, 0.05f, 16.5f);
            Surface rail = Rail("Shore coping", shore.Landing + new Vector2(-0.22f, 1.32f),
                shore.Landing + new Vector2(8.9f, 1.1f), shore.Landing.y);
            Step end = LandZone(rail.End + new Vector2(3.1f, -1f), 3.8f, 0.62f);
            Flat(5f);
            Goals("从波峰跳上断桥。",
                new[] { OllieAt(wavePeak, 3f), SurfaceStep(RouteAction.Land, bridge) },
                "连接断桥和岸边滑杆并落地。",
                OllieAt(wavePeak, 3f), SurfaceStep(RouteAction.Land, bridge), OllieAt(bridge.End),
                Air(shore), SurfaceStep(RouteAction.Grind, rail), end);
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
            Surface first = Rail("High container connector", edge + new Vector2(2.3f, -0.38f),
                edge + new Vector2(10.55f, -0.66f), edge.y - 2.6f);
            Slope(9f, -2.45f);
            Flat(4.2f);
            Surface second = Rail("Low container connector", first.End + new Vector2(2.45f, -0.55f),
                first.End + new Vector2(10.5f, -0.74f), cursor.y);
            Gap(3.25f, 0.27f, 10f);

            Segment("跳上红色集装箱，或从低箱之间越过最后一道断口。", true,
                new Vector2(6f, 0.8f), checkpoint: false);
            Surface red = UpperDeck("Red container roof", second.End + new Vector2(2.6f, 0.14f),
                second.End + new Vector2(11.6f, -0.17f), new Color32(230, 107, 95, 255));
            Gap(3.75f, 0.12f, 14f);
            Goals("从高箱落到第一根连接滑杆。",
                new[] { SurfaceStep(RouteAction.Grind, first) },
                "连接两根滑杆，落到有标记的集装箱。",
                SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second),
                SurfaceStep(RouteAction.Land, red));
        }

        private void HarborCircuit()
        {
            Segment("沿港口坡道下滑，跳过第一道检修水道。", true, new Vector2(26f, -1.2f));
            Slope(19f, -1.45f);
            Flat(6f);
            Gap(3.55f, 0.25f, 14f, 0.65f);

            Segment("高速离开碗池，跳上圆环助跑道。", true, new Vector2(49f, 4.3f), 30f);
            Bowl(3.2f, 13f, 5f, 10.8f);
            RooftopLoopTrack loop = BoostLoop(2.97f, true);

            Segment("越过港口入口，高处出口在对岸海堤。", true,
                new Vector2(11f, 1.5f), checkpoint: false);
            Crossing water = Gap(4.25f, 0.07f, 15.5f);
            Surface upper = UpperDeck("High harbor exit", water.Landing + new Vector2(0.2f, 1.35f),
                water.Landing + new Vector2(12.5f, 1.6f));
            Slope(10f, 0.55f);
            Goals("从碗池出口起跳，完整通过圆环。",
                new[] { LoopStep(loop) },
                "连接碗池出口、钢制圆环和上层海堤。",
                LoopStep(loop), Air(water), SurfaceStep(RouteAction.Land, upper));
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
            Surface rail = Rail("Amber skylight rail", roof + new Vector2(9f, 0.05f),
                roof + new Vector2(19.2f, -0.26f), cursor.y);

            Segment("跳过庭院，落到倾斜的屋顶。", true, new Vector2(7f, 0.1f), checkpoint: false);
            Crossing court = Gap(4.25f, 0.18f, 18f, 0.8f);
            Surface slant = UpperDeck("Courtyard sloping roof", court.Landing + new Vector2(-0.26f, 1.65f),
                court.Landing + new Vector2(11.2f, 1.07f));
            Flat(6f);
            Goals("滑过下坡尽头的天窗滑杆。", new[] { SurfaceStep(RouteAction.Grind, rail) },
                "从天窗滑杆跳过庭院，落到倾斜屋顶。",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), Air(court), SurfaceStep(RouteAction.Land, slant));
        }

        private void SunsetRelay()
        {
            Segment("跳上加速道进入第一个圆环，下方也有道路。", true,
                new Vector2(21f, 4.3f), 6f);
            RooftopLoopTrack first = BoostLoop(2.93f, true);
            Flat(6.5f);

            Segment("登上坡脊，跳上高处下坡道进入第二个圆环。", true,
                new Vector2(24f, 8.5f), 21f, checkpoint: false);
            RooftopLoopTrack second = GravityLoop(3.04f, true);

            Segment("跨向有标记的高处出口，低屋顶也能通过。", true, new Vector2(9f, 1.5f), checkpoint: false);
            Crossing roof = Gap(4.3f, 0.25f, 15.5f);
            Surface exit = UpperDeck("High sunset exit", roof.Landing + new Vector2(0.6f, 1.57f),
                roof.Landing + new Vector2(12.8f, 1.31f));
            Flat(5.5f);
            Goals("利用下坡助跑完成第二个圆环。", new[] { LoopStep(second) },
                "依次通过两个圆环，再跨向高处出口。",
                LoopStep(first), LoopStep(second), Air(roof), SurfaceStep(RouteAction.Land, exit));
        }

        private void LongShadows()
        {
            Segment("从墙面飞出，近处屋顶较宽，远处滑杆需要跳得更远。", true,
                new Vector2(55f, 1f), 49f);
            Flat(6f);
            Crossing first = WallTransfer(4.25f, 3.45f, 14f, 1.68f, exitRise: -0.53f);
            Surface rail = Rail("Far angled roof rail", first.Landing + new Vector2(3.1f, 1.19f),
                first.Landing + new Vector2(13.9f, 1.62f), first.Landing.y);

            Segment("从远端滑杆起跳，落到下段高台。", true, new Vector2(7f, 1.7f), checkpoint: false);
            Vector2 transition = cursor;
            Surface ramp = UpperDeck("Raised approach ramp", transition + new Vector2(3.15f, 2.3f),
                transition + new Vector2(13.7f, 3.12f));
            Slope(12f, 1.1f);

            Segment("沿助跑道下滑加速，越过最后一道屋顶断口。", true,
                new Vector2(52f, 0.8f), checkpoint: false);
            Crossing second = WallTransfer(4.32f, 4.65f, 17f, 1.8f, exitRise: -0.74f, climb: 17f);
            Goals("第一次墙面转移落到远端滑杆上。",
                new[] { Air(first), SurfaceStep(RouteAction.Grind, rail) },
                "从远端滑杆跳到高坡道，再完成一次墙面转移。",
                Air(first), SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, ramp),
                Air(second), Land(second));
        }

        private void LastLight()
        {
            Segment("滑过深碗池，保持速度驶上宽屋顶。", true, new Vector2(22f, -4.5f));
            Bowl(4.85f, 17f, 7.5f, 15.1f);
            Flat(9f);

            Segment("坡道通向圆环助跑道，下方是主赛道。", true, new Vector2(28f, 4.75f), 9f);
            Slope(7f, 0.7f);
            RooftopLoopTrack loop = BoostLoop(3.1f, true);

            Segment("两条路线都能越过下一道屋顶断口。", true, new Vector2(9f, 1.55f), checkpoint: false);
            Crossing roof = Gap(4.45f, 0.2f, 16f, 0.62f);
            Surface upper = UpperDeck("High roof after the loop", roof.Landing + new Vector2(-0.1f, 1.37f),
                roof.Landing + new Vector2(12.5f, 1.48f));
            Flat(6f);
            Goals("越过屋顶断口并落地。", new[] { Air(roof), LandAlternatives(roof, upper) },
                "完整通过圆环并直接跳上高屋顶。",
                LoopStep(loop), Air(roof), SurfaceStep(RouteAction.Land, upper));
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
            Surface second = Rail("Neon upper rail", first.End + new Vector2(3.35f, 0.63f),
                first.End + new Vector2(15.9f, 0.41f), lane.Landing.y);

            Segment("从第二根滑杆跳向倾斜的人行桥。", true, new Vector2(9f, 1.45f), checkpoint: false);
            Crossing street = Gap(3.7f, 0.17f, 15.1f, 0.72f);
            Surface bridge = UpperDeck("Sloped footbridge", street.Landing + new Vector2(-0.18f, 1.95f),
                street.Landing + new Vector2(11.8f, 1.05f));
            Step traverse = new Step(RouteAction.Traverse, bridge.End + new Vector2(-0.8f, 0.14f), new Vector2(1.1f, 0.64f));
            Goals("连接两根交错的滑杆。",
                new[] { SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second) },
                "连接两根滑杆，跳上人行桥再沿坡下滑。",
                SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second), RailExit(second),
                SurfaceStep(RouteAction.Land, bridge), traverse);
        }

        private void NightFreight()
        {
            Segment("下坡加速，从墙顶看准两座货台。", true,
                new Vector2(54f, 1.1f), 50f);
            Flat(8f);
            Crossing first = WallTransfer(4.18f, 3.25f, 11.7f, 1.75f, 0.92f, -0.62f);

            Segment("上层货台较短，落地后继续冲向第二面墙。", true,
                new Vector2(16f, 3.5f), checkpoint: false);
            Slope(8f, 0.82f);
            Crossing second = WallTransfer(4.35f, 5.4f, 14.5f, 1.58f, 0.74f, -0.53f, 13f, 12.5f);

            Segment("上层平台跨过沟渠，走低处坡道时需要起跳。", true,
                new Vector2(10f, 0.35f), checkpoint: false);
            Slope(6f, -0.32f);
            Gap(3.3f, 0.15f, 13.3f, -0.18f);
            Goals("完成两次货场转移并落地。",
                new[] { Air(first), LandAlternatives(first, first.Upper), Air(second), LandAlternatives(second, second.Upper) },
                "经过上层货台，第二次墙面转移落到远侧出口。",
                Air(first), SurfaceStep(RouteAction.Land, first.Upper), Air(second), SurfaceStep(RouteAction.Land, second.Upper));
        }

        private void SkylineRelay()
        {
            Segment("走高架圆环，或从下方检修道通过。", true, new Vector2(21f, 4.6f), 6f);
            RooftopLoopTrack first = BoostLoop(3.13f, true);
            Flat(4.8f);

            Segment("保持速度，飞离墙顶到另一座屋顶。", true, new Vector2(49f, 1.15f), checkpoint: false);
            Crossing wall = WallTransfer(3.92f, 3.52f, 14.1f, 1.67f, 0.83f, -0.3f, 17f);

            Segment("从坡脊跳上高处下坡道，进入最后一个钢制圆环。", true,
                new Vector2(51f, 5.7f), 22f, checkpoint: false);
            RooftopLoopTrack second = GravityLoop(3.12f, true);
            // The high lane drops back to the main deck before the last Ollie.
            Flat(10f);
            Gap(3.95f, 0.29f, 15.2f);
            Goals("通过第一个圆环，再完成墙面转移。",
                new[] { LoopStep(first), Air(wall), LandAlternatives(wall, wall.Upper) },
                "通过第一个圆环，完成墙面转移，再通过第二个圆环。",
                LoopStep(first), Air(wall), LandAlternatives(wall, wall.Upper), LoopStep(second));
        }

        private void MidnightRun()
        {
            Segment("滑入碗池，留意下层助跑道和前方的高架圆环。", true, new Vector2(19f, -3.3f));
            Slope(17f, -3.9f);
            Flat(7f);

            Segment("出碗池后跳上圆环，或滑向墙面助跑道。", true,
                new Vector2(34f, 5f), 16f);
            Slope(13.8f, 3.9f);
            Vector2 exit = cursor;
            Step bowlExit = new Step(RouteAction.Traverse, exit + Vector2.up * 0.22f, new Vector2(1f, 0.75f));
            RooftopLoopTrack loop = BoostLoop(3.23f, true);
            Flat(5f);

            Segment("上墙时保持速度，可选下层货台或有标记的高屋顶。", true,
                new Vector2(50f, 2f), checkpoint: false);
            Crossing wall = WallTransfer(4.45f, 5.0f, 13.4f, 1.85f, exitRise: -0.42f, climb: 17f);
            Vector2 highStart = wall.Landing + new Vector2(0.8f, 0.97f);
            Vector2 highEnd = cursor + new Vector2(10.7f, 0.78f);
            Surface high = UpperDeck("Final high roof", highStart, highEnd);
            landings.Add(highStart);
            Crossing low = Gap(3.65f, 0.05f, 16.2f, 0.4f);
            Step stable = LandAlternatives(wall, new Surface(highStart, wall.Landing + new Vector2(13.8f, 0.9f), high.Collider));
            var combinedExit = new Step(RouteAction.Traverse, low.Landing + new Vector2(7.7f, 0.8f), new Vector2(1.5f, 0.93f));
            var highExit = new Step(RouteAction.Traverse, highEnd + new Vector2(-2.1f, 0.12f), new Vector2(1.2f, 0.55f));
            Goals("完成墙面转移，从任一平台滑出。",
                new[] { Air(wall), stable, combinedExit },
                "高速离开碗池，通过圆环，再从墙顶飞向高屋顶。",
                bowlExit, LoopStep(loop), Air(wall), SurfaceStep(RouteAction.Land, high), highExit);
        }
    }
}
