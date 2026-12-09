using System.Collections;
using Shade.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shade.Flow
{
    /// <summary>Fade to black, then load a scene by build index. Shared by levels, title and end screens.</summary>
    public static class SceneTransition
    {
        public static IEnumerator Load(ScreenFade fade, int buildIndex, float duration = 0.6f)
        {
            Time.timeScale = 1f;
            if (fade != null) yield return fade.FadeTo(1f, duration);
            SceneManager.LoadScene(buildIndex);
        }
    }
}
