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

        [Tooltip("The finished dish as served, shown on the results screen.")]
        [SerializeField] private GameObject _platedModel;

        [Tooltip("The dish the player assembles in the Arrange step and bakes in the Oven steps. Empty to assemble " +
                 "the plated model.")]
        [SerializeField] private GameObject _assemblyModel;

        public string RecipeId => _recipeId;
        public string DisplayName => _displayName;
        public int Chapter => _chapter;
        public IReadOnlyList<MiniGameConfig> Steps => _steps;
        public RankThresholds RankThresholds => _rankThresholds;
        public GameObject PlatedModel => _platedModel;

        /// <summary>The model the Arrange and Oven steps show: the assembly model, or the plated model without one.</summary>
        public GameObject AssemblyModel => _assemblyModel != null ? _assemblyModel : _platedModel;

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
