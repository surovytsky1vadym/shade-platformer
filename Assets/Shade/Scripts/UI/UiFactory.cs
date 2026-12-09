using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Builds uGUI elements from code (legacy Text with the built-in font), so menus and HUD need no prefabs,
    /// no EventSystem and work identically in the Editor and in builds.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color Bone = new Color32(230, 222, 200, 255);
        public static readonly Color Scarf = new Color32(214, 48, 58, 255);
        public static readonly Color Steel = new Color32(138, 147, 166, 255);
        public static readonly Color Ink = new Color32(12, 11, 20, 255);

        private static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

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
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.8f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            int tenth = Mathf.FloorToInt((seconds - total) * 10f);
            return $"{total / 60:00}:{total % 60:00}.{tenth}";
        }
    }
}
