using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    /// <summary>Fades a world-space hint text in when the player is near the sign.</summary>
    public class SignHint : MonoBehaviour
    {
        public TextMesh text;
        public TextMesh shadow; // optional dark copy behind the text
        public float showDistance = 4.5f;
        public float fadeSpeed = 5f;
        [Range(0f, 1f)] public float farAlpha = 0.6f;

        private float _alpha = -1f;

        private void Update()
        {
            if (text == null) return;
            PlayerController p = PlayerController.Active;
            bool near = p != null && Vector2.Distance(p.transform.position, transform.position) < showDistance;
            if (_alpha < 0f) _alpha = farAlpha;
            _alpha = Mathf.MoveTowards(_alpha, near ? 1f : farAlpha, fadeSpeed * Time.deltaTime);
            Color c = text.color;
            c.a = _alpha;
            text.color = c;
            if (shadow != null) shadow.color = new Color(0f, 0f, 0f, c.a);
            if (shadow != null && shadow.text != text.text) shadow.text = text.text;
        }
    }
}
