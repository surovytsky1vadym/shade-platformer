using System;
using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    /// <summary>Trigger at the end of a level. Raises Reached once when the player enters.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelGoal : MonoBehaviour
    {
        public static event Action<LevelGoal> Reached;

        public bool IsReached { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsReached || other.GetComponentInParent<PlayerController>() == null) return;
            IsReached = true;
            Debug.Log($"[Shade] Level goal reached: {gameObject.scene.name}");
            Reached?.Invoke(this);
        }
    }
}
