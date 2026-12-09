using System.Collections;
using Shade.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.Flow
{
    /// <summary>Title scene: logo, controls summary, Enter/Space starts a new run at the first level.</summary>
    public class TitleScreen : MonoBehaviour
    {
        private ScreenFade _fade;
        private Text _prompt;
        private bool _starting;

        private void Awake()
        {
            Time.timeScale = 1f;
            GameSession.Instance.ResetRun();

            Canvas canvas = UiFactory.CreateCanvas("TitleUi", 100, transform);
            Transform c = canvas.transform;
            UiFactory.CreateImage("Shade", c, new Color(0f, 0f, 0f, 0.35f));

            UiFactory.CreateText("Logo", c, "SHADE", 190, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 150f), new Vector2(0f, 380f));
            Image line = UiFactory.CreateImage("Line", c, UiFactory.Scarf, false);
            line.rectTransform.sizeDelta = new Vector2(520f, 5f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            UiFactory.CreateText("Subtitle", c, "Ніндзя-платформер про тінь у нічному лісі", 36, TextAnchor.MiddleCenter, UiFactory.Steel,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 40f), new Vector2(0f, 100f));

            UiFactory.CreateText("Controls", c,
                "A / D або стрілки — біг        Space / W — стрибок (у повітрі — подвійний)\n" +
                "Shift / L  — ривок        притиснись до стіни + стрибок — стрибок від стіни\n" +
                "Esc — пауза        R — рестарт рівня",
                26, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -150f), new Vector2(0f, -40f));

            _prompt = UiFactory.CreateText("Prompt", c, "Enter / Space — почати", 44, TextAnchor.MiddleCenter, UiFactory.Scarf,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 90f), new Vector2(0f, 160f));

            _fade = ScreenFade.Create(c, 1f);
            StartCoroutine(_fade.FadeTo(0f, 0.6f));
        }

        private void Update()
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f);
            Color col = UiFactory.Scarf;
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
