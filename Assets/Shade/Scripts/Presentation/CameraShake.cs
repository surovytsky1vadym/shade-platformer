using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Additive camera shake. The offset is removed in Update (before every LateUpdate) and re-applied in a
    /// late LateUpdate, so CameraFollow (which smooths from transform.position) never sees the shake.
    /// Call CameraShake.Shake(amplitude, duration) from anywhere; it does nothing if there is no instance.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Tooltip("Hard cap on amplitude (world units) so stacked shakes stay subtle.")]
        public float maxAmplitude = 0.35f;

        private Vector3 _applied;
        private float _amplitude, _duration, _remaining;

        /// <summary>Starts (or strengthens) a shake. A weaker shake never overrides a stronger running one.</summary>
        public static void Shake(float amplitude, float duration = 0.15f) => Instance?.Add(amplitude, duration);

        private void Add(float amplitude, float duration)
        {
            amplitude = Mathf.Min(amplitude, maxAmplitude);
            float current = _duration > 0f ? _amplitude * (_remaining / _duration) : 0f;
            if (amplitude < current) return;
            _amplitude = amplitude;
            _duration = Mathf.Max(0.01f, duration);
            _remaining = _duration;
        }

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            transform.position -= _applied;
            _applied = Vector3.zero;
        }

        private void Update()
        {
            transform.position -= _applied;
            _applied = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            float k = Mathf.Max(0f, _remaining / _duration);
            Vector2 o = Random.insideUnitCircle * (_amplitude * k);
            _applied = new Vector3(o.x, o.y, 0f);
            transform.position += _applied;
        }
    }
}
