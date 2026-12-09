using System;
using UnityEngine;

namespace Shade.UI
{
    /// <summary>
    /// Shown after the death animation: a short title and a two-item list ("Спробувати знову" preselected).
    /// It only raises events; the level flow decides what each choice does.
    /// </summary>
    public class DeathScreen : MonoBehaviour
    {
        public event Action RetryChosen;
        public event Action QuitChosen;

        public bool IsOpen => _root != null && _root.activeSelf;
        public MenuList List { get; private set; }

        private GameObject _root;

        public static DeathScreen Create(Transform canvas)
        {
            RectTransform root = UiFactory.Stretch("DeathScreen", canvas);
            var screen = root.gameObject.AddComponent<DeathScreen>();
            screen._root = root.gameObject;
            UiFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.5f));
            PanelLayout panel = PanelLayout.Create(root, 880f);
            panel.Header("Тінь розвіялась", 40, hanko: true);
            panel.Brush();
            screen.List = panel.Menu("Items",
                ("Спробувати знову", () => screen.RetryChosen?.Invoke()),
                ("Головне меню", () => screen.QuitChosen?.Invoke()));
            // Mashing J/Space while dying must not skip the screen: ignore input briefly, then require a fresh key press.
            screen.List.inputDelay = 0.35f;
            panel.Footer("W/S — вибір   Space / Enter / J — ок");
            panel.End();
            root.gameObject.SetActive(false);
            return screen;
        }

        public void Open()
        {
            _root.SetActive(true);
            List.Open();
        }

        public void Close()
        {
            List.Close();
            _root.SetActive(false);
        }
    }
}
