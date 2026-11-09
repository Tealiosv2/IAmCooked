using System.Collections.Generic;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>A recipe is an ordered list of mini-game steps plus its rank thresholds.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Recipe Definition", fileName = "Recipe")]
    public class RecipeDefinition : ScriptableObject
    {
        [SerializeField] private string _recipeId = "recipe";
        [SerializeField] private string _displayName = "New Recipe";
        [SerializeField, Min(1)] private int _chapter = 1;
        [SerializeField] private List<MiniGameConfig> _steps = new List<MiniGameConfig>();
        [SerializeField] private RankThresholds _rankThresholds = new RankThresholds();

        public string RecipeId => _recipeId;
        public string DisplayName => _displayName;
        public int Chapter => _chapter;
        public IReadOnlyList<MiniGameConfig> Steps => _steps;
        public RankThresholds RankThresholds => _rankThresholds;

#if UNITY_EDITOR
        private void OnValidate()
        {
            float sum = 0f;
            foreach (var step in _steps)
            {
                if (step != null)
                {
                    sum += step.Weight;
                }
            }

            if (_steps.Count > 0 && Mathf.Abs(sum - 1f) > 0.001f)
            {
                Debug.LogWarning($"[{name}] Step weights sum to {sum:0.###}, not 1. Totals are normalized by the sum.", this);
            }
        }
#endif
    }
}
