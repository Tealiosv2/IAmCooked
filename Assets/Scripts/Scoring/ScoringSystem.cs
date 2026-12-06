using System.Collections.Generic;
using ImCooked.Core;
using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>
    /// Listens to action and step events, turns per-action points into step scores, and publishes the
    /// weighted recipe total and rank through <see cref="GameEvents.OnScoreCalculated"/>.
    /// </summary>
    public class ScoringSystem : MonoBehaviour
    {
        private readonly List<float> _currentActions = new List<float>();
        private readonly List<StepScore> _stepScores = new List<StepScore>();

        public RecipeScore LastScore { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnRecipeStart += HandleRecipeStart;
            GameEvents.OnStepStart += HandleStepStart;
            GameEvents.OnActionComplete += HandleActionComplete;
            GameEvents.OnStepComplete += HandleStepComplete;
            GameEvents.OnRecipeComplete += HandleRecipeComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnRecipeStart -= HandleRecipeStart;
            GameEvents.OnStepStart -= HandleStepStart;
            GameEvents.OnActionComplete -= HandleActionComplete;
            GameEvents.OnStepComplete -= HandleStepComplete;
            GameEvents.OnRecipeComplete -= HandleRecipeComplete;
        }

        /// <summary>Turns a step's action points into its 0–100 score.</summary>
        public static float CalculateStepScore(IReadOnlyList<float> actionPoints, StepScoreMode mode)
        {
            if (mode == StepScoreMode.Unscored)
            {
                return 100f;
            }

            if (actionPoints.Count == 0)
            {
                return 0f;
            }

            float sum = 0f;
            foreach (var points in actionPoints)
            {
                sum += points;
            }

            var score = mode == StepScoreMode.ClampedSum ? sum : sum / actionPoints.Count;
            return Mathf.Clamp(score, 0f, 100f);
        }

        /// <summary>Weighted mean of step scores, rounded to two decimals so rank boundaries are exact.</summary>
        public static float CalculateRecipeTotal(IReadOnlyList<StepScore> steps)
        {
            float weighted = 0f;
            float weights = 0f;
            foreach (var step in steps)
            {
                weighted += step.Weighted;
                weights += step.Weight;
            }

            if (weights <= 0f)
            {
                return 0f;
            }

            return Mathf.Round(weighted / weights * 100f) / 100f;
        }

        private void HandleRecipeStart(RecipeDefinition recipe)
        {
            _stepScores.Clear();
            _currentActions.Clear();
            LastScore = null;
        }

        private void HandleStepStart(StepInfo step)
        {
            _currentActions.Clear();
        }

        private void HandleActionComplete(ActionResult result)
        {
            if (result.IsScored)
            {
                _currentActions.Add(result.Points);
            }
        }

        private void HandleStepComplete(StepInfo step)
        {
            var config = step.Config;
            var score = CalculateStepScore(_currentActions, config.ScoreMode);
            _stepScores.Add(new StepScore(config.DisplayName, config.Weight, score, config.ScoreMode != StepScoreMode.Unscored));
            _currentActions.Clear();
        }

        private void HandleRecipeComplete(RecipeDefinition recipe)
        {
            var total = CalculateRecipeTotal(_stepScores);
            var rank = recipe.RankThresholds.Evaluate(total);
            LastScore = new RecipeScore(recipe.DisplayName, _stepScores.ToArray(), total, rank);

            // The auto-save (GDD 16.3), written before the event goes out so the level map is up to date whenever a
            // listener leaves for it.
            if (!string.IsNullOrEmpty(recipe.RecipeId))
            {
                SaveService.Current.GetOrAdd(recipe.RecipeId).Record(total, rank);
                SaveService.Save();
            }

            GameEvents.RaiseScoreCalculated(LastScore);
        }
    }
}
