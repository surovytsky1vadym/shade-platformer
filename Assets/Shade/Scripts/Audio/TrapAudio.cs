using Shade.Level;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>Spike trap: click on warning, thud on extend, latch on retract.</summary>
    public class TrapAudio : MonoBehaviour
    {
        private TimedSpikeTrap _trap;
        private void OnEnable() { _trap = GetComponent<TimedSpikeTrap>(); if (_trap != null) _trap.PhaseChanged += OnPhase; }
        private void OnDisable() { if (_trap != null) _trap.PhaseChanged -= OnPhase; }

        private void OnPhase(TrapPhase phase)
        {
            switch (phase)
            {
                case TrapPhase.Warning: AudioService.Play(SoundId.TrapWarn, transform.position); break;
                case TrapPhase.Extended: AudioService.Play(SoundId.TrapExtend, transform.position); break;
                case TrapPhase.Retracting: AudioService.Play(SoundId.TrapRetract, transform.position); break;
            }
        }
    }
}
