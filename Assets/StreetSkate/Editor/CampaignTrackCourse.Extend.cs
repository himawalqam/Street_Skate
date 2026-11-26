using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void FinaleHurdle(float height, float cueLead = 2.35f)
        {
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.84f, height);
            RailSchoolTakeoff(cursor - Vector2.right * cueLead);
            Flat(11f);
        }

        private void BuildRailBridge(float demand, float releaseOffset = 1.15f)
        {
            Vector2 lip = cursor;
            float span = Mathf.Lerp(18.1f, 19.1f, demand);
            Vector2 landing = lip + new Vector2(span, Mathf.Lerp(1.37f, 1.57f, demand));
            Surface rail = Rail("Cross-gap transfer rail", lip + new Vector2(3.25f, 1.05f),
                lip + new Vector2(12.75f, 0.74f), lip.y - 5f);
            TransferRails.Add(rail.Collider);
            GapArrow(4.35f);
            GapArrow(releaseOffset);
            Arrow(rail.End - new Vector2(0.72f, 0.14f), -2f);
            FrameTerrain(lip.x - 13f, landing.x + 3f, lip.y - 0.65f, landing.y + 2.2f, 8.9f, 0.29f);
            GapTo(landing, 12.4f, tagHeight: 0.8f);
        }

        private void QuietFlat(float width)
        {
            if (width <= 0f) return;

            AddFlat(width, false);
        }
    }
}
