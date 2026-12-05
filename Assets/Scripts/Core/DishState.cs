using System.Collections.Generic;
using ImCooked.Scoring;

namespace ImCooked.Core
{
    /// <summary>The dish as it is built up across steps, so later steps and the results show what the player made.</summary>
    public class DishState
    {
        public List<SliceData> PreparedSlices { get; } = new List<SliceData>();

        /// <summary>Slots of the plated dish filled in the Arrange step. Slots not listed show as the model has them.</summary>
        public List<PlacedSlice> PlacedSlices { get; } = new List<PlacedSlice>();

        public bool IsCooked { get; set; }
        public ActionQuality CookQuality { get; set; }
    }
}
