using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>Level name card shown at the start of a level: fades in, holds, fades out.</summary>
    public class TitleCard : MonoBehaviour
    {
        private CanvasGroup _group;

        public static TitleCard Create(Transform canvas, string title)
        {
            RectTransform root = UiFactory.Stretch("TitleCard", canvas);
            var card = root.gameObject.AddComponent<TitleCard>();
            card._group = root.gameObject.AddComponent<CanvasGroup>();
            card._group.alpha = 0f;
            card._group.blocksRaycasts = false;

            // Near-black backdrop (fades out with the card, revealing the level) with a soft vignette.
            UiFactory.CreateImage("Backdrop", root, new Color(0.02f, 0.02f, 0.04f, 0.84f));
            Image vignette = UiFactory.CreateImage("Vignette", root, new Color(0f, 0f, 0f, 0.35f));
            vignette.sprite = VignetteSprite();

            // Hanko, title and brush stroke: one centred column with equal gaps.
            const int size = 40;
            const float gap = 32f, hankoScale = 0.6f, brushScale = 0.9f;
            Sprite hs = UiFactory.ThemeSprite(t => t.hanko), bs = UiFactory.ThemeSprite(t => t.brush);
            float hankoH = hs != null ? hs.rect.height * 3f * hankoScale : 80f;
            float brushH = bs != null ? bs.rect.height * 3f * brushScale : 8f;
            float textH = size * 1.5f;
            float total = hankoH + gap + textH + gap + brushH;
            float top = total * 0.5f; // y of the column's top edge, relative to screen centre
            Vector2 mid = new Vector2(0.5f, 0.5f);
            UiFactory.CreateHanko("Hanko", root, mid, new Vector2(0f, top - hankoH * 0.5f), hankoScale);
            float textY = top - hankoH - gap - textH * 0.5f;
            UiFactory.CreateText("Name", root, title, size, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, textY - textH * 0.5f), new Vector2(0f, textY + textH * 0.5f));
            UiFactory.CreateBrush("Brush", root, mid, new Vector2(0f, -top + brushH * 0.5f), brushScale);
            return card;
        }

        private static Sprite _vignette;

        /// <summary>Radial gradient (transparent centre, dark edges) generated once.</summary>
        private static Sprite VignetteSprite()
        {
            if (_vignette != null) return _vignette;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.9f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            tex.Apply();
            _vignette = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _vignette;
        }

        public IEnumerator Play(float fadeIn = 0.35f, float hold = 1.4f, float fadeOut = 0.6f)
        {
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime) { _group.alpha = t / fadeIn; yield return null; }
            _group.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime) { _group.alpha = 1f - t / fadeOut; yield return null; }
            _group.alpha = 0f;
        }
    }
}
