using ImCooked.Core;
using UnityEngine;

namespace ImCooked.MiniGames
{
    /// <summary>Marks a tappable ingredient in the Pick garden.</summary>
    public class PickTarget : MonoBehaviour
    {
        public IngredientDefinition Ingredient { get; private set; }
        public bool IsBad { get; private set; }

        /// <summary>True once tapped; resolved targets ignore further taps.</summary>
        public bool IsResolved { get; private set; }

        public void Initialize(IngredientDefinition ingredient, bool isBad)
        {
            Ingredient = ingredient;
            IsBad = isBad;
        }

        public void MarkResolved()
        {
            IsResolved = true;
        }
    }
}
