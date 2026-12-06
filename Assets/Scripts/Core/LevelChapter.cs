using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>A run of levels on the map under one banner.</summary>
    [Serializable]
    public class LevelChapter
    {
        [SerializeField] private string _title = "New Chapter";

        [Tooltip("The banner, the path's stripes and the chapter's level buttons use this color.")]
        [SerializeField] private Color _color = new Color(0.89f, 0.27f, 0.22f);

        [SerializeField] private List<LevelEntry> _levels = new List<LevelEntry>();

        public string Title => _title;
        public Color Color => _color;
        public IReadOnlyList<LevelEntry> Levels => _levels;
    }
}
