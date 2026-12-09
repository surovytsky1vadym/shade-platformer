using System;
using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    /// <summary>Trigger that moves the respawn point here when the player passes it.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public Vector2 spawnOffset = new Vector2(0f, 0.1f);
        public bool IsActive { get; private set; }

        public event Action Activated;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActive || other.GetComponentInParent<PlayerController>() == null) return;
            IsActive = true;
            RespawnSystem.Instance?.SetCheckpoint((Vector2)transform.position + spawnOffset);
            Activated?.Invoke();
        }
    }
}
