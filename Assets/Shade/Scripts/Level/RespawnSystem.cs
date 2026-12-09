using System;
using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    /// <summary>
    /// Keeps the current respawn point and puts the player back there after a failure
    /// (falling out of the level, hazards, death).
    /// </summary>
    public class RespawnSystem : MonoBehaviour
    {
        public static RespawnSystem Instance { get; private set; }

        [Tooltip("Below this Y the player counts as fallen out of the level.")]
        public float killY = -12f;

        public Vector2 RespawnPoint { get; private set; }
        public int Deaths { get; private set; }

        public event Action Respawned;

        private void Awake()
        {
            Instance = this;
            RespawnPoint = transform.position;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetCheckpoint(Vector2 point) => RespawnPoint = point;

        private void Update()
        {
            PlayerController player = PlayerController.Active;
            if (player != null && player.transform.position.y < killY)
                RespawnPlayer();
        }

        public void RespawnPlayer()
        {
            PlayerController player = PlayerController.Active;
            if (player == null) return;
            Deaths++;
            player.Teleport(RespawnPoint);
            Respawned?.Invoke();
        }
    }
}
