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

        private const float HeartSize = 34f;
        private static readonly Color HeartFull = UiFactory.Scarf;
        private static readonly Color HeartEmpty = new Color(0.25f, 0.24f, 0.32f, 0.7f);
        private static Sprite _heartSprite;

        public static LevelHud Create(Transform canvas, string title)
        {
            RectTransform root = UiFactory.CreateRect("Hud", canvas, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(624f, -24f));
            var hud = root.gameObject.AddComponent<LevelHud>();
            // Small scroll panel behind the readout (root's top-left is the panel's top-left, with a little padding).
            UiFactory.CreatePanel("Panel", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-12f, -160f), new Vector2(720f, 12f));
            hud._title = UiFactory.CreateText("Title", root, title, 24, TextAnchor.UpperLeft, UiFactory.Bone, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, -12f), new Vector2(8f, -12f));
            hud._stats = UiFactory.CreateText("Stats", root, "", 24, TextAnchor.UpperLeft, UiFactory.Gold, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, -60f), new Vector2(8f, -60f));
            hud._heartsRoot = UiFactory.CreateRect("Hearts", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, -104f), new Vector2(8f, -104f));
            return hud;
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
                rt.anchoredPosition = new Vector2(i * (HeartSize * 9f / 8f + 8f), 0f);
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
