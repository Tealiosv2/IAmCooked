using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Drag input: click-hold-move-release. Reports the collider grabbed at press (if any) and pointer positions
    /// projected onto a horizontal drag plane.
    /// </summary>
    public class DragHandler : MonoBehaviour
    {
        private Camera _camera;
        private float _planeHeight;
        private Collider _grabbed;
        private Vector3 _startPoint;
        private Vector3 _lastPoint;
        private Vector2 _lastScreenPosition;

        public event Action<DragInfo> DragStarted;
        public event Action<DragInfo> Dragged;
        public event Action<DragInfo> DragEnded;

        public bool IsDragging { get; private set; }

        public void Initialize(Camera camera, float planeHeight)
        {
            _camera = camera;
            _planeHeight = planeHeight;
        }

        public void SetPlaneHeight(float planeHeight)
        {
            _planeHeight = planeHeight;
        }

        private void Update()
        {
            // A menu over the game takes the pointer. A drag it interrupts ends where it was, as if let go the moment the
            // game paused; otherwise the click that closes the menu would drop the held item under the menu button.
            if (PointerInput.Suppressed)
            {
                if (IsDragging)
                {
                    Release(_lastScreenPosition);
                }

                return;
            }

            if (!PointerInput.TryGetPosition(out var position))
            {
                return;
            }

            if (PointerInput.WasPressedThisFrame)
            {
                Press(position);
            }
            else if (IsDragging && PointerInput.IsPressed)
            {
                Move(position);
            }

            if (IsDragging && PointerInput.WasReleasedThisFrame)
            {
                Release(position);
            }
        }

        private void OnDisable()
        {
            Cancel();
        }

        // Press/Move/Release are public so tests can simulate a drag.
        public void Press(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || _camera == null)
            {
                return;
            }

            if (!PointerInput.TryProjectToPlane(_camera, screenPosition, _planeHeight, out var point))
            {
                return;
            }

            _grabbed = PointerInput.TryRaycast(_camera, screenPosition, out var hit) ? hit.collider : null;
            _startPoint = point;
            _lastPoint = point;
            _lastScreenPosition = screenPosition;
            IsDragging = true;
            DragStarted?.Invoke(new DragInfo(_grabbed, _startPoint, point, screenPosition));
        }

        public void Move(Vector2 screenPosition)
        {
            if (!IsDragging)
            {
                return;
            }

            if (PointerInput.TryProjectToPlane(_camera, screenPosition, _planeHeight, out var point))
            {
                _lastPoint = point;
            }

            _lastScreenPosition = screenPosition;
            Dragged?.Invoke(new DragInfo(_grabbed, _startPoint, _lastPoint, screenPosition));
        }

        public void Release(Vector2 screenPosition)
        {
            if (!IsDragging)
            {
                return;
            }

            if (PointerInput.TryProjectToPlane(_camera, screenPosition, _planeHeight, out var point))
            {
                _lastPoint = point;
            }

            var info = new DragInfo(_grabbed, _startPoint, _lastPoint, screenPosition);
            IsDragging = false;
            _grabbed = null;
            DragEnded?.Invoke(info);
        }

        /// <summary>Drops the current drag without raising <see cref="DragEnded"/>.</summary>
        public void Cancel()
        {
            IsDragging = false;
            _grabbed = null;
        }
    }
}
