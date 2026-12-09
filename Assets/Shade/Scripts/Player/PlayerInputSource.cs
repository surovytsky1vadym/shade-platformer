using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// Abstract input for the player. Presses are stored as timestamps so the controller
    /// (running in FixedUpdate) can buffer them and never miss a tap between physics steps.
    /// Swap the implementation for gamepad, replays or automated tests.
    /// </summary>
    public abstract class PlayerInputSource : MonoBehaviour
    {
        public float MoveX { get; protected set; }
        public bool DownHeld { get; protected set; }
        public bool JumpHeld { get; protected set; }

        public float LastJumpPressTime { get; protected set; } = float.NegativeInfinity;
        public float LastDashPressTime { get; protected set; } = float.NegativeInfinity;
        public float LastActionPressTime { get; protected set; } = float.NegativeInfinity;

        /// <summary>Marks the buffered press as used so one press never triggers two actions.</summary>
        public void ConsumeJump() => LastJumpPressTime = float.NegativeInfinity;
        public void ConsumeDash() => LastDashPressTime = float.NegativeInfinity;
        public void ConsumeAction() => LastActionPressTime = float.NegativeInfinity;
    }
}
