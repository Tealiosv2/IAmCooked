using System.Collections.Generic;
using ImCooked.Core;
using ImCooked.MiniGames;
using ImCooked.Scoring;
using ImCooked.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImCooked.EditorTools
{
    /// <summary>
    /// One-click setup for the Ratatouille Milestone 1 prototype: ingredient, step and recipe assets with the values
    /// from ratatouille.md, the greybox material, and a playable scene. Existing assets are never overwritten, so
    /// inspector tweaks survive a rebuild; delete an asset (or the scene) to regenerate it. The one exception: an
    /// ingredient or the recipe with no model set is given its model from Assets/Art.
    /// </summary>
    public static class RatatouilleBuilder
    {
        private const string IngredientsFolder = "Assets/Data/Ingredients";
        private const string ModelsFolder = "Assets/Art/Ingredients/Models";
        private const string PlatedModelPath = "Assets/Art/Dishes/Models/RatatouillePlated.fbx";
        private const string AssemblyModelPath = "Assets/Art/Dishes/Models/RatatouilleTian.fbx";
        private const string RecipeFolder = "Assets/Data/Recipes/Ratatouille";
        private const string MaterialPath = "Assets/Resources/GreyboxLit.mat";
        private const string ScenePath = "Assets/Scenes/Ratatouille.unity";

        [MenuItem("I Am Cooked/Build Ratatouille Prototype")]
        public static void Build()
        {
            EnsureFolder(IngredientsFolder);
            EnsureFolder(RecipeFolder);
            EnsureFolder("Assets/Resources");
            CreateGreyboxMaterial();

            var zucchini = CreateIngredient("Zucchini", IngredientShape.Long, new Vector3(1.6f, 0.42f, 0.42f),
                new Color(0.2f, 0.45f, 0.18f), new Color(0.9f, 0.93f, 0.72f), BadTell.Bruise);
            var eggplant = CreateIngredient("Eggplant", IngredientShape.Long, new Vector3(1.5f, 0.62f, 0.62f),
                new Color(0.32f, 0.13f, 0.38f), new Color(0.93f, 0.9f, 0.75f), BadTell.Discolor);
            var tomato = CreateIngredient("Tomato", IngredientShape.Round, new Vector3(0.66f, 0.6f, 0.66f),
                new Color(0.85f, 0.16f, 0.12f), new Color(0.95f, 0.38f, 0.3f), BadTell.Fly);
            var squash = CreateIngredient("Yellow Squash", IngredientShape.Long, new Vector3(1.4f, 0.46f, 0.46f),
                new Color(0.95f, 0.78f, 0.18f), new Color(0.98f, 0.94f, 0.7f), BadTell.Bruise);
            var ingredients = new[] { zucchini, eggplant, tomato, squash };

            // Spec: 12 fixed positions, 8 good (2 of each) with the 4 bad ones (1 of each) mixed in.
            var pickLayout = new[]
            {
                (zucchini, false), (tomato, true), (eggplant, false), (squash, false),
                (tomato, false), (eggplant, false), (squash, true), (zucchini, false),
                (eggplant, true), (squash, false), (tomato, false), (zucchini, true)
            };

            var steps = new List<MiniGameConfig>
            {
                CreatePickStep(pickLayout),
                CreateWashStep(ingredients),
                CreateSliceStep(ingredients),
                CreateArrangeStep(),
                CreateOvenTemperatureStep(),
                CreateOvenTimeStep()
            };

            var recipe = CreateRecipe(steps);
            AssetDatabase.SaveAssets();
            BuildScene(recipe);
            Debug.Log($"Ratatouille prototype ready. Open {ScenePath} and press Play.", recipe);
        }

        private static IngredientDefinition CreateIngredient(string displayName, IngredientShape shape, Vector3 size,
            Color skin, Color flesh, BadTell badTell)
        {
            var fileName = displayName.Replace(" ", "");
            var asset = LoadOrCreate<IngredientDefinition>($"{IngredientsFolder}/{fileName}.asset", out var created);
            var so = new SerializedObject(asset);
            if (created)
            {
                so.FindProperty("_displayName").stringValue = displayName;
                so.FindProperty("_shape").enumValueIndex = (int)shape;
                so.FindProperty("_size").vector3Value = size;
                so.FindProperty("_skinColor").colorValue = skin;
                so.FindProperty("_fleshColor").colorValue = flesh;
                so.FindProperty("_badTell").enumValueIndex = (int)badTell;
            }

            FillModel(so.FindProperty("_model"), $"{ModelsFolder}/{fileName}.fbx");
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static MiniGameConfig CreatePickStep((IngredientDefinition ingredient, bool isBad)[] layout)
        {
            var asset = LoadOrCreate<TapSelectStepConfig>($"{RecipeFolder}/01_Pick.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Pick", 0.2f,
                    "Click the 8 fresh vegetables. Watch out for bruises, flies and odd colors!");
                var spawns = so.FindProperty("_spawns");
                spawns.arraySize = layout.Length;
                for (var i = 0; i < layout.Length; i++)
                {
                    var element = spawns.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_ingredient").objectReferenceValue = layout[i].ingredient;
                    element.FindPropertyRelative("_isBad").boolValue = layout[i].isBad;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static MiniGameConfig CreateWashStep(IngredientDefinition[] ingredients)
        {
            var asset = LoadOrCreate<WashStepConfig>($"{RecipeFolder}/02_Wash.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Wash", 0f,
                    "Drag each vegetable under the running tap and hold it there until the bar fills.");
                SetReferences(so.FindProperty("_ingredients"), ingredients);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static MiniGameConfig CreateSliceStep(IngredientDefinition[] ingredients)
        {
            var asset = LoadOrCreate<SliceStepConfig>($"{RecipeFolder}/03_Slice.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Slice", 0.3f,
                    "Click and swipe across the vegetable along the yellow guide line. 3 cuts each.");
                SetReferences(so.FindProperty("_ingredients"), ingredients);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static MiniGameConfig CreateArrangeStep()
        {
            var asset = LoadOrCreate<ArrangeStepConfig>($"{RecipeFolder}/04_Arrange.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Arrange", 0.25f,
                    "Fill the dish: drag each slice onto a see-through slice of the same vegetable.");
                // The baking dish, handles to the sides, as big as fits beside the tray.
                so.FindProperty("_dishPosition").vector3Value = new Vector3(-0.3f, 0f, 0.4f);
                so.FindProperty("_dishYaw").floatValue = 0f;
                so.FindProperty("_dishScale").floatValue = 2.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static MiniGameConfig CreateOvenTemperatureStep()
        {
            var asset = LoadOrCreate<TimedTapStepConfig>($"{RecipeFolder}/05_OvenTemperature.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Oven: Temp", 0.125f,
                    "The oven is heating up. Click when the needle hits the green zone (190°C).");
                SetMeter(so, "Temperature", "°C", 100f, 250f, 5f, 190f, -1f, 6f, 15f, 30f);
                so.FindProperty("_ovenAction").enumValueIndex = (int)OvenAction.LoadDish;
                so.FindProperty("_setsDoneness").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static MiniGameConfig CreateOvenTimeStep()
        {
            var asset = LoadOrCreate<TimedTapStepConfig>($"{RecipeFolder}/06_OvenTime.asset", out var created);
            if (created)
            {
                var so = StepObject(asset, "Oven: Time", 0.125f,
                    "Click to take the dish out at 40 minutes. It starts to burn after 50!");
                SetMeter(so, "Bake time", " min", 0f, 60f, 6f, 40f, 50f, 2f, 5f, 10f);
                so.FindProperty("_ovenAction").enumValueIndex = (int)OvenAction.UnloadDish;
                so.FindProperty("_setsDoneness").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        private static RecipeDefinition CreateRecipe(List<MiniGameConfig> steps)
        {
            var asset = LoadOrCreate<RecipeDefinition>($"{RecipeFolder}/Ratatouille.asset", out var created);
            var so = new SerializedObject(asset);
            if (created)
            {
                so.FindProperty("_recipeId").stringValue = "ratatouille";
                so.FindProperty("_displayName").stringValue = "Ratatouille";
                so.FindProperty("_chapter").intValue = 1;
                SetReferences(so.FindProperty("_steps"), steps);
            }

            FillModel(so.FindProperty("_platedModel"), PlatedModelPath);
            FillModel(so.FindProperty("_assemblyModel"), AssemblyModelPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static SerializedObject StepObject(MiniGameConfig asset, string displayName, float weight, string instructions)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_weight").floatValue = weight;
            so.FindProperty("_instructions").stringValue = instructions;
            return so;
        }

        private static void SetMeter(SerializedObject so, string label, string unit, float start, float end, float duration,
            float target, float warning, float perfect, float good, float ok)
        {
            so.FindProperty("_meterLabel").stringValue = label;
            so.FindProperty("_unitSuffix").stringValue = unit;
            so.FindProperty("_startValue").floatValue = start;
            so.FindProperty("_endValue").floatValue = end;
            so.FindProperty("_duration").floatValue = duration;
            so.FindProperty("_targetValue").floatValue = target;
            so.FindProperty("_warningValue").floatValue = warning;

            // Tier order matches the TimedTapStepConfig defaults: Perfect, Good, OK.
            var tiers = so.FindProperty("_tiers._tiers");
            tiers.GetArrayElementAtIndex(0).FindPropertyRelative("_maxDeviation").floatValue = perfect;
            tiers.GetArrayElementAtIndex(1).FindPropertyRelative("_maxDeviation").floatValue = good;
            tiers.GetArrayElementAtIndex(2).FindPropertyRelative("_maxDeviation").floatValue = ok;
        }

        // Only filled in when empty, so a model picked in the inspector is kept.
        private static void FillModel(SerializedProperty model, string path)
        {
            if (model.objectReferenceValue == null)
            {
                model.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }

        private static void SetReferences<T>(SerializedProperty list, IReadOnlyList<T> values) where T : Object
        {
            list.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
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

        private static void CreateGreyboxMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null)
            {
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("URP Lit shader not found; greybox geometry will use the default material.");
                return;
            }

            var material = new Material(shader) { name = "GreyboxLit" };
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.15f);
            }

            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        private static void BuildScene(RecipeDefinition recipe)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                // Built additively so whatever scene is open (and any unsaved changes in it) is left alone.
                var previous = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                PopulateScene(recipe);
                EditorSceneManager.SaveScene(scene, ScenePath);
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }

            AddSceneToBuildSettings();
            if (!SceneManager.GetActiveScene().isDirty)
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        private static void PopulateScene(RecipeDefinition recipe)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.96f, 0.9f, 0.8f);
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 10.5f, -5.6f), Quaternion.Euler(68f, 0f, 0f));

            var lightObject = new GameObject("Directional Light", typeof(Light));
            var sun = lightObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var systems = new GameObject("Recipe");
            var sequencer = systems.AddComponent<RecipeSequencer>();
            systems.AddComponent<ScoringSystem>();
            var sequencerObject = new SerializedObject(sequencer);
            sequencerObject.FindProperty("_recipe").objectReferenceValue = recipe;
            sequencerObject.FindProperty("_camera").objectReferenceValue = camera;

            // Low enough to show the height of the plated serving, with the baking dish behind it.
            sequencerObject.FindProperty("_resultsView._position").vector3Value = new Vector3(2.2f, 4.6f, -4.9f);
            sequencerObject.FindProperty("_resultsView._eulerAngles").vector3Value = new Vector3(40f, 0f, 0f);
            sequencerObject.ApplyModifiedPropertiesWithoutUndo();

            var canvasObject = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Sibling order is draw order: the fader must stay last so it covers everything.
            CreateLayer<HudView>("HUD", canvasObject.transform);
            CreateLayer<ScorePopupView>("Popups", canvasObject.transform);
            CreateLayer<ResultsScreen>("Results", canvasObject.transform);
            CreateLayer<ScreenFader>("Fader", canvasObject.transform);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static void CreateLayer<T>(string layerName, Transform canvas) where T : Component
        {
            var rect = new GameObject(layerName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<T>();
        }

        private static void AddSceneToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath))
            {
                return;
            }

            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
