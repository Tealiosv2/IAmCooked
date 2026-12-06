using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Applies the window mode option. The saved mode is applied once at startup, whichever scene the game starts in,
    /// and again whenever the Options screen changes it.
    /// </summary>
    public static class DisplaySettings
    {
        // A windowed game is 16:9, this share of the display's width (or less, if the display is narrow and tall).
        private const float WindowedWidthShare = 0.75f;
        private const float WindowedHeightShare = 0.85f;

        public static void Apply(WindowMode mode)
        {
            // The Game view ignores it, and play mode should never resize the editor.
            if (Application.isEditor)
            {
                return;
            }

            var displayWidth = Display.main.systemWidth;
            var displayHeight = Display.main.systemHeight;
            if (mode != WindowMode.Windowed)
            {
                Screen.SetResolution(displayWidth, displayHeight, ToFullScreenMode(mode));
                return;
            }

            var width = displayWidth * WindowedWidthShare;
            var height = Mathf.Min(width * 9f / 16f, displayHeight * WindowedHeightShare);
            Screen.SetResolution(Mathf.RoundToInt(height * 16f / 9f), Mathf.RoundToInt(height), FullScreenMode.Windowed);
        }

        // Exclusive full screen is Windows only (elsewhere it falls back to borderless), so on a Mac "Fullscreen" is
        // the native full-screen space, which looks different from borderless as the player expects.
        private static FullScreenMode ToFullScreenMode(WindowMode mode)
        {
            switch (mode)
            {
                case WindowMode.Fullscreen:
                    return Application.platform == RuntimePlatform.OSXPlayer
                        ? FullScreenMode.MaximizedWindow
                        : FullScreenMode.ExclusiveFullScreen;
                case WindowMode.Windowed:
                    return FullScreenMode.Windowed;
                default:
                    return FullScreenMode.FullScreenWindow;
            }
        }

        // Before the first scene loads, and only if the player isn't already in that mode (Unity restores the last
        // window itself), so a normal start doesn't flicker.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedMode()
        {
            var mode = SaveService.Current.Options.WindowMode;
            if (Screen.fullScreenMode != ToFullScreenMode(mode))
            {
                Apply(mode);
            }
        }
    }
}
