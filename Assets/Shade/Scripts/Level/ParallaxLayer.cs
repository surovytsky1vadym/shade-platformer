using UnityEngine;

namespace Shade.Level
{
    /// <summary>Background layer that follows the camera at a fraction of its movement.</summary>
    [DefaultExecutionOrder(200)] // after CameraFollow (100): otherwise the background lags the camera by one frame and jitters
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("0 = fixed in the world, 1 = moves with the camera (infinitely far).")]
        [Range(0f, 1f)] public float factorX = 0.5f;
        [Range(0f, 1f)] public float factorY = 0.8f;

        private Transform _cam;
        private Vector3 _start;
        private Vector3 _camStart;
        private bool _camCaptured;

        private void Start()
        {
            _cam = Camera.main != null ? Camera.main.transform : null;
            _start = transform.position;
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            // Captured on the first LateUpdate so every Start (camera snap to the player) has already run.
            if (!_camCaptured) { _camStart = _cam.position; _camCaptured = true; }
            Vector3 d = _cam.position - _camStart;
            transform.position = new Vector3(_start.x + d.x * factorX, _start.y + d.y * factorY, _start.z);
        }
    }
}
