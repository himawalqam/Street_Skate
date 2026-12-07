using System;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private const string MechanismArtPath = "Assets/StreetSkate/Art/Rooftop Mechanics.png";

        private SpriteRenderer MechanismArt(Transform parent, string spriteName, Vector2 size, int order,
            Vector2 center, float verticalAnchor, bool tileX = false, bool proportional = false)
        {
            const float scale = 2f / 3f;
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(MechanismArtPath))
            {
                if (asset is not Sprite sprite || sprite.name != spriteName) continue;

                SpriteRenderer renderer = FitArtwork(parent, sprite, size * scale, order, tileX, proportional);
                float height = stageIndex < 3 || proportional ? renderer.bounds.size.y : size.y * scale;
                renderer.transform.localPosition = center + Vector2.up * ((size.y - height) * 0.5f * verticalAnchor);
                return renderer;
            }

            throw new InvalidOperationException("Missing rooftop mechanism sprite: " + spriteName);
        }

        private static void FitWholeMechanismTiles(SpriteRenderer renderer)
        {
            if (renderer.drawMode != SpriteDrawMode.Tiled) return;

            Vector2 size = renderer.size;
            float tileWidth = renderer.sprite.bounds.size.x;
            float repeatWidth = Mathf.Max(1, Mathf.RoundToInt(size.x / tileWidth)) * tileWidth;
            Vector3 scale = renderer.transform.localScale;
            scale.x *= size.x / repeatWidth;
            renderer.transform.localScale = scale;
            renderer.size = new Vector2(repeatWidth, size.y);
        }

        private readonly struct CrackedSpan
        {
            public readonly float Width;
            public readonly Vector2 Exit;
            public readonly float Hold;
            public readonly float ExitArc;

            public CrackedSpan(float width, float exitGap, float exitRise, float hold, float exitArc = 0.85f)
            {
                Width = width;
                Exit = new Vector2(exitGap, exitRise);
                Hold = hold;
                ExitArc = exitArc;
            }
        }

        private void CrackedRoofs(float entryGap, float runway, params CrackedSpan[] spans)
        {
            Vector2 lip = cursor;
            FlushDeck("Rideable deck - Breakaway approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);

            Vector2 start = lip + new Vector2(entryGap, -0.45f);
            AddCrossingTags(lip, start, 0.85f);
            float bottom = start.y;
            float top = lip.y;
            foreach (CrackedSpan span in spans)
            {
                BreakawayDeck(start, span.Width, span.Hold);
                Vector2 end = start + Vector2.right * span.Width;
                start = end + span.Exit;
                AddCrossingTags(end, start, span.ExitArc);
                bottom = Mathf.Min(bottom, start.y);
                top = Mathf.Max(top, start.y);
            }

            FrameTerrain(lip.x - 9f, start.x + 7f, bottom - 3f, top + 5.7f, 7.4f, 0.24f);
            RecordLanding(start);
            ResumeDeck(start, runway, 0f);
        }

        private void BreakawayDeck(Vector2 start, float width, float delay)
        {
            Vector2 end = start + Vector2.right * width;
            EdgeCollider2D floor = OneWayEdge("Rideable deck - Breakaway panel", new[] { start, end }, 0.035f);
            var mount = new GameObject("Drop panel artwork");
            mount.transform.SetParent(floor.transform, false);
            mount.transform.localPosition = (start + end) * 0.5f - Vector2.up * 0.53f;
            SpriteRenderer renderer = MechanismArt(mount.transform, "Breakaway deck", new Vector2(width * 1.5f, 1.12f), 5,
                Vector2.zero, 1f, tileX: true, proportional: true);
            FitWholeMechanismTiles(renderer);
            var data = new SerializedObject(floor.gameObject.AddComponent<RooftopBreakawayDeck>());
            data.FindProperty("floor").objectReferenceValue = floor;
            data.FindProperty("deckArt").objectReferenceValue = renderer;
            data.FindProperty("supportSeconds").floatValue = delay;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private void MaintenanceTrolley(Vector2 floor, float travel, float period, float phase, bool crashOnImpact = true)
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
            if (crashOnImpact) Barriers.Add(blocker);

            SpriteRenderer renderer = MechanismArt(root.transform, "Maintenance trolley", new Vector2(width + 0.45f, height + 0.2f), 7,
                Vector2.zero, -1f);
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
            lastDuctExitX = entrance.x + AddedStreetLineLength + length;
            GameObject root = Child("Low clearance duct");
            root.transform.localPosition = entrance;
            const float artHeight = 1.72f;
            // 通道下沿 1.39m：站立 Hurtbox 2.04 会撞、下蹲 1.22 可通过。
            // 与 HazardFairnessAudit 的场景修复保持一致，避免重新生成时恢复旧净空。
            const float clearance = 1.39f;
            // 长管道不再用 Tiled 拉伸一张贴图（在 1–3 关的原生美术路径下会拉出斜切的白条）。
            // 改成按 7 m 一段拼同一张管道图，视觉上是「一段段接起来的低顶管」，也不会变形。
            int segments = Mathf.Clamp(Mathf.CeilToInt(length / 7f), 1, 4);
            float segmentLength = length / segments;
            SpriteRenderer sprite = null;
            for (int segment = 0; segment < segments; segment++)
            {
                SpriteRenderer piece = MechanismArt(root.transform, "Crouch duct", new Vector2(segmentLength, artHeight), 6,
                    new Vector2(segmentLength * (segment + 0.5f), clearance + artHeight * 0.5f), -1f);
                if (sprite == null) sprite = piece;
            }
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

        private void BrakeBridgeCrossing(float exitX, float entryGap, float bridgeWidth, float exitGap, float window,
            float stopSeconds = 0.33f, bool safeWait = false)
        {
            Vector2 lip = cursor;
            Vector2 pad = lip - Vector2.right * (safeWait ? 3.15f : 13f);
            const float padHalfWidth = 4.25f;
            GameObject root = Child("Brake switch and timed bridge");
            root.transform.localPosition = pad;
            SpriteRenderer switchArt = MechanismArt(root.transform, "Brake switch", new Vector2(3.8f, 1.4f), 6,
                new Vector2(0f, 0.74f), -1f);
            markings.Beam(pad + new Vector2(-padHalfWidth, -0.10f), pad + new Vector2(padHalfWidth, -0.10f),
                0.19f, new Color32(219, 152, 75, 255));
            Plate(pad - Vector2.right * 9.5f);
            Plate(pad - Vector2.right * 6.5f);

            FlushDeck("Rideable deck - Brake bridge approach");
            float step = safeWait ? 0.1f : 0.38f;
            Vector2 start = lip + new Vector2(entryGap, -step);
            Vector2 end = start + Vector2.right * bridgeWidth;
            Vector2 landing = end + new Vector2(exitGap, safeWait ? -0.12f : -0.55f);
            EdgeCollider2D bridge = OneWayEdge("Rideable deck - Brake bridge", new[] { start, end }, 0.04f);
            GameObject artRoot = Child("Timed bridge track");
            artRoot.transform.localPosition = (start + end) * 0.5f - Vector2.up * 0.23f;
            SpriteRenderer bridgeArt = FitArtwork(artRoot.transform, platformPanel, new Vector2(bridgeWidth, 0.48f), 5,
                tileX: true, proportional: true);
            FitWholeMechanismTiles(bridgeArt);
            var data = new SerializedObject(root.AddComponent<RooftopBrakeBridge>());
            data.FindProperty("bridge").objectReferenceValue = bridge;
            data.FindProperty("bridgeArt").objectReferenceValue = bridgeArt;
            data.FindProperty("switchArt").objectReferenceValue = switchArt;
            data.FindProperty("padHalfWidth").floatValue = padHalfWidth;
            data.FindProperty("brakeSeconds").floatValue = stopSeconds;
            data.FindProperty("openSeconds").floatValue = window;
            if (safeWait) BindWaitingStop(data, lip, pad, start, landing);
            data.ApplyModifiedPropertiesWithoutUndo();
            bridge.enabled = false;

            if (safeWait)
            {
                for (int index = 1; index <= 3; index++) Tags.Add(Vector2.Lerp(start, end, index / 4f) + Vector2.up * 0.64f);
            }
            else
            {
                hazardEdges.Add(lip);
                mainJumpEdges.Add(lip);
                AddCrossingTags(lip, start, 0.8f);
                AddCrossingTags(end, landing, 0.8f);
            }
            RecordLanding(landing);
            FrameTerrain(pad.x - 8f, landing.x + 6f, lip.y - 4f, lip.y + 5.5f, 8.1f, 0.25f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void BindWaitingStop(SerializedObject data, Vector2 lip, Vector2 pad, Vector2 start, Vector2 landing)
        {
            const float height = 2.2f;
            Vector2 foot = lip - Vector2.right * 1.35f;
            var blocker = Child("Brake bridge waiting shutter").AddComponent<BoxCollider2D>();
            blocker.transform.localPosition = foot + Vector2.up * (height * 0.5f);
            blocker.size = new Vector2(0.35f, height);
            blocker.sharedMaterial = contact;
            FitArtwork(blocker.transform, gateShutter, new Vector2(1.4f, height), 6);
            var canopy = Child("Brake bridge canopy").AddComponent<BoxCollider2D>();
            canopy.transform.localPosition = foot + new Vector2(0f, height + 1.35f);
            canopy.size = new Vector2(2.8f, 2.7f);
            canopy.sharedMaterial = contact;
            structure.Beam(foot + new Vector2(-1.4f, height + 0.15f),
                foot + new Vector2(1.4f, height + 0.15f), 0.28f, new Color32(91, 124, 147, 255));
            data.FindProperty("waitingBlocker").objectReferenceValue = blocker;
            data.FindProperty("waitingPanel").objectReferenceValue = blocker.GetComponentInChildren<SpriteRenderer>();
            data.FindProperty("entryDistance").floatValue = start.x - pad.x;
            data.FindProperty("safeExitDistance").floatValue = landing.x - pad.x + 1.5f;
        }

        private void WindCrossing(float exitX, float gap, float drop, float calmCycle, float activeSeconds)
        {
            Vector2 lip = cursor;
            FlushDeck("Rideable deck - Wind launch");

            Vector2 start = lip + new Vector2(2.9f, -1.25f);
            float lift = Mathf.Lerp(30f, 38.7f, Mathf.InverseLerp(32f, 45f, gap));
            BuildUpdraft(start, 11.75f, lift, calmCycle, activeSeconds);

            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            Vector2 landing = lip + new Vector2(gap, -drop);
            float crest = Mathf.Lerp(9f, 14f, Mathf.InverseLerp(32f, 45f, gap));
            AddCrossingTags(lip, landing, crest);
            RecordLanding(landing);
            FrameTerrain(lip.x - 13f, landing.x + 5.5f, Mathf.Min(lip.y, landing.y) - 2f, lip.y + 21f, 12.5f, 0.31f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void BuildUpdraft(Vector2 start, float width, float lift, float calmCycle, float activeSeconds,
            float height = 23f)
        {
            GameObject vent = Child("Roof exhaust updraft");
            vent.transform.localPosition = start;
            SpriteRenderer fan = MechanismArt(vent.transform, "Updraft vent", new Vector2(width + 0.2f, 2.6f), 4,
                new Vector2(width * 0.5f, -1.45f), 1f, tileX: true, proportional: true);
            FitWholeMechanismTiles(fan);
            var data = new SerializedObject(vent.AddComponent<RooftopUpdraft>());
            data.FindProperty("fan").objectReferenceValue = fan;
            data.FindProperty("size").vector2Value = new Vector2(width, height);
            data.FindProperty("acceleration").vector2Value = new Vector2(6.7f, lift);
            data.FindProperty("cycleSeconds").floatValue = calmCycle;
            data.FindProperty("activeSeconds").floatValue = activeSeconds;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private void GrindInterlock(Vector2 floor, float contactSeconds, int firstContact)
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
            BindGrindContacts(root, shutter, shutterArt, contactSeconds, firstContact);
            FrameTerrain(floor.x - 20f, floor.x + 7f, floor.y - 1.5f, floor.y + 9f, 6.85f, 0.24f);
        }

        private void BindGrindContacts(GameObject root, Collider2D shutter, SpriteRenderer shutterArt, float contactSeconds,
            int firstContact)
        {
            var data = new SerializedObject(root.AddComponent<RooftopGrindInterlock>());
            data.FindProperty("shutter").objectReferenceValue = shutter;
            data.FindProperty("shutterArt").objectReferenceValue = shutterArt;
            data.FindProperty("contactSeconds").floatValue = contactSeconds;
            SerializedProperty contacts = data.FindProperty("contacts");
            SerializedProperty lights = data.FindProperty("contactLights");
            int contactCount = TransferRails.Count - firstContact;
            contacts.arraySize = contactCount;
            lights.arraySize = contactCount;
            for (int i = 0; i < contactCount; i++)
            {
                var rail = (EdgeCollider2D)TransferRails[firstContact + i];
                var mount = new GameObject("Grind contact " + (i + 1));
                mount.transform.SetParent(rail.transform, false);
                Vector2 center = (rail.points[0] + rail.points[rail.pointCount - 1]) * 0.5f;
                mount.transform.localPosition = center - Vector2.up * 0.48f;
                SpriteRenderer sensor = MechanismArt(mount.transform, "Rail contact", new Vector2(1.8f, 0.75f), 6,
                    Vector2.zero, 1f);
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
            FlushDeck("Rideable deck - Spring approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);

            Vector2 start = lip + new Vector2(entryGap, -0.65f);
            AddCrossingTags(lip, start, 0.82f);
            foreach (SpringSpan span in spans)
            {
                Vector2 end = start + Vector2.right * span.Width;
                SpringPlate(start, end, span.LaunchVelocity);
                Vector2 landing = end + span.Exit;
                AddCrossingTags(end, landing, 9.5f);
                start = landing;
            }

            RecordLanding(start);
            FrameTerrain(lip.x - 9f, start.x + 8f, start.y - 3.25f, lip.y + 19f, 12.5f, 0.28f);
            ResumeDeck(start, exitX - start.x, 0f);
        }

        private void SpringPlate(Vector2 start, Vector2 end, Vector2 launchVelocity, float upperLandingOffset = 0f)
        {
            EdgeCollider2D plate = OneWayEdge("Rideable deck - Spring plate", new[] { start, end }, 0.045f);
            Vector2 artSize = new Vector2((end.x - start.x) * 1.5f, 1.62f);
            SpriteRenderer art = MechanismArt(plate.transform, "Spring plate", artSize, 6,
                (start + end) * 0.5f - Vector2.up * 0.77f, 1f, tileX: true, proportional: true);
            FitWholeMechanismTiles(art);
            var data = new SerializedObject(plate.gameObject.AddComponent<RooftopSpringPlate>());
            data.FindProperty("plate").objectReferenceValue = plate;
            data.FindProperty("springArt").objectReferenceValue = art;
            data.FindProperty("launchVelocity").vector2Value = launchVelocity;
            data.FindProperty("upperLandingOffset").floatValue = upperLandingOffset;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private RooftopStuntBeacon StuntBeacon(Vector2 floor, Vector2 takeoffWindow, Vector2 landingWindow, float endMarker)
        {
            GameObject holder = Child("Somersault launch beacon");
            holder.transform.localPosition = floor;
            SpriteRenderer signal = MechanismArt(holder.transform, "Trick beacon", new Vector2(1.84f, 2.16f), 5,
                Vector2.up * 1.52f, -1f);
            signal.color = new Color(1f, 0.57f, 0.33f);
            RooftopStuntBeacon beacon = holder.AddComponent<RooftopStuntBeacon>();
            var data = new SerializedObject(beacon);
            data.FindProperty("signal").objectReferenceValue = signal;
            data.FindProperty("takeoffWindow").vector2Value = takeoffWindow;
            data.FindProperty("landingWindow").vector2Value = landingWindow;
            data.ApplyModifiedPropertiesWithoutUndo();
            Vector2 stripe = new Vector2(endMarker, floor.y);
            Plate(stripe - Vector2.right * 1.45f);
            Plate(stripe);
            return beacon;
        }
    }
}
