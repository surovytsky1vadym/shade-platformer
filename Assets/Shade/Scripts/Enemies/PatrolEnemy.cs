using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Ashigaru guard: patrols its platform and physically blocks the route.</summary>
    public class PatrolEnemy : BaseEnemy
    {
        protected override void CreateStates()
        {
            DefaultState = new EnemyPatrolState(this);
        }
    }
}
