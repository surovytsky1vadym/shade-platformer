using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Flips the enemy's visual child to its facing direction.</summary>
    public class EnemyVisual : MonoBehaviour
    {
        public BaseEnemy enemy;
        public Transform visual;

        private void LateUpdate()
        {
            if (enemy == null || visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * enemy.Facing;
            visual.localScale = s;
        }
    }
}
