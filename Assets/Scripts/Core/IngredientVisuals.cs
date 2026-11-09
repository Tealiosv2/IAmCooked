using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Greybox models for ingredients in their whole and sliced states.</summary>
    public static class IngredientVisuals
    {
        public const float SliceThickness = 0.06f;

        /// <summary>
        /// Builds a whole ingredient lying along local X with its underside at the root's origin.
        /// The collider (if any) is on the "Body" child.
        /// </summary>
        public static GameObject CreateWhole(IngredientDefinition ingredient, Transform parent, Color color,
            bool withCollider, out Renderer body)
        {
            var root = new GameObject(ingredient.DisplayName);
            root.transform.SetParent(parent, false);

            var size = ingredient.Size;
            var center = new Vector3(0f, size.y * 0.5f, 0f);
            GameObject bodyObject;
            if (ingredient.Shape == IngredientShape.Round)
            {
                bodyObject = Greybox.Create(PrimitiveType.Sphere, "Body", root.transform, center, size, color, withCollider);
            }
            else
            {
                // The capsule's axis is local Y; rolling it 90° lays it along X. Its scale is (height, half length, depth).
                bodyObject = Greybox.Create(PrimitiveType.Capsule, "Body", root.transform, center,
                    new Vector3(size.y, size.x * 0.5f, size.z), color, withCollider);
                bodyObject.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            body = bodyObject.GetComponent<Renderer>();
            return root;
        }

        /// <summary>
        /// Builds a round slice (skin rim + flesh) whose underside sits at the root's origin.
        /// Uneven slices are stretched and tipped so a bad cut stays visible.
        /// </summary>
        public static GameObject CreateSlice(SliceData slice, Transform parent, float diameter, bool withCollider)
        {
            var root = new GameObject(slice.Ingredient.DisplayName + " Slice");
            root.transform.SetParent(parent, false);

            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);

            var unevenness = Mathf.Clamp01(slice.Unevenness);
            var stretch = new Vector3(1f + 0.4f * unevenness, 1f, 1f - 0.22f * unevenness);
            pivot.localRotation = Quaternion.Euler(0f, 0f, 16f * unevenness);

            var center = new Vector3(0f, SliceThickness * 0.5f, 0f);
            Greybox.Create(PrimitiveType.Cylinder, "Skin", pivot, center,
                Vector3.Scale(new Vector3(diameter, SliceThickness * 0.5f, diameter), stretch),
                slice.Ingredient.SkinColor, withCollider);
            Greybox.Create(PrimitiveType.Cylinder, "Flesh", pivot, center,
                Vector3.Scale(new Vector3(diameter * 0.84f, SliceThickness * 0.5f + 0.005f, diameter * 0.84f), stretch),
                slice.Ingredient.FleshColor);
            return root;
        }
    }
}
