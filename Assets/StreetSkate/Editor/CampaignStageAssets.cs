using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignStageAssets
    {
        private const string Folder = "Assets/StreetSkate/Campaign/Stages";

        internal static string PathFor(string stageId) => $"{Folder}/{stageId}.prefab";

        internal static string[] Paths() => AssetDatabase.FindAssets("t:Prefab", new[] { Folder })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();

        internal static GameObject[] Roots(GameObject stage) => Enumerable.Range(0, stage.transform.childCount)
            .Select(index => stage.transform.GetChild(index).gameObject).ToArray();

        internal static GameObject Open(string path)
        {
            GameObject stage = PrefabUtility.LoadPrefabContents(path);
            try
            {
                CampaignFacadePacking.Restore(stage);
            }
            catch
            {
                PrefabUtility.UnloadPrefabContents(stage);
                throw;
            }
            stage.SetActive(true);
            return stage;
        }

        internal static void Save(GameObject stage, string path)
        {
            stage.SetActive(false);
            CampaignFacadePacking.Pack(stage);
            PrefabUtility.SaveAsPrefabAsset(stage, path, out bool saved);
            if (!saved) throw new System.IO.IOException("Could not save " + path);
        }
    }
}
