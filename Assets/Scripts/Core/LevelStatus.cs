namespace ImCooked.Core
{
    public enum LevelStatus
    {
        /// <summary>A placeholder stop with no recipe or scene yet.</summary>
        ComingSoon,

        /// <summary>The level before it has not been cleared yet.</summary>
        Locked,

        /// <summary>Playable, not cleared yet.</summary>
        Open,

        /// <summary>Cleared with Bronze or better.</summary>
        Completed
    }
}
