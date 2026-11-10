using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate.Editor
{
    public static class CampaignTrackBaker
    {
        private const string Campaign = "Assets/StreetSkate/Campaign";
        private const string Art = "Assets/StreetSkate/Art";
        private const string TrackTiles = Art + "/Track Tiles";
        private const string MeshFolder = Campaign + "/Track Geometry";
        private const string RouteName = "02  Skatepark course";
        private const string BackupFolder = "Library/StreetSkateTrackBackup";
        private const int ReviewedStage = 14;

        [MenuItem("Street Skate/Bake Campaign Tracks (Keep 01 and 14)")]
        public static void Bake()
        {
            BakeCourses(0);
        }

        private static void BakeCourses(int stage)
        {
            Scene active = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
                    .Any(i => SceneManager.GetSceneAt(i).isDirty))
            {
                throw new InvalidOperationException("Save the open scenes before baking campaign tracks.");
            }

            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(Campaign + "/Rooftop Campaign.asset");
            if (campaign.Count != CampaignTrackCourse.Routes.Length + 1)
            {
                throw new InvalidOperationException("The track layouts must cover every stage after First Push.");
            }

            Material material = TrackMaterial();
            Sprite hazard = TrackDecal("Detail_Hazard", new Vector2(66f, 70f) / 128f);
            Sprite boostArrow = TrackDecal("Detail_ArrowRight", new Vector2(50.5f, 71f) / 128f);
            var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Art + "/SkateContact.physicsMaterial2D");
            Sprite tag = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/GoldTag.png");
            if (tag == null || contact == null) throw new InvalidOperationException("Missing campaign track art or contact material.");
            Directory.CreateDirectory(BackupFolder);
            var campaignData = new SerializedObject(campaign);
            int bakedCount = 0;
            for (int index = 1; index < campaign.Count; index++)
            {
                if (index + 1 == ReviewedStage || (stage > 0 && index + 1 != stage)) continue;

                string name = campaign.GetLevel(index).SceneName;
                string path = Campaign + "/Stages/" + name + ".unity";
                string backup = Path.Combine(BackupFolder, name + ".unity");
                if (!File.Exists(backup)) File.Copy(path, backup);

                Scene scene = SceneManager.GetSceneByPath(path);
                bool alreadyOpen = scene.isLoaded;
                if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    int tags = BakeScene(scene, index, material, contact, tag, hazard, boostArrow, out Mesh mesh);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);

                    SerializedProperty level = campaignData.FindProperty("levels").GetArrayElementAtIndex(index);
                    level.FindPropertyRelative("twoStars").intValue = Mathf.CeilToInt(tags * 0.43f) * 100;
                    level.FindPropertyRelative("threeStars").intValue = Mathf.CeilToInt(tags * 0.82f) * 100;
                    campaignData.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssetIfDirty(mesh);
                    AssetDatabase.SaveAssetIfDirty(campaign);
                    bakedCount++;
                }
                finally
                {
                    if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
                }
            }

            SceneManager.SetActiveScene(active);
            AssetDatabase.SaveAssetIfDirty(material);
            Debug.Log($"Baked {bakedCount} skatepark courses.");
        }

        private static Material TrackMaterial()
        {
            const string path = TrackTiles + "/Ground_Top_High.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException("Missing track fascia texture.");
            }

            if (importer.wrapModeU != TextureWrapMode.Repeat || importer.wrapModeV != TextureWrapMode.Clamp ||
                importer.maxTextureSize != 128 || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.filterMode != FilterMode.Bilinear)
            {
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 128;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            const string materialPath = TrackTiles + "/Steel Track Tiles.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) throw new InvalidOperationException("Cannot find the unlit sprite shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite TrackDecal(string name, Vector2 pivot)
        {
            string path = TrackTiles + "/" + name + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException("Missing track decal " + path);
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (importer.textureType != TextureImporterType.Sprite || settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                settings.spritePivot != pivot || importer.spritePixelsPerUnit != 128f)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Could not import " + path);
            return sprite;
        }

        private static int BakeScene(Scene scene, int index, Material material, PhysicsMaterial2D contact, Sprite tag,
            Sprite hazard, Sprite boostArrow, out Mesh mesh)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            RooftopRun run = roots.Select(root => root.GetComponent<RooftopRun>()).Single(component => component != null);
            RooftopSkater rider = roots.Select(root => root.GetComponent<RooftopSkater>()).Single(component => component != null);
            RooftopCamera camera = roots.Select(root => root.GetComponent<RooftopCamera>()).Single(component => component != null);

            var root = new GameObject(RouteName);
            SceneManager.MoveGameObjectToScene(root, scene);
            CampaignTrackCourse.Section[] route = CampaignTrackCourse.Routes[index - 1];
            var course = new CampaignTrackCourse(root.transform, contact, index, hazard, boostArrow);
            mesh = SaveMesh(scene.name, course.Build(route));
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Vector2 spawn = new Vector2(2.4f, 0.05f);
            Transform start = Marker(root.transform, "Start", spawn);
            Transform finish = Marker(root.transform, "Finish", course.Finish);
            Transform[] checkpoints = course.Checkpoints.Select((point, i) => Marker(root.transform, "Checkpoint " + (i + 1), point)).ToArray();
            Transform[] tags = CreateTags(root.transform, course.Tags, tag, course.Finish.x);
            BindRun(run, start, finish, checkpoints, tags, route, course.Starts);
            BindRider(rider, spawn, course);
            BindCamera(roots, camera, route, course.Starts, course.Finish.x);

            GameObject previousCourse = roots.SingleOrDefault(previous => previous.name == RouteName);
            foreach (GameObject previous in roots)
            {
                if (previousCourse != null ? previous == previousCourse : IsOldRouteRoot(previous))
                {
                    UnityEngine.Object.DestroyImmediate(previous);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            return tags.Length;
        }

        private static bool IsOldRouteRoot(GameObject root)
        {
            string name = root.name;
            return name.StartsWith("02  ", StringComparison.Ordinal) || name.StartsWith("03  ", StringComparison.Ordinal) ||
                name.StartsWith("04  ", StringComparison.Ordinal) || name.StartsWith("05  ", StringComparison.Ordinal) ||
                name.StartsWith("06  ", StringComparison.Ordinal);
        }

        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder(Campaign, "Track Geometry");
            string path = MeshFolder + "/" + name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous != null)
            {
                previous.Clear();
                previous.vertices = mesh.vertices;
                previous.uv = mesh.uv;
                previous.colors32 = mesh.colors32;
                previous.triangles = mesh.triangles;
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(previous);
                return previous;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Transform[] CreateTags(Transform parent, IEnumerable<Vector2> points, Sprite tag, float finishX)
        {
            Transform container = Marker(parent, "Gold tags", Vector2.zero);
            var tags = new List<Transform>();
            foreach (Vector2 point in points)
            {
                if (point.x >= finishX) continue;

                Transform marker = Marker(container, "Tag " + (tags.Count + 1), point);
                SpriteRenderer renderer = marker.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = tag;
                renderer.sortingOrder = 9;
                float scale = 0.34f / tag.bounds.size.x;
                marker.localScale = new Vector3(scale, scale, 1f);
                tags.Add(marker);
            }
            return tags.ToArray();
        }

        private static Transform Marker(Transform parent, string name, Vector2 point)
        {
            Transform marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = point;
            return marker;
        }

        private static void BindRun(RooftopRun run, Transform start, Transform finish, Transform[] checkpoints, Transform[] tags,
            CampaignTrackCourse.Section[] route, IReadOnlyList<float> starts)
        {
            var data = new SerializedObject(run);
            data.FindProperty("spawn").objectReferenceValue = start;
            data.FindProperty("finish").objectReferenceValue = finish;
            data.FindProperty("fallHeight").floatValue = -6.5f;
            data.FindProperty("gates").arraySize = 0;
            data.FindProperty("lifts").arraySize = 0;
            SetReferences(data.FindProperty("pickups"), tags);
            SetReferences(data.FindProperty("checkpoints"), checkpoints);
            SerializedProperty cues = data.FindProperty("cues");
            cues.arraySize = route.Length + 1;
            SetCue(cues.GetArrayElementAtIndex(0), 0f, "HOLD RIGHT TO PUSH   /   A OR LEFT TO LIFT");
            for (int i = 0; i < route.Length; i++)
            {
                CampaignTrackCourse.Section section = route[i];
                SetCue(cues.GetArrayElementAtIndex(i + 1), starts[i], Cue(section));
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCue(SerializedProperty cue, float x, string text)
        {
            cue.FindPropertyRelative("x").floatValue = x;
            cue.FindPropertyRelative("text").stringValue = text;
        }

        private static string Cue(CampaignTrackCourse.Section section)
        {
            string count = section.Count > 1 ? $" x{section.Count}" : "";
            switch (section.Kind)
            {
                case CampaignTrackCourse.Track.Stairs: return $"STAIR RAIL{count}   /   OLLIE ONTO THE HANDRAIL";
                case CampaignTrackCourse.Track.Rollers: return $"PUMP TRACK{count}   /   LIFT OVER THE CREST";
                case CampaignTrackCourse.Track.Bowl: return $"HALF PIPE{count}   /   RELEASE OLLIE ON THE WAY UP";
                case CampaignTrackCourse.Track.Wall: return $"WALL TRANSFER{count}   /   GAIN SPEED DOWNHILL, LIFT AFTER THE LIP";
                case CampaignTrackCourse.Track.Loop: return $"LOOP{count}   /   SPEED TO LOOP, SLOW TO BYPASS";
                default: throw new ArgumentOutOfRangeException();
            }
        }

        private static void BindRider(RooftopSkater rider, Vector2 spawn, CampaignTrackCourse course)
        {
            rider.transform.position = spawn;
            var data = new SerializedObject(rider);
            data.FindProperty("trackControls").boolValue = true;
            data.FindProperty("barriers").arraySize = 0;
            SetReferences(data.FindProperty("rails"), course.Rails);
            SetReferences(data.FindProperty("wallTracks"), course.Walls);
            SetReferences(data.FindProperty("loopTracks"), course.Loops);
            if (course.Loops.Count > 0 || course.Walls.Count > 0)
            {
                SerializedProperty hullReference = data.FindProperty("loopHull");
                if (!(hullReference.objectReferenceValue is CircleCollider2D hull))
                {
                    hull = rider.gameObject.AddComponent<CircleCollider2D>();
                    hullReference.objectReferenceValue = hull;
                }

                BoxCollider2D footprint = rider.GetComponent<BoxCollider2D>();
                hull.offset = footprint.offset;
                hull.radius = footprint.offset.y;
                hull.sharedMaterial = footprint.sharedMaterial;
                hull.enabled = false;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindCamera(GameObject[] roots, RooftopCamera camera, CampaignTrackCourse.Section[] route,
            IReadOnlyList<float> starts, float finish)
        {
            var confiner = roots.Single(root => root.name == "Camera framing bounds").GetComponent<PolygonCollider2D>();
            confiner.transform.position = Vector3.zero;
            confiner.offset = Vector2.zero;
            confiner.pathCount = 1;
            confiner.SetPath(0, new[] { new Vector2(-18f, -10f), new Vector2(finish + 20f, -10f),
                new Vector2(finish + 20f, 16f), new Vector2(-18f, 16f) });

            var data = new SerializedObject(camera);
            SerializedProperty shots = data.FindProperty("shots");
            shots.arraySize = route.Length;
            for (int i = 0; i < route.Length; i++)
            {
                SerializedProperty shot = shots.GetArrayElementAtIndex(i);
                CampaignTrackCourse.Track kind = route[i].Kind;
                bool tall = kind == CampaignTrackCourse.Track.Loop || kind == CampaignTrackCourse.Track.Wall;
                shot.FindPropertyRelative("from").floatValue = starts[i] - (i == 0 ? 9f : 4f);
                shot.FindPropertyRelative("to").floatValue = i + 1 < route.Length ? starts[i + 1] - 4f : finish + 10f;
                shot.FindPropertyRelative("size").floatValue = tall ? 5.2f : 4.35f;
                shot.FindPropertyRelative("screenY").floatValue = tall ? 0.67f : 0.59f;
                shot.FindPropertyRelative("forwardRoom").floatValue = tall ? 0.13f : 0.17f;
                shot.FindPropertyRelative("speedZoom").floatValue = tall ? 0.65f : 0.38f;
                shot.FindPropertyRelative("verticalDamping").floatValue = tall ? 1.05f : 0.62f;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReferences<T>(SerializedProperty property, IReadOnlyList<T> references) where T : UnityEngine.Object
        {
            property.arraySize = references.Count;
            for (int i = 0; i < references.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
            }
        }
    }
}
