using System;
using Shade.Core;
using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Base for enemy behaviours. A behaviour is a state; enemies are combinations of behaviours.</summary>
    public abstract class EnemyState : State<BaseEnemy>
    {
        protected EnemyState(BaseEnemy owner) : base(owner) { }
        protected EnemyConfig Config => Owner.Config;
        protected Rigidbody2D Body => Owner.Body;
    }

    /// <summary>
    /// Walks back and forth across the home platform, pausing at edges and walls.
    /// <see cref="Reaction"/> lets an enemy plug in "what to do when the player is noticed".
    /// </summary>
    public class EnemyPatrolState : EnemyState
    {
        /// <summary>Checked every physics step; return a state to switch to it, or null to keep patrolling.</summary>
        public Func<State<BaseEnemy>> Reaction;
        public float SpeedMultiplier = 1f;

        private float _pause;

        public EnemyPatrolState(BaseEnemy owner) : base(owner) { }

        public override string Name => _pause > 0f ? "Idle" : "Patrol";

        public override void Enter() => _pause = 0f;

        public override void FixedTick(float dt)
        {
            State<BaseEnemy> reaction = Reaction?.Invoke();
            if (reaction != null)
            {
                Owner.ChangeState(reaction);
                return;
            }

            if (_pause > 0f)
            {
                _pause -= dt;
                Owner.MoveHorizontal(0f, Config.acceleration, dt);
                if (_pause <= 0f) Owner.SetFacing(-Owner.Facing);
                return;
            }

            if (!Owner.CanMove(Owner.Facing))
            {
                _pause = Config.turnPause;
                Owner.MoveHorizontal(0f, Config.acceleration * 2f, dt);
                return;
            }

            Owner.MoveHorizontal(Owner.Facing * Config.patrolSpeed * SpeedMultiplier, Config.acceleration, dt);
        }
    }

    /// <summary>Wind-up (telegraph) → fast charge until edge/wall/timeout → recover (vulnerable).</summary>
    public class EnemyChargeState : EnemyState
    {
        private enum Phase { Windup, Charge, Recover }
        private Phase _phase;
        private float _timer;

        public EnemyChargeState(BaseEnemy owner) : base(owner) { }

        public override string Name => _phase == Phase.Windup ? "ChargeWindup" : _phase == Phase.Charge ? "Charge" : "Recover";

        public override void Enter()
        {
            _phase = Phase.Windup;
            _timer = Config.chargeWindup;
            Vector2 d = Owner.ToTarget;
            if (!float.IsInfinity(d.x)) Owner.SetFacing(d.x >= 0f ? 1 : -1);
        }

        public override void FixedTick(float dt)
        {
            _timer -= dt;
            switch (_phase)
            {
                case Phase.Windup:
                    Owner.MoveHorizontal(0f, Config.acceleration * 2f, dt);
                    if (_timer <= 0f) { _phase = Phase.Charge; _timer = Config.chargeMaxDuration; }
                    break;
                case Phase.Charge:
                    Owner.MoveHorizontal(Owner.Facing * Config.chargeSpeed, Config.acceleration * 3f, dt);
                    if (_timer <= 0f || !Owner.CanMove(Owner.Facing))
                    {
                        _phase = Phase.Recover;
                        _timer = Config.chargeRecover;
                    }
                    break;
                case Phase.Recover:
                    Owner.MoveHorizontal(0f, Config.acceleration * 3f, dt);
                    if (_timer <= 0f) Owner.ReturnToDefault();
                    break;
            }
        }
    }

    /// <summary>
    /// Crouch → ballistic jump to the player's x (clamped to the home platform, so it never jumps off) → land.
    /// </summary>
    public class EnemyJumpToPlayerState : EnemyState
    {
        private enum Phase { Windup, Air, Land }
        private Phase _phase;
        private float _timer;

        public float LastJumpTime { get; private set; } = float.NegativeInfinity;

        public EnemyJumpToPlayerState(BaseEnemy owner) : base(owner) { }

        public override string Name => _phase == Phase.Windup ? "JumpWindup" : _phase == Phase.Air ? (Body.linearVelocity.y > 0f ? "Jump" : "Fall") : "Land";

        public bool Ready => Time.time - LastJumpTime >= Config.jumpCooldown;

        public override void Enter()
        {
            _phase = Phase.Windup;
            _timer = Config.jumpWindup;
            Vector2 d = Owner.ToTarget;
            if (!float.IsInfinity(d.x)) Owner.SetFacing(d.x >= 0f ? 1 : -1);
        }

        public override void FixedTick(float dt)
        {
            _timer -= dt;
            switch (_phase)
            {
                case Phase.Windup:
                    Owner.MoveHorizontal(0f, Config.acceleration * 3f, dt);
                    if (_timer <= 0f) Launch();
                    break;
                case Phase.Air:
                    if (_timer <= 0f && Owner.Sensor.Grounded && Body.linearVelocity.y <= 0.01f)
                    {
                        _phase = Phase.Land;
                        _timer = 0.25f;
                        Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                    }
                    break;
                case Phase.Land:
                    Owner.MoveHorizontal(0f, Config.acceleration * 3f, dt);
                    if (_timer <= 0f) Owner.ReturnToDefault();
                    break;
            }
        }

        private void Launch()
        {
            Vector2 pos = Body.position;
            float targetX = Owner.Target != null ? Owner.Target.position.x : pos.x + Owner.Facing * 2f;
            float dx = Mathf.Clamp(targetX - pos.x, -Config.jumpMaxDistance, Config.jumpMaxDistance);
            float landX = Mathf.Clamp(pos.x + dx, Owner.HomeMinX, Owner.HomeMaxX);

            float t = Config.jumpAirTime;
            float g = Mathf.Abs(Physics2D.gravity.y) * Body.gravityScale;
            Body.linearVelocity = new Vector2((landX - pos.x) / t, 0.5f * g * t);

            LastJumpTime = Time.time;
            _phase = Phase.Air;
            _timer = 0.1f; // ignore ground contact right after take-off
        }
    }

    /// <summary>Flies along a waypoint route with a gentle bob.</summary>
    public class EnemyFlyRouteState : EnemyState
    {
        public Func<State<BaseEnemy>> Reaction;
        public Vector2[] Route; // world positions
        private int _index;

        public EnemyFlyRouteState(BaseEnemy owner, Vector2[] route) : base(owner) => Route = route;

        public override string Name => "Fly";

        public override void FixedTick(float dt)
        {
            State<BaseEnemy> reaction = Reaction?.Invoke();
            if (reaction != null) { Owner.ChangeState(reaction); return; }

            if (Route == null || Route.Length == 0) return;
            Vector2 goal = Route[_index];
            Vector2 pos = Body.position;
            if (Vector2.Distance(pos, goal) < 0.25f) _index = (_index + 1) % Route.Length;

            Vector2 dir = (goal - pos).normalized;
            Vector2 desired = dir * Config.flySpeed;
            desired.y += Mathf.Cos(Time.time * Config.bobFrequency * Mathf.PI * 2f) * Config.bobAmplitude * Config.bobFrequency;
            Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, desired, Config.acceleration * dt);
            if (Mathf.Abs(dir.x) > 0.1f) Owner.SetFacing(dir.x > 0f ? 1 : -1);
        }

        /// <summary>Index of the route point closest to the current position (used when returning).</summary>
        public void SnapIndexToNearest()
        {
            float best = float.MaxValue;
            for (int i = 0; i < Route.Length; i++)
            {
                float d = Vector2.Distance(Body.position, Route[i]);
                if (d < best) { best = d; _index = i; }
            }
        }
    }

    /// <summary>Hover back (telegraph) → dive at the player's last position → fly back to the route.</summary>
    public class EnemySwoopState : EnemyState
    {
        private enum Phase { Windup, Dive, Return }
        private Phase _phase;
        private float _timer;
        private Vector2 _diveDir;
        private float _diveDistance;
        private Vector2 _diveStart;
        private readonly EnemyFlyRouteState _route;

        public float LastSwoopTime { get; private set; } = float.NegativeInfinity;

        public EnemySwoopState(BaseEnemy owner, EnemyFlyRouteState route) : base(owner) => _route = route;

        public override string Name => _phase == Phase.Windup ? "SwoopWindup" : _phase == Phase.Dive ? "Swoop" : "Fly";

        public bool Ready => Time.time - LastSwoopTime >= Config.swoopCooldown;

        public override void Enter()
        {
            _phase = Phase.Windup;
            _timer = Config.swoopWindup;
        }

        public override void FixedTick(float dt)
        {
            _timer -= dt;
            switch (_phase)
            {
                case Phase.Windup:
                {
                    if (Owner.Target == null) { Owner.ReturnToDefault(); break; }
                    Vector2 d = Owner.ToTarget;
                    Owner.SetFacing(d.x >= 0f ? 1 : -1);
                    Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, -d.normalized * 1.2f, 20f * dt);
                    if (_timer <= 0f)
                    {
                        Vector2 aim = d + Vector2.up * 0.5f;
                        _diveDir = aim.normalized;
                        _diveDistance = aim.magnitude + 1.5f;
                        _diveStart = Body.position;
                        _phase = Phase.Dive;
                        _timer = 1.2f;
                        LastSwoopTime = Time.time;
                    }
                    break;
                }
                case Phase.Dive:
                    Body.linearVelocity = _diveDir * Config.swoopSpeed;
                    bool blocked = Owner.Sensor.Grounded || Owner.Sensor.WallSide != 0 || Owner.Sensor.Ceiling;
                    if (_timer <= 0f || blocked || Vector2.Distance(Body.position, _diveStart) >= _diveDistance)
                    {
                        _phase = Phase.Return;
                        _route.SnapIndexToNearest();
                    }
                    break;
                case Phase.Return:
                {
                    Vector2 goal = _route.Route[0];
                    float best = float.MaxValue;
                    foreach (Vector2 p in _route.Route)
                    {
                        float dd = Vector2.Distance(Body.position, p);
                        if (dd < best) { best = dd; goal = p; }
                    }
                    Vector2 to = goal - Body.position;
                    Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, to.normalized * Config.flySpeed * 1.4f, 30f * dt);
                    if (Mathf.Abs(to.x) > 0.1f) Owner.SetFacing(to.x > 0f ? 1 : -1);
                    if (to.magnitude < 0.4f) Owner.ReturnToDefault();
                    break;
                }
            }
        }
    }
}
