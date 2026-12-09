using Shade.Animation;
using Shade.Core;
using Shade.Enemies;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Delivers the katana hits. The dash is an attack too: every FixedUpdate of a dash sweeps its box and slashes
/// each enemy once per dash ("Dash Slash" animation event only logs/notifies). The J swing happens only when the "Katana Slash" action event arrives
    /// (from the attack animation through <see cref="AnimationEventRelay"/>, or called directly by tests):
    /// logs the action once per swing and hits enemies inside a box in front of the player.
    /// A slash kills a normal enemy in one hit; front-armored enemies (<see cref="EnemyConfig.frontArmored"/>)
    /// can only be killed from behind — a hit on the armored front costs the player one heart. Feedback (hit-stop, sparks, flash) listens to the events.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour, IActionEventReceiver
    {
        public const string SlashAction = "Katana Slash";
        public const string DashSlashAction = "Dash Slash";

        private readonly System.Collections.Generic.List<Collider2D> _hits = new System.Collections.Generic.List<Collider2D>(8);
        private readonly System.Collections.Generic.HashSet<BaseEnemy> _struck = new System.Collections.Generic.HashSet<BaseEnemy>();
        private readonly System.Collections.Generic.HashSet<BaseEnemy> _dashStruck = new System.Collections.Generic.HashSet<BaseEnemy>();
        private int _dashId = -1;
        private PlayerController _player;

        /// <summary>An enemy died from this slash.</summary>
        public event System.Action<BaseEnemy> EnemyKilled;
        /// <summary>The slash was blocked by an enemy's armored front (argument: the enemy). The player pays a heart.</summary>
        public event System.Action<BaseEnemy> SlashBlocked;

        private void Awake() => _player = GetComponent<PlayerController>();

        /// <summary>Entry point for animation events. Unknown names and events outside a swing/dash are ignored.</summary>
        public void OnActionEvent(string action)
        {
            if (action == SlashAction)
            {
                PlayerAttackState attack = _player.AttackState;
                if (_player.Machine.Current != attack || attack.ActionFired) return;
                attack.ActionFired = true;

                Debug.Log("[Action] " + action);
                _player.NotifyActionPerformed(action);
                HitEnemies(AttackBoxCenter(false), _player.Config.attackBoxSize, _struck);
            }
            else if (action == DashSlashAction)
            {
                PlayerDashState dash = _player.DashState;
                if (_player.Machine.Current != dash || dash.ActionFired) return;
                dash.ActionFired = true;

                Debug.Log("[Action] " + action);
                _player.NotifyActionPerformed(action);
            }
        }

        // The dash is an attack: every FixedUpdate of the dash sweeps its box; each enemy is resolved once per dash.
        private void FixedUpdate()
        {
            PlayerDashState dash = _player.DashState;
            if (_player.Machine.Current != dash) return;
            if (_dashId != dash.DashId)
            {
                _dashId = dash.DashId;
                _dashStruck.Clear();
            }
            HitEnemies(AttackBoxCenter(true), _player.Config.dashBoxSize, _dashStruck);
        }

        private Vector2 AttackBoxCenter(bool dash)
        {
            PlayerMovementConfig c = _player.Config;
            Vector2 o = dash ? c.dashBoxCenter : c.attackBoxCenter;
            return (Vector2)_player.transform.position + new Vector2(o.x * _player.Facing, o.y);
        }

        private void HitEnemies(Vector2 center, Vector2 size, System.Collections.Generic.HashSet<BaseEnemy> struck)
        {
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = Layers.EnemyMask };
            _hits.Clear();
            Physics2D.OverlapBox(center, size, 0f, filter, _hits);
            Vector2 from = _player.transform.position;
            if (struck == _struck) struck.Clear(); // an enemy with several colliders is hit once per swing
            foreach (Collider2D hit in _hits)
            {
                var enemy = hit.GetComponent<BaseEnemy>();
                if (enemy == null || enemy.IsDead || !struck.Add(enemy)) continue;
                switch (enemy.TakeHit(from))
                {
                    case SlashResult.Killed: EnemyKilled?.Invoke(enemy); break;
                    case SlashResult.Blocked: OnBlocked(enemy); break;
                }
            }
        }

        // Armored front: the enemy is untouched, the player pays one heart (Hurt/Death interrupts a dash or swing).
        private void OnBlocked(BaseEnemy enemy)
        {
            SlashBlocked?.Invoke(enemy);
            Vector2 source = enemy.Collider.bounds.center;
            if (_player.TryHurt(source, 1)) return;
            // Invulnerable: no heart lost, but the clang still stops the dash.
            if (_player.Machine.Current == _player.DashState) _player.Knockback(source);
            else _player.PushBack(_player.Facing > 0 ? -1 : 1);
        }

        private void OnDrawGizmosSelected()
        {
            if (_player == null) _player = GetComponent<PlayerController>();
            if (_player == null || _player.Config == null) return;
            PlayerMovementConfig c = _player.Config;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(AttackBoxCenter(false), c.attackBoxSize);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(AttackBoxCenter(true), c.dashBoxSize);
        }
    }
}
