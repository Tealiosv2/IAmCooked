using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Timed-tap step: a meter runs from start to end over a duration; tap as close to the target value as possible.
    /// If the meter reaches the end untouched it auto-triggers at the end value.
    /// </summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Steps/Timed Tap Step", fileName = "TimedTapStep")]
    public class TimedTapStepConfig : MiniGameConfig
    {
        [Header("Meter")]
        [SerializeField] private string _meterLabel = "Temperature";
        [SerializeField] private string _unitSuffix = "°C";
        [SerializeField] private float _startValue = 100f;
        [SerializeField] private float _endValue = 250f;
        [SerializeField, Min(0.1f)] private float _duration = 5f;
        [SerializeField] private float _targetValue = 190f;

        [Tooltip("From this value on, the oven window flashes a warning orange. Set it below the start value to turn it off.")]
        [SerializeField] private float _warningValue = -1f;

        [Tooltip("Pause before the meter starts moving.")]
        [SerializeField, Min(0f)] private float _startDelay = 0.8f;

        [Tooltip("Deviation = |value at tap - target|, in meter units.")]
        [SerializeField] private ScoreTierTable _tiers = new ScoreTierTable(
            new ScoreTier("Miss", 0f, 10f, ActionQuality.Miss),
            new ScoreTier("Perfect!", 6f, 100f, ActionQuality.Perfect),
            new ScoreTier("Good!", 15f, 70f, ActionQuality.Good),
            new ScoreTier("OK...", 30f, 40f, ActionQuality.Ok));

        [Header("Oven")]
        [SerializeField] private OvenAction _ovenAction = OvenAction.LoadDish;

        [Tooltip("This step's result decides how baked the dish looks.")]
        [SerializeField] private bool _setsDoneness;

        [SerializeField] private CameraView _cameraView = new CameraView(new Vector3(0f, 1.7f, -6.6f), new Vector3(8f, 0f, 0f), 45f);

        public string MeterLabel => _meterLabel;
        public string UnitSuffix => _unitSuffix;
        public float StartValue => _startValue;
        public float EndValue => _endValue;
        public float Duration => _duration;
        public float TargetValue => _targetValue;
        public float WarningValue => _warningValue;
        public float StartDelay => _startDelay;
        public ScoreTierTable Tiers => _tiers;
        public OvenAction OvenAction => _ovenAction;
        public bool SetsDoneness => _setsDoneness;

        public override StepScoreMode ScoreMode => StepScoreMode.Average;
        public override CameraView CameraView => _cameraView;

        public override MiniGameBase CreateMiniGame(GameObject host)
        {
            return host.AddComponent<TimedTapMiniGame>();
        }
    }
}
