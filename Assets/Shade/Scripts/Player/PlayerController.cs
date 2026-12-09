using System;
using Shade.Core;
using Shade.Level;
using UnityEngine;

namespace Shade.Player
{
    public enum JumpKind { Ground, Double, Wall }

    /// <summary>
    /// Player movement core. Owns the Rigidbody2D, environment sensor and the state machine,
    /// and exposes a small movement API (horizontal acceleration, gravity, jumps) that states use.
    /// Gameplay only — animation and VFX listen to the public events and never drive movement.
    /// Hit points live in the separate <see cref="Core.Health"/> component: this controller only subscribes to
    /// its events and picks the Hurt or Death state.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private LayerMask solidMask;
        [SerializeField] private bool drawGizmos = true;

        /// <summary>The player currently in the scene (enemies, camera and UI use it).</summary>
        public static PlayerController Active { get; private set; }

        public PlayerMovementConfig Config => config;
        public Rigidbody2D Body { get; private set; }
        public BodySensor Sensor { get; private set; }
        public PlayerInputSource Input { get; private set; }
        public StateMachine<PlayerController> Machine { get; private set; }
        /// <summary>Hearts. The maximum comes from <see cref="PlayerMovementConfig.maxHearts"/>.</summary>
        public Health Health { get; private set; }

        public PlayerGroundedState GroundedState { get; private set; }
        public PlayerAirState AirState { get; private set; }
        public PlayerDashState DashState { get; private set; }
        public PlayerWallSlideState WallSlideState { get; private set; }
        public PlayerHurtState HurtState { get; private set; }
        public PlayerDeathState DeathState { get; private set; }
        public PlayerAttackState AttackState { get; private set; }

        /// <summary>+1 facing right, -1 facing left.</summary>
        public int Facing { get; private set; } = 1;
        public bool CanDoubleJump { get; set; }
        public bool CanDash { get; set; }
        public float LastGroundedTime { get; set; } = float.NegativeInfinity;
        public float LastWallTime { get; set; } = float.NegativeInfinity;
        public int LastWallSide { get; set; }
        public float LastDashTime { get; set; } = float.NegativeInfinity;
        /// <summary>Air control multiplier is ramped from 0 back to 1 until this time (wall jump / knockback).</summary>
        public float ControlLockUntil { get; set; } = float.NegativeInfinity;
        public float ControlLockDuration { get; set; } = 1f;
        public bool JumpedSinceGrounded { get; set; }
        /// <summary>Gameplay freeze (cutscenes, death, level transition).</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>No new hits are accepted until this time (set by the hurt state).</summary>
        public float InvulnerableUntil { get; set; } = float.NegativeInfinity;
        public bool IsInvulnerable => Time.time < InvulnerableUntil;
        public bool IsDead => Machine?.Current == DeathState;

        public string StateName => Machine?.Current?.Name ?? "-";

        public event Action<JumpKind> Jumped;
        /// <summary>Argument: downward speed at touchdown (positive).</summary>
        public event Action<float> Landed;
        public event Action Dashed;
        public event Action<string> StateChanged;
        /// <summary>Raised when the player takes a hit (hurt state entered).</summary>
        public event Action Hurt;
        /// <summary>Raised when the player dies (death state entered).</summary>
        public event Action Died;
        /// <summary>Raised when an action (e.g. "Katana Slash") actually happens — fired by the animation event.</summary>
        public event Action<string> ActionPerformed;

        private float _lastFallSpeed;
        private Collider2D _platformCollider;
        private MovingPlatform _platform;

        private void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Input = GetComponent<PlayerInputSource>();
            Health = GetComponent<Health>();
            Health.Init(config.maxHearts);
            Health.Damaged += OnDamaged;
            Health.Died += OnHealthDied;
            if (solidMask == 0) solidMask = Layers.SolidMask;
            Sensor = new BodySensor(GetComponent<CapsuleCollider2D>(), solidMask);

            Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.gravityScale = config.GravityScale;
            CanDash = true;
            CanDoubleJump = config.doubleJumpEnabled;

            GroundedState = new PlayerGroundedState(this);
            AirState = new PlayerAirState(this);
            DashState = new PlayerDashState(this);
            WallSlideState = new PlayerWallSlideState(this);
            HurtState = new PlayerHurtState(this);
            DeathState = new PlayerDeathState(this);
            AttackState = new PlayerAttackState(this);

