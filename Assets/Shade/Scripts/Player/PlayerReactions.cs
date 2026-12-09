using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Maps contacts to reactions: enemy touch → damage (a heart; ignored while invulnerable or dead),
    /// hazard touch → instant death. Debug keys: H = remove a heart (Hurt), N = test Death.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerContactSensor))]
    public class PlayerReactions : MonoBehaviour
    {
        public KeyCode hurtKey = KeyCode.H;
        public KeyCode deathKey = KeyCode.N;

        private PlayerController _player;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            var sensor = GetComponent<PlayerContactSensor>();
            sensor.EnemyTouched += enemy =>
            {
                if (_player.StateName == "Dash") return; // the dash is an attack: PlayerCombat resolves the enemy (kill, or one heart on an armored front)
                var e = enemy.GetComponent<Enemies.BaseEnemy>();
                _player.TryHurt(enemy.bounds.center, e != null ? e.Config.contactDamage : 1);
            };
            sensor.HazardTouched += _ => _player.Die();
        }

        private void Update()
        {
            if (Input.GetKeyDown(hurtKey))
                _player.TryHurt((Vector2)_player.transform.position - Vector2.right * _player.Facing);
            if (Input.GetKeyDown(deathKey))
                _player.Die();
        }
    }
}
