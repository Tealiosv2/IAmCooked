using System.Collections.Generic;

namespace ImCooked.Scoring
{
    /// <summary>Payload of <c>GameEvents.OnScoreCalculated</c>: the per-step breakdown and final rank.</summary>
    public class RecipeScore
    {
        public RecipeScore(string recipeName, IReadOnlyList<StepScore> steps, float total, Rank rank)
        {
            RecipeName = recipeName;
            Steps = steps;
            Total = total;
            Rank = rank;
        }

        public string RecipeName { get; }
        public IReadOnlyList<StepScore> Steps { get; }
        public float Total { get; }
        public Rank Rank { get; }
    }
}
