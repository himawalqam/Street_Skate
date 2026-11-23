using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate.Editor
{
    public static class CampaignStampBridges
    {
        private const string Stage = "03_ROOFTOPSTEPS";
        private const string ArtFolder = "Assets/StreetSkate/Art/Stamp Bridge/";
        private const string Holder = "Street stamp bridges";

        private static readonly (string deck, float exitGap, float exitHeight, float hold)[] Crossings =
        {
            ("Rideable deck1", 1.05f, 0.42f, 2.2f),
            ("Rideable deck2", 2.6f, 0.55f, 1.75f),
            ("Rideable deck6", 3.2f, 0.65f, 1.48f)
        };

        internal static RooftopStampBridge[] AddToCourse(Transform root, RooftopSkater rider, bool replace = false)
        {
            Transform existing = root.Find(Holder);
            if (existing != null && !replace) return existing.GetComponentsInChildren<RooftopStampBridge>();

            var decks = root.GetComponentsInChildren<EdgeCollider2D>()
                .Where(edge => !edge.usedByEffector && edge.name.StartsWith("Rideable deck", StringComparison.Ordinal))
                .Select(edge => (edge, points: edge.points)).ToArray();
            var routes = Crossings.Select(crossing =>
            {
                var start = decks.Single(deck => deck.edge.name == crossing.deck);
                Vector2 lip = start.edge.transform.TransformPoint(start.points[start.points.Length - 1]);
                Vector2 landing = decks.Select(deck => (Vector2)deck.edge.transform.TransformPoint(deck.points[0]))
                    .Where(point => point.x > lip.x + 0.1f).OrderBy(point => point.x).First();
                if (landing.x - lip.x <= crossing.exitGap + 3f)
                    throw new InvalidOperationException($"Stamp bridge does not fit after {crossing.deck}.");

                return (lip, landing, start.edge.sharedMaterial, crossing.exitGap, crossing.exitHeight, crossing.hold);
            }).ToArray();

            var group = new GameObject(Holder).transform;
            group.SetParent(root, false);
            var bridges = new RooftopStampBridge[routes.Length];
            for (int i = 0; i < routes.Length; i++)
            {
                var route = routes[i];
                var area = new GameObject("Street stamp " + (i + 1)).transform;
                area.SetParent(group, false);
                area.position = route.lip;

                bridges[i] = CreateCrossing(area, route.landing - route.lip, route.sharedMaterial,
                    route.exitGap, route.exitHeight, route.hold);
                var data = new SerializedObject(bridges[i]);
                data.FindProperty("rider").objectReferenceValue = rider;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            return bridges;
        }

        internal static RooftopStampBridge CreateCrossing(Transform area, Vector2 landing, PhysicsMaterial2D contact,
            float exitGap, float exitHeight, float hold)
        {
            Sprite station = LoadSprite("Stamp Station");
            Sprite target = LoadSprite("Stamp Target");
            Sprite panel = LoadSprite("Folding Panel");
            SpriteRenderer stationArt = AddSprite(area, "Roller station", station, new Vector2(-0.45f, -0.38f), 1.75f, 8);
            SpriteRenderer targetArt = AddSprite(area, "Air stamp target", target, new Vector2(0.8f, 1.78f), 1.26f, 13);
            Vector2 entry = new Vector2(1.3f, -0.55f);
            Vector2 exit = landing + new Vector2(-exitGap, exitHeight);

            var surface = new GameObject("Temporary one-way skate deck");
            surface.transform.SetParent(area, false);
            var deck = surface.AddComponent<EdgeCollider2D>();
            deck.points = new[] { entry, exit };
            deck.edgeRadius = 0.025f;
            deck.sharedMaterial = contact;
            deck.usedByEffector = true;
            deck.enabled = false;
            var effector = surface.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 165f;

            var bridge = area.gameObject.AddComponent<RooftopStampBridge>();
            var data = new SerializedObject(bridge);
            data.FindProperty("entry").vector2Value = entry;
            data.FindProperty("exit").vector2Value = exit;
            data.FindProperty("landing").vector2Value = landing;
            data.FindProperty("holdSeconds").floatValue = hold;
            data.FindProperty("needsExitJump").boolValue = exitGap > 2f;
            data.FindProperty("panelSkin").objectReferenceValue = panel;
            data.FindProperty("station").objectReferenceValue = stationArt;
            data.FindProperty("target").objectReferenceValue = targetArt;
            data.FindProperty("deck").objectReferenceValue = deck;
            data.ApplyModifiedPropertiesWithoutUndo();
            return bridge;
        }

        public static int InstallInBakedScene(Scene scene, bool replace = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.name != Stage || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open the saved Rooftop Steps scene in Edit Mode.");

            RooftopRun run = scene.GetRootGameObjects().Select(root => root.GetComponent<RooftopRun>())
                .Single(component => component != null);
            var data = new SerializedObject(run);
            var spawn = (Transform)data.FindProperty("spawn").objectReferenceValue;
            var rider = (RooftopSkater)data.FindProperty("rider").objectReferenceValue;
            RooftopStampBridge[] bridges = AddToCourse(spawn.parent, rider, replace);
            RooftopMechanism[] mechanisms = spawn.parent.GetComponentsInChildren<RooftopMechanism>();
            SerializedProperty target = data.FindProperty("routeMechanisms");
            target.arraySize = mechanisms.Length;
            for (int i = 0; i < mechanisms.Length; i++)
                target.GetArrayElementAtIndex(i).objectReferenceValue = mechanisms[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            return bridges.Length;
        }

        private static Sprite LoadSprite(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing stamp bridge sprite " + name);
            return sprite;
        }

        private static SpriteRenderer AddSprite(Transform area, string name, Sprite sprite, Vector2 position, float height, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(area, false);
            renderer.transform.localPosition = position;
            renderer.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
