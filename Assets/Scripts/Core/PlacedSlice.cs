using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>A slot of the plated dish the player filled in the Arrange step, and how far off they dropped it.</summary>
    public readonly struct PlacedSlice
    {
        public PlacedSlice(int slotIndex, Vector3 offset)
        {
            SlotIndex = slotIndex;
            Offset = offset;
        }

        /// <summary>Index into <see cref="PlatedDishView.Slots"/>.</summary>
        public int SlotIndex { get; }

        /// <summary>How far the slices sit from where the model has them, in the dish's local space.</summary>
        public Vector3 Offset { get; }
    }
}
