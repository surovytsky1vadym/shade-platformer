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
            Vector2 mid = new Vector2(0.5f, 0.5f);
            UiFactory.CreateImage("Shade", c, new Color(0f, 0f, 0f, 0.4f));
            UiFactory.CreatePanel("Panel", c, mid, mid, new Vector2(-640f, -260f), new Vector2(640f, 400f));

            UiFactory.CreateText("Header", c, "Шлях пройдено", 72, TextAnchor.MiddleCenter, UiFactory.Bone, mid, mid, new Vector2(-600f, 200f), new Vector2(600f, 330f));
            UiFactory.CreateBrush("Brush", c, mid, new Vector2(0f, 180f), 1.6f);
            UiFactory.CreateHanko("Hanko", c, mid, new Vector2(555f, 330f), 0.8f);

            UiFactory.CreateText("TimeLabel", c, "Загальний час", 24, TextAnchor.MiddleRight, UiFactory.Steel, mid, mid, new Vector2(-500f, 70f), new Vector2(-20f, 130f));
            UiFactory.CreateText("TimeValue", c, UiFactory.FormatTime(session.TotalTime), 40, TextAnchor.MiddleLeft, UiFactory.Gold, mid, mid, new Vector2(20f, 70f), new Vector2(500f, 130f));
            UiFactory.CreateText("DeathsLabel", c, "Смертей", 24, TextAnchor.MiddleRight, UiFactory.Steel, mid, mid, new Vector2(-500f, 0f), new Vector2(-20f, 60f));
            UiFactory.CreateText("DeathsValue", c, session.Deaths.ToString(), 40, TextAnchor.MiddleLeft, UiFactory.Gold, mid, mid, new Vector2(20f, 0f), new Vector2(500f, 60f));

            MenuList list = MenuList.Create(c, "Menu", mid, new Vector2(0f, -100f));
            list.SetItems(("Грати знову", PlayAgain), ("Головне меню", ToMenu));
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
