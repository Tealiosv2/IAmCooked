using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Drag step (Arrange): drop each slice on the next glowing slot of a spiral in the baking dish.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Arrange Step", fileName = "ArrangeStep")]
    public class ArrangeStepConfig : MiniGameConfig
    {
        [SerializeField, Min(1)] private int _slotCount = 12;
        [SerializeField, Min(0.5f)] private float _dishRadius = 1.9f;
        [SerializeField, Min(0.1f)] private float _sliceDiameter = 0.6f;

        [Header("Spiral (outside in)")]
        [SerializeField] private float _outerRadius = 1.4f;
        [SerializeField] private float _innerRadius = 0.25f;
        [SerializeField] private float _degreesPerSlot = 52f;

        [Tooltip("Deviation = distance from the drop point to the slot centre, as a fraction of the slice width. " +
                 "Beyond the last tier the slice goes back to the tray.")]
        [SerializeField] private ScoreTierTable _tiers = new ScoreTierTable(
            new ScoreTier("Too far!", 0f, 0f, ActionQuality.Rejected),
            new ScoreTier("Perfect!", 0.1f, 100f, ActionQuality.Perfect),
            new ScoreTier("Good!", 0.25f, 70f, ActionQuality.Good),
            new ScoreTier("OK...", 0.5f, 40f, ActionQuality.Ok));

        [Tooltip("How much of the placement error stays visible after the slice snaps into its slot.")]
        [SerializeField, Range(0f, 1f)] private float _residualOffset = 0.5f;

        [Tooltip("Used when no slices were prepared earlier, e.g. when starting the recipe at this step.")]
        [SerializeField] private List<IngredientDefinition> _fallbackIngredients = new List<IngredientDefinition>();

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(0f, 8.2f, -0.15f), new Vector3(90f, 0f, 0f), 40f);

        public int SlotCount => _slotCount;
        public float DishRadius => _dishRadius;
        public float SliceDiameter => _sliceDiameter;
        public float OuterRadius => _outerRadius;
        public float InnerRadius => _innerRadius;
        public float DegreesPerSlot => _degreesPerSlot;
        public ScoreTierTable Tiers => _tiers;
        public float ResidualOffset => _residualOffset;
        public IReadOnlyList<IngredientDefinition> FallbackIngredients => _fallbackIngredients;

        public override StepScoreMode ScoreMode => StepScoreMode.Average;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<ArrangeMiniGame>();
        }
    }
}
