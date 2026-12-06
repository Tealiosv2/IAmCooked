using System.Collections.Generic;
using System.IO;
using ImCooked.Core;
using ImCooked.UI;
using UnityEditor;
using UnityEngine;

namespace ImCooked.EditorTools
{
    /// <summary>
    /// One-click setup for the level-select map: a level map asset with the existing recipes (plus "coming soon"
    /// placeholders) and the LevelSelect scene, put first in the build so a build starts on the map. The map asset and
    /// scene are never overwritten; delete one to regenerate it.
    /// </summary>
    public static class LevelSelectBuilder
    {
        private const string MapPath = "Assets/Data/LevelMap.asset";
        private const string ScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string RatatouillePath = "Assets/Data/Recipes/Ratatouille/Ratatouille.asset";
        private const string CapreseSaladPath = "Assets/Data/Recipes/CapreseSalad/CapreseSalad.asset";

        [MenuItem("I Am Cooked/Build Level Select")]
        public static void Build()
        {
            BuilderUtility.EnsureFolder("Assets/Data");
            var map = CreateMap();
            AssetDatabase.SaveAssets();
            var audio = AudioSetupBuilder.EnsureAssets();

            BuilderUtility.CreateSceneIfMissing(ScenePath, () => PopulateScene(map, audio));
            BuilderUtility.AddSceneToBuildSettings(ScenePath, true);
            WarnAboutMissingScenes(map);
            BuilderUtility.OpenSceneIfClean(ScenePath);
            Debug.Log($"Level select ready. Open {ScenePath} and press Play. Edit {MapPath} to add levels.", map);
        }

        private static LevelMapDefinition CreateMap()
        {
            var map = BuilderUtility.LoadOrCreate<LevelMapDefinition>(MapPath, out var created);
            if (!created)
            {
                return map;
            }

            var so = new SerializedObject(map);
            var chapters = so.FindProperty("_chapters");
            chapters.arraySize = 2;

            var garden = chapters.GetArrayElementAtIndex(0);
            SetChapter(garden, "Garden Fresh", new Color(0.89f, 0.27f, 0.22f), 6);
            SetLevel(garden, 0, CapreseSaladPath, "CapreseSalad");
            SetLevel(garden, 1, RatatouillePath, "Ratatouille");

            SetChapter(chapters.GetArrayElementAtIndex(1), "Coming Soon", new Color(0.36f, 0.64f, 0.27f), 4);
            so.ApplyModifiedPropertiesWithoutUndo();
            return map;
        }

        // Every level starts as an empty placeholder: a grown array copies its last element into the new ones.
        private static void SetChapter(SerializedProperty chapter, string title, Color color, int levelCount)
        {
            chapter.FindPropertyRelative("_title").stringValue = title;
            chapter.FindPropertyRelative("_color").colorValue = color;
            var levels = chapter.FindPropertyRelative("_levels");
            levels.arraySize = levelCount;
            for (var i = 0; i < levelCount; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("_recipe").objectReferenceValue = null;
                level.FindPropertyRelative("_sceneName").stringValue = "";
            }
        }

        private static void SetLevel(SerializedProperty chapter, int index, string recipePath, string sceneName)
        {
            var recipe = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(recipePath);
            if (recipe == null)
            {
                Debug.LogWarning($"Level select: no recipe at {recipePath}, level {index + 1} left as a placeholder.");
                return;
            }

            var level = chapter.FindPropertyRelative("_levels").GetArrayElementAtIndex(index);
            level.FindPropertyRelative("_recipe").objectReferenceValue = recipe;
            level.FindPropertyRelative("_sceneName").stringValue = sceneName;
        }

        private static void PopulateScene(LevelMapDefinition map, AudioLibrary audio)
        {
            // The map is all UI; the camera only clears the screen behind it.
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.34f, 0.21f, 0.13f);
            camera.cullingMask = 0;

            var canvas = BuilderUtility.CreateCanvas();
            var screen = BuilderUtility.CreateLayer<LevelSelectScreen>("Level Select", canvas);
            BuilderUtility.CreateLayer<ScreenFader>("Fader", canvas);
            BuilderUtility.CreateEventSystem();
            AudioSetupBuilder.CreateAudioManager(audio, MusicTrack.Menu);

            var screenObject = new SerializedObject(screen);
            screenObject.FindProperty("_map").objectReferenceValue = map;
            screenObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WarnAboutMissingScenes(LevelMapDefinition map)
        {
            var inBuild = new HashSet<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    inBuild.Add(Path.GetFileNameWithoutExtension(scene.path));
                }
            }

            foreach (var chapter in map.Chapters)
            {
                foreach (var level in chapter.Levels)
                {
                    if (level.IsPlayable && !inBuild.Contains(level.SceneName))
                    {
                        Debug.LogWarning($"Level select: scene '{level.SceneName}' for {level.Recipe.DisplayName} is " +
                                         "not in the build settings, so its level can't be loaded.", map);
                    }
                }
            }
        }
    }
}
