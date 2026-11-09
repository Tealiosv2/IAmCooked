using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Tap-select input: a left-click raycasts into the scene and reports the collider it hit.</summary>
    public class TapSelectHandler : MonoBehaviour
    {
        private Camera _camera;

        /// <summary>Raised with the collider hit and the hit point.</summary>
        public event Action<Collider, Vector3> Selected;

        public void Initialize(Camera camera)
        {
            _camera = camera;
        }

        private void Update()
        {
            if (PointerInput.WasPressedThisFrame && PointerInput.TryGetPosition(out var position))
            {
                HandleTap(position);
            }
        }

        /// <summary>Processes a tap at a screen position. Public so tests can simulate input.</summary>
        public void HandleTap(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || _camera == null)
            {
                return;
            }

            if (PointerInput.TryRaycast(_camera, screenPosition, out var hit))
            {
                Selected?.Invoke(hit.collider, hit.point);
            }
        }
    }
}
