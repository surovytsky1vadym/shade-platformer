using System.Collections.Generic;
using Shade.Core;
using Shade.Flow;
using Shade.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Small top-left readout: level name, deaths on this level, the run timer and the player's hearts
    /// (icons are Images built through <see cref="UiFactory"/>; full hearts in the accent colour, lost ones dim).
    /// </summary>
    public class LevelHud : MonoBehaviour
    {
        private Text _title;
        private Text _stats;
        private string _lastStats;
        private RectTransform _heartsRoot;
        private readonly List<Image> _hearts = new List<Image>();
        private Health _health;
        private int _shownHearts = -1;

        private const float HeartSize = 24f;
        private static readonly Color HeartFull = UiFactory.Scarf;
        private static readonly Color HeartEmpty = new Color(0.25f, 0.24f, 0.32f, 0.7f);
        private static Sprite _heartSprite;

        public static LevelHud Create(Transform canvas, string title)
        {
            const float pad = 24f, gap = 8f, textH = 24f;
            // Panel sized to its content: title row, stats row, hearts row, equal padding on all sides.
            RectTransform root = UiFactory.CreateRect("Hud", canvas, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(24f, -24f);
            var hud = root.gameObject.AddComponent<LevelHud>();
            UiFactory.CreatePanel("Panel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud._title = HudText("Title", root, title, UiFactory.Bone, pad);
            hud._stats = HudText("Stats", root, "Смертей: 0    00:00.0", UiFactory.Gold, pad + textH + gap);
            float heartTop = pad + 2f * (textH + gap);
            hud._heartsRoot = UiFactory.CreateRect("Hearts", root, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            hud._heartsRoot.anchoredPosition = new Vector2(pad, -heartTop);
            float width = Mathf.Max(hud._title.preferredWidth, hud._stats.preferredWidth + 48f, 200f) + 2f * pad;
            root.sizeDelta = new Vector2(width, heartTop + HeartSize + pad);
            return hud;
        }

        private static Text HudText(string name, RectTransform root, string content, Color color, float top)
        {
            Text t = UiFactory.CreateText(name, root, content, 16, TextAnchor.MiddleLeft, color, new Vector2(0f, 1f), new Vector2(0f, 1f));
            t.rectTransform.pivot = new Vector2(0f, 1f);
            t.rectTransform.sizeDelta = new Vector2(1200f, 24f);
            t.rectTransform.anchoredPosition = new Vector2(24f, -top);
            return t;
        }

        /// <summary>Pixel-art heart, drawn once (no art files needed; point filtered so it stays crisp).</summary>
        private static Sprite HeartSprite()
        {
            if (_heartSprite != null) return _heartSprite;
            string[] rows =
            {
                ".##...##.",
                "####.####",
                "#########",
                "#########",
                ".#######.",
                "..#####..",
                "...###...",
                "....#....",
            };
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : Color.clear);
            tex.Apply();
            _heartSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
            return _heartSprite;
        }

        private void RebuildHearts(int max)
        {
            foreach (Image img in _hearts) Destroy(img.gameObject);
            _hearts.Clear();
            for (int i = 0; i < max; i++)
            {
                Image img = UiFactory.CreateImage("Heart" + i, _heartsRoot, HeartFull, stretch: false);
                img.sprite = HeartSprite();
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(HeartSize * 9f / 8f, HeartSize);
                rt.anchoredPosition = new Vector2(i * (HeartSize * 9f / 8f + 6f), 0f);
                _hearts.Add(img);
            }
            _shownHearts = -1;
        }

        private void UpdateHearts()
        {
            PlayerController player = PlayerController.Active;
            Health health = player != null ? player.Health : null;
            if (health == null) return;
            if (health != _health || _hearts.Count != health.Max)
            {
                _health = health;
                RebuildHearts(health.Max);
            }
            if (_shownHearts == health.Current) return;
            _shownHearts = health.Current;
            for (int i = 0; i < _hearts.Count; i++)
                _hearts[i].color = i < health.Current ? HeartFull : HeartEmpty;
        }

        private void Update()
        {
            UpdateHearts();
            GameSession s = GameSession.Instance;
            string text = $"Смертей: {s.LevelDeaths}    {UiFactory.FormatTime(s.TotalTime)}";
            if (text == _lastStats) return;
            _lastStats = text;
            _stats.text = text;
        }
    }
}
