using Shade.Level;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>Checkpoint lantern ignition.</summary>
    public class CheckpointAudio : MonoBehaviour
    {
        private Checkpoint _cp;
        private void OnEnable() { _cp = GetComponent<Checkpoint>(); if (_cp != null) _cp.Activated += OnActivated; }
        private void OnDisable() { if (_cp != null) _cp.Activated -= OnActivated; }
        private void OnActivated() => AudioService.Play(SoundId.CheckpointIgnite, transform.position);
    }
}
