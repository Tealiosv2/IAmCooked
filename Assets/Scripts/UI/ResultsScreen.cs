using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>Per-step score breakdown, recipe total and rank, with Retry and Back to Menu.</summary>
    public class ResultsScreen : MonoBehaviour
    {
        private const float RowHeight = 46f;

        private const string DefaultMenuScene = "LevelSelect";

        [Tooltip("Scene loaded by Back to Menu; empty means " + DefaultMenuScene + ". If the scene is not in the " +
                 "build settings, the button restarts the recipe.")]
        [SerializeField] private string _menuSceneName = DefaultMenuScene;

        private GameObject _panel;
        private Text _title;
        private RectTransform _rows;
        private Text _rank;

        private void Awake()
        {
            var panel = UiFactory.CreatePanel("Results Panel", transform, new Color(0.08f, 0.07f, 0.07f, 0.88f));
            UiFactory.Place(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(720f, 900f));
            _panel = panel.gameObject;

            _title = UiFactory.CreateText("Title", panel.transform, 44, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
            UiFactory.PlaceRow(_title.rectTransform, 30f, 60f, 30f);

            _rows = UiFactory.CreateRect("Rows", panel.transform);
            UiFactory.PlaceRow(_rows, 110f, RowHeight * 8f, 40f);

            _rank = UiFactory.CreateText("Rank", panel.transform, 92, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            UiFactory.PlaceRow(_rank.rectTransform, 520f, 130f, 30f);
            UiFactory.AddOutline(_rank);

            var retry = UiFactory.CreateButton("Retry", panel.transform, "Retry", new Color(0.85f, 0.45f, 0.2f));
            UiFactory.Place((RectTransform)retry.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 50f), new Vector2(290f, 84f));
            retry.onClick.AddListener(HandleRetry);

            var menu = UiFactory.CreateButton("Back To Menu", panel.transform, "Back to Menu", new Color(0.3f, 0.32f, 0.36f));
            UiFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 50f), new Vector2(290f, 84f));
            menu.onClick.AddListener(HandleMenu);

            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnScoreCalculated += Show;
            GameEvents.OnRecipeStart += HandleRecipeStart;
        }

        private void OnDisable()
        {
            GameEvents.OnScoreCalculated -= Show;
            GameEvents.OnRecipeStart -= HandleRecipeStart;
        }

        private void Show(RecipeScore score)
        {
            _panel.SetActive(true);
            _title.text = $"{score.RecipeName} — Results";

            foreach (Transform row in _rows)
            {
                Destroy(row.gameObject);
            }

            var index = 0;
            AddRow(index++, "Step", "Weight", "Score", new Color(0.7f, 0.7f, 0.7f), FontStyle.Bold);
            var weightSum = 0f;
            foreach (var step in score.Steps)
            {
                weightSum += step.Weight;
                AddRow(index++, step.StepName, $"{step.Weight * 100f:0.#}%", step.IsScored ? $"{step.Score:0.#}" : "—",
                    Color.white, FontStyle.Normal);
            }

            AddRow(index, "Total", $"{weightSum * 100f:0.#}%", $"{score.Total:0.##}", new Color(1f, 0.86f, 0.35f), FontStyle.Bold);

            _rank.text = RankLabel(score.Rank);
            _rank.color = RankColor(score.Rank);
        }

        private void AddRow(int index, string step, string weight, string value, Color color, FontStyle style)
        {
            var row = UiFactory.CreateRect($"Row {index}", _rows);
            UiFactory.PlaceRow(row, index * RowHeight, RowHeight, 0f);

            var stepText = UiFactory.CreateText("Step", row, 28, TextAnchor.MiddleLeft, color, style);
            SetColumn(stepText.rectTransform, 0f, 0.56f);
            stepText.text = step;

            var weightText = UiFactory.CreateText("Weight", row, 28, TextAnchor.MiddleRight, color, style);
            SetColumn(weightText.rectTransform, 0.56f, 0.78f);
            weightText.text = weight;

            var valueText = UiFactory.CreateText("Score", row, 28, TextAnchor.MiddleRight, color, style);
            SetColumn(valueText.rectTransform, 0.78f, 1f);
            valueText.text = value;
        }

        private static void SetColumn(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void HandleRecipeStart(RecipeDefinition recipe)
        {
            _panel.SetActive(false);
        }

        private void HandleRetry()
        {
            GameEvents.RaiseRestartRequested();
        }

        private void HandleMenu()
        {
            var menuScene = string.IsNullOrEmpty(_menuSceneName) ? DefaultMenuScene : _menuSceneName;
            if (Application.CanStreamedLevelBeLoaded(menuScene))
            {
                SceneManager.LoadScene(menuScene);
                return;
            }

            Debug.Log($"ResultsScreen: menu scene '{menuScene}' is not in the build settings " +
                      "(I Am Cooked > Build Level Select adds it), restarting the recipe.");
            GameEvents.RaiseRestartRequested();
        }

        private static string RankLabel(Rank rank)
        {
            switch (rank)
            {
                case Rank.Gold:
                    return "GOLD";
                case Rank.Silver:
                    return "SILVER";
                case Rank.Bronze:
                    return "BRONZE";
                default:
                    return "NO RANK";
            }
        }

        private static Color RankColor(Rank rank)
        {
            switch (rank)
            {
                case Rank.Gold:
                    return new Color(1f, 0.82f, 0.2f);
                case Rank.Silver:
                    return new Color(0.82f, 0.84f, 0.88f);
                case Rank.Bronze:
                    return new Color(0.82f, 0.52f, 0.26f);
                default:
                    return new Color(0.6f, 0.6f, 0.6f);
            }
        }
    }
}
