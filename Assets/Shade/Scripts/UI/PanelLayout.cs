using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Vertical layout for scroll panels (pause, death, end): one inner padding on every side, equal gaps between blocks
    /// (header, brush, content, menu, footer), the panel is sized to its content and the hanko sits inside the top-right
    /// corner with the same padding. Add blocks top to bottom, then call <see cref="End"/>.
    /// </summary>
    public class PanelLayout
    {
        public const float Pad = 48f;
        public const float Gap = 32f;
        public const float RowGap = 8f;

        public RectTransform Rect { get; private set; }
        public float Width { get; private set; }
        public float InnerWidth => Width - 2f * Pad;

        private float _y = Pad;
        private bool _first = true;
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);

        public static PanelLayout Create(Transform parent, float width)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Image panel = UiFactory.CreatePanel("Panel", parent, mid, mid, Vector2.zero, Vector2.zero);
            panel.rectTransform.sizeDelta = new Vector2(width, 2f * Pad);
            return new PanelLayout { Rect = panel.rectTransform, Width = width };
        }

        /// <summary>Reserves a block of height <paramref name="h"/>; returns the distance from the panel's top to its top edge.</summary>
        public float Place(float h, float gap = Gap)
        {
            if (!_first) _y += gap;
            _first = false;
            float top = _y;
            _y += h;
            return top;
        }

        public static float TextHeight(int size) => size * 1.5f;

        private Text AddText(string name, string content, int size, TextAnchor align, Color color, float top, float h, float width, float x = 0f)
        {
            Text t = UiFactory.CreateText(name, Rect, content, size, align, color, TopCenter, TopCenter);
            t.rectTransform.sizeDelta = new Vector2(width, h);
            t.rectTransform.anchoredPosition = new Vector2(x, -(top + h * 0.5f));
            return t;
        }

        /// <summary>Centered title; with a hanko the row is as tall as the seal, which sits in the top-right corner.</summary>
        public Text Header(string content, int size, bool hanko)
        {
            Sprite hs = UiFactory.ThemeSprite(t => t.hanko);
            float hankoSize = hs != null ? hs.rect.height * 3f * HankoScale : 80f;
            float h = hanko ? Mathf.Max(hankoSize, TextHeight(size)) : TextHeight(size);
            float top = Place(h);
            Text t = AddText("Header", content, size, TextAnchor.MiddleCenter, UiFactory.Bone, top, h, InnerWidth);
            if (hanko)
            {
                Image img = UiFactory.CreateHanko("Hanko", Rect, new Vector2(1f, 1f),
                    new Vector2(-Pad - hankoSize * 0.5f, -(top + h * 0.5f)), HankoScale);
            }
            return t;
        }

        public const float HankoScale = 0.6f;
        public const float BrushScale = 0.9f;

        public void Brush()
        {
            Sprite bs = UiFactory.ThemeSprite(t => t.brush);
            float h = bs != null ? bs.rect.height * 3f * BrushScale : 8f;
            float top = Place(h);
            UiFactory.CreateBrush("Brush", Rect, TopCenter, new Vector2(0f, -(top + h * 0.5f)), BrushScale);
        }

        /// <summary>Two-column stats grid: labels right-aligned to one edge, values left-aligned to another, equal row heights.</summary>
        public void Stats(params (string label, string value)[] rows)
        {
            const float labelW = 340f, valueW = 260f, colGap = 32f, rowH = 56f;
            float top = Place(rows.Length * rowH + (rows.Length - 1) * RowGap);
            float x0 = -(labelW + colGap + valueW) * 0.5f;
            float labelCx = x0 + labelW * 0.5f;
            float valueCx = x0 + labelW + colGap + valueW * 0.5f;
            for (int i = 0; i < rows.Length; i++)
            {
                float y = top + i * (rowH + RowGap);
                AddText("Label" + i, rows[i].label, 24, TextAnchor.MiddleRight, UiFactory.Steel, y, rowH, labelW, labelCx);
                AddText("Value" + i, rows[i].value, 32, TextAnchor.MiddleLeft, UiFactory.Gold, y, rowH, valueW, valueCx);
            }
        }

        /// <summary>A selectable list spanning the inner width (highlight edges line up with the padding).</summary>
        public MenuList Menu(string name, params (string label, Action onChosen)[] items)
        {
            const float pitch = 64f;
            float h = items.Length * pitch - RowGap;
            float top = Place(h);
            MenuList list = MenuList.Create(Rect, name, TopCenter, new Vector2(0f, -(top + (pitch - RowGap) * 0.5f)));
            list.rowHeight = pitch;
            list.width = InnerWidth;
            list.fontSize = 24;
            list.SetItems(items);
            return list;
        }

        public Text Footer(string content)
        {
            float h = TextHeight(16);
            float top = Place(h);
            return AddText("Hint", content, 16, TextAnchor.MiddleCenter, UiFactory.Steel, top, h, InnerWidth);
        }

        /// <summary>Sizes the panel to the content plus the bottom padding.</summary>
        public void End() => Rect.sizeDelta = new Vector2(Width, _y + Pad);
    }
}
