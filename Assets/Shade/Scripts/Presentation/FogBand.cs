using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>Slowly drifts a fog sprite sideways (relative to its parent, i.e. the camera).</summary>
    public class FogBand : MonoBehaviour
    {
        public float range = 3f;
        public float period = 45f;
        public float phase;

        private Vector3 _home;

        private void Awake() => _home = transform.localPosition;

        private void Update()
        {
            float x = Mathf.Sin(Time.time * Mathf.PI * 2f / period + phase) * range;
            transform.localPosition = _home + new Vector3(x, 0f, 0f);
        }
    }
}
