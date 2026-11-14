using UnityEditor;

namespace StreetSkate.Editor
{
    internal static class CampaignLevelAccessMenu
    {
        private const string MenuPath = "Tools/Street Skate/解锁全部关卡";
        private const string CampaignPath = "Assets/StreetSkate/Campaign/Rooftop Campaign.asset";

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            if (campaign == null) return;

            var data = new SerializedObject(campaign);
            data.FindProperty("unlockAllLevels").boolValue = !campaign.UnlockAllLevels;
            data.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(campaign);
            Menu.SetChecked(MenuPath, campaign.UnlockAllLevels);
        }

        [MenuItem(MenuPath, true)]
        private static bool Validate()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<RooftopCampaign>(CampaignPath);
            Menu.SetChecked(MenuPath, campaign != null && campaign.UnlockAllLevels);
            return campaign != null;
        }
    }
}
