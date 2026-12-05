using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>Each recipe's best total and rank, saved in PlayerPrefs under the recipe ID.</summary>
    public static class ProgressStore
    {
        private const string KeyPrefix = "ImCooked.Best.";

        public static bool TryGetBest(string recipeId, out float total, out Rank rank)
        {
            total = 0f;
            rank = Rank.None;
            if (string.IsNullOrEmpty(recipeId) || !PlayerPrefs.HasKey(TotalKey(recipeId)))
            {
                return false;
            }

            total = PlayerPrefs.GetFloat(TotalKey(recipeId));
            rank = (Rank)Mathf.Clamp(PlayerPrefs.GetInt(RankKey(recipeId)), (int)Rank.None, (int)Rank.Gold);
            return true;
        }

        /// <summary>Saves the total and rank if they beat the saved best. Returns true for a new best.</summary>
        public static bool RecordBest(string recipeId, float total, Rank rank)
        {
            if (string.IsNullOrEmpty(recipeId) || (TryGetBest(recipeId, out var best, out _) && best >= total))
            {
                return false;
            }

            PlayerPrefs.SetFloat(TotalKey(recipeId), total);
            PlayerPrefs.SetInt(RankKey(recipeId), (int)rank);
            PlayerPrefs.Save();
            return true;
        }

        public static void Clear(string recipeId)
        {
            PlayerPrefs.DeleteKey(TotalKey(recipeId));
            PlayerPrefs.DeleteKey(RankKey(recipeId));
            PlayerPrefs.Save();
        }

        private static string TotalKey(string recipeId) => $"{KeyPrefix}{recipeId}.Total";
        private static string RankKey(string recipeId) => $"{KeyPrefix}{recipeId}.Rank";
    }
}
