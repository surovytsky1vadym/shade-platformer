using UnityEngine;

namespace Shade.Core
{
    /// <summary>Global runtime settings applied before any scene loads.</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            // 60 Hz physics so input buffering and short dashes are evaluated at frame-like precision.
            Time.fixedDeltaTime = 1f / 60f;
            Application.targetFrameRate = 120;
        }
    }
}
