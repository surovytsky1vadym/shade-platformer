using Shade.Player;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Dash feedback: fading after-images (pooled copies of the current player sprite, alternating dark red and
    /// indigo) and a short speed streak behind the player.
    /// </summary>
    public class PlayerDashFx : MonoBehaviour
    {
        public PlayerController player;
        [Tooltip("Renderer of the Visual child (sprite and flip are copied from it).")] public SpriteRenderer source;
        public ParticleSystem streak;
        public Color tintA = new Color(0.62f, 0.1f, 0.2f, 0.6f);
        public Color tintB = new Color(0.28f, 0.22f, 0.7f, 0.55f);
        public Color streakColor = new Color(0.7f, 0.75f, 1f, 0.5f);
        public int poolSize = 10;
        public float interval = 0.035f;
        public float fadeTime = 0.28f;
        public int sortingOrder = 9;

        private SpriteRenderer[] _images;
        private float[] _age;
        private Color[] _tint;
        private Transform _holder;
        private int _next;
        private float _timer;
        private bool _dashing;

        private void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            _holder = new GameObject("DashAfterImages").transform;
            _images = new SpriteRenderer[poolSize];
            _age = new float[poolSize];
            _tint = new Color[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("AfterImage");
                go.transform.SetParent(_holder, false);
                _images[i] = go.AddComponent<SpriteRenderer>();
                _images[i].sortingOrder = sortingOrder;
                go.SetActive(false);
                _age[i] = float.MaxValue;
            }
        }

        private void OnDestroy()
        {
            if (_holder != null) Destroy(_holder.gameObject);
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Dashed += OnDashed;
            player.StateChanged += OnState;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Dashed -= OnDashed;
            player.StateChanged -= OnState;
            _dashing = false;
        }

        private void OnState(string state) => _dashing = state == "Dash";

        private void OnDashed()
        {
            _timer = 0f;
            if (streak == null) return;
            int dir = player.Facing;
            Vector2 p = (Vector2)transform.position + new Vector2(-dir * 0.4f, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 pos = p + new Vector2(-dir * Random.Range(0f, 0.5f), Random.Range(-0.35f, 0.35f));
                FxUtil.Emit(streak, pos, new Vector2(-dir * Random.Range(2f, 5f), 0f), Random.Range(0.18f, 0.3f), streakColor, Random.Range(0.08f, 0.13f));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_dashing && source != null)
            {
                _timer -= dt;
                if (_timer <= 0f)
                {
                    _timer = interval;
                    Spawn();
                }
            }

            for (int i = 0; i < _images.Length; i++)
            {
                if (_age[i] >= fadeTime) continue;
                _age[i] += dt;
                if (_age[i] >= fadeTime)
                {
                    _images[i].gameObject.SetActive(false);
                    continue;
                }
                Color c = _tint[i];
                c.a *= 1f - _age[i] / fadeTime;
                _images[i].color = c;
            }
        }

        private void Spawn()
        {
            int i = _next;
            _next = (_next + 1) % _images.Length;
            SpriteRenderer sr = _images[i];
            Transform t = sr.transform;
            t.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            // Copy the scale without the squash & stretch parent: a squashed point-filtered sprite drops pixel rows.
            Vector3 scale = source.transform.lossyScale;
            Transform squash = source.transform.parent;
            if (squash != null && squash != player.transform)
                scale = new Vector3(scale.x / squash.localScale.x, scale.y / squash.localScale.y, scale.z);
            t.localScale = scale;
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.flipY = source.flipY;
            _tint[i] = i % 2 == 0 ? tintA : tintB;
            sr.color = _tint[i];
            _age[i] = 0f;
            sr.gameObject.SetActive(true);
        }
    }
}
