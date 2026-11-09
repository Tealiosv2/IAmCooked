using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Shared feedback colors per action quality (popups, gauge flashes, results).</summary>
    public static class QualityPalette
    {
        public static Color For(ActionQuality quality)
        {
            switch (quality)
            {
                case ActionQuality.Perfect:
                    return new Color(1f, 0.84f, 0.2f);
                case ActionQuality.Good:
                    return new Color(0.45f, 0.9f, 0.4f);
                case ActionQuality.Ok:
                    return new Color(1f, 0.6f, 0.25f);
                case ActionQuality.Miss:
                    return new Color(0.95f, 0.3f, 0.28f);
                default:
                    return new Color(0.85f, 0.85f, 0.85f);
            }
        }
    }
}
