using System.Collections.Generic;
using UnityEngine;

namespace Shade.Core
{
    /// <summary>
    /// Environment checks for any 2D body: ground below, walls on both sides, ceiling.
    /// Uses thin overlap boxes around the collider bounds, so it works for any collider shape/size.
    /// </summary>
    public sealed class BodySensor
    {
        private readonly Collider2D _collider;
        private readonly List<Collider2D> _hits = new List<Collider2D>(4);
        private ContactFilter2D _filter;

        public float Probe = 0.06f;

        public bool Grounded { get; private set; }
        public Collider2D GroundCollider { get; private set; }
        public bool WallLeft { get; private set; }
        public bool WallRight { get; private set; }
        public bool Ceiling { get; private set; }

        /// <summary>-1 wall on the left, +1 on the right, 0 none (left wins if both).</summary>
        public int WallSide => WallLeft ? -1 : WallRight ? 1 : 0;

        public BodySensor(Collider2D collider, LayerMask solidMask)
        {
            _collider = collider;
            _filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = solidMask };
        }

        public void Refresh()
        {
            Bounds b = _collider.bounds;

            // Feet: slightly narrower than the body so touching a wall doesn't count as ground.
            Vector2 feet = new Vector2(b.center.x, b.min.y - Probe * 0.5f);
            GroundCollider = First(feet, new Vector2(b.size.x * 0.86f, Probe));
            Grounded = GroundCollider != null;

            // Sides: shorter than the body so floor/ceiling edges don't count as walls.
            Vector2 sideSize = new Vector2(Probe, b.size.y * 0.55f);
            float sideY = b.center.y + b.size.y * 0.05f;
            WallLeft = First(new Vector2(b.min.x - Probe * 0.5f, sideY), sideSize) != null;
            WallRight = First(new Vector2(b.max.x + Probe * 0.5f, sideY), sideSize) != null;

            Ceiling = First(new Vector2(b.center.x, b.max.y + Probe * 0.5f), new Vector2(b.size.x * 0.86f, Probe)) != null;
        }

        private Collider2D First(Vector2 center, Vector2 size)
        {
            _hits.Clear();
            Physics2D.OverlapBox(center, size, 0f, _filter, _hits);
            foreach (Collider2D hit in _hits)
                if (hit != _collider) return hit;
            return null;
        }

        public void DrawGizmos()
        {
            if (_collider == null) return;
            Bounds b = _collider.bounds;
            Gizmos.color = Grounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - Probe * 0.5f), new Vector3(b.size.x * 0.86f, Probe));
            float sideY = b.center.y + b.size.y * 0.05f;
            Gizmos.color = WallLeft ? Color.cyan : Color.gray;
            Gizmos.DrawWireCube(new Vector3(b.min.x - Probe * 0.5f, sideY), new Vector3(Probe, b.size.y * 0.55f));
            Gizmos.color = WallRight ? Color.cyan : Color.gray;
            Gizmos.DrawWireCube(new Vector3(b.max.x + Probe * 0.5f, sideY), new Vector3(Probe, b.size.y * 0.55f));
        }
    }
}
