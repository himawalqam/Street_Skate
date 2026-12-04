using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopCampaign : ScriptableObject
    {
        public const int PublishedStageCount = 15;

        [Serializable]
        public sealed class Level
        {
            [SerializeField] private string sceneName;
            [SerializeField] private string title;
            [SerializeField] private string district;
            [SerializeField] private int twoStars;
            [SerializeField] private int threeStars;

            public string SceneName => sceneName;
            public string Title => title;
            public string District => district;
            public int TwoStars => twoStars;
            public int ThreeStars => threeStars;
        }

        [SerializeField] private Level[] levels = Array.Empty<Level>();
        [SerializeField] private bool unlockAllLevels;

        public int Count => levels.Length;
        public bool UnlockAllLevels => unlockAllLevels;
        public Level GetLevel(int index) => levels[index];

        /// <summary>索引越界读星数一律返回 0：地图面板的按钮数量来自旧场景（20 个），
        /// 而战役只有 15 关，越界访问曾经直接抛 IndexOutOfRangeException。</summary>
        internal bool HasLevel(int index) => index >= 0 && index < levels.Length;

        public int GetStars(int index)
        {
            return HasLevel(index) ? RooftopPreferences.GetInt(Key(index, "stars"), 0) : 0;
        }

        public int GetBestScore(int index)
        {
            return HasLevel(index) ? RooftopPreferences.GetInt(Key(index, "score"), 0) : 0;
        }

        /// <summary>最佳通关时间（秒）；未通关返回正无穷。</summary>
        public float GetBestTime(int index)
        {
            return RooftopPreferences.GetFloat(Key(index, "time"), float.PositiveInfinity);
        }

        public bool IsUnlocked(int index)
        {
            return index >= 0 && index < levels.Length && (unlockAllLevels || index == 0 || GetStars(index - 1) > 0);
        }

        internal bool TryRecordFirstPlay(int index)
        {
            if (!IsUnlocked(index) || GetStars(index) > 0) return false;

            string playedKey = Key(index, "played");
            if (RooftopPreferences.HasKey(playedKey)) return false;

            RooftopPreferences.SetInt(playedKey, 1);
            RooftopPreferences.Save();
            return true;
        }

        public int EarnedStars(int index, int score)
        {
            Level level = levels[index];
            if (score >= level.ThreeStars) return 3;
            return score >= level.TwoStars ? 2 : 1;
        }

        public void RecordClear(int index, int stars, float seconds, int score)
        {
            int bestStars = GetStars(index);
            if (stars > bestStars) RooftopPreferences.SetInt(Key(index, "stars"), stars);
            if (score > GetBestScore(index)) RooftopPreferences.SetInt(Key(index, "score"), score);

            string timeKey = Key(index, "time");
            float bestTime = RooftopPreferences.GetFloat(timeKey, float.PositiveInfinity);
            if (seconds < bestTime) RooftopPreferences.SetFloat(timeKey, seconds);

            RooftopPreferences.Save();
        }

        private string Key(int index, string record)
        {
            return $"StreetSkate.Campaign.{levels[index].SceneName}.{record}";
        }
    }
}
