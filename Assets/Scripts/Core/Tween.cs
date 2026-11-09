using System.Collections;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Minimal coroutine tweens for greybox animation. Each one stops quietly if its target is destroyed.</summary>
    public static class Tween
    {
        public static IEnumerator MoveTo(Transform target, Vector3 worldPosition, float seconds)
        {
            if (target == null)
            {
                yield break;
            }

            var from = target.position;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null)
                {
                    yield break;
                }

                target.position = Vector3.LerpUnclamped(from, worldPosition, Ease(t / seconds));
                yield return null;
            }

            if (target != null)
            {
                target.position = worldPosition;
            }
        }

        public static IEnumerator ScaleTo(Transform target, Vector3 localScale, float seconds)
        {
            if (target == null)
            {
                yield break;
            }

            var from = target.localScale;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null)
                {
                    yield break;
                }

                target.localScale = Vector3.LerpUnclamped(from, localScale, Ease(t / seconds));
                yield return null;
            }

            if (target != null)
            {
                target.localScale = localScale;
            }
        }

        public static IEnumerator RotateTo(Transform target, Quaternion localRotation, float seconds)
        {
            if (target == null)
            {
                yield break;
            }

            var from = target.localRotation;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null)
                {
                    yield break;
                }

                target.localRotation = Quaternion.SlerpUnclamped(from, localRotation, Ease(t / seconds));
                yield return null;
            }

            if (target != null)
            {
                target.localRotation = localRotation;
            }
        }

        public static IEnumerator Shake(Transform target, float seconds, float magnitude)
        {
            if (target == null)
            {
                yield break;
            }

            var origin = target.localPosition;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null)
                {
                    yield break;
                }

                var falloff = 1f - t / seconds;
                target.localPosition = origin + new Vector3(Mathf.Sin(t * 70f), 0f, Mathf.Cos(t * 55f)) * (magnitude * falloff);
                yield return null;
            }

            if (target != null)
            {
                target.localPosition = origin;
            }
        }

        /// <summary>Quick scale-up-and-back pop.</summary>
        public static IEnumerator Punch(Transform target, float amount, float seconds)
        {
            if (target == null)
            {
                yield break;
            }

            var origin = target.localScale;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null)
                {
                    yield break;
                }

                target.localScale = origin * (1f + amount * Mathf.Sin(t / seconds * Mathf.PI));
                yield return null;
            }

            if (target != null)
            {
                target.localScale = origin;
            }
        }

        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
