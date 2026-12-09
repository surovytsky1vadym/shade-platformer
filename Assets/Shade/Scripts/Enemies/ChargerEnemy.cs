using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Boar: patrols; when it sees the player on its level it telegraphs and charges.</summary>
    public class ChargerEnemy : BaseEnemy
    {
        protected override void CreateStates()
        {
            var charge = new EnemyChargeState(this);
            var patrol = new EnemyPatrolState(this) { SpeedMultiplier = 0.8f };
            patrol.Reaction = () => CanSeeTarget(config.detectRange, config.detectHeight) ? charge : null;
            DefaultState = patrol;
        }
    }
}
