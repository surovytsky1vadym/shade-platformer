using Shade.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>Small top-left readout: level name, deaths on this level and the run timer.</summary>
    public class LevelHud : MonoBehaviour
    {
        private Text _title;
        private Text _stats;
        private string _lastStats;

        public static LevelHud Create(Transform canvas, string title)
        {
            RectTransform root = UiFactory.CreateRect("Hud", canvas, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(624f, -24f));
            var hud = root.gameObject.AddComponent<LevelHud>();
            // Small scroll panel behind the readout (root's top-left is the panel's top-left, with a little padding).
            UiFactory.CreatePanel("Panel", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-12f, -108f), new Vector2(720f, 12f));
            hud._title = UiFactory.CreateText("Title", root, title, 24, TextAnchor.UpperLeft, UiFactory.Bone, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, -12f), new Vector2(8f, -12f));
            hud._stats = UiFactory.CreateText("Stats", root, "", 24, TextAnchor.UpperLeft, UiFactory.Gold, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, -60f), new Vector2(8f, -60f));
            return hud;
        }

        private void Update()
        {
            GameSession s = GameSession.Instance;
            string text = $"Смертей: {s.LevelDeaths}    {UiFactory.FormatTime(s.TotalTime)}";
            if (text == _lastStats) return;
            _lastStats = text;
            _stats.text = text;
        }
    }
}
