using Shade.Level;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Checkpoint lantern presentation: unlit sprite (frames[0]) until Checkpoint.Activated, then the flame
    /// flickers through frames[1..], the glow fades in and a burst of sparks flies up.
    /// </summary>
    public class CheckpointLantern : MonoBehaviour
    {
        public Checkpoint checkpoint;
        public SpriteRenderer lantern;
        [Tooltip("0 = unlit, 1..n = flame frames.")] public Sprite[] frames;
        public GlowPulse glow;
        public ParticleSystem sparks;
        public float flickerInterval = 0.11f;
        public float glowFadeTime = 0.6f;
        public Color sparkColor = new Color(1f, 0.72f, 0.3f, 1f);
        public Vector2 sparkOrigin = new Vector2(0f, 0.85f);

        private bool _lit;
        private float _timer, _fade;
        private int _frame;

        private void Awake()
        {
            if (checkpoint == null) checkpoint = GetComponent<Checkpoint>();
            if (glow != null) glow.intensity = 0f;
        }

        private void OnEnable()
        {
            if (checkpoint == null) return;
            checkpoint.Activated += OnActivated;
            if (checkpoint.IsActive) Light(false);
        }

        private void OnDisable()
        {
            if (checkpoint != null) checkpoint.Activated -= OnActivated;
        }

        private void OnActivated() => Light(true);

        private void Light(bool withSparks)
        {
            _lit = true;
            if (!withSparks || sparks == null) return;
            Vector2 o = (Vector2)transform.position + sparkOrigin;
            for (int i = 0; i < 18; i++)
            {
                Vector2 v = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 4.2f));
                FxUtil.Emit(sparks, o + new Vector2(Random.Range(-0.1f, 0.1f), 0f), v, Random.Range(0.07f, 0.16f), sparkColor, Random.Range(0.5f, 1.1f));
            }
        }

        private void Update()
        {
            if (!_lit || lantern == null || frames == null || frames.Length < 2) return;
            _fade = Mathf.Min(1f, _fade + Time.deltaTime / Mathf.Max(0.01f, glowFadeTime));
            if (glow != null) glow.intensity = _fade;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = flickerInterval * Random.Range(0.7f, 1.4f);
            int next = Random.Range(1, frames.Length - 1);
            if (_frame >= 1 && next >= _frame) next++; // never repeat the same frame
            _frame = Mathf.Clamp(next, 1, frames.Length - 1);
            lantern.sprite = frames[_frame];
        }
    }
}
