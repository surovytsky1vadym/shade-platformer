using Shade.Level;
using Shade.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Shade.UI
{
    /// <summary>
    /// Shows an arrow with a small lantern at the screen edge pointing back to the nearest checkpoint the player
    /// has run past without activating it (and that would actually move the respawn point forward).
    /// Fades out when the checkpoint is activated, on screen, or too far away. Presentation only.
    /// </summary>
    public class CheckpointArrow : MonoBehaviour
    {
        public float maxDistance = 25f;
        public float fadeStart = 14f;
        public float edgeMargin = 90f;

        private Checkpoint[] _checkpoints;
        private RectTransform _root, _arrow, _icon;
        private RectTransform _canvasRect;
        private CanvasGroup _group;
        private float _alpha;
        private Vector2 _pos;
        private float _angle;

        public static CheckpointArrow Create(Transform canvas)
        {
            RectTransform root = UiFactory.CreateRect("CheckpointArrow", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var a = root.gameObject.AddComponent<CheckpointArrow>();
            a._root = root;
            a._canvasRect = canvas as RectTransform;
            a._group = root.gameObject.AddComponent<CanvasGroup>();
            a._group.alpha = 0f;
            a._group.blocksRaycasts = false;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            a._arrow = UiFactory.CreateOrnament("Arrow", root, UiFactory.ThemeSprite(t => t.arrow), mid, Vector2.zero, 1.3f).rectTransform;
            a._icon = UiFactory.CreateOrnament("Lantern", root, UiFactory.ThemeSprite(t => t.lanternIcon), mid, Vector2.zero, 1.3f).rectTransform;
            return a;
        }

        private void Update()
        {
            Camera cam = Camera.main;
            PlayerController player = PlayerController.Active;
            RespawnSystem respawn = RespawnSystem.Instance;
            if (_checkpoints == null) _checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);

            float target = 0f;
            Checkpoint best = null;
            if (cam != null && player != null && respawn != null)
            {
                Vector2 pp = player.transform.position;
                float bestDist = float.MaxValue;
                foreach (Checkpoint cp in _checkpoints)
                {
                    if (cp == null || cp.IsActive) continue;
                    Vector2 cpPos = cp.transform.position;
                    if (cpPos.x >= pp.x - 1f) continue;                 // not passed yet
                    if (cpPos.x <= respawn.RespawnPoint.x + 0.5f) continue; // would not improve the respawn point
                    float d = Vector2.Distance(pp, cpPos);
                    if (d < maxDistance && d < bestDist) { best = cp; bestDist = d; }
                }
                if (best != null)
                {
                    Vector3 v = cam.WorldToViewportPoint(best.transform.position + Vector3.up * 1.2f);
                    bool onScreen = v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f;
                    if (!onScreen)
                    {
                        target = 1f - Mathf.Clamp01((bestDist - fadeStart) / (maxDistance - fadeStart));
                        Place(new Vector2(v.x - 0.5f, v.y - 0.5f));
                    }
                }
            }
            _alpha = Mathf.MoveTowards(_alpha, target, 3f * Time.unscaledDeltaTime);
            _group.alpha = _alpha;
            if (_alpha > 0.01f)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 8f;
                Vector2 dir = new Vector2(Mathf.Cos(_angle * Mathf.Deg2Rad), Mathf.Sin(_angle * Mathf.Deg2Rad));
                _root.anchoredPosition = _pos + dir * bob;
                _arrow.localRotation = Quaternion.Euler(0f, 0f, _angle);
                _icon.anchoredPosition = -dir * 64f;
            }
        }

        /// <summary>Puts the arrow on the screen edge in the direction of the target (viewport offset from the centre).</summary>
        private void Place(Vector2 offsetFromCentre)
        {
            Vector2 size = _canvasRect != null ? _canvasRect.rect.size : new Vector2(1920f, 1080f);
            Vector2 d = new Vector2(offsetFromCentre.x * size.x, offsetFromCentre.y * size.y);
            if (d.sqrMagnitude < 1f) d = Vector2.left;
            Vector2 half = size * 0.5f - Vector2.one * edgeMargin;
            float k = Mathf.Min(half.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), half.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
            _pos = d * k;
            _angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }
    }
}
