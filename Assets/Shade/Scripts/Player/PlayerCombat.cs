using Shade.Animation;
using Shade.Core;
using Shade.Enemies;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Delivers the katana hit. It happens only when the "Katana Slash" action event arrives
    /// (from the attack animation through <see cref="AnimationEventRelay"/>, or called directly by tests):
    /// logs the action once per swing and hits enemies inside a box in front of the player.
    /// A slash kills a normal enemy in one hit; front-armored enemies (<see cref="EnemyConfig.frontArmored"/>)
    /// block it and can only be killed from behind. Feedback (hit-stop, sparks, flash) listens to the events.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour, IActionEventReceiver
    {
        public const string SlashAction = "Katana Slash";

        private readonly System.Collections.Generic.List<Collider2D> _hits = new System.Collections.Generic.List<Collider2D>(8);
        private readonly System.Collections.Generic.HashSet<BaseEnemy> _struck = new System.Collections.Generic.HashSet<BaseEnemy>();
        private PlayerController _player;

        /// <summary>An enemy died from this slash.</summary>
        public event System.Action<BaseEnemy> EnemyKilled;
        /// <summary>The slash was blocked by an enemy's armored front (argument: the enemy).</summary>
        public event System.Action<BaseEnemy> SlashBlocked;

        private void Awake() => _player = GetComponent<PlayerController>();

        /// <summary>Entry point for animation events. Unknown names and events outside a swing are ignored.</summary>
        public void OnActionEvent(string action)
        {
            if (action != SlashAction) return;
            PlayerAttackState attack = _player.AttackState;
            if (_player.Machine.Current != attack || attack.ActionFired) return;
            attack.ActionFired = true;

            Debug.Log("[Action] " + action);
            _player.NotifyActionPerformed(action);
            HitEnemies();
        }

        private void HitEnemies()
        {
            PlayerMovementConfig c = _player.Config;
            Vector2 center = (Vector2)_player.transform.position + new Vector2(c.attackBoxCenter.x * _player.Facing, c.attackBoxCenter.y);
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = Layers.EnemyMask };
            _hits.Clear();
            Physics2D.OverlapBox(center, c.attackBoxSize, 0f, filter, _hits);
            Vector2 from = _player.transform.position;
            bool blocked = false;
            _struck.Clear(); // an enemy with several colliders is hit once per swing
            foreach (Collider2D hit in _hits)
            {
                var enemy = hit.GetComponent<BaseEnemy>();
                if (enemy == null || enemy.IsDead || !_struck.Add(enemy)) continue;
                switch (enemy.TakeHit(from))
                {
                    case SlashResult.Killed: EnemyKilled?.Invoke(enemy); break;
                    case SlashResult.Blocked: blocked = true; SlashBlocked?.Invoke(enemy); break;
                }
            }
            if (blocked) _player.PushBack(_player.Facing > 0 ? -1 : 1); // bounce back from the clang
        }

        private void OnDrawGizmosSelected()
        {
            if (_player == null) _player = GetComponent<PlayerController>();
            if (_player == null || _player.Config == null) return;
            PlayerMovementConfig c = _player.Config;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube((Vector2)transform.position + new Vector2(c.attackBoxCenter.x * _player.Facing, c.attackBoxCenter.y), c.attackBoxSize);
        }
    }
}
