using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Toad oni: slow patrol; hops toward the player but never leaves its own platform.</summary>
    public class JumperEnemy : BaseEnemy
    {
        protected override void CreateStates()
        {
            var jump = new EnemyJumpToPlayerState(this);
            var patrol = new EnemyPatrolState(this) { SpeedMultiplier = 0.6f };
            patrol.Reaction = () =>
                jump.Ready && Sensor.Grounded && CanSeeTarget(config.detectRange, config.detectHeight + 2f) ? jump : null;
            DefaultState = patrol;
        }
    }
}
