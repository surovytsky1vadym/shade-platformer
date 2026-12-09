using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Maps contacts to reactions: enemy touch → Hurt (ignored while invulnerable or dead),
    /// hazard touch → Death. Debug keys: H = test Hurt, N = test Death.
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
            sensor.EnemyTouched += enemy => _player.TryHurt(enemy.bounds.center);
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
