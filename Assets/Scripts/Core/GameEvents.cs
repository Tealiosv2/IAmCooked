using System;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Global event hub. Systems publish and subscribe here instead of holding references to each other.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<RecipeDefinition> OnRecipeStart;
        public static event Action<StepInfo> OnStepStart;
        public static event Action<ActionInfo> OnActionStart;
        public static event Action<ActionResult> OnActionComplete;
        public static event Action<StepInfo> OnStepComplete;
        public static event Action<RecipeDefinition> OnRecipeComplete;
        public static event Action<RecipeScore> OnScoreCalculated;

        /// <summary>Short HUD status line for the current step, e.g. "Picked 3/8".</summary>
        public static event Action<string> OnStatusChanged;

        /// <summary>Requests a screen fade to an alpha (first arg) over a duration in seconds (second arg).</summary>
        public static event Action<float, float> OnFadeRequested;

        public static event Action OnRestartRequested;

        /// <summary>An option changed on the Options screen; read the new values from SaveService.Current.Options.</summary>
        public static event Action OnOptionsChanged;

        public static void RaiseRecipeStart(RecipeDefinition recipe) => OnRecipeStart?.Invoke(recipe);
        public static void RaiseStepStart(StepInfo step) => OnStepStart?.Invoke(step);
        public static void RaiseActionStart(ActionInfo action) => OnActionStart?.Invoke(action);
        public static void RaiseActionComplete(ActionResult result) => OnActionComplete?.Invoke(result);
        public static void RaiseStepComplete(StepInfo step) => OnStepComplete?.Invoke(step);
        public static void RaiseRecipeComplete(RecipeDefinition recipe) => OnRecipeComplete?.Invoke(recipe);
        public static void RaiseScoreCalculated(RecipeScore score) => OnScoreCalculated?.Invoke(score);
        public static void RaiseStatusChanged(string status) => OnStatusChanged?.Invoke(status);
        public static void RaiseFadeRequested(float alpha, float seconds) => OnFadeRequested?.Invoke(alpha, seconds);
        public static void RaiseRestartRequested() => OnRestartRequested?.Invoke();
        public static void RaiseOptionsChanged() => OnOptionsChanged?.Invoke();

        // Static events outlive a play session when domain reload is disabled, so clear them on every entry.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSubscribers()
        {
            OnRecipeStart = null;
            OnStepStart = null;
            OnActionStart = null;
            OnActionComplete = null;
            OnStepComplete = null;
            OnRecipeComplete = null;
            OnScoreCalculated = null;
            OnStatusChanged = null;
            OnFadeRequested = null;
            OnRestartRequested = null;
            OnOptionsChanged = null;
        }
    }
}
