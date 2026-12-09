using Shade.Player;
using UnityEngine;

namespace Shade.Tests
{
    /// <summary>Scripted input for automated movement tests.</summary>
    public class ScriptedInput : PlayerInputSource
    {
        public void SetMove(float x) => MoveX = x;
        public void PressJump() { LastJumpPressTime = Time.time; JumpHeld = true; }
        public void ReleaseJump() => JumpHeld = false;
        public void PressDash() => LastDashPressTime = Time.time;
        public void PressAction() => LastActionPressTime = Time.time;
    }
}
