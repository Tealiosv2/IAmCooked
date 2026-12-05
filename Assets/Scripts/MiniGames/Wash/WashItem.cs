using ImCooked.Core;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>An ingredient waiting to be washed. Shows its progress as a bar and by brightening from dirty to clean.</summary>
    public class WashItem : MonoBehaviour
    {
        private const float BarWidth = 0.9f;

        private static readonly Color BarBackColor = new Color(0.12f, 0.12f, 0.14f);
        private static readonly Color BarFillColor = new Color(0.35f, 0.85f, 1f);

        private Renderer _body;
        private GameObject _bar;
        private Transform _barFill;

        public IngredientDefinition Ingredient { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public float Progress { get; private set; }
        public bool IsWashed { get; private set; }

        public void Initialize(IngredientDefinition ingredient, Renderer body, Vector3 homePosition)
        {
            Ingredient = ingredient;
            _body = body;
            HomePosition = homePosition;

            _bar = new GameObject("Progress Bar");
            _bar.transform.SetParent(transform, false);
            _bar.transform.localPosition = new Vector3(0f, ingredient.Size.y + 0.45f, 0f);
            Greybox.Create(PrimitiveType.Cube, "Back", _bar.transform, Vector3.zero, new Vector3(BarWidth, 0.09f, 0.06f), BarBackColor);
            _barFill = Greybox.Create(PrimitiveType.Cube, "Fill", _bar.transform, new Vector3(0f, 0f, -0.01f),
                new Vector3(0f, 0.1f, 0.06f), BarFillColor).transform;

            SetProgress(0f);
        }

        public void SetProgress(float progress)
        {
            Progress = Mathf.Clamp01(progress);
            IngredientVisuals.SetSkinColor(_body, Color.Lerp(Ingredient.RawColor, Ingredient.WashedColor, Progress));
            _bar.SetActive(Progress > 0f && !IsWashed);
            _barFill.localScale = new Vector3(BarWidth * Progress, 0.1f, 0.06f);
            _barFill.localPosition = new Vector3(-BarWidth * 0.5f * (1f - Progress), 0f, -0.01f);
        }

        public void MarkWashed()
        {
            SetProgress(1f);
            IsWashed = true;
            _bar.SetActive(false);
        }
    }
}
