using UnityEngine;
using Item = StreetSkate.RooftopWorkshopCatalog.Item;

namespace StreetSkate
{
    internal static class RooftopWorkshopSave
    {
        private const string Prefix = "StreetSkate.Workshop.v1.";

        internal static bool HasCustomEquipment => PlayerPrefs.HasKey(EquippedKey(false)) || PlayerPrefs.HasKey(EquippedKey(true));

        internal static bool IsUnlocked(Item item)
        {
            return item.UnlockedByDefault || PlayerPrefs.GetInt(UnlockKey(item), 0) == 1;
        }

        internal static void Unlock(Item item)
        {
            if (IsUnlocked(item)) return;

            PlayerPrefs.SetInt(UnlockKey(item), 1);
            PlayerPrefs.Save();
        }

        internal static Item Equipped(Item[] items, bool decks)
        {
            string id = PlayerPrefs.GetString(EquippedKey(decks), string.Empty);
            foreach (Item item in items)
            {
                if (item.Id == id && IsUnlocked(item)) return item;
            }

            return items[0];
        }

        internal static void Equip(Item item, bool decks)
        {
            if (!IsUnlocked(item)) return;

            string key = EquippedKey(decks);
            if (item.UnlockedByDefault)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, item.Id);
            PlayerPrefs.Save();
        }

        private static string UnlockKey(Item item) => Prefix + "Unlocked." + item.Id;
        private static string EquippedKey(bool decks) => Prefix + (decks ? "EquippedDeck" : "EquippedRider");
    }
}
