using Shade.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.Flow
{
    /// <summary>Title scene: logo with hanko seal, controls table with key caps, Enter/Space starts a new run at the first level.</summary>
    public class TitleScreen : MonoBehaviour
    {
        private ScreenFade _fade;
        private Text _prompt;
        private bool _starting;

        private static readonly (string[] keys, string text)[] Controls =
        {
            (new[] { "A", "D", "/", "<", ">" }, "біг"),
            (new[] { "Space", "/", "W" }, "стрибок, подвійний у повітрі"),
            (new[] { "Shift", "/", "L" }, "ривок — удар"),
            (new[] { "J" }, "удар катаною"),
            (new[] { "Esc" }, "пауза"),
            (new[] { "R" }, "рестарт рівня"),
        };

        private void Awake()
        {
            Time.timeScale = 1f;
            GameSession.Instance.ResetRun();

            Canvas canvas = UiFactory.CreateCanvas("TitleUi", 100, transform);
            Transform c = canvas.transform;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            UiFactory.CreateImage("Shade", c, new Color(0f, 0f, 0f, 0.4f));

            UiFactory.CreateText("Logo", c, "SHADE", 112, TextAnchor.MiddleCenter, UiFactory.Bone, mid, mid, new Vector2(-500f, 320f), new Vector2(500f, 460f));
            UiFactory.CreateHanko("Hanko", c, mid, new Vector2(400f, 405f), 0.8f);
            UiFactory.CreateBrush("Brush", c, mid, new Vector2(0f, 290f), 1.4f);
            UiFactory.CreateText("Subtitle", c, "Ніндзя-платформер про тінь у нічному лісі", 16, TextAnchor.MiddleCenter, UiFactory.Steel,
                mid, mid, new Vector2(-700f, 215f), new Vector2(700f, 255f));

            // Controls: neat two-column table (key caps | action) on a scroll panel, equal padding inside.
            float rowH = 52f;
            const float pad = 48f, gap = 24f;
            float headerH = 36f, noteH = 24f;
            float panelH = pad + headerH + gap + Controls.Length * rowH + gap + noteH + pad;
            float top = 150f; // panel top edge relative to screen centre
            UiFactory.CreatePanel("Panel", c, mid, mid, new Vector2(-640f, top - panelH), new Vector2(640f, top));
            UiFactory.CreateText("Header", c, "Керування", 24, TextAnchor.MiddleCenter, UiFactory.Gold, mid, mid,
                new Vector2(-300f, top - pad - headerH), new Vector2(300f, top - pad));
            float y = top - pad - headerH - gap - rowH * 0.5f;
            const float splitX = -140f;
            foreach (var (keys, text) in Controls)
            {
                UiFactory.CreateKeyRow(c, keys, splitX - 20f, y);
                UiFactory.CreateText("Action", c, text, 16, TextAnchor.MiddleLeft, UiFactory.Bone, mid, mid,
                    new Vector2(splitX + 30f, y - rowH * 0.5f), new Vector2(splitX + 560f, y + rowH * 0.5f));
                y -= rowH;
            }
            UiFactory.CreateText("WallNote", c, "У повітрі біля стіни + стрибок = стрибок від стіни", 16, TextAnchor.MiddleCenter, UiFactory.Steel,
                mid, mid, new Vector2(-560f, y + rowH * 0.5f - gap - noteH), new Vector2(560f, y + rowH * 0.5f - gap));

            _prompt = UiFactory.CreateText("Prompt", c, "Enter / Space — почати", 32, TextAnchor.MiddleCenter, UiFactory.Scarf,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 56f), new Vector2(0f, 112f));

            _fade = ScreenFade.Create(c, 1f);
            StartCoroutine(_fade.FadeTo(0f, 0.6f));
        }

        private void Update()
        {
            float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f));
            Color col = Color.Lerp(UiFactory.Scarf, UiFactory.Bone, 0.25f);
            col.a = pulse;
            _prompt.color = col;

            if (_starting) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                _starting = true;
                StartCoroutine(SceneTransition.Load(_fade, LevelCatalog.FirstLevelIndex(), 0.6f));
            }
            if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        }
    }
}
