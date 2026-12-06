using System.Collections;
using ImCooked.Scoring;
using UnityEngine;
using UnityEngine.Audio;

namespace ImCooked.Core
{
    /// <summary>
    /// Plays the game's sound by listening to <see cref="GameEvents"/>; no gameplay system calls it. Shared cues come
    /// from the <see cref="AudioLibrary"/>, mini-game cues from the current step's <see cref="StepAudioProfile"/>. A cue
    /// with no clips is skipped, so the game runs with whatever subset of sounds has been assigned. The player's volume
    /// options scale everything: Master on the listener, and Music, SFX and Ambient on their own sources.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const float DuckFadeSeconds = 0.2f;
        private const float UnduckFadeSeconds = 1f;

        [SerializeField] private AudioLibrary _library;
        [SerializeField] private MusicTrack _music = MusicTrack.Cooking;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.6f;

        [Tooltip("Music volume, as a share of normal, while a rank jingle plays.")]
        [SerializeField, Range(0f, 1f)] private float _musicDuck = 0.3f;

        [SerializeField, Min(0f)] private float _ambienceFadeSeconds = 0.4f;

        [Tooltip("How many sound effects can play at once. When all are busy the oldest one is cut off.")]
        [SerializeField, Min(1)] private int _voices = 8;

        [Header("Optional mixer routing")]
        [SerializeField] private AudioMixerGroup _sfxOutput;
        [SerializeField] private AudioMixerGroup _musicOutput;

        private AudioSource[] _sfx;
        private int _nextVoice;
        private AudioSource _ambienceSource;
        private AudioSource _musicSource;
        private Coroutine _ambienceFade;
        private Coroutine _musicFade;
        private StepAudioProfile _step;

        private static GameOptions Options => SaveService.Current.Options;

        // The music's level at the player's Music volume.
        private float MusicLevel => _musicVolume * Options.GetGain(VolumeChannel.Music);

        private void Awake()
        {
            _sfx = new AudioSource[_voices];
            for (var i = 0; i < _voices; i++)
            {
                _sfx[i] = CreateSource(_sfxOutput, false, 128);
            }

            _ambienceSource = CreateSource(_sfxOutput, true, 64);
            _musicSource = CreateSource(_musicOutput, true, 0);
            AudioListener.volume = Options.GetGain(VolumeChannel.Master);
        }

        private void OnEnable()
        {
            GameEvents.OnRecipeStart += HandleRecipeStart;
            GameEvents.OnStepStart += HandleStepStart;
            GameEvents.OnActionStart += HandleActionStart;
            GameEvents.OnActionComplete += HandleActionComplete;
            GameEvents.OnStepComplete += HandleStepComplete;
            GameEvents.OnScoreCalculated += HandleScoreCalculated;
            GameEvents.OnOptionsChanged += ApplyOptions;
        }

        private void OnDisable()
        {
            GameEvents.OnRecipeStart -= HandleRecipeStart;
            GameEvents.OnStepStart -= HandleStepStart;
            GameEvents.OnActionStart -= HandleActionStart;
            GameEvents.OnActionComplete -= HandleActionComplete;
            GameEvents.OnStepComplete -= HandleStepComplete;
            GameEvents.OnScoreCalculated -= HandleScoreCalculated;
            GameEvents.OnOptionsChanged -= ApplyOptions;
        }

        private void Start()
        {
            if (_library == null)
            {
                Debug.LogWarning("AudioManager has no AudioLibrary, so the game is silent. Run I Am Cooked > Set Up Audio.", this);
                return;
            }

            var music = _library.ForMusic(_music);
            if (music != null)
            {
                _musicSource.clip = music;
                _musicSource.volume = MusicLevel;
                _musicSource.Play();
            }
        }

        private void HandleRecipeStart(RecipeDefinition recipe)
        {
            // A retry: drop whatever the last run left playing and bring the music back up after the results jingle.
            _step = null;
            StopAmbience(0f);
            if (_musicSource.isPlaying)
            {
                RestartFade(ref _musicFade, Fade(_musicSource, MusicLevel, DuckFadeSeconds, false));
            }
        }

        private void HandleStepStart(StepInfo step)
        {
            _step = step.Config != null ? step.Config.Audio : null;
            if (_library != null)
            {
                Play(_library.StepStart);
            }

            StartAmbience(_step);
        }

        private void HandleActionStart(ActionInfo action)
        {
            if (_step != null)
            {
                Play(_step.ActionStart);
            }
        }

