using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>Full-screen black overlay that fades in/out on unscaled time (works while paused).</summary>
    public class ScreenFade : MonoBehaviour
    {
        private Image _image;

        public float Alpha => _image != null ? _image.color.a : 0f;

        public static ScreenFade Create(Transform canvas, float startAlpha)
        {
            Image img = UiFactory.CreateImage("Fade", canvas, new Color(0f, 0f, 0f, startAlpha));
            var fade = img.gameObject.AddComponent<ScreenFade>();
            fade._image = img;
            return fade;
        }

        public void SetAlpha(float a)
        {
            Color c = _image.color;
            c.a = a;
            _image.color = c;
        }

        public IEnumerator FadeTo(float target, float duration)
        {
            float from = Alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(from, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
        }
    }
}
