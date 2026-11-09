namespace ImCooked.Core
{
    /// <summary>A slice produced by the Slice step. Unevenness carries a bad cut into later steps.</summary>
    public readonly struct SliceData
    {
        public SliceData(IngredientDefinition ingredient, float unevenness)
        {
            Ingredient = ingredient;
            Unevenness = unevenness;
        }

        public IngredientDefinition Ingredient { get; }

        /// <summary>0 = a neat round, 1 = visibly lopsided.</summary>
        public float Unevenness { get; }
    }
}
