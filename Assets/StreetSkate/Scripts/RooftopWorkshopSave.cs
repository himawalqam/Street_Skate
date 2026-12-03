using Item = StreetSkate.RooftopWorkshopCatalog.Item;

namespace StreetSkate
{
    internal static class RooftopWorkshopSave
    {
        private const string Prefix = "StreetSkate.Workshop.v1.";
        private const string EquippedDeckKey = Prefix + "EquippedDeck";

        internal static bool HasCustomDeck => RooftopPreferences.HasKey(EquippedDeckKey);

        internal static bool IsUnlocked(Item item)
        {
            return item.UnlockedByDefault || RooftopPreferences.GetInt(UnlockKey(item), 0) == 1;
        }

        internal static void Unlock(Item item)
        {
            if (IsUnlocked(item)) return;

            RooftopPreferences.SetInt(UnlockKey(item), 1);
            RooftopPreferences.Save();
        }

        internal static Item Equipped(Item[] decks)
        {
            string id = RooftopPreferences.GetString(EquippedDeckKey, string.Empty);
            foreach (Item item in decks)
            {
                if (item.Id == id && IsUnlocked(item)) return item;
            }

            return decks[0];
        }

        internal static void Equip(Item item)
        {
            if (!IsUnlocked(item)) return;

            if (item.UnlockedByDefault)
                RooftopPreferences.DeleteKey(EquippedDeckKey);
            else
                RooftopPreferences.SetString(EquippedDeckKey, item.Id);
            RooftopPreferences.Save();
        }

        private static string UnlockKey(Item item) => Prefix + "Unlocked." + item.Id;
    }
}
