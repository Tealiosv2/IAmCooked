using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>Payload of <c>GameEvents.OnActionComplete</c>: the outcome of one player action.</summary>
    public readonly struct ActionResult
    {
        public ActionResult(float points, string label, ActionQuality quality, bool isScored, Vector3 worldPosition)
        {
            Points = points;
            Label = label;
            Quality = quality;
            IsScored = isScored;
            WorldPosition = worldPosition;
        }

        public float Points { get; }
        public string Label { get; }
        public ActionQuality Quality { get; }

        /// <summary>False for feedback-only actions that the scoring system ignores.</summary>
        public bool IsScored { get; }

        public Vector3 WorldPosition { get; }

        public static ActionResult FromTier(ScoreTier tier, Vector3 worldPosition)
        {
            return new ActionResult(tier.Points, tier.Label, tier.Quality, tier.Quality != ActionQuality.Rejected, worldPosition);
        }

        public static ActionResult Feedback(string label, ActionQuality quality, Vector3 worldPosition)
        {
            return new ActionResult(0f, label, quality, false, worldPosition);
        }
    }
}
