using Shade.UI;
using UnityEngine;

namespace Shade.Flow
{
    /// <summary>Final scene: shows the total time and deaths of the run; a selectable list offers "play again" / "main menu".</summary>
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
                        UiFactory.CreateImage("Shade", c, new Color(0f, 0f, 0f, 0.4f));
            PanelLayout panel = PanelLayout.Create(c, 880f);
            panel.Header("Шлях пройдено", 40, hanko: true);
            panel.Brush();
            panel.Stats(("Загальний час", UiFactory.FormatTime(session.TotalTime)), ("Смертей", session.Deaths.ToString()));
            MenuList list = panel.Menu("Menu", ("Грати знову", PlayAgain), ("Головне меню", ToMenu));
            panel.End();
            list.Open();

            _fade = ScreenFade.Create(c, 1f);
            StartCoroutine(_fade.FadeTo(0f, 0.8f));
        }

        private void PlayAgain() => Leave(LevelCatalog.FirstLevelIndex());

        private void ToMenu() => Leave(Mathf.Max(0, LevelCatalog.IndexOf(LevelCatalog.TitleScene)));

        private void Leave(int sceneIndex)
        {
            if (_leaving) return;
            _leaving = true;
            GameSession.Instance.ResetRun();
            StartCoroutine(SceneTransition.Load(_fade, sceneIndex, 0.6f));
        }

        private void Update()
        {
            if (_leaving) return;
            if (Input.GetKeyDown(KeyCode.Escape)) ToMenu();
        }
    }
}
