using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImCooked.EditorTools
{
    /// <summary>Asset, scene and UI setup shared by the one-click builders.</summary>
    internal static class BuilderUtility
    {
        public static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        /// <summary>
        /// Builds and saves a scene at the path unless one is already there. It is built additively, so whatever scene
        /// is open (and any unsaved changes in it) is left alone.
        /// </summary>
        public static void CreateSceneIfMissing(string path, Action populate)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                return;
            }

            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            populate();
            EditorSceneManager.SaveScene(scene, path);
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }

        /// <summary>
        /// Opens a scene (additively, unless it is open already), lets <paramref name="edit"/> change it, and saves it
        /// when the edit returns true. A scene open with unsaved changes is skipped, because saving the edit would save
        /// someone's half-done work too.
        /// </summary>
        public static void EditScene(string path, Func<Scene, bool> edit)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var wasLoaded = scene.isLoaded;
            if (wasLoaded && scene.isDirty)
            {
                Debug.LogWarning($"Skipped {path}: it has unsaved changes. Save it and run the menu item again.");
                return;
            }

            if (!wasLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            if (edit(scene))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (!wasLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>The first <typeparamref name="T"/> in the scene, inactive objects included, or null.</summary>
        public static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>Opens the scene, unless the open one has unsaved changes.</summary>
        public static void OpenSceneIfClean(string path)
        {
            if (!SceneManager.GetActiveScene().isDirty)
            {
                EditorSceneManager.OpenScene(path);
            }
        }

        /// <summary>Adds the scene to the build if it is missing. With <paramref name="first"/> it is also moved to the
        /// front, making it the scene a build starts in.</summary>
        public static void AddSceneToBuildSettings(string path, bool first)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var index = scenes.FindIndex(s => s.path == path);
            if (index == 0 || (index > 0 && !first))
            {
                return;
            }

            if (index > 0)
            {
                scenes.RemoveAt(index);
            }

            var scene = new EditorBuildSettingsScene(path, true);
            if (first)
            {
                scenes.Insert(0, scene);
            }
            else
            {
                scenes.Add(scene);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        /// <summary>A 1920x1080-referenced screen-space overlay canvas, like the game's other UI.</summary>
        public static Transform CreateCanvas()
        {
            var canvasObject = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject.transform;
        }

        /// <summary>A full-screen child of the canvas holding one UI component. Sibling order is draw order.</summary>
        public static T CreateLayer<T>(string layerName, Transform canvas) where T : Component
        {
            var rect = new GameObject(layerName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect.gameObject.AddComponent<T>();
        }

        public static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
