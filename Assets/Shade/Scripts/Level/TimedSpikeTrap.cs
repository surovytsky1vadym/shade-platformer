using System;
using UnityEngine;

namespace Shade.Level
{
    public enum TrapPhase { Retracted, Warning, Extended, Retracting }

    /// <summary>
    /// Floor spikes on a fixed cycle: retracted, warning flash (not dangerous), extended (deadly),
    /// retracting. The Hazard-layer trigger is enabled only while extended, so the player can read the
    /// rhythm from the sprite alone. Period and offset are configurable per trap.
    /// </summary>
    public class TimedSpikeTrap : MonoBehaviour
    {
        [Tooltip("Full cycle length in seconds.")]
        public float period = 2.4f;
        [Tooltip("Shifts the cycle so neighbouring traps are out of phase.")]
        public float offset;
        public float warningTime = 0.4f;
        public float extendedTime = 0.8f;
        public float retractTime = 0.15f;

        [SerializeField] private Collider2D hitbox;
        [SerializeField] private SpriteRenderer visual;
        [Tooltip("trap_0 (retracted), trap_1 (warning), trap_2 (retracting), trap_3 (extended).")]
        [SerializeField] private Sprite[] frames;

        public TrapPhase Phase { get; private set; } = TrapPhase.Retracted;
        public bool IsDangerous => Phase == TrapPhase.Extended;

        /// <summary>Raised when the phase changes (sound, particles and similar listen here).</summary>
        public event Action<TrapPhase> PhaseChanged;

        private float _startTime;
        private static readonly Color WarningTint = new Color(1f, 0.55f, 0.45f, 1f);

        private void Awake()
        {
            if (hitbox == null) hitbox = GetComponent<Collider2D>();
            _startTime = Time.time;
            Apply(PhaseAt(CycleTime(Time.time)), true);
        }

        private void Update()
        {
            float t = CycleTime(Time.time);
            Apply(PhaseAt(t), false);

            // Warning flash: alternate retracted/warning frames so it reads as "about to fire".
            if (visual != null && frames != null && frames.Length >= 2 && Phase == TrapPhase.Warning)
            {
                bool on = Mathf.FloorToInt(t * 12f) % 2 == 0;
                visual.sprite = frames[on ? 1 : 0];
                visual.color = on ? WarningTint : Color.white;
            }
        }

        private float CycleTime(float time) => Mathf.Repeat(time - _startTime + offset, Mathf.Max(0.1f, period));

        /// <summary>Phase at a time inside the cycle [0, period). Public for tests and editor tooling.</summary>
        public TrapPhase PhaseAt(float t)
        {
            float tail = warningTime + extendedTime + retractTime;
            float retracted = Mathf.Max(0f, period - tail);
            if (t < retracted) return TrapPhase.Retracted;
            t -= retracted;
            if (t < warningTime) return TrapPhase.Warning;
            t -= warningTime;
            if (t < extendedTime) return TrapPhase.Extended;
            return TrapPhase.Retracting;
        }

        private void Apply(TrapPhase phase, bool force)
        {
            if (!force && phase == Phase) return;
            Phase = phase;
            if (hitbox != null) hitbox.enabled = phase == TrapPhase.Extended;
            if (visual != null && frames != null && frames.Length >= 4)
            {
                visual.color = Color.white;
                visual.sprite = phase switch
                {
                    TrapPhase.Warning => frames[1],
                    TrapPhase.Retracting => frames[2],
                    TrapPhase.Extended => frames[3],
                    _ => frames[0],
                };
            }
            PhaseChanged?.Invoke(phase);
        }
    }
}
