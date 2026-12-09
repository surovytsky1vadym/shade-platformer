using UnityEngine;

namespace Shade.Animation
{
    /// <summary>Animator parameter names written by <c>PlayerAnimationDriver</c>. One place for code and editor tools.</summary>
    public static class PlayerAnim
    {
        public const string Speed = "Speed";                  // float, |vx| relative to the ground
        public const string VerticalSpeed = "VerticalSpeed";  // float
        public const string Grounded = "Grounded";            // bool
        public const string Dashing = "Dashing";              // bool
        public const string WallSliding = "WallSliding";      // bool
        public const string Hurt = "Hurt";                    // trigger
        public const string Dead = "Dead";                    // bool
        public const string Attack = "Attack";                // trigger
        public const string DoubleJump = "DoubleJump";        // trigger

        public static readonly int SpeedId = Animator.StringToHash(Speed);
        public static readonly int VerticalSpeedId = Animator.StringToHash(VerticalSpeed);
        public static readonly int GroundedId = Animator.StringToHash(Grounded);
        public static readonly int DashingId = Animator.StringToHash(Dashing);
        public static readonly int WallSlidingId = Animator.StringToHash(WallSliding);
        public static readonly int HurtId = Animator.StringToHash(Hurt);
        public static readonly int DeadId = Animator.StringToHash(Dead);
        public static readonly int AttackId = Animator.StringToHash(Attack);
        public static readonly int DoubleJumpId = Animator.StringToHash(DoubleJump);
    }

    /// <summary>What an enemy is doing, as the animator sees it (int parameter "Mode").</summary>
    public enum EnemyMode
    {
        Idle = 0,
        Move = 1,
        Windup = 2,
        Attack = 3,   // charge / swoop
        Rise = 4,
        Fall = 5,
        Land = 6,
        Recover = 7,
        Hurt = 8,     // also fired as the Hurt trigger; Mode stays here so locomotion transitions do not interrupt it
    }

    /// <summary>Animator parameter names written by <c>EnemyAnimationDriver</c>.</summary>
    public static class EnemyAnim
    {
        public const string Mode = "Mode";    // int (EnemyMode)
        public const string Speed = "Speed";  // float, |vx|
        public const string Hurt = "Hurt";    // trigger
        public const string Dead = "Dead";    // bool

        public static readonly int ModeId = Animator.StringToHash(Mode);
        public static readonly int SpeedId = Animator.StringToHash(Speed);
        public static readonly int HurtId = Animator.StringToHash(Hurt);
        public static readonly int DeadId = Animator.StringToHash(Dead);
    }
}
