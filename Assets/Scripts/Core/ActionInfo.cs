using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Payload of <see cref="GameEvents.OnActionStart"/>: an action (grab, swipe, meter run) has begun.</summary>
    public readonly struct ActionInfo
    {
        public ActionInfo(MiniGameConfig step, Vector3 worldPosition)
        {
            Step = step;
            WorldPosition = worldPosition;
        }

        public MiniGameConfig Step { get; }
        public Vector3 WorldPosition { get; }
    }
}
