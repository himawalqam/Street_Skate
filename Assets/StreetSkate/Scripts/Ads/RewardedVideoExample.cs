using UnityEngine;

namespace StreetSkate
{
    public sealed class RewardedVideoExample : MonoBehaviour
    {
        // 将此方法连接到明确告知奖励内容的“观看广告”按钮。
        public void WatchRewardedVideo()
        {
            var ads = RewardedVideoManager.Instance;
            if (ads == null)
            {
                Debug.LogWarning("[TapTap] 激励视频管理器尚未从启动场景加载。");
                return;
            }

            ads.Show(GrantReward,
                message => Debug.LogWarning($"[TapTap] {message}"),
                completed =>
                {
                    if (!completed) Debug.Log("[TapTap] 广告提前关闭，未发放奖励。");
                });
        }

        private static void GrantReward()
        {
            // 将此处换成游戏的奖励发放方法，例如增加一次复活机会。
            Debug.Log("[TapTap] 玩家完整观看了激励视频，可以发放奖励。");
        }
    }
}
