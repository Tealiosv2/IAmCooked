namespace ImCooked.Core
{
    /// <summary>Payload of the step events: which step of the recipe is starting or finishing.</summary>
    public readonly struct StepInfo
    {
        public StepInfo(int index, int count, MiniGameConfig config)
        {
            Index = index;
            Count = count;
            Config = config;
        }

        public int Index { get; }
        public int Count { get; }
        public MiniGameConfig Config { get; }
    }
}
