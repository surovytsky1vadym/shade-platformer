using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    /// <summary>Fades a world-space hint text in when the player is near the sign.</summary>
    public class SignHint : MonoBehaviour
    {
        public TextMesh text;
        public float showDistance = 4.5f;
        public float fadeSpeed = 5f;

        private float _alpha;

        private void Update()
        {
            if (text == null) return;
            PlayerController p = PlayerController.Active;
            bool near = p != null && Vector2.Distance(p.transform.position, transform.position) < showDistance;
            _alpha = Mathf.MoveTowards(_alpha, near ? 1f : 0.25f, fadeSpeed * Time.deltaTime);
            Color c = text.color;
            c.a = _alpha;
            text.color = c;
        }
    }
}
