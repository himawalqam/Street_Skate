using System;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private const string MechanismArtPath = "Assets/StreetSkate/Art/Rooftop Mechanics.png";

        private static SpriteRenderer MechanismArt(Transform parent, string spriteName, Vector2 size, int order)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(MechanismArtPath))
            {
                if (asset is not Sprite sprite || sprite.name != spriteName) continue;

                FitArtwork(parent, sprite, size, order);
                return parent.GetChild(parent.childCount - 1).GetComponent<SpriteRenderer>();
            }

            throw new InvalidOperationException("Missing rooftop mechanism sprite: " + spriteName);
        }

        private void BreakawayCrossing(float exitX, float entryGap, float firstWidth, float middleGap,
            float secondWidth, float exitGap, float delay)
        {
            // 第 8 关起裂板撑得更短：落脚后几乎没有停顿，必须直接进入下一跳。
            if (stageIndex >= 7) delay *= 0.78f;
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            FlushDeck("Rideable deck - Breakaway approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);

            Vector2 first = lip + new Vector2(entryGap, -0.45f);
            Vector2 second = first + new Vector2(firstWidth + middleGap, -0.45f);
            Vector2 landing = second + new Vector2(secondWidth + exitGap, -0.45f);
            BreakawayDeck(first, firstWidth, delay);
            BreakawayDeck(second, secondWidth, delay - 0.04f);
            AddCrossingTags(lip, first, 0.85f);
            AddCrossingTags(first + Vector2.right * firstWidth, second, 0.83f);
            AddCrossingTags(second + Vector2.right * secondWidth, landing, 0.88f);
            FrameTerrain(lip.x - 9f, landing.x + 7f, landing.y - 3f, lip.y + 5.7f, 7.4f, 0.24f);
            RecordLanding(landing);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void BreakawayDeck(Vector2 start, float width, float delay)
        {
            Vector2 end = start + Vector2.right * width;
            EdgeCollider2D floor = OneWayEdge("Rideable deck - Breakaway panel", new[] { start, end }, 0.035f);
            var mount = new GameObject("Drop panel artwork");
            mount.transform.SetParent(floor.transform, false);
            mount.transform.localPosition = (start + end) * 0.5f - Vector2.up * 0.53f;
            SpriteRenderer renderer = MechanismArt(mount.transform, "Breakaway deck", new Vector2(width, 1.12f), 5);
            var data = new SerializedObject(floor.gameObject.AddComponent<RooftopBreakawayDeck>());
            data.FindProperty("floor").objectReferenceValue = floor;
            data.FindProperty("deckArt").objectReferenceValue = renderer;
            data.FindProperty("supportSeconds").floatValue = delay;
            data.ApplyModifiedPropertiesWithoutUndo();
            Arrow(end - new Vector2(0.95f, 0.14f), 0f);
        }

        private void MaintenanceTrolley(Vector2 floor, float travel, float period, float phase)
        {
            const float width = 1.58f;
            const float height = 0.87f;
            GameObject root = Child("Maintenance trolley");
            root.transform.localPosition = floor + Vector2.up * (height * 0.5f);
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            BoxCollider2D blocker = root.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(width, height);
            Barriers.Add(blocker);

            SpriteRenderer renderer = MechanismArt(root.transform, "Maintenance trolley", new Vector2(width + 0.45f, height + 0.2f), 7);
            var data = new SerializedObject(root.AddComponent<RooftopMaintenanceTrolley>());
            data.FindProperty("vehicle").objectReferenceValue = renderer;
            data.FindProperty("travel").floatValue = travel;
            data.FindProperty("period").floatValue = period;
            data.FindProperty("startPhase").floatValue = phase;
            data.ApplyModifiedPropertiesWithoutUndo();

            Plate(floor - Vector2.right * (travel + 5f));
            Plate(floor + Vector2.right * (travel + 0.65f));
            Color32 warning = new Color32(211, 132, 62, 255);
            markings.Beam(floor + new Vector2(-travel, -0.16f), floor + new Vector2(travel, -0.16f), 0.1f, warning);
        }

        private void CrouchDuct(Vector2 entrance, float length)
        {
            GameObject root = Child("Low clearance duct");
            root.transform.localPosition = entrance;
            const float artHeight = 1.72f;
            SpriteRenderer sprite = MechanismArt(root.transform, "Crouch duct", new Vector2(length, artHeight), 6);
            sprite.transform.localPosition = new Vector2(length * 0.5f, 0.87f + artHeight * 0.5f);
            var data = new SerializedObject(root.AddComponent<RooftopCrouchDuct>());
            data.FindProperty("length").floatValue = length;
            data.FindProperty("indicator").objectReferenceValue = sprite;
            data.ApplyModifiedPropertiesWithoutUndo();

            Plate(entrance - Vector2.right * 2.8f);
            Plate(entrance - Vector2.right * 1.35f);
            Color32 amber = new Color32(202, 144, 76, 255);
            structure.Beam(entrance + new Vector2(0.18f, 2.28f), entrance + new Vector2(0.18f, 3.8f), 0.15f, amber);
            structure.Beam(entrance + new Vector2(length - 0.18f, 2.28f), entrance + new Vector2(length - 0.18f, 3.8f), 0.15f, amber);
        }

        private void BrakeBridgeCrossing(float exitX, float entryGap, float bridgeWidth, float exitGap, float window)
        {
            Vector2 lip = cursor;
            Vector2 pad = lip - Vector2.right * 13f;
            const float padHalfWidth = 4.25f;
            GameObject root = Child("Brake switch and timed bridge");
            root.transform.localPosition = pad;
            SpriteRenderer switchArt = MechanismArt(root.transform, "Brake switch", new Vector2(3.8f, 1.4f), 6);
            switchArt.transform.localPosition = new Vector2(0f, 0.74f);
            markings.Beam(pad + new Vector2(-padHalfWidth, -0.10f), pad + new Vector2(padHalfWidth, -0.10f),
                0.19f, new Color32(219, 152, 75, 255));
            Plate(pad - Vector2.right * 9.5f);
            Plate(pad - Vector2.right * 6.5f);

            MarkGapTakeoff(alternateTiming: true, charged: true);
            FlushDeck("Rideable deck - Brake bridge approach");
            Vector2 start = lip + new Vector2(entryGap, -0.38f);
            Vector2 end = start + Vector2.right * bridgeWidth;
            Vector2 landing = end + new Vector2(exitGap, -0.55f);
            EdgeCollider2D bridge = OneWayEdge("Rideable deck - Brake bridge", new[] { start, end }, 0.04f);
            GameObject artRoot = Child("Timed bridge track");
            artRoot.transform.localPosition = (start + end) * 0.5f - Vector2.up * 0.23f;
            FitArtwork(artRoot.transform, platformPanel, new Vector2(bridgeWidth, 0.48f), 5);
            var data = new SerializedObject(root.AddComponent<RooftopBrakeBridge>());
            data.FindProperty("bridge").objectReferenceValue = bridge;
            data.FindProperty("bridgeArt").objectReferenceValue = artRoot.GetComponentInChildren<SpriteRenderer>();
            data.FindProperty("switchArt").objectReferenceValue = switchArt;
            data.FindProperty("padHalfWidth").floatValue = padHalfWidth;
            data.FindProperty("brakeSeconds").floatValue = 0.33f;
            data.FindProperty("openSeconds").floatValue = window;
            data.ApplyModifiedPropertiesWithoutUndo();
            bridge.enabled = false;

            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            AddCrossingTags(lip, start, 0.8f);
            AddCrossingTags(end, landing, 0.8f);
            RecordLanding(landing);
            Arrow(end - new Vector2(0.9f, 0.13f), 0f);
            FrameTerrain(pad.x - 8f, landing.x + 6f, lip.y - 4f, lip.y + 5.5f, 8.1f, 0.25f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void WindCrossing(float exitX, float gap, float drop, float calmCycle = 0f)
        {
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            FlushDeck("Rideable deck - Wind launch");

            Vector2 start = lip + new Vector2(2.9f, -1.25f);
            const float width = 8.7f;
            GameObject vent = Child("Roof exhaust updraft");
            vent.transform.localPosition = start;
            SpriteRenderer fan = MechanismArt(vent.transform, "Updraft vent", new Vector2(width + 0.2f, 2.6f), 4);
            fan.transform.localPosition = new Vector2(width * 0.5f, -1.45f);
            var air = new SpriteRenderer[6];
            for (int i = 0; i < air.Length; i++)
            {
                var liftArrow = new GameObject("Airflow arrow");
                liftArrow.transform.SetParent(vent.transform, false);
                liftArrow.transform.localPosition = new Vector2(1.25f + (i % 3) * 3.05f, 0.85f + (i / 3) * 2.7f);
                liftArrow.transform.localRotation = Quaternion.Euler(0f, 0f, 75f);
                FitArtwork(liftArrow.transform, boostArrow, new Vector2(1.45f, 0.78f), 6);
                air[i] = liftArrow.GetComponentInChildren<SpriteRenderer>();
            }

            var data = new SerializedObject(vent.AddComponent<RooftopUpdraft>());
            data.FindProperty("fan").objectReferenceValue = fan;
            data.FindProperty("size").vector2Value = new Vector2(width, 16f);
            data.FindProperty("acceleration").vector2Value = calmCycle > 0f ? new Vector2(7f, 29f) : new Vector2(5f, 25.5f);
            data.FindProperty("cycleSeconds").floatValue = calmCycle;
            data.FindProperty("activeSeconds").floatValue = 2.55f;
            SerializedProperty arrows = data.FindProperty("airflow");
            arrows.arraySize = air.Length;
            for (int i = 0; i < air.Length; i++)
            {
                arrows.GetArrayElementAtIndex(i).objectReferenceValue = air[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            Vector2 landing = lip + new Vector2(gap, -drop);
            RecordLanding(landing);
            FrameTerrain(lip.x - 13f, landing.x + 5.5f, landing.y - 3f, lip.y + 13.7f, 10.65f, 0.31f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void GrindInterlock(Vector2 floor, float contactSeconds)
        {
            GameObject root = Child("Grind powered shutter");
            root.transform.localPosition = floor;
            GameObject door = new GameObject("Grind power barrier");
            door.transform.SetParent(root.transform, false);
            door.transform.localPosition = Vector2.up * 2.65f;
            BoxCollider2D shutter = door.AddComponent<BoxCollider2D>();
            shutter.size = new Vector2(0.75f, 5.3f);
            Barriers.Add(shutter);
            FitArtwork(root.transform, gateShutter, new Vector2(1.7f, 5.3f), 6);
            SpriteRenderer shutterArt = root.GetComponentInChildren<SpriteRenderer>();
            shutterArt.transform.localPosition = Vector2.up * 2.65f;
            BindGrindContacts(root, shutter, shutterArt, contactSeconds);
            FrameTerrain(floor.x - 20f, floor.x + 7f, floor.y - 1.5f, floor.y + 9f, 6.85f, 0.24f);
        }

        private void BindGrindContacts(GameObject root, Collider2D shutter, SpriteRenderer shutterArt, float contactSeconds)
        {
            var data = new SerializedObject(root.AddComponent<RooftopGrindInterlock>());
            data.FindProperty("shutter").objectReferenceValue = shutter;
            data.FindProperty("shutterArt").objectReferenceValue = shutterArt;
            data.FindProperty("contactSeconds").floatValue = contactSeconds;
            SerializedProperty contacts = data.FindProperty("contacts");
            SerializedProperty lights = data.FindProperty("contactLights");
            contacts.arraySize = TransferRails.Count;
            lights.arraySize = TransferRails.Count;
            for (int i = 0; i < TransferRails.Count; i++)
            {
                var rail = (EdgeCollider2D)TransferRails[i];
                var mount = new GameObject("Grind contact " + (i + 1));
                mount.transform.SetParent(rail.transform, false);
                Vector2 center = (rail.points[0] + rail.points[rail.pointCount - 1]) * 0.5f;
                mount.transform.localPosition = center - Vector2.up * 0.48f;
                SpriteRenderer sensor = MechanismArt(mount.transform, "Rail contact", new Vector2(1.8f, 0.75f), 6);
                sensor.color = new Color(1f, 0.62f, 0.4f);
                contacts.GetArrayElementAtIndex(i).objectReferenceValue = rail;
                lights.GetArrayElementAtIndex(i).objectReferenceValue = sensor;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private readonly struct SpringSpan
        {
            public readonly float Width;
            public readonly Vector2 Exit;
            public readonly Vector2 LaunchVelocity;

            public SpringSpan(float width, float exitGap, float exitDrop, float horizontalSpeed, float verticalSpeed)
            {
                Width = width;
                Exit = new Vector2(exitGap, -exitDrop);
                LaunchVelocity = new Vector2(horizontalSpeed, verticalSpeed);
            }
        }

        private void SpringCrossing(float exitX, float entryGap, params SpringSpan[] spans)
        {
            Vector2 lip = cursor;
            MarkGapTakeoff(alternateTiming: true, charged: true);
            FlushDeck("Rideable deck - Spring approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);

            Vector2 start = lip + new Vector2(entryGap, -0.65f);
            AddCrossingTags(lip, start, 0.82f);
            foreach (SpringSpan span in spans)
            {
                Vector2 end = start + Vector2.right * span.Width;
                EdgeCollider2D plate = OneWayEdge("Rideable deck - Spring plate", new[] { start, end }, 0.045f);
                SpriteRenderer springArt = MechanismArt(plate.transform, "Spring plate", new Vector2(span.Width, 1.62f), 6);
                springArt.transform.localPosition = (start + end) * 0.5f - Vector2.up * 0.77f;
                var data = new SerializedObject(plate.gameObject.AddComponent<RooftopSpringPlate>());
                data.FindProperty("plate").objectReferenceValue = plate;
                data.FindProperty("springArt").objectReferenceValue = springArt;
                data.FindProperty("launchVelocity").vector2Value = span.LaunchVelocity;
                data.ApplyModifiedPropertiesWithoutUndo();
                Vector2 landing = end + span.Exit;
                AddCrossingTags(end, landing, 2.8f);
                start = landing;
            }

            RecordLanding(start);
            FrameTerrain(lip.x - 9f, start.x + 8f, start.y - 3.25f, lip.y + 10.4f, 9.45f, 0.28f);
            ResumeDeck(start, exitX - start.x, 0f);
        }

        private RooftopStuntBeacon StuntBeacon(Vector2 floor, Vector2 takeoffWindow, Vector2 landingWindow, float safetyLine)
        {
            GameObject holder = Child("Somersault launch beacon");
            holder.transform.localPosition = floor;
            SpriteRenderer signal = MechanismArt(holder.transform, "Trick beacon", new Vector2(1.84f, 2.16f), 5);
            signal.transform.localPosition = Vector2.up * 1.52f;
            signal.color = new Color(1f, 0.57f, 0.33f);
            RooftopStuntBeacon beacon = holder.AddComponent<RooftopStuntBeacon>();
            var data = new SerializedObject(beacon);
            data.FindProperty("signal").objectReferenceValue = signal;
            data.FindProperty("takeoffWindow").vector2Value = takeoffWindow;
            data.FindProperty("landingWindow").vector2Value = landingWindow;
            data.FindProperty("safetyLine").floatValue = safetyLine;
            data.ApplyModifiedPropertiesWithoutUndo();
            Vector2 stripe = new Vector2(safetyLine, floor.y);
            Plate(stripe - Vector2.right * 1.45f);
            Plate(stripe);
            return beacon;
        }
    }
}
