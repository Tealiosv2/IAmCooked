using System;
using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>Minimum recipe totals (inclusive) for each rank.</summary>
    [Serializable]
    public class RankThresholds
    {
        [SerializeField, Range(0f, 100f)] private float _gold = 90f;
        [SerializeField, Range(0f, 100f)] private float _silver = 75f;
        [SerializeField, Range(0f, 100f)] private float _bronze = 50f;

        public RankThresholds()
        {
        }

        public RankThresholds(float gold, float silver, float bronze)
        {
            _gold = gold;
            _silver = silver;
            _bronze = bronze;
        }

        public float Gold => _gold;
        public float Silver => _silver;
        public float Bronze => _bronze;

        public Rank Evaluate(float total)
        {
            if (total >= _gold)
            {
                return Rank.Gold;
            }

            if (total >= _silver)
            {
                return Rank.Silver;
            }

            return total >= _bronze ? Rank.Bronze : Rank.None;
        }
    }
}
