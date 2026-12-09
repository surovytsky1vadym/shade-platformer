using UnityEngine;

namespace Shade.Player
{
    /// <summary>Flips the visual child to match the facing direction. Pure presentation.</summary>
    public class PlayerVisual : MonoBehaviour
    {
        public PlayerController player;
        public Transform visual;

        private void LateUpdate()
        {
            if (player == null || visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * player.Facing;
            visual.localScale = s;
        }
    }
}
