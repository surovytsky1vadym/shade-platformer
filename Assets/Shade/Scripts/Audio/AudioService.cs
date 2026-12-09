using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shade.Audio
{
    /// <summary>
    /// Global sound player: a pool of one-shot sources, a crossfading music channel and fading ambience layers.
    /// It is created automatically (DontDestroyOnLoad), so wiring a new sound is a single line anywhere:
    /// <c>AudioService.Play(SoundId.Block, transform.position);</c>
    /// Gameplay code never needs to know about it; the Audio components subscribe to gameplay events instead.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        private const int PoolSize = 20;
        private const string KeyMaster = "shade.vol.master", KeySfx = "shade.vol.sfx", KeyMusic = "shade.vol.music";

        public static AudioService Instance { get; private set; }

        /// <summary>Raised for every play request, before volume/cooldown checks (tests and tooling listen here).</summary>
        public static event Action<SoundId, Vector3> PlayRequested;

        // ---- volumes ---------------------------------------------------------------------------

        private static float _master = -1f, _sfx = -1f, _music = -1f;
        public static float MasterVolume { get => Load(ref _master, KeyMaster); set => Store(ref _master, KeyMaster, value); }
        public static float SfxVolume { get => Load(ref _sfx, KeySfx); set => Store(ref _sfx, KeySfx, value); }
        public static float MusicVolume { get => Load(ref _music, KeyMusic); set => Store(ref _music, KeyMusic, value); }

        private static float Load(ref float cache, string key)
        {
            if (cache < 0f) cache = Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
            return cache;
        }

        private static void Store(ref float cache, string key, float v)
        {
            cache = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(key, cache);
        }

        /// <summary>Temporary music attenuation (pause menu); 1 = none.</summary>
        public static float MusicDuck { get; set; } = 1f;

        // ---- spatial helper ---------------------------------------------------------------------

        public const float NearDistance = 7f;
        public const float FarDistance = 22f;
        public const float PanWidth = 14f;

        private static Camera _cam;

        /// <summary>Distance falloff and stereo pan of a world point relative to the camera (2D game: x/y only).</summary>
        public static void Spatialize(Vector3 position, out float gain, out float pan)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) { gain = 1f; pan = 0f; return; }
            Vector2 d = (Vector2)position - (Vector2)_cam.transform.position;
            gain = 1f - Mathf.Clamp01((d.magnitude - NearDistance) / (FarDistance - NearDistance));
            gain *= gain;
            pan = Mathf.Clamp(d.x / PanWidth, -0.75f, 0.75f);
        }

        // ---- public API -------------------------------------------------------------------------

        /// <summary>Plays a non-positional sound.</summary>
        public static void Play(SoundId id, float volumeScale = 1f, float pitchScale = 1f) =>
            Ensure().PlayInternal(id, null, volumeScale, pitchScale);

        /// <summary>Plays a sound at a world position (distance falloff and pan, if the bank entry is spatial).</summary>
        public static void Play(SoundId id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f) =>
            Ensure().PlayInternal(id, position, volumeScale, pitchScale);

        /// <summary>Starts (or retargets) the music track; the previous one fades out. Same id = just a volume change.</summary>
        public static void SetMusic(SoundId id, float volumeScale = 1f, float fade = 2f) => Ensure().SetMusicInternal(id, volumeScale, fade);

        /// <summary>Sets the active ambience layers (each fades in/out). Pass no ids to silence the ambience.</summary>
        public static void SetAmbience(float fade, params SoundId[] ids) => Ensure().SetAmbienceInternal(ids, fade);

        public static SoundBank Bank => Ensure()._bank;

        // ---- implementation ---------------------------------------------------------------------

        private SoundBank _bank;
        private readonly AudioSource[] _pool = new AudioSource[PoolSize];
        private int _next;

        private class Layer
        {
            public SoundId id;
            public AudioSource source;
            public float level, target, fade;
            public float scale = 1f;
            public bool music;
        }
        private readonly List<Layer> _layers = new List<Layer>();
        private SoundId _currentMusic;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() => Ensure();

        private static AudioService Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioService");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioService>();
            return Instance;
        }

        private void Awake()
        {
            Instance = this;
            _bank = Resources.Load<SoundBank>("SoundBank");
            if (_bank != null) _bank.ResetRuntimeState();
            if (_bank == null) Debug.LogWarning("[Shade] SoundBank asset is missing (Resources/SoundBank): the game will be silent.");
            for (int i = 0; i < PoolSize; i++) _pool[i] = NewSource("Sfx" + i);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private AudioSource NewSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _cam = null;
            MusicDuck = 1f;
            SceneAudio.Apply(scene.name);
        }

        private void PlayInternal(SoundId id, Vector3? position, float volumeScale, float pitchScale)
        {
            PlayRequested?.Invoke(id, position ?? Vector3.zero);
            if (_bank == null) return;
            SoundBank.Entry e = _bank.Get(id);
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            if (Time.unscaledTime - e.LastPlayTime < e.cooldown) return;

            float gain = 1f, pan = 0f;
            if (position.HasValue && e.spatial) Spatialize(position.Value, out gain, out pan);
            float vol = e.volume * volumeScale * gain * MasterVolume * SfxVolume;
            if (vol < 0.01f) return;

            AudioClip clip = e.Pick();
            if (clip == null) return;
            e.LastPlayTime = Time.unscaledTime;
            AudioSource s = NextSource();
            s.panStereo = pan;
            s.pitch = e.RandomPitch() * pitchScale;
            s.PlayOneShot(clip, vol);
        }

        private AudioSource NextSource()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                AudioSource s = _pool[(_next + i) % PoolSize];
                if (!s.isPlaying) { _next = (_next + i + 1) % PoolSize; return s; }
            }
            AudioSource steal = _pool[_next];   // everything busy: cut the oldest
            _next = (_next + 1) % PoolSize;
            steal.Stop();
            return steal;
        }

        private void SetMusicInternal(SoundId id, float scale, float fade)
        {
            foreach (Layer l in _layers)
            {
                if (!l.music) continue;
                if (l.id == id && id != SoundId.None) { l.target = 1f; l.scale = scale; l.fade = Mathf.Max(0.01f, fade); }
                else { l.target = 0f; l.fade = Mathf.Max(0.01f, fade); }
            }
            _currentMusic = id;
            if (id == SoundId.None || FindLayer(id, true) != null) return;
            AddLayer(id, true, scale, fade);
        }

        private void SetAmbienceInternal(SoundId[] ids, float fade)
        {
            foreach (Layer l in _layers)
            {
                if (l.music) continue;
                bool keep = Array.IndexOf(ids, l.id) >= 0;
                l.target = keep ? 1f : 0f;
                l.fade = Mathf.Max(0.01f, fade);
            }
            foreach (SoundId id in ids)
                if (FindLayer(id, false) == null) AddLayer(id, false, 1f, fade);
        }

        private Layer FindLayer(SoundId id, bool music)
        {
            foreach (Layer l in _layers) if (l.id == id && l.music == music && l.target > 0f) return l;
            return null;
        }

        private void AddLayer(SoundId id, bool music, float scale, float fade)
        {
            SoundBank.Entry e = _bank != null ? _bank.Get(id) : null;
            AudioClip clip = e?.Pick();
            if (clip == null) return;
            AudioSource s = NewSource((music ? "Music_" : "Amb_") + id);
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            s.time = UnityEngine.Random.value * clip.length * (music ? 0f : 1f);
            s.Play();
            _layers.Add(new Layer { id = id, source = s, level = 0f, target = 1f, fade = Mathf.Max(0.01f, fade), scale = scale, music = music });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                Layer l = _layers[i];
                l.level = Mathf.MoveTowards(l.level, l.target, dt / l.fade);
                SoundBank.Entry e = _bank.Get(l.id);
                float bus = l.music ? MusicVolume * MusicDuck : SfxVolume;
                l.source.volume = l.level * (e != null ? e.volume : 1f) * l.scale * bus * MasterVolume;
                if (l.target <= 0f && l.level <= 0f)
                {
                    Destroy(l.source.gameObject);
                    _layers.RemoveAt(i);
                }
            }
        }
    }
}
