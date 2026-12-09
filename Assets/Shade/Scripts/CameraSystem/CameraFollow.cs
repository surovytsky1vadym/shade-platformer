using Shade.Level;
using Shade.Player;
using UnityEngine;

namespace Shade.CameraSystem
{
    /// <summary>
    /// Smooth follow camera with horizontal look-ahead and optional level bounds.
    /// Execution order 100: after everything that moves in LateUpdate with the default order, and before
    /// <see cref="Level.ParallaxLayer"/> (200) and CameraShake (1000), so layers always read the final camera position.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.5f);
        [Tooltip("Seconds to catch up horizontally / vertically.")]
        public float smoothX = 0.12f;
        public float smoothY = 0.2f;
        [Tooltip("Horizontal catch-up time at dash speed. A dash is 3.5 units in 0.15 s: with the normal smoothing the player shoots " +
                 "ahead of the camera and then slides back across the screen, which reads as a freeze and jitter.")]
        public float dashSmoothX = 0.07f;
        [Tooltip("Horizontal speed (units/s) where the camera starts tightening, and where it is fully tight.")]
        public Vector2 tightenSpeeds = new Vector2(9f, 18f);
        [Tooltip("Camera leads this far in the facing direction.")]
        public float lookAhead = 2.2f;
        public float lookAheadSmooth = 0.4f;

        [Tooltip("When falling faster than this (units/s) the camera looks down so the landing is visible.")]
        public float fallLookThreshold = 11f;
        public float fallLookDown = 3f;
        public float fallLookSmooth = 0.25f;

        public bool useBounds;
        public Rect bounds = new Rect(0f, 0f, 100f, 30f);

        private Camera _cam;
        private PlayerController _player;
        private RespawnSystem _respawn;
        private float _velX, _velY, _ahead, _aheadVel, _down, _downVel;

        private void Awake() => _cam = GetComponent<Camera>();

        private void OnDisable()
        {
            if (_respawn != null) _respawn.Respawned -= SnapToTarget;
            _respawn = null;
        }

        private void Start()
        {
            _respawn = RespawnSystem.Instance;
            if (_respawn != null) _respawn.Respawned += SnapToTarget;
            if (target == null && PlayerController.Active != null) target = PlayerController.Active.transform;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = (Vector2)target.position + offset;
            p.z = transform.position.z;
            transform.position = Clamp(p);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerController.Active == null) return;
                target = PlayerController.Active.transform;
            }

            if (_player == null || _player.transform != target) _player = target.GetComponent<PlayerController>();
            PlayerController player = _player;
            float facing = player != null ? player.Facing : 1f;
            _ahead = Mathf.SmoothDamp(_ahead, facing * lookAhead, ref _aheadVel, lookAheadSmooth);

            float fall = player != null ? -player.Body.linearVelocity.y : 0f;
            float downTarget = fallLookDown * Mathf.Clamp01((fall - fallLookThreshold) / 6f);
            _down = Mathf.SmoothDamp(_down, downTarget, ref _downVel, fallLookSmooth);

            Vector2 goal = (Vector2)target.position + offset + new Vector2(_ahead, -_down);
            Vector3 p = transform.position;
            float speedX = player != null ? Mathf.Abs(player.Body.linearVelocity.x) : 0f;
            float tight = Mathf.InverseLerp(tightenSpeeds.x, tightenSpeeds.y, speedX);
            p.x = Mathf.SmoothDamp(p.x, goal.x, ref _velX, Mathf.Lerp(smoothX, dashSmoothX, tight));
            p.y = Mathf.SmoothDamp(p.y, goal.y, ref _velY, smoothY);
            transform.position = Clamp(p);
        }

        private Vector3 Clamp(Vector3 p)
        {
            if (!useBounds || _cam == null) return p;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            p.x = bounds.width > halfW * 2f ? Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW) : bounds.center.x;
            p.y = bounds.height > halfH * 2f ? Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH) : bounds.center.y;
            return p;
        }

        private void OnDrawGizmosSelected()
        {
            if (!useBounds) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
