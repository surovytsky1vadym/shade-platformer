using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Brief colour flash over a sprite. The silhouettes are almost black, so tinting does not read:
    /// instead an overlay renderer (child of the visual, so it inherits flip/scale) copies the sprite each frame.
    /// </summary>
    public class SpriteFlash : MonoBehaviour
    {
        public SpriteRenderer source;
        public SpriteRenderer overlay;

        private float _remaining, _duration;
        private Color _color;

        public void Flash(Color color, float duration)
        {
            if (overlay == null || source == null) return;
            _color = color;
            _duration = Mathf.Max(0.01f, duration);
            _remaining = _duration;
            overlay.enabled = true;
            Apply();
        }

        private void LateUpdate()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                overlay.enabled = false;
                return;
            }
            Apply();
        }

        private void Apply()
        {
            overlay.sprite = source.sprite;
            overlay.flipX = source.flipX;
            overlay.flipY = source.flipY;
            Color c = _color;
            c.a *= Mathf.Clamp01(_remaining / _duration);
            overlay.color = c;
        }
    }
}
