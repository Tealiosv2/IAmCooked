using ImCooked.Core;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>
    /// Base for every recipe step. The sequencer adds a subclass to a host object, calls <see cref="Begin"/>, and waits
    /// for <see cref="IsComplete"/>. Subclasses build their station under their own transform (so it is cleaned up
    /// with the host) and report actions through <see cref="GameEvents"/>.
    /// </summary>
    public abstract class MiniGameBase : MonoBehaviour
    {
        public bool IsComplete { get; private set; }

        protected StepInfo Step { get; private set; }
        protected RecipeContext Context { get; private set; }
        protected Camera Camera => Context.Camera;

        public void Begin(StepInfo step, RecipeContext context)
        {
            Step = step;
            Context = context;
            IsComplete = false;
            OnBegin();
        }

        protected abstract void OnBegin();

        protected void Complete()
        {
            IsComplete = true;
        }

        protected void ReportActionStart(Vector3 worldPosition)
        {
            GameEvents.RaiseActionStart(new ActionInfo(Step.Config, worldPosition));
        }

        protected void ReportAction(ActionResult result)
        {
            GameEvents.RaiseActionComplete(result);
        }

        protected void SetStatus(string status)
        {
            GameEvents.RaiseStatusChanged(status);
        }
    }
}
