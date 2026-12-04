using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        /// <summary>玩家实际重力：Physics2D.gravity(−9.81) × Player.prefab gravityScale(2.5)。</summary>
        private const float AirGravity = 24.525f;

        private void AddDensityRoof(Vector2 end, bool track)
        {
            // 长屋面不再自动打洞：断口宽度改由路段合成器按运动包络决定，
            // 这里只负责把屋面铺到指定终点。
            Add(end);
        }

    }
}
