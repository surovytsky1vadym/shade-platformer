using System;
using Shade.Player;
using UnityEngine;

namespace Shade.Level
{
    public enum CrumbleState { Solid, Shaking, Fallen }

    /// <summary>
    /// Solid platform that gives way: once the player stands on it, it shakes, then falls away
    /// (collider off) and comes back after a delay. Navigation by timing: keep moving.
    /// Gameplay runs in FixedUpdate; the shake and fall are visual only (Update).
    /// </summary>
    public class CrumblingPlatform : MonoBehaviour
    {
        public float shakeTime = 0.5f;
        [Tooltip("Seconds from the moment it falls until it is solid again.")]
        public float respawnDelay = 2.5f;
        public float shakeAmplitude = 0.05f;

        [SerializeField] private Collider2D body;
        [SerializeField] private SpriteRenderer sprite;

        public CrumbleState State { get; private set; } = CrumbleState.Solid;

        public event Action Shaking;
        public event Action Fell;
        public event Action Restored;

        private float _stateStart;
        private float _fallVelocity;
        private Vector3 _restPosition;
        private Transform _visual;
        private bool _fadeIn;

        private void Awake()
        {
            if (body == null) body = GetComponent<Collider2D>();
            if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
            _visual = sprite != null ? sprite.transform : null;
            if (_visual != null) _restPosition = _visual.localPosition;
        }

        private void FixedUpdate()
        {
            float elapsed = Time.time - _stateStart;
            switch (State)
            {
                case CrumbleState.Solid:
                    PlayerController p = PlayerController.Active;
                    if (p != null && p.Sensor != null && p.Sensor.GroundCollider == body) Enter(CrumbleState.Shaking);
                    break;
                case CrumbleState.Shaking:
                    if (elapsed >= shakeTime) Enter(CrumbleState.Fallen);
                    break;
                case CrumbleState.Fallen:
                    // Never reappear inside the player: wait until the spot is free.
                    if (elapsed >= respawnDelay && !PlayerInside()) Enter(CrumbleState.Solid);
                    break;
            }
        }

        private bool PlayerInside()
        {
            PlayerController p = PlayerController.Active;
            if (p == null || body == null) return false;
            Bounds b = body.bounds;
            b.Expand(0.1f);
            return b.Intersects(p.GetComponent<Collider2D>().bounds);
        }

        private void Enter(CrumbleState next)
        {
            State = next;
            _stateStart = Time.time;
            switch (next)
            {
                case CrumbleState.Shaking:
                    Shaking?.Invoke();
                    break;
                case CrumbleState.Fallen:
                    body.enabled = false;
                    _fallVelocity = 0f;
                    Fell?.Invoke();
                    break;
                case CrumbleState.Solid:
                    body.enabled = true;
                    _fadeIn = true;
                    ResetVisual();
                    Restored?.Invoke();
                    break;
            }
        }

        private void Update()
        {
            if (_visual == null) return;
            float elapsed = Time.time - _stateStart;
            switch (State)
            {
                case CrumbleState.Shaking:
                    float k = 0.4f + 0.6f * Mathf.Clamp01(elapsed / Mathf.Max(0.01f, shakeTime));
                    float dx = Mathf.Sin(Time.time * 70f) * shakeAmplitude * k;
                    float dy = Mathf.Sin(Time.time * 53f + 1f) * shakeAmplitude * 0.5f * k;
                    _visual.localPosition = _restPosition + new Vector3(dx, dy, 0f);
                    break;
                case CrumbleState.Fallen:
                    _fallVelocity += 30f * Time.deltaTime;
                    _visual.localPosition += Vector3.down * (_fallVelocity * Time.deltaTime);
                    SetAlpha(1f - Mathf.Clamp01(elapsed / 0.45f));
                    break;
                case CrumbleState.Solid:
                    if (_fadeIn) SetAlpha(Mathf.Clamp01(elapsed / 0.25f)); // quick fade-in after returning
                    break;
            }
        }

        private void ResetVisual()
        {
            if (_visual != null) _visual.localPosition = _restPosition;
            SetAlpha(0f);
        }

        private void SetAlpha(float a)
        {
            if (sprite == null) return;
            Color c = sprite.color;
            c.a = a;
            sprite.color = c;
        }
    }
}
