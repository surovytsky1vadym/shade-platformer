using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Debug only: U = hurt the nearest enemy, I = kill the nearest enemy (to test enemy reactions by key).</summary>
    public class EnemyDebugKeys : MonoBehaviour
    {
        public KeyCode hurtKey = KeyCode.U;
        public KeyCode killKey = KeyCode.I;

        private void Update()
        {
            if (Input.GetKeyDown(hurtKey)) Nearest()?.Hurt(transform.position);
            if (Input.GetKeyDown(killKey)) Nearest()?.Kill();
        }

        private BaseEnemy Nearest()
        {
            BaseEnemy best = null;
            float bestDist = float.MaxValue;
            foreach (BaseEnemy e in FindObjectsByType<BaseEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (e.IsDead) continue;
                float d = Vector2.Distance(e.transform.position, transform.position);
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }
    }
}
