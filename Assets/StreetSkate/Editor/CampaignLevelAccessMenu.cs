using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignLevelAccessMenu
    {
        private const string UnlockMenuPath = "Tools/Street Skate/解锁全部关卡";
        private const string ResetMenuPath = "Tools/Street Skate/重置游戏";
        private const string CampaignPath = "Assets/StreetSkate/Campaign/Rooftop Campaign.asset";
        private const int UnlockMenuPriority = 1000;
        private const int ResetMenuPriority = UnlockMenuPriority + 1;

        [MenuItem(UnlockMenuPath, false, UnlockMenuPriority)]
        private static void Toggle()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            if (campaign == null) return;

            SetUnlockAllLevels(campaign, !campaign.UnlockAllLevels);
        }

        [MenuItem(ResetMenuPath, false, ResetMenuPriority)]
        private static void ResetGame()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            if (campaign == null) return;
            if (!EditorUtility.DisplayDialog("重置游戏",
                "关闭全部关卡解锁，并清除本地关卡进度、成绩、教学记录和偏好设置。此操作无法撤销。",
                "重置", "取消")) return;

            SetUnlockAllLevels(campaign, false);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        private static void SetUnlockAllLevels(RooftopCampaign campaign, bool unlockAll)
        {
            if (campaign.UnlockAllLevels != unlockAll)
            {
                var data = new SerializedObject(campaign);
                data.FindProperty("unlockAllLevels").boolValue = unlockAll;
                data.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(campaign);
            }

            Menu.SetChecked(UnlockMenuPath, campaign.UnlockAllLevels);
        }

        [MenuItem(UnlockMenuPath, true, UnlockMenuPriority)]
        private static bool ValidateUnlock()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            Menu.SetChecked(UnlockMenuPath, campaign != null && campaign.UnlockAllLevels);
            return campaign != null;
        }

        [MenuItem(ResetMenuPath, true, ResetMenuPriority)]
        private static bool ValidateReset()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode &&
                AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath) != null;
        }
    }
}
