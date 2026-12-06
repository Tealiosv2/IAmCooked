using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Everything in save.json (GDD 16.3). JsonUtility writes the field names as they are (with the underscore), the
    /// recipes as a list and ranks as numbers; the data is the GDD's.
    /// </summary>
    [Serializable]
    public class SaveModel
    {
        [SerializeField] private int _version = 1;
        [SerializeField] private List<RecipeRecord> _recipes = new List<RecipeRecord>();
        [SerializeField] private List<string> _unlocked = new List<string>();
        [SerializeField] private List<string> _seenPrompts = new List<string>();
        [SerializeField] private GameOptions _options = new GameOptions();

        public int Version => _version;
        public IReadOnlyList<RecipeRecord> Recipes => _recipes;

        /// <summary>IDs of the recipes the player has opened, in the order they opened.</summary>
        public List<string> Unlocked => _unlocked;

        /// <summary>First-encounter prompts already shown (GDD 11.4). Nothing shows them yet.</summary>
        public List<string> SeenPrompts => _seenPrompts;

        public GameOptions Options => _options;
        public bool HasProgress => _recipes.Count > 0;

        public RecipeRecord Find(string recipeId)
        {
            return _recipes.Find(record => record.RecipeId == recipeId);
        }

        public RecipeRecord GetOrAdd(string recipeId)
        {
            var record = Find(recipeId);
            if (record == null)
            {
                record = new RecipeRecord(recipeId);
                _recipes.Add(record);
            }

            return record;
        }

        /// <summary>Clears ranks and unlocks; keeps the options.</summary>
        public void ClearProgress()
        {
            _recipes.Clear();
            _unlocked.Clear();
            _seenPrompts.Clear();
        }
    }
}
