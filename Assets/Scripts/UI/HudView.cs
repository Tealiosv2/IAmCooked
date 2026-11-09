using ImCooked.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>Top-left panel with the current step, its instructions and a live status line.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private Vector2 _panelSize = new Vector2(660f, 168f);

        private GameObject _panel;
        private Text _title;
        private Text _instructions;
        private Text _status;
        private string _recipeName = "";

        private void Awake()
        {
            var panel = UiFactory.CreatePanel("Step Panel", transform, new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), _panelSize);
            _panel = panel.gameObject;

            _title = UiFactory.CreateText("Title", panel.transform, 26, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
            UiFactory.PlaceRow(_title.rectTransform, 12f, 34f, 18f);
            _instructions = UiFactory.CreateText("Instructions", panel.transform, 20, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.9f));
            UiFactory.PlaceRow(_instructions.rectTransform, 50f, 64f, 18f);
            _status = UiFactory.CreateText("Status", panel.transform, 24, TextAnchor.UpperLeft, new Color(1f, 0.86f, 0.35f), FontStyle.Bold);
            UiFactory.PlaceRow(_status.rectTransform, 122f, 34f, 18f);

            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnRecipeStart += HandleRecipeStart;
            GameEvents.OnStepStart += HandleStepStart;
            GameEvents.OnStatusChanged += HandleStatusChanged;
            GameEvents.OnRecipeComplete += HandleRecipeComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnRecipeStart -= HandleRecipeStart;
            GameEvents.OnStepStart -= HandleStepStart;
            GameEvents.OnStatusChanged -= HandleStatusChanged;
            GameEvents.OnRecipeComplete -= HandleRecipeComplete;
        }

        private void HandleRecipeStart(RecipeDefinition recipe)
        {
            _recipeName = recipe.DisplayName;
            _panel.SetActive(true);
        }

        private void HandleStepStart(StepInfo step)
        {
            _panel.SetActive(true);
            _title.text = $"{_recipeName}  ·  Step {step.Index + 1}/{step.Count}: {step.Config.DisplayName}";
            _instructions.text = step.Config.Instructions;
            _status.text = "";
        }

        private void HandleStatusChanged(string status)
        {
            _status.text = status;
        }

        private void HandleRecipeComplete(RecipeDefinition recipe)
        {
            _panel.SetActive(false);
        }
    }
}
