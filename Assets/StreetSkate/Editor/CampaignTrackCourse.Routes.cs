using UnityEngine;
using RouteAction = StreetSkate.RooftopRouteChallenge.Action;
using Step = StreetSkate.RooftopRouteChallenge.Step;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void FirstPush()
        {
            Segment("Hold PUSH to roll. Hold and release OLLIE at the yellow deck.", false, new Vector2(8f, 1.3f));
            UpperDeck("Practice curb", cursor + new Vector2(6f, 0.42f), cursor + new Vector2(9.4f, 0.42f));
            Flat(13f);
            Roller(15f, 0.85f);
            Flat(8f);

            Segment("Ollie onto the low rail. Release again before the roof gap.", false, new Vector2(13f, 1.15f), 6f);
            Surface rail = Rail("Low practice rail", cursor + new Vector2(6f, 0.7f), cursor + new Vector2(20f, 0.72f), cursor.y);
            Flat(21.15f);
            Crossing roof = Gap(3.15f, 0.15f, 14f);
            Goals("Grind the low rail and land on the last roof.",
                new[] { SurfaceStep(RouteAction.Grind, rail), Land(roof) },
                "Ollie off the low rail and clear the roof gap in one jump.",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), Air(roof), Land(roof));
        }

        private void RailSchool()
        {
            Segment("Use a short Ollie over the yellow hurdle.", false, new Vector2(10f, 0.5f), checkpoint: false);
            Flat(10f);
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.88f, 0.57f);
            RailSchoolTakeoff(cursor - Vector2.right * 0.85f);
            Flat(10f);
            Slope(12f, 1.3f);
            Flat(6.55f);

            Segment("Ollie onto the gold stair rail, then jump from its tip onto the awning.", true,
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
                "OLLIE AT THE ARROWS TO REACH THE RAIL", "LAND ON THE GOLD STAIR RAIL", "OLLIE FROM THE RAIL TIP",
                "LAND ON THE GOLD AWNING", "RAIL TEST PASSED"));
            Goals("Grind the bonus rail after the awning.", new[] { railOllie, grind, exit, awningLand, bonusGrind },
                "Ollie from the awning to the bonus rail and land on the roof.",
                railOllie, grind, exit, awningLand, OllieAt(awning.End, 1.65f), bonusGrind, roofLand);

            Segment("Brake before the shutter. Push across the arrows and complete the steel loop.", true, new Vector2(45f, 2.6f));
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
                "BRAKE AT THE STRIPE. GREEN: PUSH THROUGH THE LOOP", "LOOP TEST PASSED"));

            Segment("Brake after the loop. Short Ollie to the middle deck, then charge for the higher roof.", true,
                new Vector2(28f, 0.6f));
            Plate(cursor + Vector2.right * 1.4f);
            Slope(10f, -0.62f);
            Flat(8f);
            Crossing middle = Gap(4.15f, 0.38f, 8.5f);
            Crossing final = Gap(6.55f, -0.40f, 14f);
            RailSchoolTakeoff(middle.Lip);
            RailSchoolTakeoff(final.Lip);
            Exams.Add(new RooftopRouteChallenge.Exam(new[] { OllieAt(middle.Lip), Land(middle), OllieAt(final.Lip), Land(final) },
                "BRAKE, THEN SHORT OLLIE TO THE MIDDLE DECK", "LAND ON THE MIDDLE DECK", "CHARGE AND JUMP TO THE HIGH ROOF",
                "LAND ON THE HIGH ROOF", "LANDING TEST PASSED"));

            RailSchoolWorkshop();
            RailSchoolRailBridge();
            RailSchoolFinalRun();
        }

        private void RailSchoolWorkshop()
        {
            Segment("Clear both workshop hurdles, then jump to the raised service roof.", true, new Vector2(37f, 0.6f));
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
                "JUMP BOTH HURDLES, THEN OLLIE TO THE HIGH ROOF", "LAND ON THE HIGH ROOF", "WORKSHOP PASSED"));
        }

        private void RailSchoolRailBridge()
        {
            Segment("Use the ascending rail to cross onto the bridge deck.", true, new Vector2(43f, 1.4f));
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
                "OLLIE ONTO THE ASCENDING RAIL", "LAND ON THE BRIDGE RAIL", "JUMP FROM THE RAIL TIP",
                "LAND ON THE GOLD BRIDGE", "BRIDGE PASSED"));
        }

        private void RailSchoolFinalRun()
        {
            Segment("Link three jumps: long across the trench, short onto the roof, then up to the finish.", true,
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
                "CHARGE FOR THE FIRST TRENCH", "LAND AFTER THE TRENCH", "SHORT OLLIE TO THE NARROW ROOF",
                "LAND ON THE NARROW ROOF", "CHARGE FOR THE FINAL ROOF", "LAND AT THE FINISH", "FINAL TEST PASSED"));
        }

        private void RooftopSteps()
        {
            Segment("Build speed down the long slope and clear the shallow gap.", true, new Vector2(19f, -1.1f));
            Slope(18f, -1.65f);
            Flat(4f);
            Gap(3.2f, 0.2f, 11f, 0.85f);
            Flat(5f);

            Segment("Jump at the slope crest to reach the high roof. The near deck is below.", true, new Vector2(18f, 1.2f), 9f);
            Slope(11f, 1.22f);
            Crossing near = Gap(3.6f, 0.7f, 16.3f);
            Surface high = UpperDeck("Upper roof", near.Landing + new Vector2(0.7f, 1.75f),
                near.Landing + new Vector2(11.25f, 1.54f));

            Segment("The upper eave lines up the next gap. The lower deck has its own lip.", true, new Vector2(8f, 1.35f), checkpoint: false);
            Gap(3.65f, 0.46f, 10f);
            Vector2 secondStart = cursor - Vector2.right * 10f;
            Surface eave = UpperDeck("Upper eave", secondStart + new Vector2(-2.68f, 1.46f),
                secondStart + new Vector2(7.2f, 1.22f));
            Flat(6.5f);
            Crossing exit = Gap(3.3f, 0.12f, 14f, -0.45f);
            Goals("Ollie at the crest onto the high roof.",
                new[] { OllieAt(near.Lip), SurfaceStep(RouteAction.Land, high) },
                "Link the high roof and eave, then clear the last gap.",
                OllieAt(near.Lip), SurfaceStep(RouteAction.Land, high), SurfaceStep(RouteAction.Land, eave), Air(exit), Land(exit));
        }

        private void MorningCircuit()
        {
            Segment("Hold speed through the U and roll out onto the broad roof.", true, new Vector2(18f, -2f));
            Bowl(2.8f, 14f, 7f, 13f);
            Flat(11f);

            Segment("Aim for the gold rail above the bowl exit, or follow the lower bend.", true, new Vector2(27f, 0.55f), 22f);
            Bowl(2.6f, 11f, 5f, 9.6f);
            Vector2 lip = cursor;
            Surface rail = Rail("Bowl exit coping rail", lip + new Vector2(2.65f, 1.15f),
                lip + new Vector2(13.7f, 1.03f), lip.y - 1.1f);
            Slope(9f, -1.15f);
            Flat(4f);

            Segment("Jump off the rail onto the backslope. The low path rides round the bend.", true, new Vector2(7f, 0.6f), checkpoint: false);
            Surface back = UpperDeck("Reverse slope landing", cursor + new Vector2(3.1f, 2.37f),
                cursor + new Vector2(12.9f, 0.85f));
            Slope(12.5f, 0.58f);
            Flat(3.6f);
            Gap(3.4f, 0.35f, 14f, -0.52f);
            Goals("Ollie from the U exit onto the upper rail.", new[] { OllieAt(lip), SurfaceStep(RouteAction.Grind, rail) },
                "Ollie from the U to the rail, then to the backslope.",
                OllieAt(lip), SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, back),
                new Step(RouteAction.Traverse, back.End + new Vector2(-1f, 0.32f), new Vector2(1.1f, 0.62f)));
        }

        private void LoadingDocks()
        {
            Segment("Follow the loading ramp. The marked roof edge is a short Ollie.", false, new Vector2(22f, -0.75f));
            Slope(16f, -1.45f);
            Flat(6f);
            Gap(3.25f, 0.24f, 11f);
            Slope(9f, 1.1f);

            Segment("Keep PUSH held on the wall approach. The lip launches you across.", true, new Vector2(52f, 1.2f), 48f);
            Crossing wall = WallTransfer(4.1f, 3.05f, 15f, 1.82f, 1.02f, -0.66f);
            Slope(9f, -0.65f);

            Segment("Follow the ramp from the cargo deck and Ollie at the striped edge.", false,
                new Vector2(9f, 0.7f), checkpoint: false);
            Slope(8f, 0.63f);
            Crossing dock = Gap(3.95f, 0.28f, 15f);
            Goals("Fly off the wall and land on the marked cargo deck.",
                new[] { Air(wall), SurfaceStep(RouteAction.Land, wall.Upper) },
                "Land on the cargo deck, ride down the ramp and jump the loading trench.",
                Air(wall), SurfaceStep(RouteAction.Land, wall.Upper), Air(dock), Land(dock));
        }

        private void CraneYard()
        {
            Segment("The crane route descends to a short crossing. Keep the landing in view.", true, new Vector2(18f, -0.8f));
            Slope(18f, -1.3f);
            Gap(3.15f, 0.26f, 12f);
            Roller(15f, 0.7f);

            Segment("Ollie onto the steel deck for the loop, or follow the road underneath.", true, new Vector2(23f, 4.15f), 5f);
            RooftopLoopTrack loop = BoostLoop(2.78f, true);

            Segment("Carry your speed to the gantry. The upper span is marked in gold.", true,
                new Vector2(8f, 1.3f), checkpoint: false);
            Crossing bridge = Gap(3.9f, 0.13f, 15f);
            Surface upper = UpperDeck("Upper gantry span", bridge.Landing + new Vector2(-0.35f, 1.31f),
                bridge.Landing + new Vector2(13f, 0.89f));
            Slope(13f, 0.7f);
            Goals("Ride all the way around the steel loop.", new[] { LoopStep(loop) },
                "Exit the steel loop and cross onto the upper gantry.",
                LoopStep(loop), Air(bridge), SurfaceStep(RouteAction.Land, upper));
        }

        private void ScaffoldLine()
        {
            Segment("Jump onto the broad scaffold. Land with room to roll.", true, new Vector2(18f, 0.65f));
            Slope(11f, 0.75f);
            Flat(5f);
            Gap(3.75f, 0.12f, 14f);

            Segment("The angled rail starts above the scaffold. Jump from its tail.", true, new Vector2(17f, 2f), 5f);
            Vector2 start = cursor;
            Surface rail = Rail("Inclined scaffold rail", start + new Vector2(6.1f, 0.83f),
                start + new Vector2(17f, 1.61f), start.y - 0.6f);
            Slope(17f, -0.68f);
            Flat(1.4f);
            Crossing scaffold = Gap(3.3f, 0.12f, 13f, 0.7f);
            Surface angled = UpperDeck("Angled scaffold exit", scaffold.Landing + new Vector2(0f, 1.66f),
                scaffold.Landing + new Vector2(11.1f, 0.92f));

            Segment("Jump the alley after the scaffold descends.", false, new Vector2(9f, 0.65f), checkpoint: false);
            Flat(5.8f);
            Crossing alley = Gap(3.5f, 0.65f, 14f, -0.52f);
            Goals("Grind the angled rail and Ollie back to the scaffold.",
                new[] { SurfaceStep(RouteAction.Grind, rail), RailExit(rail), LandAlternatives(scaffold, angled) },
                "Land on the slanted exit from the rail, then clear the alley.",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, angled), Air(alley), Land(alley));
        }

        private void ShiftChange()
        {
            Segment("The wall lip sends you onto the first freight deck.", true, new Vector2(55f, 1f), 50f);
            Flat(7f);
            Crossing first = WallTransfer(3.9f, 3.15f, 13.8f, 1.64f, 1.04f, -0.42f);

            Segment("Land toward the front of the freight deck and keep rolling into the next wall.", true,
                new Vector2(47f, 1f), checkpoint: false);
            Flat(3.5f);
            Crossing second = WallTransfer(4.15f, 3.85f, 12.2f, 1.57f, 1.05f, -0.3f, 15f);

            Segment("Clear the loading trench from the last cargo deck.", false, new Vector2(6f, 0.8f), checkpoint: false);
            Flat(3.7f);
            Crossing trench = Gap(3.55f, 0.37f, 13f);
            Goals("Land both wall transfers.",
                new[] { Air(first), LandAlternatives(first, first.Upper), Air(second), LandAlternatives(second, second.Upper) },
                "Land both wall transfers on the upper decks, then jump the trench.",
                Air(first), SurfaceStep(RouteAction.Land, first.Upper), Air(second), SurfaceStep(RouteAction.Land, second.Upper),
                Air(trench), Land(trench));
        }

        private void Waterfront()
        {
            Segment("Drop from the outer seawall into the wide drainage bowl.", true, new Vector2(24f, -3.3f));
            Slope(13f, -1.65f);
            Bowl(2.7f, 13f, 7f, 12f);
            Flat(5f);

            Segment("Jump from the bowl exit to reach the seawall. The boardwalk is below.", true,
                new Vector2(29f, 0.2f), 24f);
            Bowl(2.8f, 11f, 5f, 10.8f);
            Vector2 bowlExit = cursor;
            Surface top = UpperDeck("Seawall cap", cursor + new Vector2(3.2f, 1.42f),
                cursor + new Vector2(15.2f, 1.26f));
            Slope(9f, -0.8f);
            Flat(6.7f);

            Segment("Clear the water and follow the sloped bank back to shore.", true, new Vector2(8f, 0.7f), checkpoint: false);
            Crossing water = Gap(4f, 0.2f, 15f, 1.21f);
            Flat(5f);
            Goals("Ollie from the bowl onto the marked seawall.", new[] { OllieAt(bowlExit), SurfaceStep(RouteAction.Land, top) },
                "From the bowl, cross the seawall to the sloped bank.",
                OllieAt(bowlExit), SurfaceStep(RouteAction.Land, top), OllieAt(top.End), Air(water), Land(water));
        }

        private void Breakwater()
        {
            Segment("Read the wave crest and jump onto the wide breakwater.", false, new Vector2(22f, 0.9f));
            Roller(16f, 1.35f);
            Flat(4.5f);
            Gap(3.55f, 0.1f, 12f);
            Slope(9f, 0.62f);

            Segment("Jump at the wave peak for the high bridge. The low path has two short crossings.", true,
                new Vector2(18f, 1.7f), 7f);
            Vector2 wavePeak = cursor + new Vector2(7f, 1.32f);
            Roller(14f, 1.32f);
            Vector2 lowLip = cursor;
            Surface bridge = UpperDeck("Broken bridge upper deck", lowLip + new Vector2(-3.4f, 2.17f),
                lowLip + new Vector2(11.9f, 1.81f));
            Gap(3.25f, 0.7f, 8.15f);

            Segment("Jump from the broken bridge to the shore rail, or use the last low deck.", true,
                new Vector2(10f, 1.15f), checkpoint: false);
            Crossing shore = Gap(3.72f, 0.05f, 16.5f);
            Surface rail = Rail("Shore coping", shore.Landing + new Vector2(-0.22f, 1.32f),
                shore.Landing + new Vector2(8.9f, 1.1f), shore.Landing.y);
            Step end = LandZone(rail.End + new Vector2(3.1f, -1f), 3.8f, 0.62f);
            Flat(5f);
            Goals("Ollie from the wave crest onto the broken bridge.",
                new[] { OllieAt(wavePeak, 3f), SurfaceStep(RouteAction.Land, bridge) },
                "Link the broken bridge to the shore rail and land.",
                OllieAt(wavePeak, 3f), SurfaceStep(RouteAction.Land, bridge), OllieAt(bridge.End),
                Air(shore), SurfaceStep(RouteAction.Grind, rail), end);
        }

        private void ContainerRoofs()
        {
            Segment("Jump across the first stack of shipping containers.", true, new Vector2(19f, 1f));
            Slope(15f, 1.45f);
            Flat(4.5f);
            Gap(3.7f, 0.13f, 13f);

            Segment("The high container feeds two rails. The lower containers are wide enough to reset.", true,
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

            Segment("Ollie to the red container, or take the last gap between the low boxes.", true,
                new Vector2(6f, 0.8f), checkpoint: false);
            Surface red = UpperDeck("Red container roof", second.End + new Vector2(2.6f, 0.14f),
                second.End + new Vector2(11.6f, -0.17f), new Color32(230, 107, 95, 255));
            Gap(3.75f, 0.12f, 14f);
            Goals("Drop from the high container onto the first connector rail.",
                new[] { SurfaceStep(RouteAction.Grind, first) },
                "Connect both rails and land on the marked container.",
                SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second),
                SurfaceStep(RouteAction.Land, red));
        }

        private void HarborCircuit()
        {
            Segment("Follow the harbor descent and cross the first service inlet.", true, new Vector2(26f, -1.2f));
            Slope(19f, -1.45f);
            Flat(6f);
            Gap(3.55f, 0.25f, 14f, 0.65f);

            Segment("Carry speed out of the U, then Ollie onto the loop runway.", true, new Vector2(49f, 4.3f), 30f);
            Bowl(3.2f, 13f, 5f, 10.8f);
            RooftopLoopTrack loop = BoostLoop(2.97f, true);

            Segment("Cross the harbor entrance. The high exit is on the far seawall.", true,
                new Vector2(11f, 1.5f), checkpoint: false);
            Crossing water = Gap(4.25f, 0.07f, 15.5f);
            Surface upper = UpperDeck("High harbor exit", water.Landing + new Vector2(0.2f, 1.35f),
                water.Landing + new Vector2(12.5f, 1.6f));
            Slope(10f, 0.55f);
            Goals("Ollie from the U exit and complete the loop.",
                new[] { LoopStep(loop) },
                "Link the U exit, steel loop and upper seawall.",
                LoopStep(loop), Air(water), SurfaceStep(RouteAction.Land, upper));
        }
        private void AmberLine()
        {
            Segment("Use the short rail to warm up before the fast roof.", false, new Vector2(16f, 1.3f));
            Slope(12f, 1.35f);
            Rail("Warm-up coping", cursor + new Vector2(3.3f, 0.66f), cursor + new Vector2(11.4f, 0.62f), cursor.y);
            Flat(15f);

            Segment("Jump early on the descent for the rail. The service path continues below.", true,
                new Vector2(18f, 0.65f), 8f);
            Vector2 roof = cursor;
            Slope(15f, -2.2f);
            Flat(5.1f);
            Surface rail = Rail("Amber skylight rail", roof + new Vector2(9f, 0.05f),
                roof + new Vector2(19.2f, -0.26f), cursor.y);

            Segment("Ollie across the courtyard onto the sloping roof.", true, new Vector2(7f, 0.1f), checkpoint: false);
            Crossing court = Gap(4.25f, 0.18f, 18f, 0.8f);
            Surface slant = UpperDeck("Courtyard sloping roof", court.Landing + new Vector2(-0.26f, 1.65f),
                court.Landing + new Vector2(11.2f, 1.07f));
            Flat(6f);
            Goals("Grind the skylight rail at the end of the downhill.", new[] { SurfaceStep(RouteAction.Grind, rail) },
                "Ollie off the skylight rail across the courtyard and land on the sloping roof.",
                SurfaceStep(RouteAction.Grind, rail), RailExit(rail), Air(court), SurfaceStep(RouteAction.Land, slant));
        }

        private void SunsetRelay()
        {
            Segment("Ollie onto the boost lane for the first loop. The road runs underneath.", true,
                new Vector2(21f, 4.3f), 6f);
            RooftopLoopTrack first = BoostLoop(2.93f, true);
            Flat(6.5f);

            Segment("Climb the ridge and jump onto the high downhill to reach the second loop.", true,
                new Vector2(24f, 8.5f), 21f, checkpoint: false);
            RooftopLoopTrack second = GravityLoop(3.04f, true);

            Segment("Cross to the marked high exit. The lower roof remains open.", true, new Vector2(9f, 1.5f), checkpoint: false);
            Crossing roof = Gap(4.3f, 0.25f, 15.5f);
            Surface exit = UpperDeck("High sunset exit", roof.Landing + new Vector2(0.6f, 1.57f),
                roof.Landing + new Vector2(12.8f, 1.31f));
            Flat(5.5f);
            Goals("Complete the second loop using its gravity runway.", new[] { LoopStep(second) },
                "Complete both loops in order, then cross to the high exit.",
                LoopStep(first), LoopStep(second), Air(roof), SurfaceStep(RouteAction.Land, exit));
        }

        private void LongShadows()
        {
            Segment("Launch from the wall. The near roof is wide, and the far rail needs more distance.", true,
                new Vector2(55f, 1f), 49f);
            Flat(6f);
            Crossing first = WallTransfer(4.25f, 3.45f, 14f, 1.68f, exitRise: -0.53f);
            Surface rail = Rail("Far angled roof rail", first.Landing + new Vector2(3.1f, 1.19f),
                first.Landing + new Vector2(13.9f, 1.62f), first.Landing.y);

            Segment("Jump off the far rail and land high on the next approach.", true, new Vector2(7f, 1.7f), checkpoint: false);
            Vector2 transition = cursor;
            Surface ramp = UpperDeck("Raised approach ramp", transition + new Vector2(3.15f, 2.3f),
                transition + new Vector2(13.7f, 3.12f));
            Slope(12f, 1.1f);

            Segment("Carry your speed down the run-in and across the last roof gap.", true,
                new Vector2(52f, 0.8f), checkpoint: false);
            Crossing second = WallTransfer(4.32f, 4.65f, 17f, 1.8f, exitRise: -0.74f, climb: 17f);
            Goals("Land the first wall transfer on the far rail.",
                new[] { Air(first), SurfaceStep(RouteAction.Grind, rail) },
                "Ollie off the far rail to the raised ramp, then land the next wall transfer.",
                Air(first), SurfaceStep(RouteAction.Grind, rail), RailExit(rail), SurfaceStep(RouteAction.Land, ramp),
                Air(second), Land(second));
        }

        private void LastLight()
        {
            Segment("Follow the deep bowl and carry speed onto the wide roof.", true, new Vector2(22f, -4.5f));
            Bowl(4.85f, 17f, 7.5f, 15.1f);
            Flat(9f);

            Segment("The ramp reaches the loop runway. The main deck continues below.", true, new Vector2(28f, 4.75f), 9f);
            Slope(7f, 0.7f);
            RooftopLoopTrack loop = BoostLoop(3.1f, true);

            Segment("Cross the next roof gap from either lane.", true, new Vector2(9f, 1.55f), checkpoint: false);
            Crossing roof = Gap(4.45f, 0.2f, 16f, 0.62f);
            Surface upper = UpperDeck("High roof after the loop", roof.Landing + new Vector2(-0.1f, 1.37f),
                roof.Landing + new Vector2(12.5f, 1.48f));
            Flat(6f);
            Goals("Clear the roof gap and land.", new[] { Air(roof), LandAlternatives(roof, upper) },
                "Complete the loop and cross directly to the high roof.",
                LoopStep(loop), Air(roof), SurfaceStep(RouteAction.Land, upper));
        }

        private void NeonEntry()
        {
            Segment("Ride the broad stairs and try the short rail above them.", false, new Vector2(11f, 0.55f));
            Flat(8f);
            Vector2 stair = cursor;
            Stairs(10, 0.19f, 0.97f);
            Rail("Neon stair rail", stair + new Vector2(-1.65f, 0.72f),
                cursor + new Vector2(1.2f, 0.68f), cursor.y);
            Flat(10.4f);

            Segment("The rails are staggered. Jump from the low rail to the high rail.", true, new Vector2(19f, 1.45f), 7f);
            Vector2 start = cursor;
            Surface first = Rail("Neon lower rail", start + new Vector2(6.4f, 0.74f),
                start + new Vector2(15.6f, 0.88f), start.y);
            Flat(16.35f);
            Crossing lane = Gap(3.35f, 0.18f, 12.6f);
            Surface second = Rail("Neon upper rail", first.End + new Vector2(3.35f, 0.63f),
                first.End + new Vector2(15.9f, 0.41f), lane.Landing.y);

            Segment("Aim for the sloped footbridge from the second rail.", true, new Vector2(9f, 1.45f), checkpoint: false);
            Crossing street = Gap(3.7f, 0.17f, 15.1f, 0.72f);
            Surface bridge = UpperDeck("Sloped footbridge", street.Landing + new Vector2(-0.18f, 1.95f),
                street.Landing + new Vector2(11.8f, 1.05f));
            Step traverse = new Step(RouteAction.Traverse, bridge.End + new Vector2(-0.8f, 0.14f), new Vector2(1.1f, 0.64f));
            Goals("Connect the two staggered rails.",
                new[] { SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second) },
                "Connect both rails, Ollie to the footbridge and ride down its slope.",
                SurfaceStep(RouteAction.Grind, first), SurfaceStep(RouteAction.Grind, second), RailExit(second),
                SurfaceStep(RouteAction.Land, bridge), traverse);
        }

        private void NightFreight()
        {
            Segment("Build speed on the descent and read both cargo decks from the wall lip.", true,
                new Vector2(54f, 1.1f), 50f);
            Flat(8f);
            Crossing first = WallTransfer(4.18f, 3.25f, 11.7f, 1.75f, 0.92f, -0.62f);

            Segment("The upper deck runs out sooner. Carry the landing into the second wall.", true,
                new Vector2(16f, 3.5f), checkpoint: false);
            Slope(8f, 0.82f);
            Crossing second = WallTransfer(4.35f, 5.4f, 14.5f, 1.58f, 0.74f, -0.53f, 13f, 12.5f);

            Segment("The high deck crosses the trench. Ollie if you take the lower ramp.", true,
                new Vector2(10f, 0.35f), checkpoint: false);
            Slope(6f, -0.32f);
            Gap(3.3f, 0.15f, 13.3f, -0.18f);
            Goals("Land both freight transfers.",
                new[] { Air(first), LandAlternatives(first, first.Upper), Air(second), LandAlternatives(second, second.Upper) },
                "Use the upper cargo deck and then land the second wall transfer at the far exit.",
                Air(first), SurfaceStep(RouteAction.Land, first.Upper), Air(second), SurfaceStep(RouteAction.Land, second.Upper));
        }

        private void SkylineRelay()
        {
            Segment("Take the elevated loop or follow the service road underneath.", true, new Vector2(21f, 4.6f), 6f);
            RooftopLoopTrack first = BoostLoop(3.13f, true);
            Flat(4.8f);

            Segment("Keep moving through the wall lip and onto the other roof.", true, new Vector2(49f, 1.15f), checkpoint: false);
            Crossing wall = WallTransfer(3.92f, 3.52f, 14.1f, 1.67f, 0.83f, -0.3f, 17f);

            Segment("Jump from the ridge onto the high downhill for the final steel loop.", true,
                new Vector2(51f, 5.7f), 22f, checkpoint: false);
            RooftopLoopTrack second = GravityLoop(3.12f, true);
            // The high lane drops back to the main deck before the last Ollie.
            Flat(10f);
            Gap(3.95f, 0.29f, 15.2f);
            Goals("Complete the first loop, then land the wall transfer.",
                new[] { LoopStep(first), Air(wall), LandAlternatives(wall, wall.Upper) },
                "Complete the first loop, land the wall transfer and complete the second loop.",
                LoopStep(first), Air(wall), LandAlternatives(wall, wall.Upper), LoopStep(second));
        }

        private void MidnightRun()
        {
            Segment("Roll into the bowl. Look for the lower runway and the raised loop ahead.", true, new Vector2(19f, -3.3f));
            Slope(17f, -3.9f);
            Flat(7f);

            Segment("Climb out of the bowl and Ollie to the loop, or roll into the wall approach.", true,
                new Vector2(34f, 5f), 16f);
            Slope(13.8f, 3.9f);
            Vector2 exit = cursor;
            Step bowlExit = new Step(RouteAction.Traverse, exit + Vector2.up * 0.22f, new Vector2(1f, 0.75f));
            RooftopLoopTrack loop = BoostLoop(3.23f, true);
            Flat(5f);

            Segment("Hold speed up the wall. Choose the low cargo deck or the marked high roof.", true,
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
            Goals("Land the wall transfer and ride out from either deck.",
                new[] { Air(wall), stable, combinedExit },
                "Keep speed out of the bowl, complete the loop and fly from the wall onto the high roof.",
                bowlExit, LoopStep(loop), Air(wall), SurfaceStep(RouteAction.Land, high), highExit);
        }
    }
}
