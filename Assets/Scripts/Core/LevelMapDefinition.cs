using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// The level-select map: chapters of levels in play order. Levels are numbered from 1 across chapters, and each one
    /// opens once the level before it is cleared (see <see cref="LevelProgression"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Level Map", fileName = "LevelMap")]
    public class LevelMapDefinition : ScriptableObject
    {
        [SerializeField] private List<LevelChapter> _chapters = new List<LevelChapter>();

        public IReadOnlyList<LevelChapter> Chapters => _chapters;
    }
}