            Machine = new StateMachine<PlayerController>();
            Machine.Changed += (_, next) => StateChanged?.Invoke(next.Name);
        }

        /// <summary>Adds a custom state type (e.g. from an extension component). States are plain classes.</summary>
        public void ChangeState(State<PlayerController> state) => Machine.ChangeState(state);

        private void OnDestroy()
        {
            if (Health == null) return;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnHealthDied;
        }

        // A hit that left hearts → Hurt state; the hit that took the last heart → Death state (via Died).
        private void OnDamaged(int amount, Vector2 from)
        {
            if (Health.IsDead) return;
            HurtState.Source = from;
            Machine.ChangeState(HurtState);
        }

        private void OnHealthDied(Vector2 from) => Machine.ChangeState(DeathState);

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        private void Start()
        {
            Sensor.Refresh();
            Machine.ChangeState(Sensor.Grounded ? GroundedState : (State<PlayerController>)AirState);
        }

        private void Update() => Machine.Tick(Time.deltaTime);

        private void FixedUpdate()
        {
            Sensor.Refresh();
            if (Sensor.Grounded) LastGroundedTime = Time.time;
            if (Sensor.WallSide != 0)
            {
                LastWallTime = Time.time;
                LastWallSide = Sensor.WallSide;
            }

            Machine.FixedTick(Time.fixedDeltaTime);

            if (Body.linearVelocity.y < 0f) _lastFallSpeed = -Body.linearVelocity.y;
        }

        // ---- Input helpers --------------------------------------------------------------

        public float MoveInput => InputEnabled && Input != null ? Input.MoveX : 0f;
        public bool JumpHeld => InputEnabled && Input != null && Input.JumpHeld;

        public bool JumpBuffered =>
            InputEnabled && Input != null && Time.time - Input.LastJumpPressTime <= config.jumpBufferTime;

        public bool DashRequested =>
            InputEnabled && Input != null && config.dashEnabled && CanDash &&
            Time.time - Input.LastDashPressTime <= config.jumpBufferTime &&
            Time.time - LastDashTime >= config.dashCooldown;

        public bool AttackRequested =>
            InputEnabled && Input != null && Time.time - Input.LastActionPressTime <= config.jumpBufferTime;

        public bool CoyoteAvailable => !JumpedSinceGrounded && Time.time - LastGroundedTime <= config.coyoteTime;

        public bool WallCoyoteAvailable =>
            config.wallJumpEnabled && LastWallSide != 0 && Time.time - LastWallTime <= config.wallCoyoteTime;

        // ---- Movement API used by states --------------------------------------------------

        public void UpdateFacingFromInput()
        {
            float x = MoveInput;
            if (x > 0.1f) Facing = 1;
            else if (x < -0.1f) Facing = -1;
        }

        public void SetFacing(int dir)
        {
            if (dir != 0) Facing = dir > 0 ? 1 : -1;
        }

        /// <summary>Accelerates horizontal velocity toward input * maxSpeed with separate accel/brake/turn rates.</summary>
        public void ApplyHorizontal(float accel, float decel, float turn, float dt, float control = 1f)
        {
            Vector2 v = Body.linearVelocity;
            float target = MoveInput * config.maxRunSpeed;
            float rate;
            if (Mathf.Abs(MoveInput) < 0.01f) rate = decel;
            else if (Mathf.Abs(v.x) > 0.01f && Mathf.Sign(target) != Mathf.Sign(v.x)) rate = turn;
            else if (Mathf.Abs(v.x) > Mathf.Abs(target)) rate = decel; // above top speed (after dash): ease down
            else rate = accel;

            v.x = Mathf.MoveTowards(v.x, target, rate * control * dt);
            Body.linearVelocity = v;
        }

        /// <summary>Air control factor: 0 right after a wall jump/knockback, ramps back to 1.</summary>
        public float AirControlFactor
        {
            get
            {
                float remaining = ControlLockUntil - Time.time;
                if (remaining <= 0f) return 1f;
                return 1f - Mathf.Clamp01(remaining / Mathf.Max(0.0001f, ControlLockDuration));
            }
        }

        /// <summary>Sets gravity scale for a natural arc: faster fall, jump cut, apex hang. Clamps fall speed.</summary>
        public void ApplyJumpGravity()
        {
            float vy = Body.linearVelocity.y;
            float scale = config.GravityScale;
            if (vy < -0.01f) scale *= config.fallGravityMultiplier;
            else if (vy > 0.01f && !JumpHeld) scale *= config.jumpCutGravityMultiplier;
            if (Mathf.Abs(vy) < config.apexThreshold && JumpHeld) scale *= config.apexGravityMultiplier;
            Body.gravityScale = scale;

            if (vy < -config.maxFallSpeed)
                Body.linearVelocity = new Vector2(Body.linearVelocity.x, -config.maxFallSpeed);
        }

        public void SetGravityEnabled(bool on) => Body.gravityScale = on ? config.GravityScale : 0f;

        public void Jump(JumpKind kind)
        {
            Vector2 v = Body.linearVelocity;
            switch (kind)
            {
                case JumpKind.Ground:
                    v.y = config.JumpVelocity;
                    break;
                case JumpKind.Double:
                    v.y = config.DoubleJumpVelocity;
                    CanDoubleJump = false;
                    // Double jump lets you redirect instantly: snap horizontal to input direction.
                    if (Mathf.Abs(MoveInput) > 0.1f && Mathf.Sign(MoveInput) != Mathf.Sign(v.x))
                        v.x = MoveInput * config.maxRunSpeed * 0.6f;
                    break;
                case JumpKind.Wall:
                    int away = -LastWallSide;
                    v = new Vector2(away * config.wallJumpVelocity.x, config.wallJumpVelocity.y);
                    SetFacing(away);
                    LockControl(config.wallJumpControlLock);
                    LastWallSide = 0;
                    break;
            }

            Body.linearVelocity = v;
            Body.gravityScale = config.GravityScale;
            JumpedSinceGrounded = true;
            Input?.ConsumeJump();
            Jumped?.Invoke(kind);
            ChangeState(AirState);
        }

        public void LockControl(float duration)
        {
            ControlLockDuration = Mathf.Max(0.0001f, duration);
            ControlLockUntil = Time.time + duration;
        }

        /// <summary>Pushes the player away from a point (enemy bump, hit reaction).</summary>
        public void Knockback(Vector2 from)
        {
            int dir = transform.position.x >= from.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * config.knockbackVelocity.x, config.knockbackVelocity.y);
            Body.gravityScale = config.GravityScale;
            LockControl(config.knockbackControlLock);
            JumpedSinceGrounded = true;
            ChangeState(AirState);
        }

        /// <summary>
        /// Enemy hit: removes hearts; the Hurt state (knockback + stun + invulnerability) follows through the Health event.
        /// False if ignored (invulnerable or dead).
        /// </summary>
        public bool TryHurt(Vector2 from, int damage = 1)
        {
            if (IsDead || IsInvulnerable) return false;
            return Health.TakeDamage(damage, from);
        }

        /// <summary>Hazard, pit or debug kill: empties the hearts at once; the respawn happens when the death state finishes.</summary>
        public void Die()
        {
            if (IsDead) return;
            Health.Kill(transform.position);
        }

        /// <summary>Short horizontal push (a blocked slash) with a brief loss of air control. Does not change state.</summary>
        public void PushBack(int dir)
        {
            Vector2 v = Body.linearVelocity;
            v.x = (dir >= 0 ? 1 : -1) * config.blockPushback;
            Body.linearVelocity = v;
            LockControl(config.blockControlLock);
        }

        internal void NotifyHurt() => Hurt?.Invoke();
        internal void NotifyDied() => Died?.Invoke();
        public void NotifyActionPerformed(string action) => ActionPerformed?.Invoke(action);

        /// <summary>Instantly moves the player (respawn, level start) and resets movement state.</summary>
        public void Teleport(Vector2 position)
        {
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector2.zero;
            CanDash = true;
            CanDoubleJump = config.doubleJumpEnabled;
            JumpedSinceGrounded = false;
            LastGroundedTime = float.NegativeInfinity;
            LastWallTime = float.NegativeInfinity;
            LastWallSide = 0;
            _lastFallSpeed = 0f;
            ControlLockUntil = float.NegativeInfinity;
            Body.gravityScale = config.GravityScale;
            Health.ResetFull();
            ChangeState(AirState);
        }

        /// <summary>Called by states on touchdown.</summary>
        public void NotifyLanded()
        {
            Landed?.Invoke(_lastFallSpeed);
            _lastFallSpeed = 0f;
        }

        internal void NotifyDashed() => Dashed?.Invoke();

        /// <summary>Velocity of a moving platform under the player (zero if none).</summary>
        public Vector2 GroundVelocity
        {
            get
            {
                Collider2D ground = Sensor.GroundCollider;
                if (!Sensor.Grounded || ground == null) return Vector2.zero;
                if (ground != _platformCollider)
                {
                    _platformCollider = ground;
                    _platform = ground.GetComponentInParent<MovingPlatform>();
                }
                return _platform != null ? _platform.Velocity : Vector2.zero;
            }
        }

        private void OnDrawGizmos()
        {
            if (drawGizmos && Sensor != null) Sensor.DrawGizmos();
        }
    }
}
