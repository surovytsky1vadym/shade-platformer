using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>Soft glow sprite that breathes (scale + alpha, with a little noise so neighbours are out of sync).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowPulse : MonoBehaviour
    {
        public Color color = new Color(1f, 0.75f, 0.45f, 0.5f);
        public float baseScale = 1.6f;
        [Range(0f, 0.5f)] public float scaleAmount = 0.08f;
        [Range(0f, 1f)] public float alphaAmount = 0.25f;
        public float speed = 1.6f;
        [Tooltip("Master brightness 0..1 (the checkpoint lantern fades this in).")]
        [Range(0f, 1f)] public float intensity = 1f;

        private SpriteRenderer _sr;
        private float _phase;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _phase = (transform.position.x * 1.7f + transform.position.y * 0.9f) % 100f;
        }

        private void LateUpdate()
        {
            float t = Time.time * speed + _phase;
            float n = 0.5f + 0.35f * Mathf.Sin(t) + 0.15f * Mathf.Sin(t * 2.7f + 1.3f); // 0..1
            float s = baseScale * (1f + (n - 0.5f) * 2f * scaleAmount);
            transform.localScale = new Vector3(s, s, 1f);
            Color c = color;
            c.a *= intensity * Mathf.Lerp(1f - alphaAmount, 1f, n);
            _sr.color = c;
        }
    }
}
