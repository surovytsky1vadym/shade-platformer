using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shade.Audio
{
    public enum SoundCategory { Sfx, Music, Ambience }

    /// <summary>
    /// The single place where sounds are configured: per sound one or more clips (a random one is picked),
    /// volume, pitch and random pitch variance. Built by the editor (Shade/Build Sound Bank) and loaded
    /// from Resources at runtime, so gameplay and audio code never reference clips directly.
    /// </summary>
    [CreateAssetMenu(menuName = "Shade/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId id;
            public SoundCategory category = SoundCategory.Sfx;
            [Tooltip("One of these is picked at random on every play (never the same twice in a row).")]
            public AudioClip[] clips;
            [Range(0f, 1.5f)] public float volume = 1f;
            [Range(0.25f, 3f)] public float pitch = 1f;
            [Tooltip("Random pitch offset, plus/minus.")] [Range(0f, 0.5f)] public float pitchVariance = 0.05f;
            [Tooltip("Positional: volume falls off and the sound pans by distance from the camera.")] public bool spatial;
            public bool loop;
            [Tooltip("Minimum seconds between two plays of this sound (stops stacking).")] public float cooldown;

            [NonSerialized] public int LastIndex = -1;
            [NonSerialized] public float LastPlayTime = float.NegativeInfinity;

            public AudioClip Pick()
            {
                if (clips == null || clips.Length == 0) return null;
                int i = UnityEngine.Random.Range(0, clips.Length);
                if (clips.Length > 1 && i == LastIndex) i = (i + 1) % clips.Length;
                LastIndex = i;
                return clips[i];
            }

            public float RandomPitch() => pitch * (1f + UnityEngine.Random.Range(-pitchVariance, pitchVariance));
        }

        public List<Entry> entries = new List<Entry>();

        private Dictionary<SoundId, Entry> _map;

        // Runtime-only state must not survive from a previous play session (domain reload may be off).
        private void OnEnable() => ResetRuntimeState();

        private void OnValidate() => _map = null;

        /// <summary>Clears cooldown/last-clip state and the lookup cache.</summary>
        public void ResetRuntimeState()
        {
            _map = null;
            if (entries == null) return;
            foreach (Entry e in entries)
            {
                if (e == null) continue;
                e.LastIndex = -1;
                e.LastPlayTime = float.NegativeInfinity;
            }
        }

        public Entry Get(SoundId id)
        {
            if (_map == null) BuildMap();
            return _map.TryGetValue(id, out Entry entry) ? entry : null;
        }

        private void BuildMap()
        {
            _map = new Dictionary<SoundId, Entry>();
            foreach (Entry e in entries)
            {
                if (e == null) continue;
                if (_map.ContainsKey(e.id)) { Debug.LogWarning($"[Shade] SoundBank has a duplicate entry for {e.id}; the last one wins.", this); }
                _map[e.id] = e;
            }
        }
    }
}
