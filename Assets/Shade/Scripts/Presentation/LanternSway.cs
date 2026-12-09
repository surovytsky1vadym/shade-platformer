using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>Pendulum sway for hanging lanterns: rotates the pivot (sprite pivot is at the top) with a gentle gust modulation.</summary>
    public class LanternSway : MonoBehaviour
    {
        public Transform pivot;
        public float amplitude = 4f;
        public float period = 3.4f;
        [Tooltip("Extra slow gusts, in degrees.")] public float gust = 1.5f;

        private float _phase;

        private void Awake() => _phase = Mathf.Abs(transform.position.x * 0.77f + transform.position.y * 1.31f) % 6.28f;

        private void Update()
        {
            if (pivot == null) return;
            float t = Time.time;
            float a = amplitude * Mathf.Sin(t * Mathf.PI * 2f / period + _phase)
                      + gust * (Mathf.PerlinNoise(t * 0.25f, _phase) - 0.5f) * 2f;
            pivot.localRotation = Quaternion.Euler(0f, 0f, a);
        }
    }
}
