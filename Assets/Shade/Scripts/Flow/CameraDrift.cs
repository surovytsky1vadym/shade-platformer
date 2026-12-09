using UnityEngine;

namespace Shade.Flow
{
    /// <summary>Slowly sways the camera so the parallax layers of a menu backdrop gently move.</summary>
    public class CameraDrift : MonoBehaviour
    {
        public float amplitude = 2.5f;
        public float speed = 0.15f;

        private Vector3 _start;

        private void Awake() => _start = transform.position;

        private void Update() =>
            transform.position = _start + new Vector3(Mathf.Sin(Time.unscaledTime * speed * Mathf.PI * 2f) * amplitude, 0f, 0f);
    }
}
