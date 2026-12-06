using System;
using System.Collections;
using ImCooked.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>
    /// Escape during a recipe pauses it (GDD 11.1): every timer stops, clicks stop reaching the game, and a menu offers
    /// Resume, Restart Recipe, Options and Quit to Cookbook. Escape again resumes, or closes Options first. Only between
    /// the recipe's start and its results; the results screen has its own buttons.
    /// </summary>
    // Runs before OptionsScreen, so the Escape that closes Options isn't also read here as "resume".
    [DefaultExecutionOrder(-10)]
    public class PauseScreen : MonoBehaviour
    {
        private const string DefaultCookbookScene = "LevelSelect";

        private static readonly Color TitleColor = new Color(0.89f, 0.27f, 0.22f);
        private static readonly Color ResumeColor = new Color(0.34f, 0.68f, 0.28f);
        private static readonly Color RestartColor = new Color(0.95f, 0.58f, 0.2f);
        private static readonly Color OptionsColor = new Color(0.27f, 0.52f, 0.78f);
        private static readonly Color QuitColor = new Color(0.58f, 0.54f, 0.5f);
        private static readonly Color HintColor = new Color(0.36f, 0.2f, 0.12f, 0.7f);

        [Tooltip("Scene loaded by Quit to Cookbook; empty means " + DefaultCookbookScene + ".")]
        [SerializeField] private string _cookbookSceneName = DefaultCookbookScene;

        [SerializeField, Min(0f)] private float _fadeSeconds = 0.35f;

        private ModalCard _menu;
        private OptionsScreen _options;
        private Text _hint;
        private bool _inRecipe;
        private bool _leaving;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            _hint = UiFactory.CreateText("Hint", transform, 26, TextAnchor.UpperRight, HintColor, FontStyle.Bold);
            UiFactory.Place(_hint.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -28f),
                new Vector2(320f, 40f));
            _hint.text = "Esc  ·  Pause";
            _hint.enabled = false;

            _menu = ModalCard.Create("Pause Menu", transform, new Vector2(560f, 600f), "Paused", TitleColor, null);
            AddMenuButton(0, "Resume", ResumeColor, Resume);
            AddMenuButton(1, "Restart Recipe", RestartColor, Restart);
            AddMenuButton(2, "Options", OptionsColor, OpenOptions);
            AddMenuButton(3, "Quit to Cookbook", QuitColor, Quit);

            var optionsLayer = UiFactory.CreateRect("Options Layer", transform);
            UiFactory.Stretch(optionsLayer);
            _options = optionsLayer.gameObject.AddComponent<OptionsScreen>();
            _options.Closed += HandleOptionsClosed;
        }

        private void OnEnable()
        {
            GameEvents.OnRecipeStart += HandleRecipeStart;
            GameEvents.OnRecipeComplete += HandleRecipeComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnRecipeStart -= HandleRecipeStart;
            GameEvents.OnRecipeComplete -= HandleRecipeComplete;

            // Leaving the scene must never strand the game frozen. Only the global state: the menus may be gone.
            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = 1f;
                PointerInput.Suppressed = false;
            }
        }

        private void Update()
        {
            var escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escape && _inRecipe && !_leaving && !_options.IsOpen)
            {
                SetPaused(!IsPaused);
            }
        }

        public void SetPaused(bool paused)
        {
            if (paused == IsPaused)
            {
                return;
            }

            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            PointerInput.Suppressed = paused;
            if (paused)
            {
                _menu.Show();
                StartCoroutine(_menu.PopIn());
            }
            else
            {
                _options.Hide();
                _menu.Hide();
            }
        }

        private void AddMenuButton(int index, string label, Color color, Action onClick)
        {
            // Four 88-high buttons stacked under the title bar, 18 apart.
            _menu.AddButton(label, color, 0f, 362f - index * 106f, 420f, onClick);
        }

        private void Resume()
        {
            SetPaused(false);
        }

        private void Restart()
        {
            SetPaused(false);
            GameEvents.RaiseRestartRequested();
        }

        private void OpenOptions()
        {
            _menu.Hide();
            _options.Show();
        }

        private void HandleOptionsClosed()
        {
            if (IsPaused && !_leaving)
            {
                _menu.Show();
            }
        }

        private void Quit()
        {
            var scene = string.IsNullOrEmpty(_cookbookSceneName) ? DefaultCookbookScene : _cookbookSceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"PauseScreen: scene '{scene}' is not in the build settings " +
                               "(I Am Cooked > Build Level Select adds it).", this);
                return;
            }

            StartCoroutine(QuitTo(scene));
        }

        // Still paused while the screen fades, so nothing in the recipe moves or scores on the way out.
        private IEnumerator QuitTo(string scene)
        {
            _leaving = true;
            _menu.Hide();
            _hint.enabled = false;
            GameEvents.RaiseFadeRequested(1f, _fadeSeconds);
            yield return new WaitForSecondsRealtime(_fadeSeconds);

            Time.timeScale = 1f;
            PointerInput.Suppressed = false;
            IsPaused = false;
            SceneManager.LoadScene(scene);
        }

        private void HandleRecipeStart(RecipeDefinition recipe)
        {
            _inRecipe = true;
            _hint.enabled = true;
        }

        private void HandleRecipeComplete(RecipeDefinition recipe)
        {
            _inRecipe = false;
            _hint.enabled = false;
        }
    }
}
