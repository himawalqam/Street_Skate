using UnityEngine;
using Effect = StreetSkate.RooftopWorkshopCatalog.Effect;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        private float equippedTopSpeed = TopSpeed;
        private float jumpPowerScale = 1f;
        private float railSupportScale = 1f;
        private float accelerationScale = 1f;
        private float coastDragScale = 1f;

        private void ApplyWorkshopEquipment()
        {
            if (visual == null || !RooftopWorkshopSave.HasCustomDeck) return;

            RooftopWorkshopCatalog catalog = RooftopWorkshopCatalog.Load();
            if (catalog == null) return;

            var deck = RooftopWorkshopSave.Equipped(catalog.Decks);
            equippedTopSpeed = TopSpeed * deck.Multiplier(Effect.Speed);
            jumpPowerScale = deck.Multiplier(Effect.Jump);
            railSupportScale = deck.Multiplier(Effect.RailSupport);
            accelerationScale = deck.Multiplier(Effect.Acceleration);
            coastDragScale = deck.Multiplier(Effect.CoastDrag);

            if (deck.UnlockedByDefault) return;

            foreach (SpriteRenderer part in visual.GetComponentsInChildren<SpriteRenderer>(true))
            {
                part.sprite = deck.ResolveSprite(part.sprite);
            }
        }
    }
}
