using System;
using UnityEngine;

namespace Shade.Core
{
    /// <summary>
    /// Reusable hit points shared by the player (hearts) and enemies. The component only stores and changes
    /// the number: it knows nothing about movement, states or animation. Owners (PlayerController, BaseEnemy)
    /// read the maximum from their config in Awake via <see cref="Init"/> and subscribe to the events to
    /// choose a reaction (Hurt / Death state), while HUD and VFX can listen to the same events.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int max = 1;

        /// <summary>Maximum hit points.</summary>
        public int Max => max;
        /// <summary>Current hit points (0 = dead).</summary>
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;

        /// <summary>Raised on every hit that was applied: (damage, world point the hit came from). Current is already reduced.</summary>
        public event Action<int, Vector2> Damaged;
        /// <summary>Raised once when the hit points reach 0 (after <see cref="Damaged"/>).</summary>
        public event Action<Vector2> Died;
        /// <summary>Raised when hit points were restored: (amount).</summary>
        public event Action<int> Healed;
        /// <summary>Raised after any change (damage, heal, reset): (current, max). Convenient for the HUD.</summary>
        public event Action<int, int> Changed;

        private bool _initialised;

        private void Awake()
        {
            if (!_initialised) Current = max;
        }

        /// <summary>Sets the maximum (from a config) and refills to full without raising events.</summary>
        public void Init(int maxHealth)
        {
            max = Mathf.Max(1, maxHealth);
            Current = max;
            _initialised = true;
        }

        /// <summary>Removes hit points. False when already dead or the amount is not positive.</summary>
        public bool TakeDamage(int amount, Vector2 source)
        {
            if (IsDead || amount <= 0) return false;
            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount, source);
            Changed?.Invoke(Current, max);
            if (Current == 0) Died?.Invoke(source);
            return true;
        }

        /// <summary>Instant kill (hazards, pits, debug). Raises <see cref="Damaged"/> and <see cref="Died"/>.</summary>
        public bool Kill(Vector2 source) => TakeDamage(Current, source);

        /// <summary>Restores hit points, never above the maximum. Ignored for dead owners (use <see cref="ResetFull"/>).</summary>
        public void Heal(int amount)
        {
            if (IsDead || amount <= 0 || Current >= max) return;
            int before = Current;
            Current = Mathf.Min(max, Current + amount);
            Healed?.Invoke(Current - before);
            Changed?.Invoke(Current, max);
        }

        /// <summary>Back to full health (respawn).</summary>
        public void ResetFull()
        {
            if (Current == max) return;
            int before = Current;
            Current = max;
            Healed?.Invoke(max - before);
            Changed?.Invoke(Current, max);
        }
    }
}
