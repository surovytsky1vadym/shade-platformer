using Shade.Animation;
using Shade.Core;
using Shade.Enemies;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Delivers the katana hit. It happens only when the "Katana Slash" action event arrives
    /// (from the attack animation through <see cref="AnimationEventRelay"/>, or called directly by tests):
    /// logs the action once per swing and hurts enemies inside a box in front of the player.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour, IActionEventReceiver
    {
        public const string SlashAction = "Katana Slash";

        private readonly System.Collections.Generic.List<Collider2D> _hits = new System.Collections.Generic.List<Collider2D>(8);
        private PlayerController _player;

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
            foreach (Collider2D hit in _hits)
            {
                var enemy = hit.GetComponent<BaseEnemy>();
                if (enemy != null && !enemy.IsDead) enemy.TakeHit(_player.transform.position);
            }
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
