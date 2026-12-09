using System.Collections.Generic;
using Shade.Enemies;
using UnityEngine;

namespace Shade.Animation
{
    /// <summary>
    /// Generic driver for every enemy: maps <see cref="BaseEnemy.StateName"/> to the shared Animator contract
    /// (Mode int, Speed, Hurt trigger, Dead bool). A new enemy type needs only a new AnimatorController that
    /// reads these parameters; state names that are not mapped fall back to <see cref="EnemyMode.Idle"/>
    /// (add your own with <see cref="Map"/>). Never changes gameplay.
    /// </summary>
    [RequireComponent(typeof(BaseEnemy))]
    public class EnemyAnimationDriver : MonoBehaviour
    {
        private static readonly Dictionary<string, EnemyMode> Modes = new Dictionary<string, EnemyMode>
        {
            { "Idle", EnemyMode.Idle },
            { "Patrol", EnemyMode.Move },
            { "Fly", EnemyMode.Move },
            { "ChargeWindup", EnemyMode.Windup },
            { "JumpWindup", EnemyMode.Windup },
            { "SwoopWindup", EnemyMode.Windup },
            { "Charge", EnemyMode.Attack },
            { "Swoop", EnemyMode.Attack },
            { "Jump", EnemyMode.Rise },
            { "Fall", EnemyMode.Fall },
            { "Land", EnemyMode.Land },
            { "Recover", EnemyMode.Recover },
            { "Hurt", EnemyMode.Hurt },
        };

        /// <summary>Registers the animation mode for a custom enemy state name.</summary>
        public static void Map(string stateName, EnemyMode mode) => Modes[stateName] = mode;

        public Animator animator;

        private BaseEnemy _enemy;

        private void Awake()
        {
            _enemy = GetComponent<BaseEnemy>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            if (_enemy == null) _enemy = GetComponent<BaseEnemy>();
            _enemy.StateChanged += OnStateChanged;
        }

        private void OnDisable() => _enemy.StateChanged -= OnStateChanged;

        private void OnStateChanged(string state)
        {
            if (state == "Hurt" && animator != null && animator.isActiveAndEnabled) animator.SetTrigger(EnemyAnim.HurtId);
        }

        private void LateUpdate()
        {
            if (animator == null || _enemy.Machine.Current == null) return;
            string state = _enemy.StateName;
            if (!Modes.TryGetValue(state, out EnemyMode mode)) mode = EnemyMode.Idle;
            animator.SetInteger(EnemyAnim.ModeId, (int)mode);
            animator.SetFloat(EnemyAnim.SpeedId, Mathf.Abs(_enemy.Body.linearVelocity.x));
            animator.SetBool(EnemyAnim.DeadId, _enemy.IsDead);
        }
    }
}
