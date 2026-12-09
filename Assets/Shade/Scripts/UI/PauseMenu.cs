using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Pause overlay driven by the keyboard (W/S or arrows to choose, Enter to confirm; Esc closes it).
    /// It only raises events; the level flow decides what each item does.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private static readonly string[] Items = { "Продовжити", "Почати рівень заново", "Вийти в меню" };

        public event Action ResumeChosen;
        public event Action RestartChosen;
        public event Action QuitChosen;

        public bool IsOpen => _root != null && _root.activeSelf;

        private GameObject _root;
        private Text[] _labels;
        private int _index;

        public static PauseMenu Create(Transform canvas)
        {
            RectTransform root = UiFactory.Stretch("PauseMenu", canvas);
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu._root = root.gameObject;
            UiFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.65f));
            UiFactory.CreateText("Header", root, "Пауза", 72, TextAnchor.MiddleCenter, UiFactory.Bone,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 90f), new Vector2(0f, 190f));

            menu._labels = new Text[Items.Length];
            for (int i = 0; i < Items.Length; i++)
            {
                menu._labels[i] = UiFactory.CreateText("Item" + i, root, Items[i], 40, TextAnchor.MiddleCenter, UiFactory.Steel,
                    new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -i * 70f - 40f), new Vector2(0f, -i * 70f + 20f));
            }
            UiFactory.CreateText("Hint", root, "Esc — закрити     R — рестарт рівня", 24, TextAnchor.MiddleCenter, UiFactory.Steel,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 50f), new Vector2(0f, 90f));
            root.gameObject.SetActive(false);
            return menu;
        }

        public void Open()
        {
            _index = 0;
            _root.SetActive(true);
            Refresh();
        }

        public void Close() => _root.SetActive(false);

        private void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) { _index = (_index + 1) % Items.Length; Refresh(); }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) { _index = (_index + Items.Length - 1) % Items.Length; Refresh(); }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (_index == 0) ResumeChosen?.Invoke();
                else if (_index == 1) RestartChosen?.Invoke();
                else QuitChosen?.Invoke();
            }
        }

        private void Refresh()
        {
            for (int i = 0; i < _labels.Length; i++)
            {
                bool on = i == _index;
                _labels[i].text = on ? "» " + Items[i] + " «" : Items[i];
                _labels[i].color = on ? UiFactory.Bone : UiFactory.Steel;
            }
        }
    }
}
