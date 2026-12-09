using Shade.Level;
using UnityEngine;

namespace Shade.Player
{
    /// <summary>F1 toggles a runtime readout of the player's movement state for tuning and debugging.</summary>
    public class MovementDebugOverlay : MonoBehaviour
    {
        public bool visible;
        private GUIStyle _style;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible) return;
            PlayerController p = PlayerController.Active;
            if (p == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };

            Vector2 v = p.Body.linearVelocity;
            string text =
                $"State: {p.StateName}\n" +
                $"Velocity: {v.x,6:0.00} {v.y,6:0.00}\n" +
                $"Grounded: {p.Sensor.Grounded}  Wall: {p.Sensor.WallSide}\n" +
                $"Dash ready: {p.CanDash}  Double jump: {p.CanDoubleJump}\n" +
                $"Air control: {p.AirControlFactor:0.00}  Gravity x{p.Body.gravityScale:0.00}\n" +
                $"Deaths: {(RespawnSystem.Instance != null ? RespawnSystem.Instance.Deaths : 0)}\n" +
                $"FPS: {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}";
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Box(new Rect(10, 10, 300, 140), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(18, 14, 290, 136), text, _style);
        }
    }
}
