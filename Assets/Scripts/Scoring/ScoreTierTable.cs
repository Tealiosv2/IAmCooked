using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>
    /// Maps a measured deviation to a scoring tier. The tightest tier that contains the deviation wins;
    /// anything beyond every tier gets the fallback (a low-scoring miss, or a rejected retry).
    /// </summary>
    [Serializable]
    public class ScoreTierTable
    {
        [SerializeField] private List<ScoreTier> _tiers = new List<ScoreTier>();
        [SerializeField] private ScoreTier _fallback = new ScoreTier("Miss", 0f, 10f, ActionQuality.Miss);

        public ScoreTierTable()
        {
        }

        public ScoreTierTable(ScoreTier fallback, params ScoreTier[] tiers)
        {
            _fallback = fallback;
            _tiers = new List<ScoreTier>(tiers);
        }

        public IReadOnlyList<ScoreTier> Tiers => _tiers;
        public ScoreTier Fallback => _fallback;

        public ScoreTier Evaluate(float deviation)
        {
            deviation = Mathf.Abs(deviation);
            ScoreTier best = null;
            foreach (var tier in _tiers)
            {
                if (tier == null || deviation > tier.MaxDeviation)
                {
                    continue;
                }

                if (best == null || tier.MaxDeviation < best.MaxDeviation)
                {
                    best = tier;
                }
            }

            return best ?? _fallback;
        }
    }
}
