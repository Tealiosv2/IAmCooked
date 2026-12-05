using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// One part of a plated dish that the player places in the Arrange step: the model's slices of one ingredient in
    /// one spot, from a child object named Slot_NN_&lt;Ingredient&gt;.
    /// </summary>
    public class PlatedSlot
    {
        public PlatedSlot(int index, string ingredientName, Transform transform)
        {
            Index = index;
            IngredientName = ingredientName;
            Transform = transform;
            HomeLocalPosition = transform.localPosition;
            // Slots modelled with their pivot at the model's origin have no aiming point of their own.
            HasPivotAnchor = HomeLocalPosition.sqrMagnitude > 1e-8f;
            Renderers = transform.GetComponentsInChildren<Renderer>(true);
            Materials = new Material[Renderers.Length][];
            BaseColors = new Color[Renderers.Length][];
            for (var r = 0; r < Renderers.Length; r++)
            {
                Materials[r] = Renderers[r].sharedMaterials;
                BaseColors[r] = new Color[Materials[r].Length];
                for (var m = 0; m < Materials[r].Length; m++)
                {
                    BaseColors[r][m] = Materials[r][m] != null ? Materials[r][m].color : Color.white;
                }
            }
        }

        /// <summary>Position in the dish's slot order, as stored in <see cref="PlacedSlice.SlotIndex"/>.</summary>
        public int Index { get; }

        /// <summary>Name of the ingredient asset whose slices go here, e.g. "YellowSquash".</summary>
        public string IngredientName { get; }

        public Transform Transform { get; }
        public Vector3 HomeLocalPosition { get; }
        public Renderer[] Renderers { get; }

        /// <summary>Each renderer's own materials, put back when a see-through slot is filled.</summary>
        public Material[][] Materials { get; }

        /// <summary>The colors of those materials.</summary>
        public Color[][] BaseColors { get; }

        public bool IsGhost { get; set; }

        /// <summary>Whether the model puts this slot's pivot where the player should aim.</summary>
        public bool HasPivotAnchor { get; }

        /// <summary>
        /// Where the player aims to fill this slot, in world space: the slot's pivot when the model puts it there
        /// (e.g. the middle of the part of a slice that shows), otherwise the middle of its bounds.
        /// </summary>
        public Vector3 Anchor => HasPivotAnchor ? Transform.position : WorldBounds.center;

        /// <summary>World-space box around the slot's slices.</summary>
        public Bounds WorldBounds
        {
            get
            {
                var bounds = Renderers.Length > 0 ? Renderers[0].bounds : new Bounds(Transform.position, Vector3.zero);
                for (var i = 1; i < Renderers.Length; i++)
                {
                    bounds.Encapsulate(Renderers[i].bounds);
                }

                return bounds;
            }
        }
    }
}
