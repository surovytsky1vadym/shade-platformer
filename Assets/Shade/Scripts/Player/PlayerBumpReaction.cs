using UnityEngine;

namespace Shade.Player
{
    /// <summary>Movement-release reaction: enemies knock the player back, hazards send them to the checkpoint.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerContactSensor))]
    public class PlayerBumpReaction : MonoBehaviour
    {
        private PlayerController _player;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            var sensor = GetComponent<PlayerContactSensor>();
            sensor.EnemyTouched += enemy => _player.Knockback(enemy.bounds.center);
            sensor.HazardTouched += _ => Level.RespawnSystem.Instance?.RespawnPlayer();
        }
    }
}
