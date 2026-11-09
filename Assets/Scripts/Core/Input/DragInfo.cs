using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>State of a drag gesture, with points projected onto the handler's drag plane.</summary>
    public readonly struct DragInfo
    {
        public DragInfo(Collider grabbed, Vector3 startPoint, Vector3 currentPoint, Vector2 screenPosition)
        {
            Grabbed = grabbed;
            StartPoint = startPoint;
            CurrentPoint = currentPoint;
            ScreenPosition = screenPosition;
        }

        /// <summary>Collider under the pointer when the drag began, or null.</summary>
        public Collider Grabbed { get; }

        public Vector3 StartPoint { get; }
        public Vector3 CurrentPoint { get; }
        public Vector2 ScreenPosition { get; }
    }
}
