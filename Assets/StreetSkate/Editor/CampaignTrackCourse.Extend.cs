using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void FinaleHurdle(float height)
        {
            RailSchoolBarrier("Low yellow hurdle", cursor, 0.84f, height);
            Flat(11f);
        }

        private void BuildRailBridge(float demand)
        {
            Vector2 lip = cursor;
            float span = Mathf.Lerp(18.1f, 19.1f, demand);
            Vector2 landing = lip + new Vector2(span, Mathf.Lerp(1.37f, 1.57f, demand));
            Surface rail = Rail("Cross-gap transfer rail", lip + new Vector2(3.25f, 1.05f),
                lip + new Vector2(12.75f, 0.74f), lip.y - 5f);
            TransferRails.Add(rail.Collider);
            if (stageIndex is 2 or 3) PracticeRailRecovery(lip, landing);
            FrameTerrain(lip.x - 13f, landing.x + 3f, lip.y - 0.65f, landing.y + 2.2f, 8.9f, 0.29f);
            GapTo(landing, 12.4f, tagHeight: 0.8f);
        }

        private void PracticeRailRecovery(Vector2 lip, Vector2 landing)
        {
            Vector2 entry = lip + new Vector2(-0.08f, -0.12f);
            Vector2 middle = Vector2.Lerp(lip, landing, 0.55f) - Vector2.up * 1.1f;
            Vector2 exit = landing + new Vector2(0.16f, 0.02f);
            Color32 tint = new Color32(106, 181, 223, 255);
            UpperDeck("Lower maintenance recovery", entry, middle, tint);
            UpperDeck("Lower maintenance exit", middle, exit, tint);
        }

        private void QuietFlat(float width)
        {
            if (width <= 0f) return;

            AddFlat(width);
        }
    }
}
