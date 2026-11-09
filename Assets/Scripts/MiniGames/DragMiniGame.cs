using ImCooked.Core;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Base for click-hold-move steps (Wash, Slice, Arrange). Owns the <see cref="DragHandler"/>.</summary>
    public abstract class DragMiniGame : MiniGameBase
    {
        protected DragHandler Drag { get; private set; }

        protected sealed override void OnBegin()
        {
            Drag = gameObject.AddComponent<DragHandler>();
            Drag.Initialize(Camera, 0f);
            Drag.DragStarted += OnDragStarted;
            Drag.Dragged += OnDragged;
            Drag.DragEnded += OnDragEnded;
            OnDragGameBegin();
        }

        protected abstract void OnDragGameBegin();
        protected abstract void OnDragStarted(DragInfo drag);
        protected abstract void OnDragged(DragInfo drag);
        protected abstract void OnDragEnded(DragInfo drag);

        protected bool TryProjectToHeight(Vector2 screenPosition, float height, out Vector3 worldPoint)
        {
            return PointerInput.TryProjectToPlane(Camera, screenPosition, height, out worldPoint);
        }
    }
}
