using Shade.Core;
using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Crow: flies a waypoint route; dives at the player when they come close, then returns.</summary>
    public class FlyerEnemy : BaseEnemy
    {
        [Tooltip("Route points relative to the spawn position.")]
        public Vector2[] route = { new Vector2(-3f, 0f), new Vector2(3f, 0f) };

        protected override bool UsesGravity => false;

        protected override void CreateStates()
        {
            var points = new Vector2[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = SpawnPosition + route[i];

            var fly = new EnemyFlyRouteState(this, points);
            var swoop = new EnemySwoopState(this, fly);
            fly.Reaction = () =>
            {
                if (!swoop.Ready || Target == null) return null;
                Vector2 d = ToTarget;
                bool near = d.magnitude <= config.detectRange && d.y < 0.5f;
                bool leashed = Vector2.Distance(Target.position, SpawnPosition) <= config.leashRange + 4f;
                bool visible = !Physics2D.Linecast(Body.position, (Vector2)Target.position + Vector2.up * 0.6f, Layers.SolidMask);
                return near && leashed && visible ? swoop : null;
            };
            DefaultState = fly;
        }

        protected override void OnDrawGizmos()
        {
            base.OnDrawGizmos();
            if (route == null) return;
            Vector2 origin = Application.isPlaying ? SpawnPosition : (Vector2)transform.position;
            Gizmos.color = Color.magenta;
            for (int i = 0; i < route.Length; i++)
                Gizmos.DrawLine(origin + route[i], origin + route[(i + 1) % route.Length]);
        }
    }
}
