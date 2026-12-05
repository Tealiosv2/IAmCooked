using System;
using ImCooked.Core;
using ImCooked.MiniGames;
using ImCooked.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImCooked.EditorTools
{
    /// <summary>
    /// One-click audio setup: an empty <see cref="AudioLibrary"/>, one <see cref="StepAudioProfile"/> per mini-game type
    /// (given to every step asset that has none), and an <see cref="AudioManager"/> in each recipe and level-select
    /// scene in the build. Existing assets and assignments are never overwritten; run it again after adding a recipe.
    /// </summary>
    public static class AudioSetupBuilder
    {
        private const string AudioFolder = "Assets/Data/Audio";
        private const string LibraryPath = AudioFolder + "/AudioLibrary.asset";

        // Oven temperature and oven time are both timed-tap steps, so they share the oven profile.
        private static readonly (Type configType, string profileName)[] Profiles =
        {
            (typeof(TapSelectStepConfig), "PickAudio"),
            (typeof(WashStepConfig), "WashAudio"),
            (typeof(SliceStepConfig), "SliceAudio"),
            (typeof(ArrangeStepConfig), "ArrangeAudio"),
            (typeof(TimedTapStepConfig), "OvenAudio")
        };

        [MenuItem("I Am Cooked/Set Up Audio")]
        public static void Build()
        {
            var library = EnsureAssets();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    AddToScene(scene.path, library);
                }
            }

            Selection.activeObject = library;
            EditorGUIUtility.PingObject(library);
            Debug.Log($"Audio ready. Drop clips into {LibraryPath} and the step profiles next to it.", library);
        }

        /// <summary>Creates the library and step profiles if missing and gives each step asset without a profile its type's.</summary>
        internal static AudioLibrary EnsureAssets()
        {
            BuilderUtility.EnsureFolder(AudioFolder);
            var library = BuilderUtility.LoadOrCreate<AudioLibrary>(LibraryPath, out _);

            foreach (var (configType, profileName) in Profiles)
            {
                var profile = BuilderUtility.LoadOrCreate<StepAudioProfile>($"{AudioFolder}/{profileName}.asset", out _);
                foreach (var guid in AssetDatabase.FindAssets($"t:{configType.Name}"))
                {
                    var config = AssetDatabase.LoadAssetAtPath<MiniGameConfig>(AssetDatabase.GUIDToAssetPath(guid));
                    if (config == null || config.Audio != null)
                    {
                        continue;
                    }

                    var so = new SerializedObject(config);
                    so.FindProperty("_audio").objectReferenceValue = profile;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            AssetDatabase.SaveAssets();
            return library;
        }

        /// <summary>Adds an "Audio" object with an <see cref="AudioManager"/> to the active scene.</summary>
        internal static AudioManager CreateAudioManager(AudioLibrary library, MusicTrack music)
        {
            var manager = new GameObject("Audio").AddComponent<AudioManager>();
            var so = new SerializedObject(manager);
            so.FindProperty("_library").objectReferenceValue = library;
            so.FindProperty("_music").enumValueIndex = (int)music;
            so.ApplyModifiedPropertiesWithoutUndo();
            return manager;
        }

        // Only recipe and level-select scenes get one. A scene open with unsaved changes is skipped, because adding the
        // manager means saving the scene and that would save someone's half-done edits too.
        private static void AddToScene(string path, AudioLibrary library)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var wasLoaded = scene.isLoaded;
            if (wasLoaded && scene.isDirty)
            {
                Debug.LogWarning($"Audio setup skipped {path}: it has unsaved changes. Save it and run Set Up Audio again.");
                return;
            }

            if (!wasLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            if (!Has<AudioManager>(scene) && TryGetMusic(scene, out var music))
            {
                // New objects go into the active scene; switching it (rather than moving the object) leaves the user's
                // open scene untouched.
                var previous = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(scene);
                CreateAudioManager(library, music);
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Audio setup: added an AudioManager to {path}.");
            }

            if (!wasLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static bool TryGetMusic(Scene scene, out MusicTrack music)
        {
            music = Has<RecipeSequencer>(scene) ? MusicTrack.Cooking
                : Has<LevelSelectScreen>(scene) ? MusicTrack.Menu
                : MusicTrack.None;
            return music != MusicTrack.None;
        }

        private static bool Has<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<T>(true) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
