using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>A slice placed in the baking dish, positioned relative to the dish centre.</summary>
    public readonly struct PlacedSlice
    {
        public PlacedSlice(SliceData slice, int slotIndex, Vector2 localPosition)
        {
            Slice = slice;
            SlotIndex = slotIndex;
            LocalPosition = localPosition;
        }

        public SliceData Slice { get; }
        public int SlotIndex { get; }

        /// <summary>Position on the dish surface (x, z) relative to the dish centre.</summary>
        public Vector2 LocalPosition { get; }
    }
}
