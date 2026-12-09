using Shade.Player;
using UnityEngine;

namespace Shade.Animation
{
    /// <summary>
    /// Reads the player's gameplay state and writes Animator parameters. Never changes gameplay.
    /// Continuous values are written every frame; one-shot reactions (hurt, attack, double jump) use triggers
    /// raised from gameplay events.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimationDriver : MonoBehaviour
    {
        public Animator animator;

        private PlayerController _player;
        private bool _wasDead;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            if (_player == null) _player = GetComponent<PlayerController>();
            _player.Jumped += OnJumped;
            _player.Hurt += OnHurt;
            _player.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            _player.Jumped -= OnJumped;
            _player.Hurt -= OnHurt;
            _player.StateChanged -= OnStateChanged;
        }

        private void OnJumped(JumpKind kind)
        {
            if (kind == JumpKind.Double) Trigger(PlayerAnim.DoubleJumpId);
        }

        private void OnHurt() => Trigger(PlayerAnim.HurtId);

        private void OnStateChanged(string state)
        {
            if (state == "Attack") Trigger(PlayerAnim.AttackId);
        }

        private void Trigger(int id)
        {
            if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(id);
        }

        private void LateUpdate()
        {
            if (animator == null || _player.Machine.Current == null) return;
            Vector2 v = _player.Body.linearVelocity;
            string state = _player.StateName;
            bool dead = _player.IsDead;

            animator.SetFloat(PlayerAnim.SpeedId, Mathf.Abs(v.x - _player.GroundVelocity.x));
            animator.SetFloat(PlayerAnim.VerticalSpeedId, v.y);
            animator.SetBool(PlayerAnim.GroundedId, _player.Sensor.Grounded);
            animator.SetBool(PlayerAnim.DashingId, state == "Dash");
            animator.SetBool(PlayerAnim.WallSlidingId, state == "WallSlide");
            animator.SetBool(PlayerAnim.DeadId, dead);

            if (_wasDead && !dead)
            {   // respawned: drop reactions queued during the death
                animator.ResetTrigger(PlayerAnim.HurtId);
                animator.ResetTrigger(PlayerAnim.AttackId);
                animator.ResetTrigger(PlayerAnim.DoubleJumpId);
            }
            _wasDead = dead;
        }
    }
}
