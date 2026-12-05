using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ImCooked.Core
{
    /// <summary>
    /// One sound event with optional variations. A random clip is picked each time (never the same one twice in a row
    /// when there are several) and its pitch is nudged, so repeated chops or clicks don't sound mechanical.
    /// </summary>
    [Serializable]
    public class AudioCue
    {
        [Tooltip("Variations of this sound. Leave empty for silence.")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("Pitch is randomised by up to this much either way.")]
        [SerializeField, Range(0f, 0.5f)] private float _pitchVariance = 0.05f;

        [NonSerialized] private int _lastIndex = -1;

        public float Volume => _volume;

        public bool HasClips
        {
            get
            {
                if (_clips == null)
                {
                    return false;
                }

                foreach (var clip in _clips)
                {
                    if (clip != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public float RandomPitch()
        {
            return 1f + Random.Range(-_pitchVariance, _pitchVariance);
        }

        /// <summary>A random assigned clip, or null when there is none.</summary>
        public AudioClip PickClip()
        {
            if (!HasClips)
            {
                return null;
            }

            // Retry a few times to skip empty slots and avoid an immediate repeat; fall back to the first clip found.
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var index = Random.Range(0, _clips.Length);
                if (_clips[index] == null || (index == _lastIndex && _clips.Length > 1))
                {
                    continue;
                }

                _lastIndex = index;
                return _clips[index];
            }

            foreach (var clip in _clips)
            {
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
