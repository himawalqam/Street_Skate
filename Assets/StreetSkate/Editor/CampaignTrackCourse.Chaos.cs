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

        /// <summary>屋脊弹板 + 可选出口磨杆。Kinetic 段的加分点也复用它。</summary>
        private void SpringRoof(Vector2 point, bool rail, float variation)
        {
            SpringPlate(point, point + Vector2.right * 8f, new Vector2(11.4f, 7f + variation));
            if (!rail) return;

            Rail("Spring exit rail", point + new Vector2(11.5f, 1.55f), point + new Vector2(26f, 1.25f),
                point.y - 0.4f, applyStageLift: false);
        }
    }
}
