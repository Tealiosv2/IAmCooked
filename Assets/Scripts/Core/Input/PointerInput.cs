using UnityEngine;
using UnityEngine.InputSystem;

namespace ImCooked.Core
{
    /// <summary>Thin wrapper over the Input System pointer (mouse or touch) plus world projection helpers.</summary>
    public static class PointerInput
    {
        private const float RaycastDistance = 200f;

        /// <summary>
        /// True while a menu (pause, options) covers play. The pointer then reads as absent and never pressed, so a
        /// click on the menu is never a pick, a cut or an oven tap.
        /// </summary>
        public static bool Suppressed { get; set; }

        public static bool WasPressedThisFrame => !Suppressed && Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        public static bool IsPressed => !Suppressed && Pointer.current != null && Pointer.current.press.isPressed;
        public static bool WasReleasedThisFrame => !Suppressed && Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;

        public static bool TryGetPosition(out Vector2 position)
        {
            var pointer = Pointer.current;
            if (pointer == null || Suppressed)
            {
                position = default;
                return false;
            }

            position = pointer.position.ReadValue();
            return true;
        }

        /// <summary>Projects a screen position onto the horizontal plane at <paramref name="planeHeight"/>.</summary>
        public static bool TryProjectToPlane(Camera camera, Vector2 screenPosition, float planeHeight, out Vector3 worldPoint)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
            var ray = camera.ScreenPointToRay(screenPosition);
            if (plane.Raycast(ray, out var distance))
            {
                worldPoint = ray.GetPoint(distance);
                return true;
            }

            worldPoint = default;
            return false;
        }

        public static bool TryRaycast(Camera camera, Vector2 screenPosition, out RaycastHit hit)
        {
            var ray = camera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out hit, RaycastDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Suppressed = false;
        }
    }
}
