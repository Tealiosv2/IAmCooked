using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// Sounds for one kind of mini-game (washing, slicing, the oven...). A step's <see cref="MiniGameConfig"/> points at a
    /// profile; recipes reuse the same profiles, so a new recipe needs no new audio setup.
    /// </summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Audio/Step Audio Profile", fileName = "StepAudio")]
    public class StepAudioProfile : ScriptableObject
    {
        [Tooltip("An action begins: grabbing an item, starting a swipe, the oven meter starting to move. " +
                 "A pick starts and finishes on the same click, so give Pick only one of the two sounds.")]
        [SerializeField] private AudioCue _actionStart = new AudioCue();

        [Tooltip("The physical sound of a finished action: a pluck, a chop, a slice landing on the plate, the oven ding. " +
                 "Plays under the library's quality sound. Skipped for rejected actions.")]
        [SerializeField] private AudioCue _actionComplete = new AudioCue();

        [Tooltip("Looped while the step runs, e.g. running water while washing.")]
        [SerializeField] private AudioClip _ambience;

        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.5f;

        public AudioCue ActionStart => _actionStart;
        public AudioCue ActionComplete => _actionComplete;
        public AudioClip Ambience => _ambience;
        public float AmbienceVolume => _ambienceVolume;
    }
}
