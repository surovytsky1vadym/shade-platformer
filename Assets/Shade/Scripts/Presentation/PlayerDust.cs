using Shade.Player;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Ground/air dust feedback driven only by PlayerController events and read-only state:
    /// run puffs, skid burst on sharp turnarounds, jump / double-jump / wall-jump puffs, landing puff
    /// (scaled by impact, tiny camera shake on hard landings) and a wall-slide trickle.
    /// </summary>
    public class PlayerDust : MonoBehaviour
    {
        public PlayerController player;
        public ParticleSystem dust;
        public Color dustColor = new Color(0.6f, 0.67f, 0.82f, 0.5f);

        [Header("Running")]
        public float runSpeedThreshold = 4f;
        public float runInterval = 0.09f;
        public float skidInterval = 0.04f;

        [Header("Landing")]
        public float minLandSpeed = 3f;
        public float maxLandSpeed = 22f;
        [Tooltip("Impact speed above which the camera gets a tiny shake.")] public float hardLandSpeed = 14f;
        public float hardLandShake = 0.07f;

        [Header("Wall slide")]
        public float wallTrickleInterval = 0.07f;
        public float wallContactHeight = 0.8f;

        private bool _wallSliding;
        private float _runTimer, _skidTimer, _wallTimer;

        private void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.StateChanged += OnState;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.StateChanged -= OnState;
            _wallSliding = false;
        }

        private Vector2 Feet => transform.position;

        private void OnState(string state) => _wallSliding = state == "WallSlide";

        private void OnJumped(JumpKind kind)
        {
            switch (kind)
            {
                case JumpKind.Ground:
                    FxUtil.Puff(dust, Feet, 5, 1.6f, 0.34f, dustColor, 0.4f);
                    break;
                case JumpKind.Double:
                    FxUtil.Ring(dust, Feet + new Vector2(0f, 0.55f), 14, 0.2f, 3.2f, 0.2f, dustColor, 0.35f, 0.45f);
                    break;
                case JumpKind.Wall:
                    // Controller has already turned the player away from the wall.
                    int wallDir = -player.Facing;
                    Vector2 contact = Feet + new Vector2(wallDir * 0.32f, wallContactHeight);
                    FxUtil.Puff(dust, contact, 6, 1.5f, 0.3f, dustColor, 0.4f, new Vector2(player.Facing * 1.2f, 0.4f));
                    break;
            }
        }

        private void OnLanded(float impact)
        {
            if (impact < minLandSpeed) return;
            float t = Mathf.InverseLerp(minLandSpeed, maxLandSpeed, impact);
            int count = Mathf.RoundToInt(Mathf.Lerp(3f, 11f, t));
            FxUtil.Puff(dust, Feet, count, Mathf.Lerp(1.2f, 3.4f, t), Mathf.Lerp(0.26f, 0.5f, t), dustColor, 0.45f);
            if (impact >= hardLandSpeed) CameraShake.Shake(hardLandShake, 0.14f);
        }

        private void Update()
        {
            if (player == null || dust == null || player.Body == null || player.Sensor == null) return;
            float dt = Time.deltaTime;
            float vx = player.Body.linearVelocity.x;
            float speed = Mathf.Abs(vx);

            if (player.Sensor.Grounded && speed > runSpeedThreshold)
            {
                float input = player.MoveInput;
                bool skid = Mathf.Abs(input) > 0.2f && Mathf.Sign(input) != Mathf.Sign(vx);
                if (skid)
                {
                    _skidTimer -= dt;
                    if (_skidTimer <= 0f)
                    {
                        _skidTimer = skidInterval;
                        FxUtil.Puff(dust, Feet, 3, 2.2f, 0.34f, dustColor, 0.4f, new Vector2(Mathf.Sign(vx) * 1.2f, 0f));
                    }
                }
                else
                {
                    _runTimer -= dt;
                    if (_runTimer <= 0f)
                    {
                        _runTimer = runInterval;
                        FxUtil.Puff(dust, Feet - new Vector2(Mathf.Sign(vx) * 0.12f, 0f), 1, 0.9f, 0.24f, dustColor, 0.35f,
                            new Vector2(-Mathf.Sign(vx) * 0.6f, 0f));
                    }
                }
            }
            else
            {
                _runTimer = 0f;
                _skidTimer = 0f;
            }

            if (_wallSliding && player.Sensor.WallSide != 0)
            {
                _wallTimer -= dt;
                if (_wallTimer <= 0f)
                {
                    _wallTimer = wallTrickleInterval;
                    Vector2 contact = Feet + new Vector2(player.Sensor.WallSide * 0.32f, wallContactHeight);
                    FxUtil.Emit(dust, contact, new Vector2(-player.Sensor.WallSide * 0.3f, -0.8f), Random.Range(0.14f, 0.24f), dustColor, 0.4f);
                }
            }
            else _wallTimer = 0f;
        }
    }
}