        private void HandleActionComplete(ActionResult result)
        {
            // A rejected action didn't happen in the world (the slice goes back to the tray), so it has no physical sound.
            if (_step != null && result.Quality != ActionQuality.Rejected)
            {
                Play(_step.ActionComplete);
            }

            if (_library != null)
            {
                Play(_library.ForQuality(result.Quality));
            }
        }

        private void HandleStepComplete(StepInfo step)
        {
            _step = null;
            StopAmbience(_ambienceFadeSeconds);
            if (_library != null)
            {
                Play(_library.StepComplete);
            }
        }

        private void HandleScoreCalculated(RecipeScore score)
        {
            StopAmbience(_ambienceFadeSeconds);
            if (_library == null)
            {
                return;
            }

            var seconds = Play(_library.ForRank(score.Rank));
            if (seconds > 0f && _musicSource.isPlaying)
            {
                RestartFade(ref _musicFade, DuckMusic(seconds));
            }
        }

        /// <summary>Plays a cue on the next voice and returns how long it lasts, or 0 if the cue has no clip.</summary>
        private float Play(AudioCue cue)
        {
            var clip = cue?.PickClip();
            if (clip == null)
            {
                return 0f;
            }

            // Round-robin: the next voice is always the one started longest ago, so it is the right one to steal.
            var source = _sfx[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfx.Length;
            source.clip = clip;
            source.volume = cue.Volume * Options.GetGain(VolumeChannel.Sfx);
            source.pitch = cue.RandomPitch();
            source.Play();
            return clip.length / Mathf.Max(0.01f, source.pitch);
        }

        private void StartAmbience(StepAudioProfile profile)
        {
            if (profile == null || profile.Ambience == null)
            {
                StopAmbience(_ambienceFadeSeconds);
                return;
            }

            // Back-to-back steps with the same loop (oven temperature, then oven time) carry on without a restart.
            if (_ambienceSource.clip != profile.Ambience || !_ambienceSource.isPlaying)
            {
                _ambienceSource.clip = profile.Ambience;
                _ambienceSource.volume = 0f;
                _ambienceSource.Play();
            }

            RestartFade(ref _ambienceFade, Fade(_ambienceSource, AmbienceLevel(profile), _ambienceFadeSeconds, false));
        }

        private void StopAmbience(float seconds)
        {
            if (!_ambienceSource.isPlaying)
            {
                return;
            }

            RestartFade(ref _ambienceFade, Fade(_ambienceSource, 0f, seconds, true));
        }

        private IEnumerator DuckMusic(float seconds)
        {
            yield return Fade(_musicSource, MusicLevel * _musicDuck, DuckFadeSeconds, false);
            yield return new WaitForSecondsRealtime(seconds);
            yield return Fade(_musicSource, MusicLevel, UnduckFadeSeconds, false);
        }

        // A slider takes effect while it moves: the master on the listener, the music and the step's loop snapped to
        // their new levels. Sound effects pick up the SFX volume from their next sound.
        private void ApplyOptions()
        {
            AudioListener.volume = Options.GetGain(VolumeChannel.Master);
            if (_musicSource.isPlaying)
            {
                StopFade(ref _musicFade);
                _musicSource.volume = MusicLevel;
            }

            if (_step != null && _step.Ambience != null && _ambienceSource.isPlaying)
            {
                StopFade(ref _ambienceFade);
                _ambienceSource.volume = AmbienceLevel(_step);
            }
        }

        private static float AmbienceLevel(StepAudioProfile profile)
        {
            return profile.AmbienceVolume * Options.GetGain(VolumeChannel.Ambient);
        }

        private void RestartFade(ref Coroutine running, IEnumerator fade)
        {
            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(fade);
        }

        private void StopFade(ref Coroutine running)
        {
            if (running != null)
            {
                StopCoroutine(running);
                running = null;
            }
        }

        // Unscaled time, so fades still finish if the game is ever paused with timeScale.
        private static IEnumerator Fade(AudioSource source, float volume, float seconds, bool stopAtEnd)
        {
            var from = source.volume;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(from, volume, t / seconds);
                yield return null;
            }

            source.volume = volume;
            if (stopAtEnd)
            {
                source.Stop();
            }
        }

        private AudioSource CreateSource(AudioMixerGroup output, bool loop, int priority)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.priority = priority;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = output;
            return source;
        }
    }
}
