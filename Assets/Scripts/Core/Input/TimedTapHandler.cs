using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Timed-tap input: reports a left-click anywhere. The mini-game decides whether the timing was right.</summary>
    public class TimedTapHandler : MonoBehaviour
    {
        public event Action Tapped;

        private void Update()
        {
            if (PointerInput.WasPressedThisFrame)
            {
                HandleTap();
            }
        }

        /// <summary>Processes a tap. Public so tests can simulate input.</summary>
        public void HandleTap()
        {
            if (isActiveAndEnabled)
            {
                Tapped?.Invoke();
            }
        }
    }
}
