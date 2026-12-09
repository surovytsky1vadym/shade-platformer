using Shade.Core;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Shared base for player states: gives typed access to the controller and its config.
    /// To add a new mechanic, derive from this class, create it in your own component
    /// and call <see cref="PlayerController.ChangeState"/> — the core does not need editing.
    /// </summary>
    public abstract class PlayerState : State<PlayerController>
    {
        protected PlayerState(PlayerController owner) : base(owner) { }

        protected PlayerMovementConfig Config => Owner.Config;
        protected Rigidbody2D Body => Owner.Body;
        protected BodySensor Sensor => Owner.Sensor;

        /// <summary>Common dash entry check used by grounded/air/wall states.</summary>
        protected bool TryDash()
        {
            if (!Owner.DashRequested) return false;
            Owner.ChangeState(Owner.DashState);
            return true;
        }

        /// <summary>Common attack entry check (J pressed recently) used by grounded/air states.</summary>
        protected bool TryAttack()
        {
            if (!Owner.AttackRequested) return false;
            Owner.ChangeState(Owner.AttackState);
            return true;
        }
    }

    /// <summary>Idle and Run. Refills dash and double jump; handles buffered/coyote jumps and moving platforms.</summary>
    public class PlayerGroundedState : PlayerState
    {
        public PlayerGroundedState(PlayerController owner) : base(owner) { }

        public override string Name => Mathf.Abs(Body.linearVelocity.x - Owner.GroundVelocity.x) > 0.2f ? "Run" : "Idle";

        public override void Enter()
        {
            Owner.CanDash = true;
            Owner.CanDoubleJump = Config.doubleJumpEnabled;
            Owner.JumpedSinceGrounded = false;
            Owner.ControlLockUntil = float.NegativeInfinity;
            Owner.SetGravityEnabled(true);
        }

        public override void FixedTick(float dt)
        {
            if (!Sensor.Grounded)
            {
                Owner.ChangeState(Owner.AirState); // walked off a ledge — coyote time starts
                return;
            }

            if (Owner.JumpBuffered)
            {
                Owner.Jump(JumpKind.Ground);
                return;
            }

            if (TryDash()) return;
            if (TryAttack()) return;

            Owner.UpdateFacingFromInput();

            // Move relative to the platform we stand on, then add its velocity back.
            Vector2 platform = Owner.GroundVelocity;
            Vector2 v = Body.linearVelocity;
            v.x -= platform.x;
            Body.linearVelocity = v;
            Owner.ApplyHorizontal(Config.groundAcceleration, Config.groundDeceleration, Config.turnAcceleration, dt);
            v = Body.linearVelocity;
            v.x += platform.x;
            if (platform.y < 0f) v.y = platform.y; // stick to platforms moving down
            Body.linearVelocity = v;
        }
    }

    /// <summary>Jump rise and fall. Variable jump height, apex hang, coyote, double jump, wall detection.</summary>
    public class PlayerAirState : PlayerState
    {
        public PlayerAirState(PlayerController owner) : base(owner) { }

        public override string Name => Body.linearVelocity.y > 0.05f ? "Jump" : "Fall";

        public override void FixedTick(float dt)
        {
            if (Owner.JumpBuffered)
            {
                if (Owner.CoyoteAvailable) { Owner.Jump(JumpKind.Ground); return; }
                if (Sensor.WallSide != 0 && Config.wallJumpEnabled) { Owner.LastWallSide = Sensor.WallSide; Owner.Jump(JumpKind.Wall); return; }
                if (Owner.WallCoyoteAvailable) { Owner.Jump(JumpKind.Wall); return; }
                if (Owner.CanDoubleJump) { Owner.Jump(JumpKind.Double); return; }
            }

            if (TryDash()) return;
            if (TryAttack()) return;

            float control = Owner.AirControlFactor;
            if (control >= 1f) Owner.UpdateFacingFromInput();
            Owner.ApplyHorizontal(Config.airAcceleration, Config.airDeceleration, Config.airTurnAcceleration, dt, control);
            Owner.ApplyJumpGravity();

            // Bonk: kill upward speed on ceiling so the player doesn't stick to it.
            if (Sensor.Ceiling && Body.linearVelocity.y > 0f)
                Body.linearVelocity = new Vector2(Body.linearVelocity.x, 0f);

            if (Sensor.Grounded && Body.linearVelocity.y <= 0.01f)
            {
                Owner.NotifyLanded();
                Owner.ChangeState(Owner.GroundedState);
                return;
            }

            // Wall slide only when falling and pressing into the wall.
            int wall = Sensor.WallSide;
            if (Config.wallJumpEnabled && wall != 0 && Body.linearVelocity.y < 0f &&
                Mathf.Abs(Owner.MoveInput) > 0.1f && Mathf.Sign(Owner.MoveInput) == wall)
            {
                Owner.ChangeState(Owner.WallSlideState);
            }
        }
    }

    /// <summary>Fixed-speed horizontal burst with no gravity; slashes what it sweeps through (see PlayerCombat). Can be cancelled into a ground jump (dash-jump).</summary>
    public class PlayerDashState : PlayerState
    {
        private int _dir;
        private bool _hanging;
        private static int _counter;

        /// <summary>Identifies the current dash (PlayerCombat resets its per-dash enemy set when it changes).</summary>
        public int DashId { get; private set; }
        /// <summary>True once the "Dash Slash" event of this dash was handled (guards "exactly once per dash").</summary>
        public bool ActionFired { get; set; }

        public PlayerDashState(PlayerController owner) : base(owner) { }

        public override void Enter()
        {
            Owner.Input?.ConsumeDash();
            Owner.CanDash = false;
            Owner.LastDashTime = Time.time;
            _dir = Mathf.Abs(Owner.MoveInput) > 0.1f ? (int)Mathf.Sign(Owner.MoveInput) : Owner.Facing;
            Owner.SetFacing(_dir);
            _hanging = false;
            ActionFired = false;
            DashId = ++_counter;
            Body.gravityScale = 0f;
            Body.linearVelocity = new Vector2(_dir * Config.dashSpeed, 0f);
            Owner.NotifyDashed();
        }

        public override void FixedTick(float dt)
        {
            // Dash-jump: keep the momentum when jumping out of a grounded dash.
            if (Owner.JumpBuffered && (Sensor.Grounded || Owner.CoyoteAvailable))
            {
                EndDash();
                Owner.Jump(JumpKind.Ground);
                return;
            }

            bool hitWall = (_dir > 0 && Sensor.WallRight) || (_dir < 0 && Sensor.WallLeft);
            if (!_hanging && (TimeInState >= Config.dashDuration || hitWall))
            {
                _hanging = true;
                Body.linearVelocity = new Vector2(hitWall ? 0f : _dir * Config.maxRunSpeed * Config.dashEndSpeedMultiplier, 0f);
            }

            if (_hanging)
            {
                if (TimeInState < Config.dashDuration + Config.dashHangTime && !hitWall)
                    return;
                EndDash();
                if (Sensor.Grounded) Owner.ChangeState(Owner.GroundedState);
                else Owner.ChangeState(Owner.AirState);
                return;
            }

            Body.linearVelocity = new Vector2(_dir * Config.dashSpeed, 0f);
        }

        private void EndDash()
        {
            Owner.SetGravityEnabled(true);
            // Touching ground refills the dash immediately, otherwise it refills on landing/wall.
            if (Sensor.Grounded) Owner.CanDash = true;
        }

        public override void Exit() => Owner.SetGravityEnabled(true);
    }

    /// <summary>Slow slide down a wall. Refills dash/double jump; jumping launches away from the wall.</summary>
    public class PlayerWallSlideState : PlayerState
    {
        private int _wall;
        private float _awayTimer;

        public PlayerWallSlideState(PlayerController owner) : base(owner) { }

        public override void Enter()
        {
            _wall = Sensor.WallSide;
            _awayTimer = 0f;
            Owner.CanDash = true;
            Owner.CanDoubleJump = Config.doubleJumpEnabled;
            Owner.SetFacing(-_wall); // face away from the wall, ready to jump off
            Owner.SetGravityEnabled(true);
        }

        public override void FixedTick(float dt)
        {
            if (Owner.JumpBuffered)
            {
                Owner.LastWallSide = _wall;
                Owner.Jump(JumpKind.Wall);
                return;
            }

            if (Sensor.Grounded)
            {
                Owner.NotifyLanded();
                Owner.ChangeState(Owner.GroundedState);
                return;
            }

            bool stillOnWall = (_wall < 0 && Sensor.WallLeft) || (_wall > 0 && Sensor.WallRight);
            if (!stillOnWall)
            {
                Owner.ChangeState(Owner.AirState);
                return;
            }

            if (TryDash()) return;

            // Holding away from the wall for a short time detaches (wall stick prevents accidental drops).
            float input = Owner.MoveInput;
            if (Mathf.Abs(input) > 0.1f && Mathf.Sign(input) == -_wall) _awayTimer += dt;
            else _awayTimer = 0f;
            if (_awayTimer >= Config.wallStickTime)
            {
                Body.linearVelocity = new Vector2(-_wall * 2f, Body.linearVelocity.y);
                Owner.ChangeState(Owner.AirState);
                return;
            }

            // Gravity is replaced by an explicit slide acceleration so the slide speed is exact.
            Body.gravityScale = 0f;
            Vector2 v = Body.linearVelocity;
            v.x = 0f;
            float rate = v.y < -Config.wallSlideMaxSpeed ? Config.wallSlideAcceleration * 4f : Config.wallSlideAcceleration;
            v.y = Mathf.MoveTowards(v.y, -Config.wallSlideMaxSpeed, rate * dt);
            Body.linearVelocity = v;
        }

        public override void Exit() => Owner.SetGravityEnabled(true);
    }
}
