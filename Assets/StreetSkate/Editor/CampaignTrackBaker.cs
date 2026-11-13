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
        private const string BackupFolder = "Library/StreetSkateBeforeCampaignRedesign";
        private const int StageCount = 20;
        private static readonly Vector2 Spawn = new Vector2(2.4f, 0.05f);
        private static string bakeSessionFolder;

        /// <summary>
        /// 每次烘焙开一个带时间戳的快照目录，避免旧 BackUp「只备份首次」导致反复烘焙后无法回退。
        /// @trace LEV-003
        /// </summary>
        private static void BeginBakeSession()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            bakeSessionFolder = "Docs/snapshots/bake-" + stamp;
            Directory.CreateDirectory(bakeSessionFolder + "/Stages");
            Directory.CreateDirectory(bakeSessionFolder + "/TrackGeometry");
        }

        [MenuItem("Street Skate/Bake Campaign Routes")]
        public static void Bake()
        {
            BakeCourses(1, StageCount);
        }

        public static void BakeStage(int stage)
        {
            if (stage < 1 || stage > StageCount) throw new ArgumentOutOfRangeException(nameof(stage));

            BakeCourses(stage, stage);
        }

        private static void BakeCourses(int first, int last)
        {
            Scene active = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
                    .Any(i => SceneManager.GetSceneAt(i).isDirty))
            {
                throw new InvalidOperationException("Save the open scenes before baking campaign tracks.");
            }

            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(Campaign + "/Rooftop Campaign.asset");
            if (campaign == null || campaign.Count != StageCount)
            {
                throw new InvalidOperationException($"The campaign must contain {StageCount} levels.");
            }

            Material material = TrackMaterial();
            Sprite hazard = TrackDecal("Detail_Hazard", new Vector2(66f, 70f) / 128f);
            Sprite boostArrow = TrackDecal("Detail_ArrowRight", new Vector2(50.5f, 71f) / 128f);
            var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Art + "/SkateContact.physicsMaterial2D");
            Sprite tag = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/GoldTag.png");
            if (tag == null || contact == null) throw new InvalidOperationException("Missing campaign track art or contact material.");
            Directory.CreateDirectory(BackupFolder);
            BeginBakeSession();
            try
            {
                for (int stage = first; stage <= last; stage++)
                {
                    BakeStage(campaign.GetLevel(stage - 1).SceneName, stage - 1, material, contact, tag, hazard, boostArrow);
                }

                AssetDatabase.SaveAssetIfDirty(material);
                Debug.Log($"Baked Street Skate campaign routes {first:00}–{last:00}.");
            }
            finally
            {
                if (active.isLoaded && SceneManager.GetActiveScene() != active) SceneManager.SetActiveScene(active);
            }
        }

        private static void BakeStage(string name, int index, Material material, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, Sprite boostArrow)
        {
            string path = Campaign + "/Stages/" + name + ".unity";
            BackUp(path);
            BackUp(MeshFolder + "/" + name + ".asset");

            Scene scene = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Mesh mesh = BakeScene(scene, index, material, contact, tag, hazard, boostArrow);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);

                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void BackUp(string path)
        {
            if (!File.Exists(path)) return;

            // 保留历史行为：旧目录只在首次烘焙时生成，供既有流程使用。
            string legacy = Path.Combine(BackupFolder, Path.GetFileName(path));
            if (!File.Exists(legacy)) File.Copy(path, legacy);

            // 新增：每一轮烘焙都留一份可逐关还原的快照。
            if (string.IsNullOrEmpty(bakeSessionFolder)) return;
            string sub = path.Contains("/Stages/") ? "Stages" : "TrackGeometry";
            string target = Path.Combine(bakeSessionFolder, sub, Path.GetFileName(path));
            if (!File.Exists(target)) File.Copy(path, target);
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

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (material.mainTexture != texture)
            {
                material.mainTexture = texture;
                EditorUtility.SetDirty(material);
            }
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

        private static Mesh BakeScene(Scene scene, int index, Material material, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, Sprite boostArrow)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            RooftopRun run = roots.Select(root => root.GetComponent<RooftopRun>()).Single(component => component != null);
            RooftopSkater rider = roots.Select(root => root.GetComponent<RooftopSkater>()).Single(component => component != null);
            RooftopCamera camera = roots.Select(root => root.GetComponent<RooftopCamera>()).SingleOrDefault(component => component != null);

            var root = new GameObject(RouteName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var course = new CampaignTrackCourse(root.transform, contact, index, hazard, boostArrow);
            Mesh mesh;
            try
            {
                Mesh generated = course.Build();
                ValidateCourse(course, scene.name);
                CampaignRouteArt.Decorate(root.transform, index, course.Landmarks, course.Branches,
                    course.HazardEdges, course.Landings, course.DeckHeightAt);
                mesh = SaveMesh(scene.name, generated);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }

            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Vector2 spawnPoint = Spawn;
            if (index == 1)
            {
                Vector2 boardOffset = RailSchoolBoardOffset(rider);
                spawnPoint = (Vector2)rider.transform.position + boardOffset;
            }
            Transform start = Marker(root.transform, "Start", spawnPoint);
            Transform finish = Marker(root.transform, "Finish", course.Finish);
            Transform[] checkpoints = course.Checkpoints.Select((point, i) => Marker(root.transform, "Checkpoint " + (i + 1), point)).ToArray();
            Transform[] tags = CreateTags(root.transform, course.Tags, tag, course.Finish.x);
            BindRun(run, start, finish, checkpoints, tags, course, index + 1);
            BindRider(rider, course, index);
            if (camera != null) BindCamera(roots, camera, course);

            GameObject previousCourse = roots.SingleOrDefault(previous => previous.name == RouteName);
            foreach (GameObject previous in roots)
            {
                if (previousCourse != null ? previous == previousCourse : IsOldRouteRoot(previous))
                {
                    UnityEngine.Object.DestroyImmediate(previous);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            return mesh;
        }

        private static void ValidateCourse(CampaignTrackCourse course, string name)
        {
            int acts = course.Starts.Count;
            if (acts < 2 || acts != course.Cues.Count || acts != course.TallShots.Count ||
                acts != course.Landmarks.Count || course.Finish.x <= Spawn.x ||
                course.TwoStarSteps.Length == 0 || course.ThreeStarSteps.Length == 0)
            {
                throw new InvalidOperationException($"Incomplete route layout or challenge for {name}.");
            }

            if (course.Exams.Count > 0 && course.Exams.Count != course.Checkpoints.Count + 1)
            {
                throw new InvalidOperationException($"Each exam in {name} needs a checkpoint or the finish as its exit.");
            }

            float previous = Spawn.x;
            foreach (Vector2 checkpoint in course.Checkpoints)
            {
                if (checkpoint.x <= previous || checkpoint.x >= course.Finish.x)
                {
                    throw new InvalidOperationException($"Checkpoints in {name} must be ordered between spawn and finish.");
                }

                previous = checkpoint.x;
            }
        }

        private static bool IsOldRouteRoot(GameObject root)
        {
            return root.name == "02  Roof Tilemap" || root.name == "03  Rails and ramps" ||
                root.name == "04  Route props" || root.name == "05  Gold tags" || root.name == "06  Route markers";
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
            CampaignTrackCourse course, int stageNumber)
        {
            var data = new SerializedObject(run);
            data.FindProperty("spawn").objectReferenceValue = start;
            data.FindProperty("finish").objectReferenceValue = finish;
            data.FindProperty("fallHeight").floatValue = -15f;
            SetReferences(data.FindProperty("gates"), course.Gates);
            SetReferences(data.FindProperty("lifts"), course.Lifts);
            SetReferences(data.FindProperty("pickups"), tags);
            SetReferences(data.FindProperty("checkpoints"), checkpoints);
            SerializedProperty cues = data.FindProperty("cues");
            cues.arraySize = course.Cues.Count;
            for (int i = 0; i < course.Cues.Count; i++)
            {
                SetCue(cues.GetArrayElementAtIndex(i), course.Starts[i], course.Cues[i]);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            if (!run.TryGetComponent(out RooftopRouteChallenge challenge))
            {
                challenge = run.gameObject.AddComponent<RooftopRouteChallenge>();
            }

            // @trace NUM-002, NUM-005
            // 判定盒随关序收紧：01 关 1.35 倍，20 关 0.65 倍。
            float tolerance = CampaignStageTuning.Tolerance(stageNumber);
            challenge.Configure(course.TwoStarHint, course.ThreeStarHint,
                RooftopRouteChallenge.Scale(course.TwoStarSteps, tolerance),
                RooftopRouteChallenge.Scale(course.ThreeStarSteps, tolerance), course.Exams.ToArray());
            EditorUtility.SetDirty(challenge);
        }

        private static void SetCue(SerializedProperty cue, float x, string text)
        {
            cue.FindPropertyRelative("x").floatValue = x;
            cue.FindPropertyRelative("text").stringValue = text;
        }

        private static void BindRider(RooftopSkater rider, CampaignTrackCourse course, int index)
        {
            if (index != 1) rider.transform.position = Spawn;
            var data = new SerializedObject(rider);
            data.FindProperty("trackControls").boolValue = true;
            if (index == 1)
            {
                BindRailSchoolGroundHull(rider, data);
            }
            SetReferences(data.FindProperty("barriers"), course.Barriers);
            foreach (RooftopGate gate in course.Gates)
            {
                var gateData = new SerializedObject(gate);
                gateData.FindProperty("rider").objectReferenceValue = rider.transform;
                gateData.ApplyModifiedPropertiesWithoutUndo();
            }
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
                hull.radius = index == 1 ? 0.64f : footprint.offset.y;
                hull.offset = index == 1 ? RailSchoolBoardOffset(rider) + Vector2.up * hull.radius : footprint.offset;
                hull.sharedMaterial = footprint.sharedMaterial;
                hull.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(hull);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindRailSchoolGroundHull(RooftopSkater rider, SerializedObject data)
        {
            data.FindProperty("railSchoolMotion").boolValue = true;
            data.FindProperty("trickBoard").objectReferenceValue = rider.transform.Find("Rig/Deck");
            data.FindProperty("trickFrontFoot").objectReferenceValue = rider.transform.Find("Rig/Front shoe");
            data.FindProperty("trickBackFoot").objectReferenceValue = rider.transform.Find("Rig/Back shoe");
            Vector2 boardOffset = RailSchoolBoardOffset(rider);
            data.FindProperty("trackBoardOffset").vector2Value = boardOffset;
            data.FindProperty("spinBurst").floatValue = 20f;
            data.FindProperty("spinTargetOmega").floatValue = 360f;
            data.FindProperty("spinDriveLimit").floatValue = 1050f;
            data.FindProperty("spinSettleLimit").floatValue = 950f;
            BoxCollider2D footprint = rider.GetComponent<BoxCollider2D>();
            footprint.edgeRadius = 0.065f;
            float bottom = boardOffset.y + footprint.edgeRadius;
            float top = footprint.offset.y + footprint.size.y * 0.5f;
            footprint.size = new Vector2(footprint.size.x, top - bottom);
            footprint.offset = new Vector2(footprint.offset.x, (bottom + top) * 0.5f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(footprint);

            SerializedProperty hullReference = data.FindProperty("railSchoolGroundHull");
            if (!(hullReference.objectReferenceValue is CircleCollider2D hull))
            {
                hull = rider.gameObject.AddComponent<CircleCollider2D>();
                hullReference.objectReferenceValue = hull;
            }

            hull.radius = footprint.size.x * 0.5f + footprint.edgeRadius;
            hull.offset = boardOffset + Vector2.up * hull.radius;
            hull.sharedMaterial = footprint.sharedMaterial;
            hull.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hull);
        }

        private static Vector2 RailSchoolBoardOffset(RooftopSkater rider)
        {
            Transform board = rider.transform.Find("Rig/Deck");
            return board != null ? (Vector2)rider.transform.InverseTransformPoint(board.position) : Vector2.zero;
        }

        private static void BindCamera(GameObject[] roots, RooftopCamera camera, CampaignTrackCourse course)
        {
            var confiner = roots.Single(root => root.name == "Camera framing bounds").GetComponent<PolygonCollider2D>();
            confiner.transform.position = Vector3.zero;
            confiner.offset = Vector2.zero;
            confiner.pathCount = 1;
            float finish = course.Finish.x;
            confiner.SetPath(0, new[] { new Vector2(-18f, -16f), new Vector2(finish + 20f, -16f),
                new Vector2(finish + 20f, 22f), new Vector2(-18f, 22f) });

            var data = new SerializedObject(camera);
            SerializedProperty shots = data.FindProperty("shots");
            shots.arraySize = course.Starts.Count;
            for (int i = 0; i < course.Starts.Count; i++)
            {
                SerializedProperty shot = shots.GetArrayElementAtIndex(i);
                bool tall = course.TallShots[i];
                shot.FindPropertyRelative("from").floatValue = course.Starts[i] - (i == 0 ? 9f : 4f);
                shot.FindPropertyRelative("to").floatValue = i + 1 < course.Starts.Count ? course.Starts[i + 1] - 4f : finish + 10f;
                shot.FindPropertyRelative("size").floatValue = tall ? 5.45f : 4.45f;
                shot.FindPropertyRelative("screenY").floatValue = tall ? 0.67f : 0.59f;
                shot.FindPropertyRelative("forwardRoom").floatValue = tall ? 0.16f : 0.18f;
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
