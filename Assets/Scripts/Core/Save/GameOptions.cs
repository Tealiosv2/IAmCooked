using System;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Settings from the Options screen (GDD 11.5), kept in the save file.</summary>
    [Serializable]
    public class GameOptions
    {
        // Master, Music, SFX, Ambient, in VolumeChannel order.
        private static readonly int[] DefaultVolumes = { 80, 70, 85, 60 };

        [SerializeField] private int[] _volumes = (int[])DefaultVolumes.Clone();
        [SerializeField] private WindowMode _windowMode = WindowMode.Borderless;

        public WindowMode WindowMode
        {
            get => _windowMode;
            set => _windowMode = value;
        }

        /// <summary>The channel's volume, 0 to 100.</summary>
        public int GetVolume(VolumeChannel channel)
        {
            RepairVolumes();
            return Mathf.Clamp(_volumes[(int)channel], 0, 100);
        }

        /// <summary>The channel's volume as a 0 to 1 gain, for an AudioSource or the listener.</summary>
        public float GetGain(VolumeChannel channel)
        {
            return GetVolume(channel) / 100f;
        }

        public void SetVolume(VolumeChannel channel, int volume)
        {
            RepairVolumes();
            _volumes[(int)channel] = Mathf.Clamp(volume, 0, 100);
        }

        // A hand-edited save can have too few volumes; the missing ones get their defaults.
        private void RepairVolumes()
        {
            if (_volumes != null && _volumes.Length >= DefaultVolumes.Length)
            {
                return;
            }

            var repaired = (int[])DefaultVolumes.Clone();
            if (_volumes != null)
            {
                Array.Copy(_volumes, repaired, _volumes.Length);
            }

            _volumes = repaired;
        }
    }
}
