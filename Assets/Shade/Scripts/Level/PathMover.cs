using UnityEngine;

namespace Shade.Level
{
    /// <summary>
    /// Moves a kinematic body back and forth between local waypoints with eased ends and pauses.
    /// Base for moving platforms and moving hazards (saws).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PathMover : MonoBehaviour
    {
        [Tooltip("Waypoints relative to the start position.")]
        public Vector2[] points = { Vector2.zero, new Vector2(4f, 0f) };
        public float speed = 3f;
        public float pauseAtPoints = 0.35f;
        [Tooltip("Phase offset in seconds so several movers are out of sync.")]
        public float startDelay;

        public Vector2 Velocity { get; private set; }

        private Rigidbody2D _body;
        private Vector2 _origin;
        private int _index;
        private int _dir = 1;
        private float _pause;
        private float _segmentT;

        protected virtual void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _origin = transform.position;
            _pause = startDelay;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (points == null || points.Length < 2) { Velocity = Vector2.zero; return; }

            if (_pause > 0f)
            {
                _pause -= dt;
                Velocity = Vector2.zero;
                return;
            }

            Vector2 a = _origin + points[_index];
            Vector2 b = _origin + points[_index + _dir];
            float length = Mathf.Max(0.001f, Vector2.Distance(a, b));
            _segmentT = Mathf.Min(1f, _segmentT + speed * dt / length);

            // Smoothstep easing so platforms accelerate/brake instead of snapping direction.
            float eased = _segmentT * _segmentT * (3f - 2f * _segmentT);
            Vector2 next = Vector2.Lerp(a, b, eased);
            Velocity = (next - _body.position) / dt;
            _body.MovePosition(next);

            if (_segmentT >= 1f)
            {
                _segmentT = 0f;
                _index += _dir;
                if (_index == points.Length - 1 || _index == 0) _dir = -_dir;
                _pause = pauseAtPoints;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (points == null) return;
            Vector2 origin = Application.isPlaying ? _origin : (Vector2)transform.position;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < points.Length - 1; i++)
                Gizmos.DrawLine(origin + points[i], origin + points[i + 1]);
        }
    }
}
