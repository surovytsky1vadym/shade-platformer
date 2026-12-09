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
            Vector2 mid = new Vector2(0.5f, 0.5f);
            UiFactory.CreatePanel("Panel", root, mid, mid, new Vector2(-460f, -300f), new Vector2(460f, 300f));
            UiFactory.CreateText("Header", root, "Пауза", 80, TextAnchor.MiddleCenter, UiFactory.Bone, mid, mid, new Vector2(-300f, 150f), new Vector2(300f, 250f));
            UiFactory.CreateBrush("Brush", root, mid, new Vector2(0f, 135f), 1.1f);
            UiFactory.CreateHanko("Hanko", root, mid, new Vector2(340f, 235f), 0.7f);

            menu._list = MenuList.Create(root, "Items", mid, new Vector2(0f, 40f));
            menu._list.SetItems(
                ("Продовжити", () => menu.ResumeChosen?.Invoke()),
                ("Почати рівень заново", () => menu.RestartChosen?.Invoke()),
                ("Головне меню", () => menu.QuitChosen?.Invoke()));

            UiFactory.CreateText("Hint", root, "W/S — вибір   Enter — ок   Esc — назад", 16, TextAnchor.MiddleCenter, UiFactory.Steel,
                mid, mid, new Vector2(-400f, -270f), new Vector2(400f, -220f));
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
