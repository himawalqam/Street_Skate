using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed class CampaignStageDistribution : IPreprocessBuildWithReport
    {
        private const string Menu = "Street Skate/Stage Distribution/";
        private const string LocalFolder = "Assets/StreetSkate/Resources/Campaign Stages";
        private const string RemoteFolder = "Assets/StreetSkate/Campaign/Remote Stage Definitions";
        private const string SettingsPath = "Assets/StreetSkate/Resources/" + RooftopStageDistribution.ResourceName + ".asset";
        private const string CampaignPath = "Assets/StreetSkate/Campaign/Rooftop Campaign.asset";

        public int callbackOrder => 0;

        [MenuItem(Menu + "Select CDN Settings")]
        private static void SelectSettings()
        {
            RooftopStageDistribution settings = AssetDatabase.LoadAssetAtPath<RooftopStageDistribution>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<RooftopStageDistribution>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        [MenuItem(Menu + "Use Remote Stages")]
        private static void UseRemoteStages() => SetMode(true);

        [MenuItem(Menu + "Use Local Stages")]
        private static void UseLocalStages() => SetMode(false);

        [MenuItem(Menu + "Validate Stage Distribution")]
        private static void ValidateMenu()
        {
            bool remote = ValidateLayout();
            AssetBundleBuild[] bundles = MakeBundlePlan();
            Debug.Log($"[StreetSkate] {(remote ? "Remote" : "Local")} layout valid. {bundles.Length - 1} remote stages and one shared bundle.");
        }

        [MenuItem(Menu + "Build WebGL Stage Bundles")]
        private static void BuildRemoteBundles()
        {
            if (!ValidateLayout()) throw new InvalidOperationException("Use Remote Stages before building stage bundles.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Switch the active platform to WebGL first.");

            string destination = EditorUtility.OpenFolderPanel("Choose an empty folder for WebGL stage bundles", "", "");
            if (string.IsNullOrEmpty(destination)) return;
            if (Directory.EnumerateFileSystemEntries(destination).Any())
                throw new IOException("Choose an empty output folder.");

            AssetBundleBuild[] bundles = MakeBundlePlan();
            var options = BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode;
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(destination, bundles, options, BuildTarget.WebGL);
            if (manifest == null) throw new BuildFailedException("Stage bundle build failed.");

            foreach (AssetBundleBuild bundle in bundles)
            {
                if (manifest.GetAllDependencies(bundle.assetBundleName).Any(name => name != RooftopStageDistribution.SharedBundle))
                    throw new BuildFailedException($"Unexpected bundle dependency for {bundle.assetBundleName}.");
            }
            Debug.Log($"[StreetSkate] Exported {bundles.Length} stage bundles to {destination}.");
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            try
            {
                if (ValidateLayout() && report.summary.platform != BuildTarget.WebGL)
                    throw new InvalidOperationException("Use Local Stages for a Player target other than WebGL.");
            }
            catch (Exception exception)
            {
                throw new BuildFailedException(exception.Message);
            }
        }

        private static void SetMode(bool remote)
        {
            var settings = AssetDatabase.LoadAssetAtPath<RooftopStageDistribution>(SettingsPath);
            if (remote && (settings == null || !settings.TryGetBundleDirectory(out _)))
                throw new InvalidOperationException("Set the real versioned HTTPS bundle directory in CDN Settings first.");

            string targetFolder = remote ? RemoteFolder : LocalFolder;
            if (remote && !AssetDatabase.IsValidFolder(RemoteFolder))
                AssetDatabase.CreateFolder("Assets/StreetSkate/Campaign", "Remote Stage Definitions");
            string[] definitions = StageDefinitionPaths();
            var moved = new List<(string previous, string current)>();
            bool previouslyRemote = settings != null && settings.RemoteEnabled;
            try
            {
                foreach (string path in definitions.Skip(1))
                {
                    if (Path.GetDirectoryName(path).Replace('\\', '/') == targetFolder) continue;

                    string destination = targetFolder + "/" + Path.GetFileName(path);
                    string error = AssetDatabase.MoveAsset(path, destination);
                    if (!string.IsNullOrEmpty(error)) throw new IOException(error);

                    moved.Add((path, destination));
                }
                SaveMode(settings, remote);
                ValidateLayout();
            }
            catch
            {
                foreach (var entry in moved.AsEnumerable().Reverse())
                {
                    string error = AssetDatabase.MoveAsset(entry.current, entry.previous);
                    if (!string.IsNullOrEmpty(error)) Debug.LogError(error);
                }
                SaveMode(settings, previouslyRemote);
                throw;
            }
        }

        private static void SaveMode(RooftopStageDistribution settings, bool remote)
        {
            if (settings == null) return;

            var data = new SerializedObject(settings);
            data.FindProperty("remoteEnabled").boolValue = remote;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static bool ValidateLayout()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RooftopStageDistribution>(SettingsPath);
            bool remote = settings != null && settings.RemoteEnabled;
            if (remote && !settings.TryGetBundleDirectory(out _))
                throw new InvalidOperationException("Remote stages require a versioned HTTPS directory.");

            string[] definitions = StageDefinitionPaths();
            var excluded = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < definitions.Length; index++)
            {
                string path = definitions[index];
                string expectedFolder = remote && index > 0 ? RemoteFolder : LocalFolder;
                if (!path.StartsWith(expectedFolder + "/", StringComparison.Ordinal))
                    throw new InvalidOperationException($"Stage definition is in the wrong folder: {path}");

                if (remote && index > 0)
                {
                    excluded.Add(path);
                    var definition = AssetDatabase.LoadAssetAtPath<RooftopStageDefinition>(path);
                    excluded.Add(AssetDatabase.GetAssetPath(definition.StagePrefab));
                }
            }

            if (remote)
            {
                string[] startup = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path)
                    .Concat(AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                        path.Contains("/Resources/") && !AssetDatabase.IsValidFolder(path))).ToArray();
                string leaked = AssetDatabase.GetDependencies(startup, true).FirstOrDefault(excluded.Contains);
                if (leaked != null) throw new InvalidOperationException($"Remote stage still referenced by Player content: {leaked}");
            }
            return remote;
        }

        private static string[] StageDefinitionPaths()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            if (campaign == null || campaign.Count != RooftopCampaign.PublishedStageCount)
                throw new InvalidOperationException($"Expected {RooftopCampaign.PublishedStageCount} campaign stages.");

            var paths = new string[campaign.Count];
            for (int index = 0; index < campaign.Count; index++)
            {
                string id = campaign.GetLevel(index).SceneName;
                string local = $"{LocalFolder}/{id}.asset";
                string remote = $"{RemoteFolder}/{id}.asset";
                var localDefinition = AssetDatabase.LoadAssetAtPath<RooftopStageDefinition>(local);
                var remoteDefinition = AssetDatabase.LoadAssetAtPath<RooftopStageDefinition>(remote);
                if ((localDefinition == null) == (remoteDefinition == null))
                    throw new InvalidOperationException($"Expected exactly one definition for {id}.");

                var definition = localDefinition != null ? localDefinition : remoteDefinition;
                if (definition.StageId != id || definition.StagePrefab == null || definition.StagePrefab.activeSelf ||
                    AssetDatabase.GetAssetPath(definition.StagePrefab) != CampaignStageAssets.PathFor(id))
                    throw new InvalidOperationException($"Invalid prefab reference for {id}.");

                paths[index] = localDefinition != null ? local : remote;
            }
            foreach (string folder in new[] { LocalFolder, RemoteFolder })
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;

                string unexpected = AssetDatabase.FindAssets($"t:{nameof(RooftopStageDefinition)}", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(path => !paths.Contains(path));
                if (unexpected != null) throw new InvalidOperationException($"Unexpected stage definition: {unexpected}");
            }
            return paths;
        }

        private static AssetBundleBuild[] MakeBundlePlan()
        {
            string[] definitions = StageDefinitionPaths().Skip(1).ToArray();
            string[] shared = definitions.SelectMany(path => AssetDatabase.GetDependencies(path, true))
                .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                    AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(MonoScript))
                .GroupBy(path => path, StringComparer.Ordinal).Where(group => group.Count() > 1)
                .Select(group => group.Key).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (shared.Length == 0) throw new InvalidOperationException("No shared stage dependencies were found.");

            var plan = new List<AssetBundleBuild>(definitions.Length + 1)
            {
                new AssetBundleBuild { assetBundleName = RooftopStageDistribution.SharedBundle, assetNames = shared }
            };
            foreach (string path in definitions)
            {
                string id = Path.GetFileNameWithoutExtension(path);
                plan.Add(new AssetBundleBuild
                {
                    assetBundleName = RooftopStageDefinition.BundleName(id),
                    assetNames = new[] { path },
                    addressableNames = new[] { id }
                });
            }
            return plan.ToArray();
        }
    }
}
