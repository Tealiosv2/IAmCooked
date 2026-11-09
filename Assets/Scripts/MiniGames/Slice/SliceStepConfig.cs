using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Drag step (Slice): swipe across each ingredient along the guide lines.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Slice Step", fileName = "SliceStep")]
    public class SliceStepConfig : MiniGameConfig
    {
        [Tooltip("Ingredients brought to the board one at a time. Empty = one of each ingredient picked earlier.")]
        [SerializeField] private List<IngredientDefinition> _ingredients = new List<IngredientDefinition>();

        [SerializeField, Min(1)] private int _cutsPerIngredient = 3;

        [Tooltip("Ingredients are scaled to this length on the board (within the max thickness) so tolerances feel the same.")]
        [SerializeField, Min(0.5f)] private float _displayLength = 2f;

        [SerializeField, Min(0.2f)] private float _maxDisplayThickness = 1.2f;

        [Tooltip("Deviation = distance from the swipe midpoint to the guide line, as a fraction of the ingredient's length.")]
        [SerializeField] private ScoreTierTable _tiers = new ScoreTierTable(
            new ScoreTier("Miss", 0f, 10f, ActionQuality.Miss),
            new ScoreTier("Perfect!", 0.05f, 100f, ActionQuality.Perfect),
            new ScoreTier("Good!", 0.12f, 70f, ActionQuality.Good),
            new ScoreTier("OK...", 0.25f, 40f, ActionQuality.Ok));

        [Tooltip("Fraction of the ingredient's thickness a swipe must cross to count as a cut.")]
        [SerializeField, Range(0.1f, 1f)] private float _minSwipeCoverage = 0.6f;

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(0f, 4.4f, -0.4f), new Vector3(90f, 0f, 0f), 40f);

        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;
        public int CutsPerIngredient => _cutsPerIngredient;
        public float DisplayLength => _displayLength;
        public float MaxDisplayThickness => _maxDisplayThickness;
        public ScoreTierTable Tiers => _tiers;
        public float MinSwipeCoverage => _minSwipeCoverage;

        public override StepScoreMode ScoreMode => StepScoreMode.Average;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<SliceMiniGame>();
        }
    }
}
