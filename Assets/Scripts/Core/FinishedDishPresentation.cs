using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>The table behind the results screen, with the dish as served (the recipe's plated model).</summary>
    public static class FinishedDishPresentation
    {
        private static readonly Color TableColor = new Color(0.62f, 0.45f, 0.3f);

        // Framed by the results camera, left of the results panel.
        private static readonly Vector3 DishPosition = new Vector3(1f, 0f, -0.6f);
        private const float DishYaw = -90f;

        public static GameObject Create(Transform parent, RecipeDefinition recipe, DishState dish)
        {
            var presentation = new GameObject("Finished Dish");
            presentation.transform.SetParent(parent, false);
            Greybox.Create(PrimitiveType.Cube, "Table", presentation.transform, new Vector3(0f, -0.1f, 0f),
                new Vector3(12f, 0.2f, 8f), TableColor);
            PlatedDishView.CreatePlated(recipe, dish, presentation.transform, DishPosition, DishYaw, 1f);
            return presentation;
        }
    }
}
