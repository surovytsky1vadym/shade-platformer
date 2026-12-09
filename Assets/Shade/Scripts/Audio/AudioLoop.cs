using UnityEngine;

namespace Shade.Audio
{
    /// <summary>
    /// A looping sound owned by an object (saw whir, wall-slide scrape). In spatial mode its volume and pan follow
    /// the distance to the camera. <see cref="Intensity"/> (0..1) is faded smoothly, so the sound can be switched
    /// by a state without clicks.
    /// </summary>
    public class AudioLoop : MonoBehaviour
    {
        public SoundId id = SoundId.SawLoop;
        public bool spatial = true;
        [Tooltip("Start at full intensity (a saw always spins); otherwise a script drives Intensity.")]
        public bool alwaysOn = true;
        public float fadeSpeed = 6f;

        public float Intensity { get; set; }

        private AudioSource _source;
        private float _level;
        private float _baseVolume = 1f;

        private void Start()
        {
            SoundBank bank = AudioService.Bank;
            SoundBank.Entry e = bank != null ? bank.Get(id) : null;
            AudioClip clip = e?.Pick();
            if (clip == null) { enabled = false; return; }
            _baseVolume = e.volume;
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = clip;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.pitch = e.RandomPitch();
            _source.time = Random.value * clip.length;   // several saws must not phase together
            _source.Play();
            if (alwaysOn) Intensity = 1f;
        }

        private void Update()
        {
            if (_source == null) return;
            _level = Mathf.MoveTowards(_level, Intensity, fadeSpeed * Time.unscaledDeltaTime);
            float gain = 1f, pan = 0f;
            if (spatial) AudioService.Spatialize(transform.position, out gain, out pan);
            _source.panStereo = pan;
            _source.volume = _level * gain * _baseVolume * AudioService.MasterVolume * AudioService.SfxVolume;
        }
    }
}
