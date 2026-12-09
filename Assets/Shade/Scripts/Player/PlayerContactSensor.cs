using System;
using System.Collections.Generic;
using Shade.Core;
using Shade.Enemies;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Detects overlaps with enemies and hazards (their layers don't physically collide with the player)
    /// and raises events. What happens on contact is decided by listeners (bump, hurt, death).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerContactSensor : MonoBehaviour
    {
        [Tooltip("After a contact, further enemy contacts are ignored for this long.")]
        public float contactCooldown = 0.6f;

        /// <summary>Raised with the enemy collider when touching an enemy.</summary>
        public event Action<Collider2D> EnemyTouched;
        /// <summary>Raised with the hazard collider when touching a hazard.</summary>
        public event Action<Collider2D> HazardTouched;

        private Collider2D _body;
        private readonly List<Collider2D> _hits = new List<Collider2D>(4);
        private float _nextContact;

        private void Awake() => _body = GetComponent<Collider2D>();

        private void FixedUpdate()
        {
            Bounds b = _body.bounds;
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true };

            filter.layerMask = Layers.HazardMask;
            _hits.Clear();
            if (Physics2D.OverlapBox(b.center, b.size * 0.8f, 0f, filter, _hits) > 0)
            {
                HazardTouched?.Invoke(_hits[0]);
                return;
            }

            if (Time.time < _nextContact) return;
            filter.layerMask = Layers.EnemyMask;
            _hits.Clear();
            Physics2D.OverlapBox(b.center, b.size * 0.85f, 0f, filter, _hits);
            foreach (Collider2D hit in _hits)
            {
                // Dead enemies stay in the scene for a moment but are harmless.
                var enemy = hit.GetComponent<BaseEnemy>();
                if (enemy != null && enemy.IsDead) continue;
                _nextContact = Time.time + contactCooldown;
                EnemyTouched?.Invoke(hit);
                break;
            }
        }
    }
}
