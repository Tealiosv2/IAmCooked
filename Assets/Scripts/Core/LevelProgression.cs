using System.Collections.Generic;
using ImCooked.Scoring;

namespace ImCooked.Core
{
    /// <summary>Works out which levels are open from the saved best ranks.</summary>
    public static class LevelProgression
    {
        /// <summary>
        /// Every level on the map in play order. The first level is always open; every other one opens once the level
        /// before it is cleared with Bronze or better.
        /// </summary>
        public static List<LevelSlot> BuildSlots(LevelMapDefinition map, bool unlockAll = false)
        {
            var slots = new List<LevelSlot>();
            var previousCleared = true;
            for (var c = 0; c < map.Chapters.Count; c++)
            {
                var chapter = map.Chapters[c];
                foreach (var entry in chapter.Levels)
                {
                    var status = LevelStatus.ComingSoon;
                    var hasBest = false;
                    var best = 0f;
                    var rank = Rank.None;
                    if (entry.IsPlayable)
                    {
                        hasBest = ProgressStore.TryGetBest(entry.Recipe.RecipeId, out best, out rank);
                        if (rank != Rank.None)
                        {
                            status = LevelStatus.Completed;
                        }
                        else
                        {
                            status = previousCleared || unlockAll ? LevelStatus.Open : LevelStatus.Locked;
                        }
                    }

                    slots.Add(new LevelSlot(slots.Count + 1, c, chapter, entry, status, hasBest, best, rank));
                    previousCleared = rank != Rank.None;
                }
            }

            return slots;
        }

        /// <summary>The level the player is up to: the first open one, else the last one cleared. Null if neither.</summary>
        public static LevelSlot FindCurrent(IReadOnlyList<LevelSlot> slots)
        {
            LevelSlot lastCleared = null;
            foreach (var slot in slots)
            {
                if (slot.Status == LevelStatus.Open)
                {
                    return slot;
                }

                if (slot.Status == LevelStatus.Completed)
                {
                    lastCleared = slot;
                }
            }

            return lastCleared;
        }
    }
}
