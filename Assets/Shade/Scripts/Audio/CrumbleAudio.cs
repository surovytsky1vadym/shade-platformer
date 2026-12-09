using Shade.Level;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>Crumbling plank: creak while shaking, crash when it falls.</summary>
    public class CrumbleAudio : MonoBehaviour
    {
        private CrumblingPlatform _platform;

        private void OnEnable()
        {
            _platform = GetComponent<CrumblingPlatform>();
            if (_platform == null) return;
            _platform.Shaking += OnShake;
            _platform.Fell += OnFell;
        }

        private void OnDisable()
        {
            if (_platform == null) return;
            _platform.Shaking -= OnShake;
            _platform.Fell -= OnFell;
        }

        private void OnShake() => AudioService.Play(SoundId.CrumbleShake, transform.position);
        private void OnFell() => AudioService.Play(SoundId.CrumbleFall, transform.position);
    }
}
