using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Runtime state shared by the steps of one recipe playthrough.</summary>
    public class RecipeContext
    {
        public RecipeContext(RecipeDefinition recipe, Camera camera)
        {
            Recipe = recipe;
            Camera = camera;
        }

        public RecipeDefinition Recipe { get; }
        public Camera Camera { get; }
        public List<IngredientDefinition> PickedIngredients { get; } = new List<IngredientDefinition>();
        public DishState Dish { get; } = new DishState();
    }
}
