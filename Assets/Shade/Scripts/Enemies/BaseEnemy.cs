using System;
using Shade.Core;
using Shade.Player;
using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>
    /// Base for every enemy: physics body, environment checks, home-platform bounds, target queries
    /// and a state machine. Concrete enemies only override <see cref="CreateStates"/> to combine behaviours.
    /// Ground enemies never leave their home platform: all movement is clamped to [HomeMinX, HomeMaxX].
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class BaseEnemy : MonoBehaviour
    {
        [SerializeField] protected EnemyConfig config;
        [SerializeField] private bool drawGizmos = true;
        [Tooltip("Katana hits needed to kill this enemy.")]
        [SerializeField] private int hitsToKill = 2;

        public EnemyConfig Config => config;
        public Rigidbody2D Body { get; private set; }
        public Collider2D Collider { get; private set; }
        public BodySensor Sensor { get; private set; }
        public StateMachine<BaseEnemy> Machine { get; private set; }
        public int Facing { get; private set; } = 1;
        public float HomeMinX { get; private set; }
        public float HomeMaxX { get; private set; }
        public Vector2 SpawnPosition { get; private set; }
        public int HitsTaken { get; private set; }
        public bool IsDead => Machine?.Current == _deathState;
        public string StateName => Machine?.Current?.Name ?? "-";

        /// <summary>Entry behaviour (usually patrol). Behaviours return to it when they finish.</summary>
        public State<BaseEnemy> DefaultState { get; protected set; }

        public event Action<string> StateChanged;

        private EnemyHurtState _hurtState;
        private EnemyDeathState _deathState;

        public Transform Target => PlayerController.Active != null ? PlayerController.Active.transform : null;

        protected virtual bool UsesGravity => true;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Collider = GetComponent<Collider2D>();
            Sensor = new BodySensor(Collider, Layers.SolidMask);
            Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.gravityScale = UsesGravity ? config.gravityScale : 0f;
            SpawnPosition = transform.position;

            _hurtState = new EnemyHurtState(this);
            _deathState = new EnemyDeathState(this);
            Machine = new StateMachine<BaseEnemy>();
            Machine.Changed += (_, next) => StateChanged?.Invoke(next.Name);
        }

        protected virtual void Start()
        {
            ScanHomePlatform();
            CreateStates();
            if (Machine.Current == null) Machine.ChangeState(DefaultState); // may already be dead/hurt
        }

        /// <summary>Create behaviour states and set <see cref="DefaultState"/>.</summary>
        protected abstract void CreateStates();

        protected virtual void Update() => Machine.Tick(Time.deltaTime);

        protected virtual void FixedUpdate()
        {
            Sensor.Refresh();
            Machine.FixedTick(Time.fixedDeltaTime);
        }

        public void ChangeState(State<BaseEnemy> state) => Machine.ChangeState(state);

        public void ReturnToDefault() => Machine.ChangeState(DefaultState);

        // ---- Reactions ------------------------------------------------------------------------

        /// <summary>Counts a katana hit: stun the first time(s), die when <c>hitsToKill</c> is reached.</summary>
        public void TakeHit(Vector2 from)
        {
            if (IsDead) return;
            HitsTaken++;
            if (HitsTaken >= hitsToKill) Kill();
            else Hurt(from);
        }

        /// <summary>Short knockback away from the point and a ~0.3 s stun (state "Hurt"). Ignored when dead.</summary>
        public void Hurt(Vector2 from)
        {
            if (IsDead) return;
            _hurtState.Source = from;
            Machine.ChangeState(_hurtState);
        }

        /// <summary>Stops the enemy, makes it harmless and deactivates it after the death animation (state "Death").</summary>
        public void Kill()
        {
            if (IsDead) return;
            Machine.ChangeState(_deathState);
        }

        /// <summary>Lets flying enemies fall when they die.</summary>
        internal void EnableGravity() => Body.gravityScale = config.gravityScale;

        // ---- Environment ---------------------------------------------------------------------

        /// <summary>Walks rays along the ground from the spawn point to find where this platform ends.</summary>
        private void ScanHomePlatform()
        {
            if (!UsesGravity)
            {
                HomeMinX = float.NegativeInfinity;
                HomeMaxX = float.PositiveInfinity;
                return;
            }

            Bounds b = Collider.bounds;
            float halfW = b.extents.x;
            float footY = b.min.y + 0.05f;
            const float step = 0.25f;
            const float maxScan = 40f;

            HomeMinX = Scan(-1) + halfW + 0.05f;
            HomeMaxX = Scan(1) - halfW - 0.05f;
            if (HomeMinX > HomeMaxX) HomeMinX = HomeMaxX = b.center.x;

            float Scan(int dir)
            {
                float x = b.center.x;
                for (float d = 0f; d < maxScan; d += step)
                {
                    float nx = b.center.x + dir * (d + step);
                    bool ground = Physics2D.Raycast(new Vector2(nx, footY), Vector2.down, 0.4f, Layers.SolidMask);
                    bool wall = Physics2D.Raycast(new Vector2(x, footY + 0.2f), Vector2.right * dir, step + 0.01f, Layers.SolidMask);
                    if (!ground || wall) return x + dir * (wall ? 0f : step * 0.5f);
                    x = nx;
                }
                return x;
            }
        }

        /// <summary>True if the body can keep moving in dir without leaving the home platform or hitting a wall.</summary>
        public bool CanMove(int dir)
        {
            float x = Body.position.x;
            if (dir > 0 && (x >= HomeMaxX || Sensor.WallRight)) return false;
            if (dir < 0 && (x <= HomeMinX || Sensor.WallLeft)) return false;
            return true;
        }

        public void SetFacing(int dir)
        {
            if (dir != 0) Facing = dir > 0 ? 1 : -1;
        }

        /// <summary>Accelerates toward a horizontal speed; stops dead at platform edges/walls.</summary>
        public void MoveHorizontal(float targetSpeed, float accel, float dt)
        {
            Vector2 v = Body.linearVelocity;
            int dir = targetSpeed > 0.01f ? 1 : targetSpeed < -0.01f ? -1 : 0;
            if (dir != 0 && !CanMove(dir)) targetSpeed = 0f;
            v.x = Mathf.MoveTowards(v.x, targetSpeed, accel * dt);
            if ((v.x > 0f && !CanMove(1)) || (v.x < 0f && !CanMove(-1))) v.x = 0f;
            Body.linearVelocity = v;
            ClampToHome();
        }

        public void ClampToHome()
        {
            if (!UsesGravity) return;
            Vector2 p = Body.position;
            float clamped = Mathf.Clamp(p.x, HomeMinX, HomeMaxX);
            if (!Mathf.Approximately(clamped, p.x) && Sensor.Grounded)
            {
                Body.position = new Vector2(clamped, p.y);
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
            }
        }

        // ---- Target queries -------------------------------------------------------------------

        public Vector2 ToTarget => Target != null ? (Vector2)(Target.position - transform.position) : Vector2.positiveInfinity;

        /// <summary>Target is within range, roughly on the same height and (optionally) visible.</summary>
        public bool CanSeeTarget(float range, float maxHeight)
        {
            if (Target == null) return false;
            Vector2 d = ToTarget;
            if (Mathf.Abs(d.x) > range || Mathf.Abs(d.y) > maxHeight) return false;
            if (!config.requireLineOfSight) return true;
            Vector2 from = (Vector2)Collider.bounds.center;
            Vector2 to = (Vector2)Target.position + Vector2.up * 0.6f;
            return !Physics2D.Linecast(from, to, Layers.SolidMask);
        }

        protected virtual void OnDrawGizmos()
        {
            if (!drawGizmos) return;
            Sensor?.DrawGizmos();
            if (Application.isPlaying && UsesGravity)
            {
                Gizmos.color = new Color(1f, 0.5f, 0f);
                float y = Collider.bounds.min.y;
                Gizmos.DrawLine(new Vector3(HomeMinX, y), new Vector3(HomeMaxX, y));
            }
        }
    }
}
