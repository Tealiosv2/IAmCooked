using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>One stop on the level map: the recipe it plays and the scene that plays it.</summary>
    [Serializable]
    public class LevelEntry
    {
        [Tooltip("Leave empty for a \"coming soon\" stop.")]
        [SerializeField] private RecipeDefinition _recipe;

        [Tooltip("Scene that plays the recipe. It must be in the build settings.")]
        [SerializeField] private string _sceneName = "";

        public RecipeDefinition Recipe => _recipe;
        public string SceneName => _sceneName;

        /// <summary>False for a placeholder stop: no recipe, or no scene to load.</summary>
        public bool IsPlayable => _recipe != null && !string.IsNullOrEmpty(_sceneName);
    }
}
