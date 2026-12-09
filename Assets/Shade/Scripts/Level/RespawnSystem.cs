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

        [Tooltip("On: after death the flow waits for the death screen choice before respawning. Off: respawn is automatic (tests).")]
        public bool deathScreenEnabled;

        public Vector2 RespawnPoint { get; private set; }
        public int Deaths { get; private set; }
        /// <summary>True while the death screen is shown and the player has not chosen to retry yet.</summary>
        public bool AwaitingConfirmation { get; private set; }

        public event Action Respawned;
        /// <summary>The death animation is over and <see cref="deathScreenEnabled"/> is on: show the death screen.</summary>
        public event Action DeathScreenRequested;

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
            if (player == null || player.transform.position.y >= killY) return;
            if (!deathScreenEnabled) RespawnPlayer();
            else if (!player.IsDead) player.Die(); // falling out of the level is a death too: Death state, then the screen
        }

        /// <summary>
        /// Called when the death state ends. Respawns at once, or (with the death screen on) asks the flow to show it
        /// once; <see cref="ConfirmRespawn"/> then does the respawn.
        /// </summary>
        public void RequestRespawn()
        {
            if (!deathScreenEnabled) { RespawnPlayer(); return; }
            if (AwaitingConfirmation) return;
            AwaitingConfirmation = true;
            DeathScreenRequested?.Invoke();
        }

        /// <summary>The player chose to retry on the death screen.</summary>
        public void ConfirmRespawn()
        {
            if (AwaitingConfirmation) RespawnPlayer();
        }

        public void RespawnPlayer()
        {
            PlayerController player = PlayerController.Active;
            if (player == null) return;
            AwaitingConfirmation = false;
            Deaths++;
            player.Teleport(RespawnPoint);
            Respawned?.Invoke();
        }
    }
}
