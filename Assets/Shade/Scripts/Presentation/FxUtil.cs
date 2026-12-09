using UnityEngine;

namespace Shade.Presentation
{
    /// <summary>
    /// Small helpers for allocation-free particle effects. One shared ParticleSystem per effect kind is
    /// created once (in the editor, or on demand) and reused: gameplay code only calls Emit on it.
    /// </summary>
    public static class FxUtil
    {
        /// <summary>
        /// Creates a world-space particle system with emission and shape disabled (it is driven by Emit calls)
        /// and a fade-out / shrink over lifetime. Callers tweak the other modules afterwards.
        /// </summary>
        public static ParticleSystem CreateSystem(string name, Transform parent, Material material, int sortingOrder, int maxParticles = 64)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = 0.5f;
            main.startSize = 0.2f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = sortingOrder;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Emits a single particle with explicit parameters (no allocations).</summary>
        public static void Emit(ParticleSystem ps, Vector2 position, Vector2 velocity, float size, Color color, float lifetime, float rotation = 0f)
        {
            if (ps == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = new Vector3(velocity.x, velocity.y, 0f),
                startSize = size,
                startColor = color,
                startLifetime = lifetime,
                rotation = rotation
            };
            ps.Emit(p, 1);
        }

        /// <summary>A loose cloud of particles: random horizontal spread, mostly upward, with some randomness in size and life.</summary>
        public static void Puff(ParticleSystem ps, Vector2 position, int count, float speed, float size, Color color, float lifetime, Vector2 bias = default)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 v = new Vector2(Random.Range(-1f, 1f) * speed, Random.Range(0.05f, 0.6f) * speed) + bias;
                Vector2 pos = position + new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(0f, 0.08f));
                Emit(ps, pos, v, size * Random.Range(0.7f, 1.3f), color, lifetime * Random.Range(0.75f, 1.2f));
            }
        }

        /// <summary>Particles flying outwards on a circle (double jump ring, explosions).</summary>
        public static void Ring(ParticleSystem ps, Vector2 center, int count, float radius, float speed, float size, Color color, float lifetime, float squashY = 0.5f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.3f) / count * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * squashY);
                Emit(ps, center + dir * radius, dir * speed, size, color, lifetime);
            }
        }
    }
}
