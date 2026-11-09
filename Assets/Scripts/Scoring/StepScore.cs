namespace ImCooked.Scoring
{
    /// <summary>Final 0–100 score for one recipe step, plus its weight in the recipe total.</summary>
    public class StepScore
    {
        public StepScore(string stepName, float weight, float score, bool isScored)
        {
            StepName = stepName;
            Weight = weight;
            Score = score;
            IsScored = isScored;
        }

        public string StepName { get; }
        public float Weight { get; }
        public float Score { get; }
        public bool IsScored { get; }
        public float Weighted => Score * Weight;
    }
}
