using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Builds uGUI elements from code (legacy Text with the pixel font), so menus and HUD need no prefabs,
    /// no EventSystem and work identically in the Editor and in builds.
    /// Style: pixel font + eastern ornaments (scroll panels with red/gold borders, key caps, brush stroke, hanko seal).
    /// UI sprites are imported at 33.33 PPU, i.e. 1 sprite pixel = 3 canvas units (crisp at 1080p).
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color Bone = new Color32(236, 228, 208, 255);
        public static readonly Color Scarf = new Color32(214, 48, 58, 255);
        public static readonly Color Steel = new Color32(150, 158, 180, 255);
        public static readonly Color Ink = new Color32(12, 11, 20, 255);
        public static readonly Color Gold = new Color32(224, 184, 96, 255);

        private static Font _font;
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _font = null;
            if (_hooked) { Font.textureRebuilt -= OnFontRebuilt; _hooked = false; }
        }

        private static void OnFontRebuilt(Font f) { if (f == _font) MakePixelCrisp(f); }
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                UiTheme theme = UiTheme.Instance;
                _font = theme != null && theme.font != null ? theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                MakePixelCrisp(_font);
                if (!_hooked) { Font.textureRebuilt += OnFontRebuilt; _hooked = true; }
                return _font;
            }
        }

        private static void MakePixelCrisp(Font f)
        {
            if (f != null && f.material != null && f.material.mainTexture != null) f.material.mainTexture.filterMode = FilterMode.Point;
        }

        public static Sprite ThemeSprite(System.Func<UiTheme, Sprite> pick)
        {
            UiTheme t = UiTheme.Instance;
            return t != null ? pick(t) : null;
        }

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent) =>
            CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static Image CreateImage(string name, Transform parent, Color color, bool stretch = true)
        {
            RectTransform rt = stretch ? Stretch(name, parent) : CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Text anchored to a region of its parent (anchors are normalised 0..1).</summary>
        public static Text CreateText(string name, Transform parent, string content, int size, TextAnchor align, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin = default, Vector2 offsetMax = default, bool outline = true)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                // Hard drop shadow (no blur) fits the pixel look and keeps text readable on any background.
                var o = rt.gameObject.AddComponent<Shadow>();
                o.effectColor = new Color(0f, 0f, 0f, 0.55f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        /// <summary>Dark scroll-like 9-slice panel with a thin red border and gold inner line.</summary>
        public static Image CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ThemeSprite(t => t.panel);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            if (img.sprite == null) img.color = new Color(0.07f, 0.06f, 0.11f, 0.92f);
            return img;
        }

        /// <summary>Fixed-size image of a theme sprite at 3x pixel scale, centred on <paramref name="anchoredPos"/>.</summary>
        public static Image CreateOrnament(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 anchoredPos, float scale = 1f)
        {
            RectTransform rt = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            if (sprite != null)
            {
                rt.sizeDelta = sprite.rect.size * 3f * scale;
            }
            else
            {
                rt.sizeDelta = new Vector2(120f, 8f);
                img.color = Scarf;
            }
            rt.anchoredPosition = anchoredPos;
            return img;
        }

        /// <summary>Pixel brush-stroke underline centred at <paramref name="anchoredPos"/> (anchor = parent-relative).</summary>
        public static Image CreateBrush(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, float scale = 1f) =>
            // The brush sprite tapers to the right with transparent padding; nudge it so the visible stroke is centred.
            CreateOrnament(name, parent, ThemeSprite(t => t.brush), anchor, anchoredPos + new Vector2(BrushCentreFix * scale, 0f), scale);

        private const float BrushCentreFix = 40f;

        /// <summary>Red hanko seal with the kanji 影.</summary>
        public static Image CreateHanko(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, float scale = 1f) =>
            CreateOrnament(name, parent, ThemeSprite(t => t.hanko), anchor, anchoredPos, scale);

        public const float KeyCapHeight = 44f;

        /// <summary>Width a key cap with this label will have. "&lt;", "&gt;", "^", "v" labels are drawn as arrow glyphs.</summary>
        public static float KeyCapWidth(string label) => IsArrow(label) ? KeyCapHeight : Mathf.Max(KeyCapHeight, 24f + label.Length * 16f);

        private static bool IsArrow(string l) => l == "<" || l == ">" || l == "^" || l == "v";

        /// <summary>A key plate with its label; returns the plate. Left edge at <paramref name="leftX"/> (centre-anchored parent).</summary>
        public static RectTransform CreateKeyCap(Transform parent, string label, float leftX, float y)
        {
            float w = KeyCapWidth(label);
            RectTransform rt = CreateRect("Key_" + label, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.sizeDelta = new Vector2(w, KeyCapHeight);
            rt.anchoredPosition = new Vector2(leftX + w * 0.5f, y);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ThemeSprite(t => t.keycap);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            if (img.sprite == null) img.color = Bone;
            if (IsArrow(label))
            {
                Image g = CreateOrnament("Glyph", rt, ThemeSprite(t => t.keyArrow), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 0.8f);
                g.rectTransform.localRotation = Quaternion.Euler(0f, 0f, label == "<" ? 180f : label == "^" ? 90f : label == "v" ? -90f : 0f);
            }
            else
            {
                Text t = CreateText("Label", rt, label, 16, TextAnchor.MiddleCenter, new Color32(24, 20, 30, 255),
                    Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, outline: false);
            }
            return rt;
        }

        /// <summary>
        /// A row of key caps (separated by "/" tokens) whose right edge sits at <paramref name="rightX"/>.
        /// Returns the total width.
        /// </summary>
        public static float CreateKeyRow(Transform parent, string[] keys, float rightX, float y)
        {
            const float gap = 8f, slash = 24f;
            float total = 0f;
            for (int i = 0; i < keys.Length; i++) total += (keys[i] == "/" ? slash : KeyCapWidth(keys[i])) + (i > 0 ? gap : 0f);
            float x = rightX - total;
            for (int i = 0; i < keys.Length; i++)
            {
                if (i > 0) x += gap;
                if (keys[i] == "/")
                {
                    CreateText("Or", parent, "/", 16, TextAnchor.MiddleCenter, Steel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(x, y - 20f), new Vector2(x + slash, y + 20f));
                    x += slash;
                }
                else
                {
                    CreateKeyCap(parent, keys[i], x, y);
                    x += KeyCapWidth(keys[i]);
                }
            }
            return total;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            int tenth = Mathf.FloorToInt((seconds - total) * 10f);
            return $"{total / 60:00}:{total % 60:00}.{tenth}";
        }
    }
}
