using Shade.Enemies;
using Shade.Player;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>
    /// Player sounds, driven only by PlayerController events and read-only state (same pattern as the VFX layer):
    /// footsteps by distance run, jumps, dash, landing by impact, wall-slide scrape, katana swing on the
    /// animation event, hurt (a lost heart), death, and the katana's results (kill, armor block).
    /// </summary>
    public class PlayerAudio : MonoBehaviour
    {
        public PlayerController player;
        public PlayerCombat combat;
        [Tooltip("Distance run between two footsteps, in world units.")] public float strideLength = 1.5f;
        public float minStepSpeed = 1.5f;
        [Tooltip("Landing impact (downward speed) below this is silent.")] public float minLandSpeed = 3f;
        [Tooltip("At or above this impact the heavy landing sound is used.")] public float hardLandSpeed = 13f;
        public float maxLandSpeed = 22f;

        private AudioLoop _slide;
        private float _stride;
        private bool _sliding;

        private void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            var slideGo = new GameObject("WallSlideAudio");
            slideGo.transform.SetParent(transform, false);
            _slide = slideGo.AddComponent<AudioLoop>();
            _slide.id = SoundId.WallSlideLoop;
            _slide.spatial = false;
            _slide.alwaysOn = false;
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Dashed += OnDashed;
            player.StateChanged += OnState;
            player.Hurt += OnHurt;
            player.Died += OnDied;
            player.ActionPerformed += OnAction;
            if (combat == null) return;
            combat.EnemyKilled += OnEnemyKilled;
            combat.SlashBlocked += OnSlashBlocked;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.Dashed -= OnDashed;
            player.StateChanged -= OnState;
            player.Hurt -= OnHurt;
            player.Died -= OnDied;
            player.ActionPerformed -= OnAction;
            if (combat != null)
            {
                combat.EnemyKilled -= OnEnemyKilled;
                combat.SlashBlocked -= OnSlashBlocked;
            }
            _sliding = false;
        }

        private void OnJumped(JumpKind kind)
        {
            switch (kind)
            {
                case JumpKind.Ground: AudioService.Play(SoundId.Jump); break;
                case JumpKind.Double: AudioService.Play(SoundId.DoubleJump); break;
                case JumpKind.Wall: AudioService.Play(SoundId.WallJump); break;
            }
        }

        private void OnLanded(float impact)
        {
            if (impact < minLandSpeed) return;
            float t = Mathf.InverseLerp(minLandSpeed, maxLandSpeed, impact);
            if (impact >= hardLandSpeed) AudioService.Play(SoundId.LandHard, Mathf.Lerp(0.7f, 1f, t));
            else AudioService.Play(SoundId.LandSoft, Mathf.Lerp(0.5f, 1f, t));
            _stride = 0f;
        }

        private void OnDashed() => AudioService.Play(SoundId.Dash);

        // Hurt is raised only when hearts remain; the last heart goes through Died.
        private void OnHurt()
        {
            AudioService.Play(SoundId.PlayerHurt);
            AudioService.Play(SoundId.HeartLost);
        }

        private static void OnEnemyKilled(BaseEnemy enemy) => AudioService.Play(SoundId.EnemyKill, enemy.transform.position);
        private static void OnSlashBlocked(BaseEnemy enemy) => AudioService.Play(SoundId.Block, enemy.transform.position);

        private void OnDied()
        {
            _sliding = false;
            AudioService.Play(SoundId.PlayerDeath);
        }

        private void OnAction(string action)
        {
            if (action == "Katana Slash") AudioService.Play(SoundId.KatanaSwing);
        }

        private void OnState(string state) => _sliding = state == "WallSlide";

        private void Update()
        {
            if (player == null || player.Body == null || player.Sensor == null) return;
            _slide.Intensity = _sliding && player.Body.linearVelocity.y < -0.5f ? 1f : 0f;

            float speed = Mathf.Abs(player.Body.linearVelocity.x);
            string state = player.StateName;
            bool running = player.Sensor.Grounded && speed > minStepSpeed && state != "Dash" && state != "Hurt" && state != "Death";
            if (!running) { _stride = strideLength * 0.5f; return; }

            _stride += speed * Time.deltaTime;
            if (_stride >= strideLength)
            {
                _stride -= strideLength;
                AudioService.Play(SoundId.Footstep, Mathf.Lerp(0.6f, 1f, speed / 10f));
            }
        }
    }
}
