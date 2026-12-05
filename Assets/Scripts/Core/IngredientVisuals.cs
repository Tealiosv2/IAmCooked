using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Ingredient visuals whole, cut into pieces and sliced. With a model, pieces and slices are cut from the model
    /// itself (see <see cref="SliceableMesh"/>); without one, or when the model can't be read, they are greybox.
    /// </summary>
    public static class IngredientVisuals
    {
        public const float SliceThickness = 0.06f;

        // Ingredient models put the skin first so dirt and rot can tint it without recoloring stems and leaves.
        private const int SkinMaterialIndex = 0;

        /// <summary>
        /// Builds a whole ingredient lying along local X with its underside at the root's origin.
        /// The collider (if any) is on the "Body" child. <paramref name="body"/> is the renderer to tint with
        /// <see cref="SetSkinColor"/>.
        /// </summary>
        public static GameObject CreateWhole(IngredientDefinition ingredient, Transform parent, Color color,
            bool withCollider, out Renderer body)
        {
            var root = new GameObject(ingredient.DisplayName);
            root.transform.SetParent(parent, false);

            body = ingredient.Model != null
                ? CreateModelBody(ingredient, root.transform, color, withCollider)
                : CreateGreyboxBody(ingredient, root.transform, color, withCollider);
            return root;
        }

        /// <summary>Recolors the skin of a body from <see cref="CreateWhole"/>; safe to call every frame.</summary>
        public static void SetSkinColor(Renderer body, Color color)
        {
            Greybox.SetDynamicColor(body, color, SkinMaterialIndex);
        }

        /// <summary>
        /// Builds the part of an ingredient on the cutting board between <paramref name="start"/> and
        /// <paramref name="end"/> along its length (pass infinities for an uncut end), with the cut faces showing the
        /// flesh. It lies as in <see cref="SliceableMesh"/>: like <see cref="CreateWhole"/>, but round ingredients on
        /// their side. Null when the ingredient has no model that can be cut.
        /// </summary>
        public static GameObject CreatePiece(IngredientDefinition ingredient, Transform parent, float start, float end)
        {
            var sliceable = SliceableMesh.For(ingredient);
            var mesh = sliceable != null ? MeshSlicer.Slice(sliceable, start, end) : null;
            if (mesh == null)
            {
                return null;
            }

            var piece = new GameObject("Piece");
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshOwner>().Mesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = sliceable.Materials;
            SetSkinColor(renderer, ingredient.WashedColor);
            return piece;
        }

        /// <summary>
        /// Builds a slice lying flat with its underside at the root's origin: the ingredient's cross-section where it
        /// was cut, scaled so its widest section is <paramref name="diameter"/> across. Uneven slices are stretched and
        /// tipped so a bad cut stays visible.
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

            var sliceable = SliceableMesh.For(slice.Ingredient);
            var mesh = sliceable?.GetSlice(slice.Position);
            if (mesh != null)
            {
                var model = new GameObject("Model");
                model.transform.SetParent(pivot, false);
                model.transform.localScale = Vector3.Scale(new Vector3(diameter, SliceThickness, diameter), stretch);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = model.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = sliceable.Materials;
                SetSkinColor(renderer, slice.Ingredient.SkinColor);
                if (withCollider)
                {
                    var box = model.AddComponent<BoxCollider>();
                    box.center = mesh.bounds.center;
                    box.size = mesh.bounds.size;
                }

                return root;
            }

            var center = new Vector3(0f, SliceThickness * 0.5f, 0f);
            Greybox.Create(PrimitiveType.Cylinder, "Skin", pivot, center,
                Vector3.Scale(new Vector3(diameter, SliceThickness * 0.5f, diameter), stretch),
                slice.Ingredient.SkinColor, withCollider);
            Greybox.Create(PrimitiveType.Cylinder, "Flesh", pivot, center,
                Vector3.Scale(new Vector3(diameter * 0.84f, SliceThickness * 0.5f + 0.005f, diameter * 0.84f), stretch),
                slice.Ingredient.FleshColor);
            return root;
        }

        private static Renderer CreateModelBody(IngredientDefinition ingredient, Transform root, Color color, bool withCollider)
        {
            var size = ingredient.Size;
            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(root, false);

            var model = Object.Instantiate(ingredient.Model, bodyObject.transform, false).transform;
            model.name = "Model";

            // Uniform scale so the length matches Size.x (keeping the model's proportions), underside centred on the origin.
            var bounds = BoundsUtility.MeshBounds(model, bodyObject.transform);
            var fit = bounds.size.x > 0f ? size.x / bounds.size.x : 1f;
            model.localScale *= fit;
            model.localPosition = (model.localPosition - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)) * fit;

            if (withCollider)
            {
                // Simple shapes matching the greybox colliders, so click areas don't change and meshes needn't be readable.
                var center = new Vector3(0f, size.y * 0.5f, 0f);
                if (ingredient.Shape == IngredientShape.Round)
                {
                    var sphere = bodyObject.AddComponent<SphereCollider>();
                    sphere.center = center;
                    sphere.radius = Mathf.Max(size.x, size.y, size.z) * 0.5f;
                }
                else
                {
                    var capsule = bodyObject.AddComponent<CapsuleCollider>();
                    capsule.center = center;
                    capsule.direction = 0;
                    capsule.height = size.x;
                    capsule.radius = Mathf.Max(size.y, size.z) * 0.5f;
                }
            }

            var body = model.GetComponentInChildren<Renderer>();
            SetSkinColor(body, color);
            return body;
        }

        private static Renderer CreateGreyboxBody(IngredientDefinition ingredient, Transform root, Color color, bool withCollider)
        {
            var size = ingredient.Size;
            var center = new Vector3(0f, size.y * 0.5f, 0f);
            GameObject bodyObject;
            if (ingredient.Shape == IngredientShape.Round)
            {
                bodyObject = Greybox.Create(PrimitiveType.Sphere, "Body", root, center, size, color, withCollider);
            }
            else
            {
                // The capsule's axis is local Y; rolling it 90° lays it along X. Its scale is (height, half length, depth).
                bodyObject = Greybox.Create(PrimitiveType.Capsule, "Body", root, center,
                    new Vector3(size.y, size.x * 0.5f, size.z), color, withCollider);
                bodyObject.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            return bodyObject.GetComponent<Renderer>();
        }
    }
}
