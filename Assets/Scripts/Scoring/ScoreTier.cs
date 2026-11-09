using System;
using UnityEngine;

namespace ImCooked.Scoring
{
    /// <summary>One row of a scoring table, e.g. "Perfect: deviation up to 5% earns 100 points".</summary>
    [Serializable]
    public class ScoreTier
    {
        [SerializeField] private string _label = "Perfect!";

        [Tooltip("Largest deviation (inclusive) that still earns this tier. Units depend on the step.")]
        [SerializeField, Min(0f)] private float _maxDeviation;

        [SerializeField] private float _points = 100f;
        [SerializeField] private ActionQuality _quality = ActionQuality.Perfect;

        public ScoreTier()
        {
        }

        public ScoreTier(string label, float maxDeviation, float points, ActionQuality quality)
        {
            _label = label;
            _maxDeviation = maxDeviation;
            _points = points;
            _quality = quality;
        }

        public string Label => _label;
        public float MaxDeviation => _maxDeviation;
        public float Points => _points;
        public ActionQuality Quality => _quality;
    }
}
