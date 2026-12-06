using System.Collections;
using ImCooked.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ImCooked.UI
{
    /// <summary>Full-screen black overlay that fades on request between steps.</summary>
    public class ScreenFader : MonoBehaviour
    {
        private Image _image;
        private Coroutine _fade;

        private void Awake()
        {
            _image = UiFactory.CreatePanel("Fade", transform, Color.black);
            UiFactory.Stretch(_image.rectTransform);
            SetAlpha(0f);
        }

        private void OnEnable()
        {
            GameEvents.OnFadeRequested += Fade;
        }

        private void OnDisable()
        {
            GameEvents.OnFadeRequested -= Fade;
        }

        private void Fade(float alpha, float seconds)
        {
            if (_fade != null)
            {
                StopCoroutine(_fade);
                _fade = null;
            }

            if (seconds <= 0f || !isActiveAndEnabled)
            {
                SetAlpha(alpha);
                return;
            }

            _fade = StartCoroutine(FadeRoutine(alpha, seconds));
        }

        private IEnumerator FadeRoutine(float alpha, float seconds)
        {
            var from = _image.color.a;
            // Unscaled, so the fade out of a paused recipe (Quit to Cookbook) still runs.
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(from, alpha, t / seconds));
                yield return null;
            }

            SetAlpha(alpha);
            _fade = null;
        }

        private void SetAlpha(float alpha)
        {
            var color = _image.color;
            color.a = alpha;
            _image.color = color;
            _image.enabled = alpha > 0.001f;
        }
    }
}
