using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Reusable vertical selectable list (pause menu, end screen, future death screen).
    /// Keyboard: W/S/arrows move, Enter/Space/NumpadEnter/J confirm. Mouse: hover selects, left click confirms.
    /// Reads input every frame (Update) and never uses scaled time, so it works at Time.timeScale = 0.
    ///
    /// Usage:
    ///   var list = MenuList.Create(parent, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f));
    ///   list.SetItems(("Спробувати знову", Retry), ("Головне меню", ToMenu));
    ///   list.Open();               // shows it and selects the first item
    ///   list.Close();              // hides it and stops reading input
    /// Items are (label, callback) pairs. The first call happens on the frame after Open() so the key that opened
    /// the list can never also confirm an item.
    /// </summary>
    public class MenuList : MonoBehaviour
    {
        public float rowHeight = 64f;
        public float width = 760f;
        public int fontSize = 24;
        /// <summary>Seconds (unscaled) after Open() during which all input is ignored; keys pressed meanwhile never count.</summary>
        public float inputDelay;

        public bool IsOpen => gameObject.activeSelf;
        public int Index { get; private set; }

        /// <summary>The selection moved because of the player's input (keys or mouse); used for UI sounds.</summary>
        public event Action Moved;
        /// <summary>An item was confirmed (its callback has just been invoked).</summary>
        public event Action Confirmed;
        public event Action Opened;
        public event Action Closed;

        private readonly List<Row> _rows = new List<Row>();
        private Action[] _callbacks = new Action[0];
        private string[] _labels = new string[0];
        private Vector3 _lastMouse;
        private int _openedFrame = -1;
        private float _openedAt;

        private class Row
        {
            public RectTransform rect;
            public Image highlight;
            public Text label;
            public Image left, right;
        }

        /// <summary>Creates an (initially hidden) list. <paramref name="anchor"/> is the centre of the first row's column, offset by <paramref name="anchoredPos"/> (first row centre).</summary>
        public static MenuList Create(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos)
        {
            RectTransform rt = UiFactory.CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.anchoredPosition = anchoredPos;
            var list = rt.gameObject.AddComponent<MenuList>();
            rt.gameObject.SetActive(false);
            return list;
        }

        public void SetItems(params (string label, Action onChosen)[] items)
        {
            foreach (Row r in _rows) Destroy(r.rect.gameObject);
            _rows.Clear();
            _labels = new string[items.Length];
            _callbacks = new Action[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                _labels[i] = items[i].label;
                _callbacks[i] = items[i].onChosen;
                _rows.Add(BuildRow(i, items[i].label));
            }
            Index = 0;
            Refresh();
        }

        private Row BuildRow(int i, string label)
        {
            var row = new Row();
            Vector2 mid = new Vector2(0.5f, 0.5f);
            row.rect = UiFactory.CreateRect("Item" + i, transform, mid, mid, Vector2.zero, Vector2.zero);
            row.rect.sizeDelta = new Vector2(width, rowHeight - 8f);
            row.rect.anchoredPosition = new Vector2(0f, -i * rowHeight);
            row.highlight = UiFactory.CreateImage("Highlight", row.rect, new Color(0.7f, 0.12f, 0.18f, 0.35f));
            row.label = UiFactory.CreateText("Label", row.rect, label, fontSize, TextAnchor.MiddleCenter, UiFactory.Steel, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero);
            Sprite marker = UiFactory.ThemeSprite(t => t.marker);
            row.left = MakeMarker(row.rect, marker, new Vector2(0f, 0.5f), 24f);
            row.right = MakeMarker(row.rect, marker, new Vector2(1f, 0.5f), -24f);
            return row;
        }

        private static Image MakeMarker(RectTransform parent, Sprite s, Vector2 anchor, float x)
        {
            Image img = UiFactory.CreateOrnament("Marker", parent, s, anchor, new Vector2(x, 0f), 1.4f);
            if (s == null) img.color = UiFactory.Gold;
            return img;
        }

        public void Open()
        {
            Index = 0;
            gameObject.SetActive(true);
            _openedFrame = Time.frameCount;
            _openedAt = Time.unscaledTime;
            _lastMouse = Input.mousePosition;
            Refresh();
            Opened?.Invoke();
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            gameObject.SetActive(false);
            if (wasOpen) Closed?.Invoke();
        }

        public void Select(int index)
        {
            if (_rows.Count == 0) return;
            Index = (index % _rows.Count + _rows.Count) % _rows.Count;
            Refresh();
        }

        private void Update()
        {
            if (_rows.Count == 0 || Time.frameCount == _openedFrame) return;
            if (Time.unscaledTime - _openedAt < inputDelay) { _lastMouse = Input.mousePosition; return; }

            int before = Index;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Select(Index + 1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Select(Index - 1);

            Vector3 mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude > 1f)
            {
                _lastMouse = mouse;
                for (int i = 0; i < _rows.Count; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(_rows[i].rect, mouse, null) && i != Index) Select(i);
            }

            if (Index != before) Moved?.Invoke();

            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J);
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(_rows[Index].rect, mouse, null)) confirm = true;
            if (confirm)
            {
                Confirmed?.Invoke();
                _callbacks[Index]?.Invoke();
            }
        }

        private static readonly Color Dim = new Color32(118, 124, 146, 255);

        private void Refresh()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                bool on = i == Index;
                _rows[i].label.color = on ? UiFactory.Bone : Dim;
                _rows[i].highlight.enabled = on;
                _rows[i].left.enabled = on;
                _rows[i].right.enabled = on;
            }
        }
    }
}
