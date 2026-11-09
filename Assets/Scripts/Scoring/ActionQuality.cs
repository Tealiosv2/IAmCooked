namespace ImCooked.Scoring
{
    /// <summary>How well a single action went. Drives popups, sounds and visual results.</summary>
    public enum ActionQuality
    {
        Perfect,
        Good,
        Ok,
        Miss,

        /// <summary>The action did not count (e.g. a slice dropped too far from its slot) and must be retried.</summary>
        Rejected
    }
}
