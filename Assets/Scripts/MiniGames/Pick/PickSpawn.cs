using System;
using ImCooked.Core;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>One spawn position in the Pick garden: which ingredient grows there and whether it is bad.</summary>
    [Serializable]
    public class PickSpawn
    {
        [SerializeField] private IngredientDefinition _ingredient;
        [SerializeField] private bool _isBad;

        public PickSpawn()
        {
        }

        public PickSpawn(IngredientDefinition ingredient, bool isBad)
        {
            _ingredient = ingredient;
            _isBad = isBad;
        }

        public IngredientDefinition Ingredient => _ingredient;
        public bool IsBad => _isBad;
    }
}
