using ImCooked.Scoring;

namespace ImCooked.Core
{
    /// <summary>A level as the map shows it: its number and chapter, and where the player stands on it.</summary>
    public class LevelSlot
    {
        public LevelSlot(int number, int chapterIndex, LevelChapter chapter, LevelEntry entry, LevelStatus status,
            bool hasBest, float bestTotal, Rank bestRank)
        {
            Number = number;
            ChapterIndex = chapterIndex;
            Chapter = chapter;
            Entry = entry;
            Status = status;
            HasBest = hasBest;
            BestTotal = bestTotal;
            BestRank = bestRank;
        }

        /// <summary>1-based, counted across chapters.</summary>
        public int Number { get; }

        public int ChapterIndex { get; }
        public LevelChapter Chapter { get; }
        public LevelEntry Entry { get; }
        public LevelStatus Status { get; }

        /// <summary>True once the recipe has been finished at least once, ranked or not.</summary>
        public bool HasBest { get; }

        public float BestTotal { get; }
        public Rank BestRank { get; }

        public bool CanPlay => Status == LevelStatus.Open || Status == LevelStatus.Completed;

        /// <summary>Bronze is one star, Silver two, Gold three.</summary>
        public int Stars => (int)BestRank;
    }
}
