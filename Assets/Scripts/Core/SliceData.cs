namespace ImCooked.Core
{
    /// <summary>A slice produced by the Slice step. Unevenness carries a bad cut into later steps.</summary>
    public readonly struct SliceData
    {
        public SliceData(IngredientDefinition ingredient, float unevenness, float position = 0f)
        {
            Ingredient = ingredient;
            Unevenness = unevenness;
            Position = position;
        }

        public IngredientDefinition Ingredient { get; }

        /// <summary>0 = a neat round, 1 = visibly lopsided.</summary>
        public float Unevenness { get; }

        /// <summary>Where along the ingredient it was cut, from -1 (one end) to 1 (the other); sets its cross-section.</summary>
        public float Position { get; }
    }
}
