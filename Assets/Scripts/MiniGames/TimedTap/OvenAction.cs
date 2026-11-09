namespace ImCooked.MiniGames
{
    /// <summary>What the oven does with the dish once the timed tap is resolved.</summary>
    public enum OvenAction
    {
        None,

        /// <summary>The dish waits beside the oven and slides in after the tap.</summary>
        LoadDish,

        /// <summary>The dish starts inside and comes out after the tap, showing how baked it is.</summary>
        UnloadDish
    }
}
