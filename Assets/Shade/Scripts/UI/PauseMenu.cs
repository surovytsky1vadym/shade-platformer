using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Pause overlay: a selectable list (W/S or arrows or mouse; Enter/Space/click to confirm; Esc closes it).
    /// It only raises events; the level flow decides what each item does.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public event Action ResumeChosen;
        public event Action RestartChosen;
        public event Action QuitChosen;

        public bool IsOpen => _root != null && _root.activeSelf;

        private GameObject _root;
        private MenuList _list;

        public static PauseMenu Create(Transform canvas)
        {
            RectTransform root = UiFactory.Stretch("PauseMenu", canvas);
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu._root = root.gameObject;
            UiFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.6f));
            PanelLayout panel = PanelLayout.Create(root, 880f);
            panel.Header("Пауза", 40, hanko: true);
            panel.Brush();
            menu._list = panel.Menu("Items",
                ("Продовжити", () => menu.ResumeChosen?.Invoke()),
                ("Почати рівень заново", () => menu.RestartChosen?.Invoke()),
                ("Головне меню", () => menu.QuitChosen?.Invoke()));
            panel.Footer("W/S — вибір   Enter — ок   Esc — назад");
            panel.End();
            root.gameObject.SetActive(false);
            return menu;
        }

        public void Open()
        {
            _root.SetActive(true);
            _list.Open();
        }

        public void Close()
        {
            _list.Close();
            _root.SetActive(false);
        }
    }
}
