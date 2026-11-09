using System.Collections;
using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>Floats each action's label ("Perfect!", "Yuck!") up from where it happened.</summary>
    public class ScorePopupView : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _lifetime = 0.9f;
        [SerializeField] private float _rise = 70f;
        [SerializeField] private int _fontSize = 46;

        private void OnEnable()
        {
            GameEvents.OnActionComplete += HandleActionComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnActionComplete -= HandleActionComplete;
        }

        private void HandleActionComplete(ActionResult result)
        {
            var worldCamera = Camera.main;
            if (string.IsNullOrEmpty(result.Label) || worldCamera == null)
            {
                return;
            }

            var screenPoint = worldCamera.WorldToScreenPoint(result.WorldPosition);
            if (screenPoint.z < 0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, null, out var localPoint))
            {
                return;
            }

            var text = UiFactory.CreateText("Popup", transform, _fontSize, TextAnchor.MiddleCenter, QualityPalette.For(result.Quality), FontStyle.Bold);
            text.text = result.Label;
            UiFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), localPoint, new Vector2(420f, 80f));
            UiFactory.AddOutline(text);
            StartCoroutine(Animate(text));
        }

        private IEnumerator Animate(Text text)
        {
            var rect = text.rectTransform;
            var start = rect.anchoredPosition;
            var color = text.color;
            for (var t = 0f; t < _lifetime; t += Time.deltaTime)
            {
                var progress = t / _lifetime;
                rect.anchoredPosition = start + Vector2.up * (_rise * Tween.Ease(progress));
                rect.localScale = Vector3.one * (1f + 0.25f * Mathf.Max(0f, 1f - progress * 5f));
                color.a = 1f - progress * progress;
                text.color = color;
                yield return null;
            }

            Destroy(text.gameObject);
        }
    }
}
