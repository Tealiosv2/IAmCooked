using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Unscored drag step (Wash): hold each ingredient under the tap until it is clean.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Wash Step", fileName = "WashStep")]
    public class WashStepConfig : MiniGameConfig
    {
        [Tooltip("Ingredients lined up beside the sink. Empty = one of each ingredient picked earlier.")]
        [SerializeField] private List<IngredientDefinition> _ingredients = new List<IngredientDefinition>();

        [SerializeField, Min(0.1f)] private float _washSeconds = 1.5f;

        [Tooltip("Horizontal distance from the water stream that still counts as under it.")]
        [SerializeField, Min(0.05f)] private float _streamRadius = 0.65f;

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(0f, 5.4f, -6.4f), new Vector3(38f, 0f, 0f), 45f);

        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;
        public float WashSeconds => _washSeconds;
        public float StreamRadius => _streamRadius;

        public override StepScoreMode ScoreMode => StepScoreMode.Unscored;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<WashMiniGame>();
        }
    }
}
