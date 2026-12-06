using System.Collections.Generic;
using ImCooked.Scoring;

namespace ImCooked.Core
{
    /// <summary>Works out which levels are open from the save: the best ranks and the recipes already unlocked.</summary>
    public static class LevelProgression
    {
        /// <summary>
        /// Every level on the map in play order. The first level is always open; every other one opens once the level
        /// before it is cleared with Bronze or better, and stays open once the save lists it as unlocked.
        /// </summary>
        public static List<LevelSlot> BuildSlots(LevelMapDefinition map, bool unlockAll = false)
        {
            var save = SaveService.Current;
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
                        var id = entry.Recipe.RecipeId;
                        var record = save.Find(id);
                        hasBest = record != null && record.Attempts > 0;
                        if (hasBest)
                        {
                            best = record.BestScore;
                            rank = record.BestRank;
                        }

                        if (rank != Rank.None)
                        {
                            status = LevelStatus.Completed;
                        }
                        else
                        {
                            var open = previousCleared || unlockAll || save.Unlocked.Contains(id);
                            status = open ? LevelStatus.Open : LevelStatus.Locked;
                        }
                    }

                    slots.Add(new LevelSlot(slots.Count + 1, c, chapter, entry, status, hasBest, best, rank));
                    previousCleared = rank != Rank.None;
                }
            }

            return slots;
        }

        /// <summary>
        /// Adds every playable level's recipe to the save's unlock list (GDD 16.3), so an unlock outlasts a change to the
        /// map's order. Returns true if any was added, meaning the save needs writing.
        /// </summary>
        public static bool RecordUnlocks(IEnumerable<LevelSlot> slots, SaveModel save)
        {
            var added = false;
            foreach (var slot in slots)
            {
                var id = slot.Entry.Recipe != null ? slot.Entry.Recipe.RecipeId : null;
                if (slot.CanPlay && !string.IsNullOrEmpty(id) && !save.Unlocked.Contains(id))
                {
                    save.Unlocked.Add(id);
                    added = true;
                }
            }

            return added;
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
