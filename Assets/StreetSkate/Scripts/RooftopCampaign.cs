using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopCampaign : ScriptableObject
    {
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

        public int Count => levels.Length;
        public Level GetLevel(int index) => levels[index];

        public int GetStars(int index)
        {
            return PlayerPrefs.GetInt(Key(index, "stars"), 0);
        }

        public int GetRouteStars(int index)
        {
            return PlayerPrefs.GetInt(Key(index, "routeStars"), 0);
        }

        public int GetBestScore(int index)
        {
            return PlayerPrefs.GetInt(Key(index, "score"), 0);
        }

        /// <summary>最佳通关时间（秒）；未通关返回正无穷。</summary>
        public float GetBestTime(int index)
        {
            return PlayerPrefs.GetFloat(Key(index, "time"), float.PositiveInfinity);
        }

        /// <summary>关卡内已到达的检查点索引，-1 表示无进度。@trace LEV-007</summary>
        public int GetSavedCheckpoint(int index, bool hasExams = false)
        {
            return PlayerPrefs.GetInt(Key(index, hasExams ? "examCheckpointV2" : "checkpoint"), -1);
        }

        public void SetSavedCheckpoint(int index, int value, bool hasExams = false)
        {
            PlayerPrefs.SetInt(Key(index, hasExams ? "examCheckpointV2" : "checkpoint"), value);
            PlayerPrefs.Save();
        }

        public bool IsUnlocked(int index)
        {
            return index >= 0 && index < levels.Length && (index == 0 || GetStars(index - 1) > 0);
        }

        public int EarnedStars(int index, int score)
        {
            Level level = levels[index];
            if (score >= level.ThreeStars) return 3;
            return score >= level.TwoStars ? 2 : 1;
        }

        public void RecordClear(int index, int stars, float seconds, int score = 0, bool routeChallenge = false)
        {
            int bestStars = GetStars(index);
            if (stars > bestStars) PlayerPrefs.SetInt(Key(index, "stars"), stars);
            if (routeChallenge && stars > GetRouteStars(index)) PlayerPrefs.SetInt(Key(index, "routeStars"), stars);
            if (score > GetBestScore(index)) PlayerPrefs.SetInt(Key(index, "score"), score);

            string timeKey = Key(index, "time");
            float bestTime = PlayerPrefs.GetFloat(timeKey, float.PositiveInfinity);
            if (seconds < bestTime) PlayerPrefs.SetFloat(timeKey, seconds);

            PlayerPrefs.Save();
        }

        private string Key(int index, string record)
        {
            return $"StreetSkate.Campaign.{levels[index].SceneName}.{record}";
        }
    }
}
