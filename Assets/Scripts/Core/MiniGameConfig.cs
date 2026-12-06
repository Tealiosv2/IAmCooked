using ImCooked.MiniGames;
using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// One step of a recipe. Subclasses hold the tuning for a mini-game type and know which component plays it.
    /// </summary>
    public abstract class MiniGameConfig : ScriptableObject
    {
        [SerializeField] private string _displayName = "Step";
        [SerializeField, TextArea(2, 4)] private string _instructions = "";

        [Tooltip("Share of the recipe total. Weights across a recipe should sum to 1.")]
        [SerializeField, Min(0f)] private float _weight = 0.2f;

        [Tooltip("Sounds for this kind of mini-game. Empty plays only the shared sounds from the AudioLibrary.")]
        [SerializeField] private StepAudioProfile _audio;

        public string DisplayName => _displayName;
        public string Instructions => _instructions;
        public float Weight => _weight;
        public StepAudioProfile Audio => _audio;

        public abstract StepScoreMode ScoreMode { get; }
        public abstract CameraView CameraView { get; }

        /// <summary>Adds the component that plays this step to <paramref name="host"/>.</summary>
        public abstract MiniGameBase CreateMiniGame(GameObject host);
    }
}
