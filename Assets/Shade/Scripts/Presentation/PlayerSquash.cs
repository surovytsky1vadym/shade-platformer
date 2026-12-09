using Shade.Player;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Squash and stretch on the "Squash" parent of the Visual child (pivot at the feet). The Visual itself keeps
    /// its own scale (facing flip by PlayerVisual, animation by an Animator), so nothing fights over localScale.
    /// </summary>
    public class PlayerSquash : MonoBehaviour
    {
        public PlayerController player;
        public Transform squash;
        [Tooltip("Scale right after a jump (x, y).")] public Vector2 jumpStretch = new Vector2(0.78f, 1.28f);
        [Tooltip("Scale on a hard landing (x, y); softer landings interpolate towards 1.")] public Vector2 landSquash = new Vector2(1.38f, 0.62f);
        [Tooltip("Scale held during a dash.")] public Vector2 dashStretch = new Vector2(1.35f, 0.78f);
        public float landSpeedForFullSquash = 20f;
        public float minLandSpeed = 4f;
        public float recoverTime = 0.09f;

        private Vector2 _scale = Vector2.one, _target = Vector2.one, _vel;

        private void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.StateChanged += OnState;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.StateChanged -= OnState;
            if (squash != null) squash.localScale = Vector3.one;
        }

        private void OnJumped(JumpKind kind) => _scale = jumpStretch;

        private void OnLanded(float impact)
        {
            if (impact < minLandSpeed) return;
            float t = Mathf.Clamp01((impact - minLandSpeed) / (landSpeedForFullSquash - minLandSpeed));
            _scale = Vector2.Lerp(Vector2.one, landSquash, t);
        }

        private void OnState(string state) => _target = state == "Dash" ? dashStretch : Vector2.one;

        private void LateUpdate()
        {
            if (squash == null) return;
            _scale.x = Mathf.SmoothDamp(_scale.x, _target.x, ref _vel.x, recoverTime);
            _scale.y = Mathf.SmoothDamp(_scale.y, _target.y, ref _vel.y, recoverTime);
            squash.localScale = new Vector3(_scale.x, _scale.y, 1f);
        }
    }
}
