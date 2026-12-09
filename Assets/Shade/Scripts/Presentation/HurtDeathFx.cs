using System;
using Shade.Enemies;
using Shade.Player;
using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Reacts to "Hurt" and "Death" state names (PlayerController.StateChanged or BaseEnemy.StateChanged,
    /// whichever is on this object): sprite flash, camera shake and a burst of dark + accent particles.
    /// If those states never fire, nothing happens.
    /// </summary>
    public class HurtDeathFx : MonoBehaviour
    {
        public SpriteFlash flash;
        public ParticleSystem burst;
        [Tooltip("Height above the feet where bursts originate.")] public float centerHeight = 0.6f;
        public Color hurtFlash = new Color(1f, 0.85f, 0.85f, 0.9f);
        public Color deathFlash = new Color(1f, 0.3f, 0.3f, 0.9f);
        public Color darkColor = new Color(0.08f, 0.07f, 0.14f, 1f);
        public Color accentColor = new Color(0.84f, 0.19f, 0.23f, 1f);
        public float hurtShake = 0.12f;
        public float deathShake = 0.2f;
        public int darkCount = 16;
        public int accentCount = 8;

        private Action<string> _handler;
        private PlayerController _player;
        private BaseEnemy _enemy;

        private void OnEnable()
        {
            _handler = OnState;
            _player = GetComponent<PlayerController>();
            _enemy = GetComponent<BaseEnemy>();
            if (_player != null) _player.StateChanged += _handler;
            if (_enemy != null) _enemy.StateChanged += _handler;
        }

        private void OnDisable()
        {
            if (_player != null) _player.StateChanged -= _handler;
            if (_enemy != null) _enemy.StateChanged -= _handler;
        }

        private void OnState(string state)
        {
            if (state == "Hurt")
            {
                flash?.Flash(hurtFlash, 0.18f);
                if (hurtShake > 0f) CameraShake.Shake(hurtShake, 0.18f);
                Burst(4, 2, 2.5f);
            }
            else if (state == "Death")
            {
                flash?.Flash(deathFlash, 0.25f);
                if (deathShake > 0f) CameraShake.Shake(deathShake, 0.25f);
                Burst(darkCount, accentCount, 5f);
            }
        }

        private void Burst(int dark, int accent, float speed)
        {
            if (burst == null) return;
            Vector2 c = (Vector2)transform.position + new Vector2(0f, centerHeight);
            for (int i = 0; i < dark + accent; i++)
            {
                bool isAccent = i >= dark;
                Vector2 dir = UnityEngine.Random.insideUnitCircle;
                Vector2 v = dir * speed * UnityEngine.Random.Range(0.5f, 1f) + Vector2.up * 1.5f;
                FxUtil.Emit(burst, c + dir * 0.15f, v, UnityEngine.Random.Range(0.12f, isAccent ? 0.2f : 0.3f),
                    isAccent ? accentColor : darkColor, UnityEngine.Random.Range(0.45f, 0.8f));
            }
        }
    }
}
