using System.Collections.Generic;
using ImCooked.Scoring;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImCooked.Core
{
    /// <summary>
    /// A model of the recipe's dish: <see cref="RecipeDefinition.AssemblyModel"/> as the player builds and bakes it, or
    /// <see cref="RecipeDefinition.PlatedModel"/> as served. Children named Slot_NN_&lt;Ingredient&gt; are the slices
    /// placed in the Arrange step: they can show see-through until filled, and keep however far off the player dropped
    /// them. A slot's pivot, if not at the model's origin, is where the player aims. Children named
    /// Template_&lt;Ingredient&gt; are hidden; each is one flat slice, copied for the Arrange tray so tray slices look
    /// like the ones in the dish. Children named Plate or BakingDish are the china, which keeps its colors when the
    /// food bakes.
    /// </summary>
    public class PlatedDishView : MonoBehaviour
    {
        public const string SlotPrefix = "Slot_";
        public const string TemplatePrefix = "Template_";

        private static readonly string[] ChinaNames = { "Plate", "BakingDish" };
        private const string GhostMaterialPath = "GhostLit";

        private static readonly Color GoldenColor = new Color(0.86f, 0.6f, 0.26f);
        private static readonly Color BrownColor = new Color(0.5f, 0.3f, 0.14f);
        private static readonly Color CharredColor = new Color(0.14f, 0.08f, 0.05f);
        private static Material _ghostMaterial;
        private static MaterialPropertyBlock _emptyBlock;

        private readonly List<PlatedSlot> _slots = new List<PlatedSlot>();
        private readonly Dictionary<string, GameObject> _templates = new Dictionary<string, GameObject>();
        private GameObject _model;

        public IReadOnlyList<PlatedSlot> Slots => _slots;

        public static PlatedDishView Create(GameObject platedModel, Transform parent, Vector3 localPosition, float yaw, float scale)
        {
            var root = new GameObject("Plated " + platedModel.name);
            root.transform.SetParent(parent, false);
            root.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * scale;
            var view = root.AddComponent<PlatedDishView>();
            view._model = Instantiate(platedModel, root.transform, false);
            view.CollectParts();
            return view;
        }

        /// <summary>
        /// The assembly model as the player left it: slices where they were dropped and, once baked, browned to match.
        /// Null when the recipe has no model.
        /// </summary>
        public static PlatedDishView CreateAssembled(RecipeDefinition recipe, DishState dish, Transform parent,
            Vector3 localPosition, float yaw, float scale)
        {
            return recipe != null ? CreateFrom(recipe.AssemblyModel, true, dish, parent, localPosition, yaw, scale) : null;
        }

        /// <summary>
        /// The plated model, browned to match the bake. It shows where the slices were dropped only when it is also
        /// the model the player assembled. Null when the recipe has no plated model.
        /// </summary>
        public static PlatedDishView CreatePlated(RecipeDefinition recipe, DishState dish, Transform parent,
            Vector3 localPosition, float yaw, float scale)
        {
            return recipe != null
                ? CreateFrom(recipe.PlatedModel, recipe.PlatedModel == recipe.AssemblyModel, dish, parent, localPosition, yaw, scale)
                : null;
        }

        private static PlatedDishView CreateFrom(GameObject model, bool showPlacement, DishState dish, Transform parent,
            Vector3 localPosition, float yaw, float scale)
        {
            if (model == null)
            {
                return null;
            }

            var view = Create(model, parent, localPosition, yaw, scale);
            if (showPlacement)
            {
                // Placements are slot numbers in the assembly model, so they only fit that model.
                foreach (var placed in dish.PlacedSlices)
                {
                    if (placed.SlotIndex >= 0 && placed.SlotIndex < view._slots.Count)
                    {
                        view.SetOffset(view._slots[placed.SlotIndex], placed.Offset);
                    }
                }
            }

            if (dish.IsCooked)
            {
                view.ApplyDoneness(dish.CookQuality);
            }

            return view;
        }

        /// <summary>Shows a slot see-through in its own colors at <paramref name="alpha"/>. Safe to call every frame.</summary>
        public void SetGhost(PlatedSlot slot, float alpha)
        {
            SetGhost(slot, alpha, Color.white, 0f);
        }

        /// <summary>
        /// Shows a slot see-through at <paramref name="alpha"/>, its colors tinted towards <paramref name="glowColor"/>
        /// by <paramref name="glow"/> (0 to 1). Safe to call every frame.
        /// </summary>
        public void SetGhost(PlatedSlot slot, float alpha, Color glowColor, float glow)
        {
            var ghost = GetGhostMaterial();
            for (var r = 0; r < slot.Renderers.Length; r++)
            {
                var renderer = slot.Renderers[r];
                if (!slot.IsGhost && ghost != null)
                {
                    var ghosts = new Material[slot.Materials[r].Length];
                    for (var m = 0; m < ghosts.Length; m++)
                    {
                        ghosts[m] = ghost;
                    }

                    renderer.sharedMaterials = ghosts;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                for (var m = 0; m < slot.BaseColors[r].Length; m++)
                {
                    var color = Color.Lerp(slot.BaseColors[r][m], glowColor, glow);
                    color.a = alpha;
                    Greybox.SetDynamicColor(renderer, color, m);
                }
            }

            slot.IsGhost = true;
        }

        /// <summary>Makes a slot solid again in its own materials.</summary>
        public void Fill(PlatedSlot slot)
        {
            _emptyBlock ??= new MaterialPropertyBlock();
            for (var r = 0; r < slot.Renderers.Length; r++)
            {
                var renderer = slot.Renderers[r];
                renderer.sharedMaterials = slot.Materials[r];
                renderer.shadowCastingMode = ShadowCastingMode.On;
                for (var m = 0; m < slot.Materials[r].Length; m++)
                {
                    renderer.SetPropertyBlock(_emptyBlock, m);
                }
            }

            slot.IsGhost = false;
        }

        /// <summary>Lightens a solid slot towards white by <paramref name="amount"/> (0 to 1), e.g. to flash it.</summary>
        public void SetHighlight(PlatedSlot slot, float amount)
        {
            for (var r = 0; r < slot.Renderers.Length; r++)
            {
                for (var m = 0; m < slot.BaseColors[r].Length; m++)
                {
                    Greybox.SetDynamicColor(slot.Renderers[r], Color.Lerp(slot.BaseColors[r][m], Color.white, amount), m);
                }
            }
        }

        /// <summary>Moves a slot from where the model has it by <paramref name="offset"/>, in this dish's local space.</summary>
        public void SetOffset(PlatedSlot slot, Vector3 offset)
        {
            var home = slot.Transform.parent.TransformPoint(slot.HomeLocalPosition);
            slot.Transform.position = home + transform.TransformVector(offset);
        }

        /// <summary>A good bake keeps the food's own colors; an OK one browns it and a miss chars it.</summary>
        public void ApplyDoneness(ActionQuality quality)
        {
            if (quality != ActionQuality.Ok && quality != ActionQuality.Miss)
            {
                return;
            }

            foreach (var renderer in _model.GetComponentsInChildren<Renderer>())
            {
                if (System.Array.IndexOf(ChinaNames, renderer.name) >= 0)
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null)
                    {
                        Greybox.SetDynamicColor(renderer, CookedColor(materials[i].color, quality), i);
                    }
                }
            }
        }

        /// <summary>
        /// A copy of the model's flat slice of an ingredient, centred on the returned root with its underside at the
        /// origin, scaled to <paramref name="diameter"/> across, with a box collider. Null when the model has none.
        /// </summary>
        public GameObject CreateTemplateSlice(string ingredientName, Transform parent, float diameter)
        {
            if (!_templates.TryGetValue(ingredientName, out var template))
            {
                return null;
            }

            var root = new GameObject(ingredientName + " Slice");
            root.transform.SetParent(parent, false);
            var copy = Instantiate(template, root.transform, false);
            copy.name = "Model";
            copy.SetActive(true);

            var bounds = BoundsUtility.MeshBounds(copy.transform, root.transform);
            var across = Mathf.Max(bounds.size.x, bounds.size.z, 0.0001f);
            var fit = diameter / across;
            copy.transform.localScale *= fit;
            copy.transform.localPosition = (copy.transform.localPosition - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)) * fit;

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, bounds.size.y * fit * 0.5f, 0f);
            box.size = new Vector3(bounds.size.x * fit, Mathf.Max(bounds.size.y * fit, 0.1f), bounds.size.z * fit);
            return root;
        }

        public static Color CookedColor(Color baseColor, ActionQuality quality)
        {
            switch (quality)
            {
                case ActionQuality.Perfect:
                case ActionQuality.Good:
                    return Color.Lerp(baseColor, GoldenColor, 0.35f);
                case ActionQuality.Ok:
                    return Color.Lerp(baseColor, BrownColor, 0.5f);
                case ActionQuality.Miss:
                    return Color.Lerp(baseColor, CharredColor, 0.72f);
                default:
                    return baseColor;
            }
        }

        private void CollectParts()
        {
            var slots = new List<(int Number, string Ingredient, Transform Transform)>();
            foreach (var child in _model.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith(TemplatePrefix))
                {
                    _templates[child.name.Substring(TemplatePrefix.Length)] = child.gameObject;
                    child.gameObject.SetActive(false);
                }
                else if (TryParseSlot(child.name, out var number, out var ingredient))
                {
                    slots.Add((number, ingredient, child));
                }
            }

            slots.Sort((a, b) => a.Number.CompareTo(b.Number));
            foreach (var (_, ingredient, slotTransform) in slots)
            {
                _slots.Add(new PlatedSlot(_slots.Count, ingredient, slotTransform));
            }
        }

        // "Slot_07_Tomato" -> 7, "Tomato".
        private static bool TryParseSlot(string name, out int number, out string ingredient)
        {
            number = 0;
            ingredient = null;
            if (!name.StartsWith(SlotPrefix))
            {
                return false;
            }

            var rest = name.Substring(SlotPrefix.Length);
            var split = rest.IndexOf('_');
            if (split <= 0 || split == rest.Length - 1 || !int.TryParse(rest.Substring(0, split), out number))
            {
                return false;
            }

            ingredient = rest.Substring(split + 1);
            return true;
        }

        private static Material GetGhostMaterial()
        {
            if (_ghostMaterial == null)
            {
                _ghostMaterial = Resources.Load<Material>(GhostMaterialPath);
                if (_ghostMaterial == null)
                {
                    Debug.LogError($"Missing Resources/{GhostMaterialPath}; empty slots will show solid.");
                }
            }

            return _ghostMaterial;
        }
    }
}
