using ImCooked.Scoring;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Sounds shared by every recipe: feedback for each action quality, step transitions, rank jingles and music.
    /// Per-mini-game sounds live in <see cref="StepAudioProfile"/> assets instead.
    /// </summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Audio/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Action quality (plays over the step's own action sound)")]
        [SerializeField] private AudioCue _perfect = new AudioCue();
        [SerializeField] private AudioCue _good = new AudioCue();
        [SerializeField] private AudioCue _ok = new AudioCue();
        [SerializeField] private AudioCue _miss = new AudioCue();

        [Tooltip("The action didn't count and must be retried, e.g. a slice dropped on the wrong spot.")]
        [SerializeField] private AudioCue _rejected = new AudioCue();

        [Header("Steps")]
        [SerializeField] private AudioCue _stepStart = new AudioCue();
        [SerializeField] private AudioCue _stepComplete = new AudioCue();

        [Header("Results")]
        [SerializeField] private AudioCue _goldJingle = new AudioCue();
        [SerializeField] private AudioCue _silverJingle = new AudioCue();
        [SerializeField] private AudioCue _bronzeJingle = new AudioCue();

        [Tooltip("Played when the recipe scores below Bronze.")]
        [SerializeField] private AudioCue _noRankJingle = new AudioCue();

        [Header("Music (looped)")]
        [SerializeField] private AudioClip _menuMusic;
        [SerializeField] private AudioClip _cookingMusic;

        public AudioCue StepStart => _stepStart;
        public AudioCue StepComplete => _stepComplete;

        public AudioCue ForQuality(ActionQuality quality)
        {
            switch (quality)
            {
                case ActionQuality.Perfect: return _perfect;
                case ActionQuality.Good: return _good;
                case ActionQuality.Ok: return _ok;
                case ActionQuality.Miss: return _miss;
                default: return _rejected;
            }
        }

        public AudioCue ForRank(Rank rank)
        {
            switch (rank)
            {
                case Rank.Gold: return _goldJingle;
                case Rank.Silver: return _silverJingle;
                case Rank.Bronze: return _bronzeJingle;
                default: return _noRankJingle;
            }
        }

        public AudioClip ForMusic(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Menu: return _menuMusic;
                case MusicTrack.Cooking: return _cookingMusic;
                default: return null;
            }
        }
    }
}
