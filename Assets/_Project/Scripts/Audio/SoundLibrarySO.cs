using System;
using System.Collections.Generic;
using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.Audio
{
    [Serializable]
    public sealed class SoundEntry
    {
        public SoundId Id;
        [Tooltip("Drop any .wav/.mp3/.ogg here to replace the generated placeholder.")]
        public AudioClip Clip;
        [Tooltip("Extra takes of the same sound. One of Clip + these is picked at random each time.")]
        public AudioClip[] Variants = new AudioClip[0];
        [Range(0f, 1f)] public float Volume = 0.8f;
        [Range(0.5f, 2f)] public float PitchMin = 1f;
        [Range(0.5f, 2f)] public float PitchMax = 1f;
        [Tooltip("Ignore repeat requests closer than this (seconds). Stops rapid-fire stacking.")]
        [Min(0f)] public float MinInterval = 0.03f;
        /// <summary>Clip, or one of its extra takes, picked at random.</summary>
        public AudioClip PickClip()
        {
            if (Variants == null || Variants.Length == 0) return Clip;
            if (Clip == null) return Variants[UnityEngine.Random.Range(0, Variants.Length)];
            int i = UnityEngine.Random.Range(0, Variants.Length + 1);
            return i == 0 ? Clip : Variants[i - 1];
        }

    }

    /// <summary>SoundId -> clip + mix settings. Swap clips here without touching code.</summary>
    [CreateAssetMenu(menuName = "Elevator/Audio/Sound Library", fileName = "SoundLibrary")]
    public sealed class SoundLibrarySO : ScriptableObject
    {
        public List<SoundEntry> Entries = new List<SoundEntry>();

        [NonSerialized] private Dictionary<SoundId, SoundEntry> _lookup;

        public bool TryGet(SoundId id, out SoundEntry entry)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<SoundId, SoundEntry>();
                foreach (SoundEntry e in Entries)
                {
                    if (e != null) _lookup[e.Id] = e;
                }
            }
            return _lookup.TryGetValue(id, out entry) && entry.Clip != null;
        }

        private void OnValidate() => _lookup = null;
    }
}
