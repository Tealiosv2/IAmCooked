namespace ImCooked.Scoring
{
    /// <summary>How a step turns its per-action points into a 0–100 step score.</summary>
    public enum StepScoreMode
    {
        /// <summary>Mean of all action scores (Slice, Arrange, Oven).</summary>
        Average,

        /// <summary>Sum of action points clamped to 0–100 (Pick: +12.5 per good, −10 per bad).</summary>
        ClampedSum,

        /// <summary>Pacing step that always counts as 100 (Wash).</summary>
        Unscored
    }
}
