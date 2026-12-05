using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Drag step (Arrange): the recipe's plated model waits with its slices see-through; drag each slice from the tray
    /// onto a see-through slice of the same ingredient.
    /// </summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Arrange Step", fileName = "ArrangeStep")]
    public class ArrangeStepConfig : MiniGameConfig
    {
        [Header("Layout")]
        [SerializeField] private Vector3 _dishPosition = new Vector3(-0.7f, 0f, 0.6f);
        [SerializeField] private float _dishYaw = -90f;

        [Tooltip("Size of the recipe's plated model on the table (1 = as modelled).")]
        [SerializeField, Min(0.1f)] private float _dishScale = 2.3f;

        [Tooltip("Centre of the tray, which holds one pile per ingredient in a column running away from the camera.")]
        [SerializeField] private Vector3 _trayPosition = new Vector3(3.5f, 0f, 0.4f);

        [Tooltip("How wide the slices in the tray are.")]
        [SerializeField, Min(0.1f)] private float _sliceDiameter = 0.6f;

        [Header("Scoring")]
        [Tooltip("Deviation = distance on screen from the drop to the centre of the nearest matching spot, as a " +
                 "fraction of the spot's width. Beyond the last tier the slice goes back to the tray.")]
        [SerializeField] private ScoreTierTable _tiers = new ScoreTierTable(
            new ScoreTier("Too far!", 0f, 0f, ActionQuality.Rejected),
            new ScoreTier("Perfect!", 0.12f, 100f, ActionQuality.Perfect),
            new ScoreTier("Good!", 0.25f, 70f, ActionQuality.Good),
            new ScoreTier("OK...", 0.5f, 40f, ActionQuality.Ok));

        [Tooltip("How much of the placement error stays visible after the slice snaps into place.")]
        [SerializeField, Range(0f, 1f)] private float _residualOffset = 0.5f;

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(1f, 5.6f, -4.2f), new Vector3(48f, 0f, 0f), 40f);

        public Vector3 DishPosition => _dishPosition;
        public float DishYaw => _dishYaw;
        public float DishScale => _dishScale;
        public Vector3 TrayPosition => _trayPosition;
        public float SliceDiameter => _sliceDiameter;
        public ScoreTierTable Tiers => _tiers;
        public float ResidualOffset => _residualOffset;

        public override StepScoreMode ScoreMode => StepScoreMode.Average;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<ArrangeMiniGame>();
        }
    }
}
