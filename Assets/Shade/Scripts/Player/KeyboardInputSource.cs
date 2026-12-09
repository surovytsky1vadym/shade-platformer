using UnityEngine;

namespace Shade.Player
{
    /// <summary>Keyboard bindings: A/D or arrows, Space/W/Up/K = jump, Shift/L = dash, J = action.</summary>
    public class KeyboardInputSource : PlayerInputSource
    {
        private void Update()
        {
            float x = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            MoveX = x;
            DownHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

            JumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) ||
                       Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.K);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.K))
                LastJumpPressTime = Time.time;

            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) ||
                Input.GetKeyDown(KeyCode.L))
                LastDashPressTime = Time.time;

            if (Input.GetKeyDown(KeyCode.J))
                LastActionPressTime = Time.time;
        }
    }
}
