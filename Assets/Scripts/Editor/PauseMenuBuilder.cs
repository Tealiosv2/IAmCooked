using ImCooked.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImCooked.EditorTools
{
    /// <summary>
    /// Adds the pause menu (with its Options) to each recipe scene in the build that has none: a "Pause" layer on the
    /// HUD's canvas. Scenes from the recipe builders already have it; run this again after adding a recipe scene by hand.
    /// </summary>
    public static class PauseMenuBuilder
    {
        [MenuItem("I Am Cooked/Set Up Pause Menu")]
        public static void Build()
        {
            var added = 0;
            foreach (var buildScene in EditorBuildSettings.scenes)
            {
                if (buildScene.enabled)
                {
                    BuilderUtility.EditScene(buildScene.path, scene =>
                    {
                        var changed = AddTo(scene);
                        added += changed ? 1 : 0;
                        return changed;
                    });
                }
            }

            Debug.Log(added > 0
                ? $"Pause menu: added to {added} recipe scene(s). Press Escape during a recipe to pause."
                : "Pause menu: every recipe scene in the build already has one.");
        }

        /// <summary>The pause layer, last on the canvas so it draws over the fader.</summary>
        internal static PauseScreen AddPauseLayer(Transform canvas)
        {
            return BuilderUtility.CreateLayer<PauseScreen>("Pause", canvas);
        }

        // Only recipe scenes, found by their HUD; the level map has its own Options button.
        private static bool AddTo(Scene scene)
        {
            if (BuilderUtility.FindInScene<PauseScreen>(scene) != null)
            {
                return false;
            }

            var hud = BuilderUtility.FindInScene<HudView>(scene);
            if (hud == null || hud.transform.parent == null)
            {
                return false;
            }

            AddPauseLayer(hud.transform.parent);
            Debug.Log($"Pause menu: added to {scene.path}.");
            return true;
        }
    }
}
