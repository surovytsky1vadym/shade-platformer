using Shade.UI;
using UnityEngine;

namespace Shade.Flow
{
    /// <summary>Final scene: shows the total time and deaths of the run; Enter plays again, Esc quits.</summary>
    public class EndScreen : MonoBehaviour
    {
        private ScreenFade _fade;
        private bool _leaving;

        private void Awake()
        {
            Time.timeScale = 1f;
            GameSession session = GameSession.Instance;
            session.TimerRunning = false;

            Canvas canvas = UiFactory.CreateCanvas("EndUi", 100, transform);
            Transform c = canvas.transform;
            UiFactory.CreateImage("Shade", c, new Color(0f, 0f, 0f, 0.35f));

            UiFactory.CreateText("Header", c, "Шлях пройдено", 120, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 120f), new Vector2(0f, 300f));
            var line = UiFactory.CreateImage("Line", c, UiFactory.Scarf, false);
            line.rectTransform.sizeDelta = new Vector2(480f, 5f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 100f);

            UiFactory.CreateText("Stats", c, $"Загальний час: {UiFactory.FormatTime(session.TotalTime)}\nСмертей: {session.Deaths}",
                48, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -110f), new Vector2(0f, 60f));
            UiFactory.CreateText("Prompt", c, "Enter — грати знову        Esc — вихід", 36, TextAnchor.MiddleCenter, UiFactory.Scarf,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 90f), new Vector2(0f, 150f));

            _fade = ScreenFade.Create(c, 1f);
            StartCoroutine(_fade.FadeTo(0f, 0.8f));
        }

        private void Update()
        {
            if (_leaving) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                _leaving = true;
                GameSession.Instance.ResetRun();
                StartCoroutine(SceneTransition.Load(_fade, LevelCatalog.FirstLevelIndex(), 0.6f));
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
