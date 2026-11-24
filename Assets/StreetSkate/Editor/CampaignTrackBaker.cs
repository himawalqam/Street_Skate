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
                Sprite boostArrow = TrackDecal("Detail_ArrowRight", new Vector2(50.5f, 71f) / 128f);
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
                    int tags = BakeStage(sceneNames[i], index, material, roof, contact, tag, hazard, boostArrow, cityArt);
                    float demand = CampaignStageTuning.For(index + 1).Demand;
                    SerializedProperty level = levels.GetArrayElementAtIndex(index);
                    level.FindPropertyRelative("twoStars").intValue = Mathf.RoundToInt(tags * Mathf.Lerp(0.34f, 0.44f, demand)) * 100;
                    level.FindPropertyRelative("threeStars").intValue = Mathf.RoundToInt(tags * Mathf.Lerp(0.60f, 0.75f, demand)) * 100;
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

        private static string StagePath(string name)
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (Path.GetFileNameWithoutExtension(scene.path) != name) continue;

                string path = AssetDatabase.GUIDToAssetPath(scene.guid.ToString());
                if (!string.IsNullOrEmpty(path)) return path;
            }

            throw new InvalidOperationException($"Campaign scene {name} could not be resolved from Build Settings.");
        }

        private static int BakeStage(string name, int index, Material material, Material roof, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, Sprite boostArrow, CampaignCityArt cityArt)
        {
            string path = StagePath(name);
            BackUp(path);
            BackUp(MeshFolder + "/" + name + ".asset");
            BackUp(MeshFolder + "/" + name + " Masonry.asset");
            BackUp(MeshFolder + "/" + name + " Street Line.asset");

            Scene scene = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Mesh mesh = BakeScene(scene, index, material, roof, contact, tag, hazard, boostArrow, cityArt, out int tags);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);

                AssetDatabase.SaveAssetIfDirty(mesh);
                return tags;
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

        private static Mesh BakeScene(Scene scene, int index, Material material, Material roof, PhysicsMaterial2D contact,
            Sprite tag, Sprite hazard, Sprite boostArrow, CampaignCityArt cityArt, out int tagCount)
        {
            GameObject[] roots = scene.GetRootGameObjects();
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
            SceneManager.MoveGameObjectToScene(root, scene);
            var course = new CampaignTrackCourse(root.transform, contact, index, hazard, boostArrow);
            Mesh mesh;
            RooftopDistrictArt art;
            try
            {
                Mesh generated = course.Build(spawnPoint.x);
                ValidateCourse(course, scene.name);
                float targetSpan = CampaignStageTuning.For(index + 1).TargetSpan + course.AddedStreetLineLength +
                    course.FinishRhythmLength;
                float span = course.Finish.x - spawnPoint.x;
                if (span < previousSpan - 0.02f)
                    throw new InvalidOperationException($"{scene.name} would shrink from {previousSpan:0.00} to {span:0.00} m.");

                bool authoredRooftop = index >= 6;
                if (span < targetSpan - 0.02f || (!authoredRooftop && span > targetSpan + 0.02f))
                    throw new InvalidOperationException($"{scene.name} does not meet its route length requirement ({span:0.00} / {targetSpan:0.00} m).");

                CampaignRouteArt.Decorate(root.transform, course.Branches, course.HazardEdges, course.Landings, course.DeckHeightAt);
                mesh = SaveMesh(scene.name, generated);
                art = cityArt.Build(root.transform, run, course, index, Spawn.x);
                if (index == 2) CampaignStampBridges.AddToCourse(root.transform, rider);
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
            else if (index == 0) BindFirstPushCamera(run, spawnPoint.x);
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

        private static bool IsOldRouteRoot(GameObject root)
        {
            return root.name == "02  Roof Tilemap" || root.name == "03  Rails and ramps" ||
                root.name == "04  Route props" || root.name == "05  Gold tags" || root.name == "06  Route markers";
        }

        internal static Mesh SaveMesh(string name, Mesh mesh)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder(Campaign, "Track Geometry");
            string path = MeshFolder + "/" + name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous != null)
            {
                previous.name = name;
                previous.Clear();
                previous.indexFormat = mesh.indexFormat;
                previous.vertices = mesh.vertices;
                previous.uv = mesh.uv;
                previous.colors32 = mesh.colors32;
                previous.subMeshCount = mesh.subMeshCount;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    previous.SetTriangles(mesh.GetTriangles(submesh), submesh, false);
                }
                previous.RecalculateBounds();
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(previous);
                return previous;
            }

            mesh.name = name;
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
            SetReferences(data.FindProperty("gates"), course.Gates);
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
            var routeCues = course.Starts.Select((x, i) => (x, text: course.Cues[i]))
                .Concat(course.JumpCues).OrderBy(cue => cue.x).ToArray();
            SerializedProperty cues = data.FindProperty("cues");
            cues.arraySize = routeCues.Length;
            for (int i = 0; i < routeCues.Length; i++)
            {
                SetCue(cues.GetArrayElementAtIndex(i), routeCues[i].x, routeCues[i].text);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCue(SerializedProperty cue, float x, string text)
        {
            cue.FindPropertyRelative("x").floatValue = x;
            cue.FindPropertyRelative("text").stringValue = text;
        }

        private static void BindRider(RooftopSkater rider, CampaignTrackCourse course, Vector2 spawn)
        {
            rider.transform.position = spawn - RailSchoolBoardOffset(rider);
            var data = new SerializedObject(rider);
            SetReferences(data.FindProperty("barriers"), course.Barriers.OrderBy(barrier => barrier.transform.position.x).ToArray());
            foreach (RooftopGate gate in course.Gates)
            {
                var gateData = new SerializedObject(gate);
                gateData.FindProperty("rider").objectReferenceValue = rider.transform;
                gateData.ApplyModifiedPropertiesWithoutUndo();
            }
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

        private static void BindFirstPushCamera(RooftopRun run, float spawnX)
        {
            const float openingSize = 6.3f;
            const float riderScreenX = 0.425f;
            const float previewAspect = 16f / 9f;
            var settings = new SerializedObject(run);
            settings.FindProperty("legacyRiderScreenX").floatValue = riderScreenX;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var camera = (Camera)settings.FindProperty("routeCamera").objectReferenceValue;
            camera.orthographicSize = openingSize;
            Vector3 center = camera.transform.position;
            center.x = spawnX + (0.5f - riderScreenX) * 2f * openingSize * previewAspect;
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

            if (stageIndex == 1)
            {
                BindRailSchoolCamera(camera, finish, course.RouteX);
                return;
            }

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

        internal static void BindRailSchoolCamera(RooftopCamera camera, float finish, Func<float, float> routeX = null)
        {
            // Switch before each terrain change to give the camera room to settle at riding speed.
            (float x, float size, float screenY, float lead, float zoom, float damping, float focusY, float weight)[] shots =
            {
                (-16f, 6.5f, 0.44f, 0.29f, 0.45f, 0.55f, 0f, 0f),        // Opening roof
                (29f, 6.0f, 0.42f, 0.23f, 0.55f, 0.56f, 0f, 0f),         // Stairs and alley
                (78f, 5.55f, 0.46f, 0.20f, 0.45f, 0.60f, 0f, 0f),
                (93f, 8.20f, 0.46f, 0.24f, 0.35f, 0.48f, -3.35f, 1f),    // Gate and deep bowl
                (143f, 6.85f, 0.52f, 0.17f, 0.55f, 0.56f, 1.55f, 0.78f), // First loop
                (170f, 5.90f, 0.43f, 0.23f, 0.50f, 0.56f, 0f, 0f),
                (210f, 6.50f, 0.44f, 0.21f, 0.48f, 0.60f, -2.6f, 0.36f),
                (285f, 5.50f, 0.44f, 0.21f, 0.45f, 0.58f, 0f, 0f),
                (345f, 6.15f, 0.47f, 0.21f, 0.45f, 0.58f, 0f, 0f),       // High rail
                (455f, 6.0f, 0.42f, 0.22f, 0.50f, 0.60f, 0f, 0f),
                (516f, 6.8f, 0.49f, 0.18f, 0.60f, 0.60f, 0.9f, 0.55f),   // Second loop
                (571f, 7.85f, 0.44f, 0.23f, 0.45f, 0.48f, -2.55f, 1f),  // Freight bowl
                (619f, 5.65f, 0.44f, 0.21f, 0.50f, 0.60f, 0f, 0f),
                (697f, 6.2f, 0.45f, 0.22f, 0.55f, 0.58f, 0f, 0f),
                (728f, 10.95f, 0.46f, 0.34f, 0.45f, 0.46f, 3.78f, 1f),   // Launch and landing
                (787f, 6.35f, 0.43f, 0.21f, 0.45f, 0.55f, 0.74f, 0.50f)
            };
            if (routeX != null)
                for (int i = 0; i < shots.Length; i++) shots[i].x = routeX(shots[i].x);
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
