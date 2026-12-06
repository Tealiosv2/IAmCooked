using System;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>One recipe's best result in the save file.</summary>
    [Serializable]
    public class RecipeRecord
    {
        [SerializeField] private string _recipeId;
        [SerializeField] private float _bestScore;
        [SerializeField] private Rank _bestRank;
        [SerializeField] private int _attempts;

        /// <summary>For JsonUtility, which builds records while loading.</summary>
        public RecipeRecord()
        {
        }

        public RecipeRecord(string recipeId)
        {
            _recipeId = recipeId;
        }

        public string RecipeId => _recipeId;
        public float BestScore => _bestScore;
        public Rank BestRank => _bestRank;
        public int Attempts => _attempts;

        /// <summary>
        /// Counts the attempt and keeps the better result, so a worse run never lowers a rank (GDD 16.3: bestScore is
        /// max(existing, new), and a worse attempt changes nothing but the count). Returns true for a new best.
        /// </summary>
        public bool Record(float score, Rank rank)
        {
            _attempts++;
            if (_attempts > 1 && score <= _bestScore)
            {
                return false;
            }

            _bestScore = score;
            _bestRank = rank;
            return true;
        }
    }
}
