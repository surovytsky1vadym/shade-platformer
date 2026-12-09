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
            hud._title = UiFactory.CreateText("Title", root, title, 26, TextAnchor.UpperLeft, UiFactory.Bone, new Vector2(0f, 0f), new Vector2(0f, 0f));
            hud._stats = UiFactory.CreateText("Stats", root, "", 22, TextAnchor.UpperLeft, UiFactory.Steel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, -34f), new Vector2(0f, -34f));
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
