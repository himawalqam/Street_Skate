using System.Globalization;
using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
#endif

namespace StreetSkate
{
    internal static class RooftopPreferences
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        private static readonly Dictionary<string, string> HostEntries = new Dictionary<string, string>();
        private static bool playerPrefsDirty;

        [DllImport("__Internal")]
        private static extern string StreetSkateReadPreference(string key);

        [DllImport("__Internal")]
        private static extern int StreetSkateWritePreference(string key, string value);

        private static string ReadHost(string key)
        {
            if (HostEntries.TryGetValue(key, out string value)) return value;

            value = StreetSkateReadPreference(key);
            HostEntries[key] = value;
            return value;
        }

        private static bool WriteHost(string key, string value)
        {
            if (StreetSkateWritePreference(key, value) == 0)
            {
                HostEntries.Remove(key);
                playerPrefsDirty = true;
                return false;
            }

            HostEntries[key] = value;
            return true;
        }
#endif

        internal static bool HasKey(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string value = ReadHost(key);
            if (!string.IsNullOrEmpty(value)) return value[0] == '+';
#endif
            return PlayerPrefs.HasKey(key);
        }

        internal static string GetString(string key, string fallback = "")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string value = ReadHost(key);
            if (!string.IsNullOrEmpty(value)) return value[0] == '+' ? value.Substring(1) : fallback;
#endif
            return PlayerPrefs.GetString(key, fallback);
        }

        internal static int GetInt(string key, int fallback)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string value = ReadHost(key);
            if (!string.IsNullOrEmpty(value))
            {
                return value[0] == '+' && int.TryParse(value.Substring(1), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out int parsed) ? parsed : fallback;
            }
#endif
            return PlayerPrefs.GetInt(key, fallback);
        }

        internal static float GetFloat(string key, float fallback)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string value = ReadHost(key);
            if (!string.IsNullOrEmpty(value))
            {
                return value[0] == '+' && float.TryParse(value.Substring(1), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float parsed) ? parsed : fallback;
            }
#endif
            return PlayerPrefs.GetFloat(key, fallback);
        }

        internal static void SetString(string key, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (WriteHost(key, "+" + value)) return;
#endif
            PlayerPrefs.SetString(key, value);
        }

        internal static void SetInt(string key, int value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (WriteHost(key, "+" + value.ToString(CultureInfo.InvariantCulture))) return;
#endif
            PlayerPrefs.SetInt(key, value);
        }

        internal static void SetFloat(string key, float value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (WriteHost(key, "+" + value.ToString("R", CultureInfo.InvariantCulture))) return;
#endif
            PlayerPrefs.SetFloat(key, value);
        }

        internal static void DeleteKey(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Keep a tombstone so a deleted host value cannot fall back to an older PlayerPrefs entry.
            if (WriteHost(key, "-")) return;
#endif
            PlayerPrefs.DeleteKey(key);
        }

        internal static void Save()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!playerPrefsDirty) return;

            playerPrefsDirty = false;
#endif
            PlayerPrefs.Save();
        }
    }
}
