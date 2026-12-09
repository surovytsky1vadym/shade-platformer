using Shade.Level;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Took a hit: knocked away from the source, no control for <c>hurtDuration</c>, then back to Air/Grounded
    /// with a period of invulnerability.
    /// </summary>
    public class PlayerHurtState : PlayerState
    {
        /// <summary>World point the hit came from; set by <see cref="PlayerController.TryHurt"/> before entering.</summary>
        public Vector2 Source;

        public PlayerHurtState(PlayerController owner) : base(owner) { }

        public override string Name => "Hurt";

        public override void Enter()
        {
            int dir = Owner.transform.position.x >= Source.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * Config.knockbackVelocity.x, Config.knockbackVelocity.y);
            Body.gravityScale = Config.GravityScale;
            Owner.JumpedSinceGrounded = true;
            Owner.InvulnerableUntil = Time.time + Config.hurtDuration + Config.invulnerabilityTime;
            Owner.NotifyHurt();
        }

        public override void FixedTick(float dt)
        {
            Vector2 v = Body.linearVelocity;
            float drag = Sensor.Grounded ? Config.groundDeceleration : Config.airDeceleration * 0.5f;
            v.x = Mathf.MoveTowards(v.x, 0f, drag * dt);
            Body.linearVelocity = v;

            if (TimeInState >= Config.hurtDuration)
                Owner.ChangeState(Sensor.Grounded && Body.linearVelocity.y <= 0.01f ? (Core.State<PlayerController>)Owner.GroundedState : Owner.AirState);
        }

        public override void Exit() => Owner.SetGravityEnabled(true);
    }

    /// <summary>Stops the player, ignores input and respawns at the checkpoint after <c>deathDuration</c>.</summary>
    public class PlayerDeathState : PlayerState
    {
        public PlayerDeathState(PlayerController owner) : base(owner) { }

        public override string Name => "Death";

        public override void Enter()
        {
            Body.linearVelocity = Vector2.zero;
            Body.gravityScale = Config.GravityScale;
            Owner.NotifyDied();
        }

        public override void FixedTick(float dt)
        {
            Vector2 v = Body.linearVelocity;
            v.x = 0f;
            Body.linearVelocity = v;

            if (TimeInState < Config.deathDuration) return;
            if (RespawnSystem.Instance != null) RespawnSystem.Instance.RequestRespawn(); // teleports and enters Air (after the death screen, when enabled)
            else Owner.ChangeState(Owner.AirState);

            // Waiting for the death-screen choice: hold still instead of falling forever (Teleport/Exit restore physics).
            if (Owner.IsDead && RespawnSystem.Instance != null && RespawnSystem.Instance.AwaitingConfirmation)
            {
                Body.linearVelocity = Vector2.zero;
                Owner.SetGravityEnabled(false);
            }
        }

        public override void Exit()
        {
            Owner.SetGravityEnabled(true);
            Owner.Health.ResetFull(); // respawn: full hearts
            Owner.InvulnerableUntil = Time.time + Config.invulnerabilityTime;
        }
    }

    /// <summary>
    /// Katana swing, allowed on the ground and in the air; cannot be re-triggered while active.
    /// The state only provides the timing and movement — the actual hit is delivered by the
    /// "Katana Slash" animation event through <see cref="PlayerCombat"/>.
    /// </summary>
    public class PlayerAttackState : PlayerState
    {
        private bool _airborne;

        public PlayerAttackState(PlayerController owner) : base(owner) { }

        public override string Name => "Attack";

        /// <summary>True once the slash event of the current swing has been handled (guards "exactly once per swing").</summary>
        public bool ActionFired { get; set; }

        public override void Enter()
        {
            Owner.Input?.ConsumeAction();
            Owner.UpdateFacingFromInput();
            ActionFired = false;
            _airborne = !Sensor.Grounded;
        }

        public override void FixedTick(float dt)
        {
            Vector2 v = Body.linearVelocity;
            if (Sensor.Grounded && Body.linearVelocity.y <= 0.01f)
            {
                if (_airborne) { _airborne = false; Owner.NotifyLanded(); }
                Owner.SetGravityEnabled(true);
                float platformX = Owner.GroundVelocity.x;
                v.x = Mathf.MoveTowards(v.x - platformX, 0f, Config.groundDeceleration * dt) + platformX;
                Body.linearVelocity = v;
            }
            else
            {
                _airborne = true;
                Owner.ApplyHorizontal(Config.airAcceleration, Config.airDeceleration, Config.airTurnAcceleration, dt, Owner.AirControlFactor);
                Owner.ApplyJumpGravity();
            }

            // After the slash itself has happened a dash may cancel the recovery.
            if (ActionFired && Owner.DashRequested)
            {
                Owner.ChangeState(Owner.DashState);
                return;
            }

            if (TimeInState >= Config.attackDuration)
                Owner.ChangeState(Sensor.Grounded ? (Core.State<PlayerController>)Owner.GroundedState : Owner.AirState);
        }

        public override void Exit() => Owner.SetGravityEnabled(true);
    }
}
