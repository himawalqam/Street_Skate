using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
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
        private const int StageCount = RooftopCampaign.PublishedStageCount;
        private static readonly Vector2 Spawn = new Vector2(2.4f, 0.05f);
        private static string bakeSessionFolder;

        /// <summary>
        /// 每次烘焙开一个带时间戳的快照目录，避免旧 BackUp「只备份首次」导致反复烘焙后无法回退。
        /// @trace LEV-003
        /// </summary>
        private static void BeginBakeSession()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            bakeSessionFolder = BackupFolder + "/bake-" + stamp;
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

        public static void BakeCourses(int first, int last)
        {
            if (first < 1 || last > StageCount || last < first)
                throw new ArgumentOutOfRangeException(nameof(first), "Invalid campaign stage range.");

            Scene active = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
                    .Any(i => SceneManager.GetSceneAt(i).isDirty))
            {
                throw new InvalidOperationException("Save the open scenes before baking campaign tracks.");
            }

            const string campaignPath = Campaign + "/Rooftop Campaign.asset";
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(campaignPath);
            if (campaign == null || campaign.Count != StageCount)
            {
                throw new InvalidOperationException($"The campaign must contain {StageCount} levels.");
            }

            string[] sceneNames = Enumerable.Range(first - 1, last - first + 1)
                .Select(index => campaign.GetLevel(index).SceneName).ToArray();
            Scene[] openScenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(scene => scene.isLoaded && !string.IsNullOrEmpty(scene.path)).ToArray();
            SceneSetup[] setup = openScenes.Length > 0 ? EditorSceneManager.GetSceneManagerSetup() : null;
            Directory.CreateDirectory(BackupFolder);
            BeginBakeSession();
            try
            {
                // Bake off-screen so URP does not cull a scene while its renderers are being replaced.
                if (setup != null)
                {
                    if (setup.Length == 1)
                    {
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                    else
                    {
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                        foreach (Scene scene in openScenes)
                        {
                            if (!EditorSceneManager.CloseScene(scene, true))
                                throw new InvalidOperationException("Could not unload " + scene.path);
                        }
                    }
                }

                Material material = TrackMaterial();
                Material roof = RoofMaterial();
                Sprite hazard = TrackDecal("Detail_Hazard", new Vector2(66f, 70f) / 128f);
                var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Art + "/SkateContact.physicsMaterial2D");
                Sprite tag = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/GoldTag.png");
                if (tag == null || contact == null) throw new InvalidOperationException("Missing campaign track art or contact material.");

                var cityArt = new CampaignCityArt();
                campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(campaignPath);
                var campaignData = new SerializedObject(campaign);
                SerializedProperty levels = campaignData.FindProperty("levels");
                for (int i = 0; i < sceneNames.Length; i++)
                {
                    int index = first + i - 1;
                    int tags = BakeStage(sceneNames[i], index, material, roof, contact, tag, hazard, cityArt);
                    CampaignStageTuning.Plan plan = CampaignStageTuning.For(index + 1);
                    SerializedProperty level = levels.GetArrayElementAtIndex(index);
                    level.FindPropertyRelative("twoStars").intValue = ScoreThreshold(tags, plan.ThreeStarTagShare - 0.24f);
                    level.FindPropertyRelative("threeStars").intValue = ScoreThreshold(tags, plan.ThreeStarTagShare);
                }

                campaignData.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(campaign);
                AssetDatabase.SaveAssetIfDirty(material);
                Debug.Log($"Baked Street Skate campaign routes {first:00}–{last:00}.");
            }
            finally
            {
                if (setup != null)
                {
                    RestoreSceneSetupAfterUpdate(setup);
                }
                else if (active.isLoaded && SceneManager.GetActiveScene() != active)
                {
                    SceneManager.SetActiveScene(active);
                }
            }
        }

        private static int ScoreThreshold(int tags, float share) => Mathf.Max(1, Mathf.CeilToInt(tags * share)) * 100;

        private static void RestoreSceneSetupAfterUpdate(SceneSetup[] setup)
        {
            // URP can still hold renderer state when the editor is idle immediately after a large bake.
            const double rendererSettleSeconds = 1.0;
            double reopenAt = EditorApplication.timeSinceStartup + rendererSettleSeconds;
            EditorApplication.CallbackFunction restore = null;
            restore = () =>
            {
                if (EditorApplication.timeSinceStartup < reopenAt) return;

                EditorApplication.update -= restore;
                if (setup.Length == 1)
                    EditorSceneManager.OpenScene(setup[0].path, OpenSceneMode.Single);
                else
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            };
            EditorApplication.update += restore;
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static int BakeStage(string name, int index, Material material, Material roof, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, CampaignCityArt cityArt)
        {
            string path = CampaignStageAssets.PathFor(name);
            BackUp(path);
            BackUp(MeshFolder + "/" + name + ".asset");
            BackUp(MeshFolder + "/" + name + " Masonry.asset");
            BackUp(MeshFolder + "/" + name + " Street Line.asset");
            BackUp(MeshFolder + "/" + name + " Sky.asset");

            GameObject stage = CampaignStageAssets.Open(path);
            try
            {
                Mesh mesh = BakeStagePrefab(stage, index, material, roof, contact, tag, hazard, cityArt, out int tags);
                CampaignStageAssets.Save(stage, path);

                AssetDatabase.SaveAssetIfDirty(mesh);
                return tags;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(stage);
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
            const string path = TrackTiles + "/Skatepark Steel.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException("Missing track fascia texture.");
            }

            if (importer.wrapModeU != TextureWrapMode.Repeat || importer.wrapModeV != TextureWrapMode.Clamp ||
                importer.maxTextureSize != 512 || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.filterMode != FilterMode.Point)
            {
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 512;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Point;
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
            bool webFormatChanged = CampaignWebTextures.SetFormat(importer, TextureImporterFormat.ASTC_4x4);
            if (webFormatChanged || importer.textureType != TextureImporterType.Sprite || settings.spriteAlignment != (int)SpriteAlignment.Custom ||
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

        private static Material RoofMaterial()
        {
            const string folder = Art + "/City Rooftops/";
            const string path = folder + "Roof coping.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing roof coping texture.");

            if (importer.wrapModeU != TextureWrapMode.Repeat || importer.wrapModeV != TextureWrapMode.Clamp ||
                importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize != 1024 || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.filterMode != FilterMode.Point)
            {
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            const string materialPath = folder + "Roof coping.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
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
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return material;
        }

        private static Mesh BakeStagePrefab(GameObject stage, int index, Material material, Material roof, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, CampaignCityArt cityArt, out int tagCount)
        {
            GameObject[] roots = CampaignStageAssets.Roots(stage);
            RooftopRun run = roots.Select(root => root.GetComponent<RooftopRun>()).Single(component => component != null);
            RooftopSkater rider = roots.Select(root => root.GetComponent<RooftopSkater>()).Single(component => component != null);
            RooftopCamera camera = roots.Select(root => root.GetComponent<RooftopCamera>()).SingleOrDefault(component => component != null);
            var runSettings = new SerializedObject(run);
            Vector2 spawnPoint = index == 1 ? (Vector2)rider.transform.position + RailSchoolBoardOffset(rider) : Spawn;
            var previousSpawn = (Transform)runSettings.FindProperty("spawn").objectReferenceValue;
            var previousFinish = (Transform)runSettings.FindProperty("finish").objectReferenceValue;
            float previousSpan = previousSpawn != null && previousFinish != null ?
                previousFinish.position.x - previousSpawn.position.x : 0f;

            var root = new GameObject(RouteName);
            SceneManager.MoveGameObjectToScene(root, stage.scene);
            root.transform.SetParent(stage.transform, false);
            var course = new CampaignTrackCourse(root.transform, contact, index, hazard);
            Mesh mesh;
            RooftopDistrictArt art;
            try
            {
                Mesh generated = course.Build(spawnPoint.x);
                ValidateCourse(course, stage.name);
                float span = course.Finish.x - spawnPoint.x;
                ValidatePlannedCourse(course, root.transform, stage.name, spawnPoint.x, span, previousSpan);

                CampaignHazardWaves.Bind(run, root.transform, course, index, spawnPoint.x);
                mesh = SaveMesh(stage.name, generated);
                art = cityArt.Build(root.transform, run, course, index);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }

            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material, roof };
            renderer.sortingOrder = 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Transform start = Marker(root.transform, "Start", spawnPoint);
            Transform finish = Marker(root.transform, "Finish", course.Finish);
            Transform[] checkpoints = course.Checkpoints.Select((point, i) => Marker(root.transform, "Checkpoint " + (i + 1), point)).ToArray();
            Transform[] tags = CreateTags(root.transform, course.Tags, tag, course.Finish.x);
            tagCount = tags.Length;
            BindRun(run, start, finish, checkpoints, tags, course);
            runSettings.Update();
            runSettings.FindProperty("districtArt").objectReferenceValue = art;
            runSettings.ApplyModifiedPropertiesWithoutUndo();
            BindRider(rider, course, spawnPoint);
            if (camera != null) BindCamera(roots, camera, course, index);
            else if (index == 0) BindFirstPushCamera(run, course, spawnPoint);
            course.BindStreetLines(run);
            float viewportBottom = run.LegacyViewportBottom;
            if (camera != null)
            {
                var bounds = roots.Single(item => item.name == "Camera framing bounds").GetComponent<PolygonCollider2D>();
                viewportBottom = bounds.bounds.min.y;
            }
            cityArt.ExtendFacadeCoverage(root.transform, viewportBottom, index);

            GameObject previousCourse = roots.SingleOrDefault(previous => previous.name == RouteName);
            foreach (GameObject previous in roots)
            {
                if (previous.name == "Urban Physics Chaos" ||
                    (previousCourse != null ? previous == previousCourse : IsOldRouteRoot(previous)))
                {
                    UnityEngine.Object.DestroyImmediate(previous);
                }
            }

            return mesh;
        }

        private static void ValidateCourse(CampaignTrackCourse course, string name)
        {
            int acts = course.Starts.Count;
            if (acts < 2 || acts != course.Cues.Count || acts != course.TallShots.Count ||
                acts != course.Landmarks.Count || course.Finish.x <= Spawn.x)
            {
                throw new InvalidOperationException($"Incomplete route layout for {name}.");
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

        /// <summary>
        /// 检查路线接缝、落点和机关坐标。路线长度由编排的模块决定。
        /// </summary>
        private static void ValidatePlannedCourse(CampaignTrackCourse course, Transform routeRoot, string name,
            float spawnX, float span, float previousSpan)
        {
            if (float.IsNaN(span) || float.IsInfinity(span) || span <= 60f || span > 6000f)
                throw new InvalidOperationException($"{name}: invalid route length {span:0.00} m.");
            if (course.Finish.x <= spawnX + 30f)
                throw new InvalidOperationException($"{name}: finish is not ahead of spawn.");
            if (course.ModuleKinds.Count == 0 || course.ModuleKinds.Count != course.SectionLog.Count)
                throw new InvalidOperationException($"{name}: incomplete explicit module sequence.");
            if (course.UnconsumedSplicePlans != 0)
                throw new InvalidOperationException($"{name}: {course.UnconsumedSplicePlans} unconsumed hook plans.");

            var decks = course.MainDecks;
            for (int i = 0; i < decks.Count; i++)
            {
                Vector2[] deck = decks[i];
                if (deck.Length < 2)
                    throw new InvalidOperationException($"{name}: deck {i} has no usable span.");
                if (i > 0 && deck[0].x < decks[i - 1][decks[i - 1].Length - 1].x - 0.05f)
                    throw new InvalidOperationException($"{name}: deck {i} overlaps the previous deck.");

                for (int k = 1; k < deck.Length; k++)
                {
                    if (float.IsNaN(deck[k].x) || float.IsNaN(deck[k].y) ||
                        float.IsInfinity(deck[k].x) || float.IsInfinity(deck[k].y))
                        throw new InvalidOperationException($"{name}: deck {i} point {k} is not finite.");
                    if (deck[k].x < deck[k - 1].x - 0.05f)
                        throw new InvalidOperationException($"{name}: deck {i} point {k} runs backwards.");
                }
            }

            const float PlainEnvelope = 15.28f;
            int mechanisms = routeRoot.GetComponentsInChildren<RooftopMechanism>(true).Length;
            for (int i = 1; i < decks.Count; i++)
            {
                float previousEnd = decks[i - 1][decks[i - 1].Length - 1].x;
                float start = decks[i][0].x;
                float gap = start - previousEnd;
                if (gap <= 3f || course.IsStreetLineRejoin(start)) continue;

                if (!course.Landings.Any(point => Mathf.Abs(point.x - start) < 2.5f))
                    throw new InvalidOperationException($"{name}: a {gap:0.0} m gap at x={start:0.0} has no recorded landing.");
                if (gap > PlainEnvelope + 2f && mechanisms == 0)
                    throw new InvalidOperationException($"{name}: a {gap:0.0} m gap exceeds the jump envelope with no mechanism.");
            }

            foreach (Vector2 point in course.HazardEdges.Concat(course.Landings).Concat(course.Checkpoints))
            {
                if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y) ||
                    point.x < spawnX - 20f || point.x > course.Finish.x + 50f)
                    throw new InvalidOperationException($"{name}: invalid mechanism coordinate at {point.x:0.0}.");
            }

            Debug.Log($"[StreetSkate] {name} planned route {span:0.0} m (was {previousSpan:0.0} m), " +
                $"{course.ModuleKinds.Count} modules, {mechanisms} mechanisms.");
        }

        private static bool IsOldRouteRoot(GameObject root)
        {
            return root.name == "02  Roof Tilemap" || root.name == "03  Rails and ramps" ||
                root.name == "04  Route props" || root.name == "05  Gold tags" || root.name == "06  Route markers";
        }

        internal static Mesh SaveMesh(string name, Mesh mesh)
        {
            ModelImporterMeshCompression compression = mesh.vertexCount >= 1024
                ? ModelImporterMeshCompression.Low
                : ModelImporterMeshCompression.Off;
            mesh.name = name;
            if (CampaignRenderMesh.IsTrack(name))
            {
                Mesh compact = CampaignRenderMesh.CompactTrack(mesh);
                if (compact != null)
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = compact;
                }
                CampaignRenderMesh.DisableRuntimeReads(mesh);
            }
            MeshUtility.SetMeshCompression(mesh, compression);

            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder(Campaign, "Track Geometry");
            string path = MeshFolder + "/" + name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous != null)
            {
                EditorUtility.CopySerialized(mesh, previous);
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
            CampaignTrackCourse course)
        {
            var data = new SerializedObject(run);
            data.FindProperty("spawn").objectReferenceValue = start;
            data.FindProperty("finish").objectReferenceValue = finish;
            data.FindProperty("streetLines").arraySize = 0;
            data.FindProperty("fallHeight").floatValue = course.MainDecks.Min(deck => deck.Min(point => point.y)) - 6.5f;
            SetReferences(data.FindProperty("lifts"), course.Lifts);
            RooftopMechanism[] mechanisms = finish.parent.GetComponentsInChildren<RooftopMechanism>();
            SetReferences(data.FindProperty("routeMechanisms"), mechanisms);
            foreach (RooftopMechanism mechanism in mechanisms)
            {
                var mechanismData = new SerializedObject(mechanism);
                mechanismData.FindProperty("rider").objectReferenceValue = data.FindProperty("rider").objectReferenceValue;
                mechanismData.ApplyModifiedPropertiesWithoutUndo();
            }
            SetReferences(data.FindProperty("pickups"), tags);
            SetReferences(data.FindProperty("checkpoints"), checkpoints);
            data.FindProperty("gantryEntryRail").objectReferenceValue = course.GantryEntryRail;
            data.FindProperty("gantryBridge").objectReferenceValue = course.GantryBridge;
            data.FindProperty("gantryExitRail").objectReferenceValue = course.GantryExitRail;
            data.FindProperty("gantryLanding").objectReferenceValue = course.GantryLanding;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindRider(RooftopSkater rider, CampaignTrackCourse course, Vector2 spawn)
        {
            rider.transform.position = spawn - RailSchoolBoardOffset(rider);
            var data = new SerializedObject(rider);
            SetReferences(data.FindProperty("barriers"), course.Barriers.OrderBy(barrier => barrier.transform.position.x).ToArray());
            SetReferences(data.FindProperty("rails"), course.Rails);
            SetReferences(data.FindProperty("transferRails"), course.TransferRails);
            SetReferences(data.FindProperty("wallTracks"), course.Walls);
            SetReferences(data.FindProperty("loopTracks"), course.Loops);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector2 RailSchoolBoardOffset(RooftopSkater rider)
        {
            Transform board = rider.transform.Find("Rig/Deck");
            return board != null ? (Vector2)rider.transform.InverseTransformPoint(board.position) : Vector2.zero;
        }

        private static void BindFirstPushCamera(RooftopRun run, CampaignTrackCourse course, Vector2 spawn)
        {
            const float openingSize = 6.15f;
            const float riderScreenX = 0.34f;
            const float previewAspect = 16f / 9f;
            var settings = new SerializedObject(run);
            settings.FindProperty("legacyRiderScreenX").floatValue = riderScreenX;
            SerializedProperty shots = settings.FindProperty("legacyTerrainShots");
            shots.arraySize = course.CameraZones.Count;
            for (int i = 0; i < shots.arraySize; i++)
            {
                var zone = course.CameraZones[i];
                SerializedProperty shot = shots.GetArrayElementAtIndex(i);
                shot.FindPropertyRelative("from").floatValue = zone.from;
                shot.FindPropertyRelative("to").floatValue = zone.to;
                shot.FindPropertyRelative("size").floatValue = zone.size;
                shot.FindPropertyRelative("focusY").floatValue = zone.height;
                shot.FindPropertyRelative("focusWeight").floatValue = 0.72f;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();

            var camera = (Camera)settings.FindProperty("routeCamera").objectReferenceValue;
            camera.orthographicSize = openingSize;
            Vector3 center = camera.transform.position;
            center.x = spawn.x + (0.5f - riderScreenX) * 2f * openingSize * previewAspect;
            center.y = spawn.y + 1.8f;
            camera.transform.position = center;
            EditorUtility.SetDirty(camera);
        }

        private static void BindCamera(GameObject[] roots, RooftopCamera camera, CampaignTrackCourse course, int stageIndex)
        {
            var confiner = roots.Single(root => root.name == "Camera framing bounds").GetComponent<PolygonCollider2D>();
            confiner.transform.position = Vector3.zero;
            confiner.offset = Vector2.zero;
            confiner.pathCount = 1;
            float finish = course.Finish.x;
            float bottom = course.MainDecks.Min(deck => deck.Min(point => point.y)) - 9f;
            float top = course.MainDecks.Max(deck => deck.Max(point => point.y)) + 12f;
            if (stageIndex >= 6 && course.CameraZones.Count > 0)
            {
                top = Mathf.Max(top, course.CameraZones.Max(zone => zone.height + zone.size) + 2f);
            }
            confiner.SetPath(0, new[] { new Vector2(-18f, bottom), new Vector2(finish + 20f, bottom),
                new Vector2(finish + 20f, top), new Vector2(-18f, top) });

            float[] cueStarts = course.Starts.Select((x, i) => i == 0 ? -16f : x - 4f).ToArray();
            float[] transitions = cueStarts.Concat(course.CameraZones.SelectMany(zone => new[] { zone.from, zone.to }))
                .Where(x => x >= cueStarts[0] && x < finish).Distinct().OrderBy(x => x).ToArray();
            var shots = new (float x, float size, float screenY, float lead, float zoom, float damping, float focusY, float weight)
                [transitions.Length];
            int cue = 0;
            for (int i = 0; i < transitions.Length; i++)
            {
                float x = transitions[i];
                while (cue + 1 < cueStarts.Length && cueStarts[cue + 1] <= x) cue++;

                var zone = course.CameraZones.LastOrDefault(region => region.from <= x && x < region.to);
                if (zone.size > 0f)
                {
                    shots[i] = (x, zone.size, 0.46f, zone.lead, 0.45f, 0.49f, zone.height, 1f);
                    continue;
                }

                bool tall = course.TallShots[cue];
                float size = cue == 0 ? 6.45f : tall ? 6.15f : 5.7f;
                shots[i] = (x, size, 0.44f, cue == 0 ? 0.28f : 0.21f, 0.46f, 0.56f, 0f, 0f);
            }

            WriteCameraShots(camera, finish, shots);
        }

        private static void WriteCameraShots(RooftopCamera camera, float finish,
            (float x, float size, float screenY, float lead, float zoom, float damping, float focusY, float weight)[] shots)
        {
            var data = new SerializedObject(camera);
            SerializedProperty path = data.FindProperty("shots");
            path.arraySize = shots.Length;
            for (int i = 0; i < shots.Length; i++)
            {
                var shot = shots[i];
                SerializedProperty item = path.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("from").floatValue = shot.x;
                item.FindPropertyRelative("to").floatValue = i + 1 < shots.Length ? shots[i + 1].x : finish + 10f;
                item.FindPropertyRelative("size").floatValue = shot.size;
                item.FindPropertyRelative("screenY").floatValue = shot.screenY;
                item.FindPropertyRelative("forwardRoom").floatValue = shot.lead;
                item.FindPropertyRelative("speedZoom").floatValue = shot.zoom;
                item.FindPropertyRelative("verticalDamping").floatValue = shot.damping;
                item.FindPropertyRelative("focusY").floatValue = shot.focusY;
                item.FindPropertyRelative("focusWeight").floatValue = shot.weight;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            var vcam = (CinemachineVirtualCamera)data.FindProperty("virtualCamera").objectReferenceValue;
            CinemachineFramingTransposer framing = vcam.GetCinemachineComponent<CinemachineFramingTransposer>();
            Camera output = camera.GetComponent<Camera>();
            var opening = shots.Last(shot => shot.x <= vcam.Follow.position.x);
            LensSettings lens = vcam.m_Lens;
            lens.OrthographicSize = opening.size;
            vcam.m_Lens = lens;
            framing.m_ScreenX = data.FindProperty("riderScreenX").floatValue;
            framing.m_ScreenY = opening.screenY;
            framing.m_DeadZoneWidth = 0.015f;
            framing.m_DeadZoneHeight = 0.045f;
            framing.m_XDamping = data.FindProperty("horizontalDamping").floatValue;
            framing.m_YDamping = opening.damping;
            CinemachineConfiner2D confiner = vcam.GetComponent<CinemachineConfiner2D>();
            if (confiner != null)
            {
                confiner.m_MaxWindowSize = shots.Max(shot => shot.size + shot.zoom) + 0.1f;
                confiner.InvalidateCache();
                EditorUtility.SetDirty(confiner);
            }

            Vector3 center = vcam.Follow.position + vcam.Follow.rotation * framing.m_TrackedObjectOffset;
            const float previewAspect = 16f / 9f;
            center.x += (0.5f - framing.m_ScreenX) * 2f * opening.size * previewAspect;
            center.y += (opening.screenY - 0.5f) * 2f * opening.size;
            center.y = Mathf.Lerp(center.y, opening.focusY, opening.weight);
            center.z -= framing.m_CameraDistance;
            vcam.transform.position = center;
            vcam.PreviousStateIsValid = false;
            output.transform.position = center;
            output.orthographicSize = opening.size;
            EditorUtility.SetDirty(vcam);
            EditorUtility.SetDirty(framing);
            EditorUtility.SetDirty(output);
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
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
