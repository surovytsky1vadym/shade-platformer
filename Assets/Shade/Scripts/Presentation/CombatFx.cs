using System.Collections;
using Shade.Enemies;
using Shade.Player;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Feedback for the katana, driven only by <see cref="PlayerCombat"/> events:
    /// a kill gives a short hit-stop, a white flash on the enemy and a small shake; a blocked slash
    /// (armored front, the player then loses a heart) gives a "clang" — sparks, a quick flash on the enemy and a short shake.
    /// Never changes gameplay (the push-back after a block is done by <see cref="PlayerController.PushBack"/>).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class CombatFx : MonoBehaviour
    {
        /// <summary>Time scale during the hit-stop (not 0, so a pause that starts meanwhile is never overwritten).</summary>
        public const float StopScale = 0.02f;

        [Tooltip("Particle system for sparks; found as child \"Fx_Burst\" when empty. No particles if missing.")]
        public ParticleSystem sparks;
        public Color killFlash = new Color(1f, 1f, 1f, 0.95f);
        public Color blockFlash = new Color(0.75f, 0.85f, 1f, 0.8f);
        public Color sparkColor = new Color(1f, 0.92f, 0.6f, 1f);
        public float killShake = 0.12f;
        public float blockShake = 0.1f;
        public int sparkCount = 9;

        private PlayerCombat _combat;
        private PlayerController _player;
        private bool _stopped;

        private void Awake()
        {
            _combat = GetComponent<PlayerCombat>();
            _player = GetComponent<PlayerController>();
            if (sparks == null)
            {
                Transform t = transform.Find("Fx_Burst");
                if (t != null) sparks = t.GetComponent<ParticleSystem>();
            }
        }

        private void OnEnable()
        {
            _combat.EnemyKilled += OnKilled;
            _combat.SlashBlocked += OnBlocked;
        }

        private void OnDisable()
        {
            _combat.EnemyKilled -= OnKilled;
            _combat.SlashBlocked -= OnBlocked;
            if (_stopped && Mathf.Approximately(Time.timeScale, StopScale)) Time.timeScale = 1f;
            _stopped = false;
        }

        private void OnKilled(BaseEnemy enemy)
        {
            enemy.GetComponent<SpriteFlash>()?.Flash(killFlash, 0.12f);
            CameraShake.Shake(killShake, 0.12f);
            if (_player != null && _player.Config.hitStopDuration > 0f && isActiveAndEnabled)
                StartCoroutine(HitStop(_player.Config.hitStopDuration));
        }

        private void OnBlocked(BaseEnemy enemy)
        {
            enemy.GetComponent<SpriteFlash>()?.Flash(blockFlash, 0.08f);
            CameraShake.Shake(blockShake, 0.1f);
            if (sparks == null) return;
            Vector2 p = enemy.Collider.bounds.center;
            p.x -= enemy.Facing * enemy.Collider.bounds.extents.x * 0.6f; // on the armored front
            for (int i = 0; i < sparkCount; i++)
            {
                Vector2 dir = Random.insideUnitCircle;
                dir.x = Mathf.Abs(dir.x) * enemy.Facing * 0.5f + dir.x * 0.5f;
                FxUtil.Emit(sparks, p + dir * 0.1f, dir * Random.Range(3f, 6f) + Vector2.up, Random.Range(0.08f, 0.14f), sparkColor, Random.Range(0.12f, 0.22f));
            }
        }

        /// <summary>Freezes the game for real (unscaled) seconds. Skipped if time is already slowed or paused.</summary>
        private IEnumerator HitStop(float seconds)
        {
            if (_stopped || Time.timeScale < 0.99f) yield break;
            _stopped = true;
            Time.timeScale = StopScale;
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
            if (Mathf.Approximately(Time.timeScale, StopScale)) Time.timeScale = 1f;
            _stopped = false;
        }
    }
}
