using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Knocked back by a hit and stunned for a short time, then returns to its default behaviour.</summary>
    public class EnemyHurtState : EnemyState
    {
        public const float Duration = 0.3f;
        public Vector2 Source;

        public EnemyHurtState(BaseEnemy owner) : base(owner) { }

        public override string Name => "Hurt";

        public override void Enter()
        {
            int dir = Body.position.x >= Source.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * 3.5f, Owner.Sensor.Grounded ? 2.5f : 1f);
        }

        public override void FixedTick(float dt)
        {
            Vector2 v = Body.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, 0f, 14f * dt);
            Body.linearVelocity = v;

            // Never leave the home platform (infinite bounds for flyers make this a no-op).
            float x = Mathf.Clamp(Body.position.x, Owner.HomeMinX, Owner.HomeMaxX);
            if (!Mathf.Approximately(x, Body.position.x))
            {
                Body.position = new Vector2(x, Body.position.y);
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
            }

            if (TimeInState >= Duration) Owner.ReturnToDefault();
        }
    }

    /// <summary>Stops, no longer counts as a contact for the player, and deactivates after the death animation.</summary>
    public class EnemyDeathState : EnemyState
    {
        public const float Duration = 1.5f;

        public EnemyDeathState(BaseEnemy owner) : base(owner) { }

        public override string Name => "Death";

        public override void Enter()
        {
            Owner.EnableGravity();
            Body.linearVelocity = new Vector2(0f, Mathf.Min(0f, Body.linearVelocity.y));
        }

        public override void FixedTick(float dt)
        {
            Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
        }

        public override void Tick(float dt)
        {
            if (TimeInState >= Duration) Owner.gameObject.SetActive(false);
        }
    }
}
