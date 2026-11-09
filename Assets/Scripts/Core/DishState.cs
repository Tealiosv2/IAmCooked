using System.Collections.Generic;
using ImCooked.Scoring;

namespace ImCooked.Core
{
    /// <summary>The dish as it is built up across steps, so later steps and the results show what the player made.</summary>
    public class DishState
    {
        public List<SliceData> PreparedSlices { get; } = new List<SliceData>();
        public List<PlacedSlice> PlacedSlices { get; } = new List<PlacedSlice>();
        public float DishRadius { get; set; } = 1.9f;
        public float SliceDiameter { get; set; } = 0.6f;
        public bool IsCooked { get; set; }
        public ActionQuality CookQuality { get; set; }
    }
}
