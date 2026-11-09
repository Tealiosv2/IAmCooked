using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Tap-select step (Pick): tap every good ingredient in a grid, avoid the bad ones.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Tap Select Step", fileName = "TapSelectStep")]
    public class TapSelectStepConfig : MiniGameConfig
    {
        [Tooltip("Spawns in grid order: left to right, back row first. The step ends when every good one is picked.")]
        [SerializeField] private List<PickSpawn> _spawns = new List<PickSpawn>();

        [SerializeField, Min(1)] private int _columns = 4;
        [SerializeField] private Vector2 _spacing = new Vector2(2.3f, 2.1f);

        [Header("Scoring")]
        [SerializeField] private float _goodPickPoints = 12.5f;
        [SerializeField] private float _badPickPoints = -10f;

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(-0.8f, 12f, -4.6f), new Vector3(70f, 0f, 0f), 45f);

        public IReadOnlyList<PickSpawn> Spawns => _spawns;
        public int Columns => _columns;
        public Vector2 Spacing => _spacing;
        public float GoodPickPoints => _goodPickPoints;
        public float BadPickPoints => _badPickPoints;

        public override StepScoreMode ScoreMode => StepScoreMode.ClampedSum;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<TapSelectMiniGame>();
        }
    }
}
