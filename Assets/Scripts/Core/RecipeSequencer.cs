using System.Collections;
using ImCooked.MiniGames;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Plays a <see cref="RecipeDefinition"/>: runs each step's mini-game in order, then shows the finished dish
    /// while the results screen is up.
    /// </summary>
    public class RecipeSequencer : MonoBehaviour
    {
        [SerializeField] private RecipeDefinition _recipe;
        [SerializeField] private Camera _camera;
        [SerializeField] private bool _playOnStart = true;

        [Tooltip("Debug: jump straight to this step (0-based). Skipped steps score zero; unscored steps still count as 100.")]
        [SerializeField, Min(0)] private int _startAtStep;

        [SerializeField, Min(0f)] private float _fadeSeconds = 0.35f;

        [Tooltip("Camera pose for the finished dish behind the results screen.")]
        [SerializeField] private CameraView _resultsView = new CameraView(new Vector3(2.2f, 5.6f, -4.6f), new Vector3(50f, 0f, 0f), 40f);

        private Transform _stage;
        private Coroutine _run;

        public RecipeDefinition Recipe => _recipe;
        public RecipeContext Context { get; private set; }
        public MiniGameBase CurrentMiniGame { get; private set; }
        public bool IsRunning { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnRestartRequested += Restart;
        }

        private void OnDisable()
        {
            GameEvents.OnRestartRequested -= Restart;
        }

        private void Start()
        {
            // Skip if something already called Play before this first frame.
            if (_playOnStart && _recipe != null && _run == null)
            {
                Play(_recipe);
            }
        }

        public void Play(RecipeDefinition recipe)
        {
            if (recipe == null)
            {
                Debug.LogError("RecipeSequencer: no recipe to play.", this);
                return;
            }

            _recipe = recipe;
            if (_run != null)
            {
                StopCoroutine(_run);
            }

            ClearStage();
            _run = StartCoroutine(RunRecipe());
        }

        private void Restart()
        {
            Play(_recipe);
        }

        private IEnumerator RunRecipe()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            IsRunning = true;
            Context = new RecipeContext(_recipe, _camera);
            GameEvents.RaiseFadeRequested(1f, 0f);
            GameEvents.RaiseRecipeStart(_recipe);

            var steps = _recipe.Steps;
            for (var i = 0; i < steps.Count; i++)
            {
                var config = steps[i];
                if (config == null)
                {
                    Debug.LogWarning($"{_recipe.name}: step {i + 1} is empty, skipping it.", _recipe);
                    continue;
                }

                var step = new StepInfo(i, steps.Count, config);
                if (i < _startAtStep)
                {
                    GameEvents.RaiseStepStart(step);
                    GameEvents.RaiseStepComplete(step);
                    continue;
                }

                var host = new GameObject($"Step {i + 1} - {config.DisplayName}");
                host.transform.SetParent(_stage, false);
                config.CameraView.ApplyTo(_camera);

                var miniGame = config.CreateMiniGame(host);
                CurrentMiniGame = miniGame;
                GameEvents.RaiseStepStart(step);
                miniGame.Begin(step, Context);
                GameEvents.RaiseFadeRequested(0f, _fadeSeconds);

                while (miniGame != null && !miniGame.IsComplete)
                {
                    yield return null;
                }

                GameEvents.RaiseStepComplete(step);
                GameEvents.RaiseFadeRequested(1f, _fadeSeconds);
                yield return new WaitForSeconds(_fadeSeconds);

                CurrentMiniGame = null;
                Destroy(host);
            }

            ShowFinishedDish();
            GameEvents.RaiseFadeRequested(0f, _fadeSeconds);
            IsRunning = false;
            _run = null;
            GameEvents.RaiseRecipeComplete(_recipe);
        }

        private void ShowFinishedDish()
        {
            var presentation = new GameObject("Finished Dish").transform;
            presentation.SetParent(_stage, false);
            Greybox.Create(PrimitiveType.Cube, "Table", presentation, new Vector3(0f, -0.1f, 0f),
                new Vector3(12f, 0.2f, 8f), new Color(0.62f, 0.45f, 0.3f));
            DishView.CreateFrom(Context.Dish, presentation, Vector3.zero);
            _resultsView.ApplyTo(_camera);
        }

        private void ClearStage()
        {
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }

            // Steps build their stations at the world origin, so the stage must sit there.
            _stage = new GameObject("Stage").transform;
            _stage.SetParent(transform, false);
            _stage.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            CurrentMiniGame = null;
        }
    }
}
