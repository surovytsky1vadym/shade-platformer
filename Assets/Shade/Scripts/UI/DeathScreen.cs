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
            Vector2 mid = new Vector2(0.5f, 0.5f);
            UiFactory.CreatePanel("Panel", root, mid, mid, new Vector2(-460f, -230f), new Vector2(460f, 230f));
            UiFactory.CreateText("Header", root, "Тінь розвіялась", 48, TextAnchor.MiddleCenter, UiFactory.Bone, mid, mid, new Vector2(-420f, 100f), new Vector2(420f, 190f));
            UiFactory.CreateBrush("Brush", root, mid, new Vector2(0f, 90f), 1.1f);
            UiFactory.CreateHanko("Hanko", root, mid, new Vector2(395f, 185f), 0.55f);

            screen.List = MenuList.Create(root, "Items", mid, new Vector2(0f, 10f));
            screen.List.SetItems(
                ("Спробувати знову", () => screen.RetryChosen?.Invoke()),
                ("Головне меню", () => screen.QuitChosen?.Invoke()));

            UiFactory.CreateText("Hint", root, "W/S — вибір   Space / Enter / J — ок", 16, TextAnchor.MiddleCenter, UiFactory.Steel,
                mid, mid, new Vector2(-400f, -205f), new Vector2(400f, -165f));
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
