using Shade.Level;
using Shade.Presentation;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Builds the "living level" effects: lantern glows, goal embers and per-level ambience.</summary>
    public static class EnvironmentFxBuilder
    {
        public static void PaperLantern(GameObject root)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null || root.GetComponent<LanternSway>() != null) return;
            // Sprite pivot is the top of the lantern; the glow hangs on the body and swings with it.
            GlowPulse glow = Glow(visual, new Vector2(0f, -0.53f), -3, new Color(1f, 0.55f, 0.3f, 0.55f), 1.5f, 1.3f);
            glow.alphaAmount = 0.3f;
            var sway = root.AddComponent<LanternSway>();
            sway.pivot = visual;
        }

        /// <summary>Sign hint text uses the pixel font (crisp, point filtered) with a dark outline-like shadow copy.</summary>
        public static void Sign(GameObject root)
        {
            var tm = root.GetComponentInChildren<TextMesh>();
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Shade/Fonts/PressStart2P.ttf");
            if (tm == null || font == null) return;
            tm.font = font;
            tm.fontSize = 24;
            tm.characterSize = 0.0865f; // 1 font pixel = 1 screen pixel at 1080p with the 7-unit camera
            tm.color = new Color(0.93f, 0.9f, 0.8f, 1f);
            var mr = tm.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 30;
            if (root.transform.Find("TextShadow") != null) return;
            // 1-pixel dark shadow: a second TextMesh behind (kept in sync by SignHint.shadow)
            var sh = Object.Instantiate(tm.gameObject, tm.transform.parent);
            sh.name = "TextShadow";
            sh.transform.localPosition = tm.transform.localPosition + new Vector3(0.04f, -0.04f, 0f);
            var stm = sh.GetComponent<TextMesh>();
            stm.color = new Color(0f, 0f, 0f, 1f);
            sh.GetComponent<MeshRenderer>().sortingOrder = 29;
            var hint = root.GetComponent<SignHint>();
            if (hint != null) hint.shadow = stm;
        }

        public static void Checkpoint(GameObject root)
        {
            // Tall, wide activation zone: jumping or dashing over the lantern still counts.
            var zone = root.GetComponent<BoxCollider2D>();
            if (zone != null) { zone.size = new Vector2(2.4f, 11f); zone.offset = new Vector2(0f, 5f); }
            Transform visual = root.transform.Find("Visual");
            if (visual == null || root.GetComponent<CheckpointLantern>() != null) return;
            GlowPulse glow = Glow(root.transform, new Vector2(0f, 0.85f), -1, new Color(1f, 0.7f, 0.35f, 0.6f), 1.7f, 2.2f);
            glow.alphaAmount = 0.35f;
            glow.scaleAmount = 0.1f;

            ParticleSystem sparks = FxUtil.CreateSystem("Fx_Sparks", root.transform, FxMaterials.Alpha("FX/soft_dot"), 14, 40);
            ParticleSystem.MainModule m = sparks.main;
            m.gravityModifier = 0.5f;

            var cl = root.AddComponent<CheckpointLantern>();
            cl.checkpoint = root.GetComponent<Shade.Level.Checkpoint>();
            cl.lantern = visual.GetComponent<SpriteRenderer>();
            cl.frames = new[]
            {
                PrefabFactory.Sprite("World/lantern_0"), PrefabFactory.Sprite("World/lantern_1"),
                PrefabFactory.Sprite("World/lantern_2"), PrefabFactory.Sprite("World/lantern_3")
            };
            cl.glow = glow;
            cl.sparks = sparks;
        }

        public static void Goal(GameObject root)
        {
            if (root.transform.Find("Glow") != null) return;
            GlowPulse glow = Glow(root.transform, new Vector2(0f, 1.3f), -4, new Color(1f, 0.38f, 0.25f, 0.5f), 3.6f, 0.8f);
            glow.alphaAmount = 0.4f;
            glow.scaleAmount = 0.07f;

            // Rising embers (looping, world space so they drift away from the gate).
            ParticleSystem embers = FxUtil.CreateSystem("Fx_Embers", root.transform, FxMaterials.Alpha("FX/soft_dot"), 12, 40);
            embers.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            ParticleSystem.MainModule m = embers.main;
            m.loop = true;
            m.playOnAwake = true;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.25f, 0.9f), new Color(1f, 0.32f, 0.2f, 0.8f));
            ParticleSystem.EmissionModule e = embers.emission;
            e.enabled = true;
            e.rateOverTime = 6f;
            ParticleSystem.ShapeModule s = embers.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(2.4f, 0.2f, 0f);
            s.rotation = new Vector3(-90f, 0f, 0f); // emit upwards
            ParticleSystem.NoiseModule n = embers.noise;
            n.enabled = true;
            n.strength = 0.5f;
            n.frequency = 0.6f;
            embers.Play();
        }

        /// <summary>Fireflies, falling petals and faint fog, glued to the camera (behind all gameplay sprites).</summary>
        public static void Ambient(Transform camera)
        {
            if (camera.Find("Ambient") != null) return;
            var amb = new GameObject("Ambient").transform;
            amb.SetParent(camera, false);
            amb.localPosition = new Vector3(0f, 0f, 10f);

            Material soft = FxMaterials.Alpha("FX/soft_dot");

            // Fireflies: drift slowly near the ground part of the view, pulsing in and out.
            ParticleSystem ff = FxUtil.CreateSystem("Fireflies", amb, soft, -20, 40);
            ff.transform.localPosition = new Vector3(0f, -2.2f, 0f);
            ParticleSystem.MainModule m = ff.main;
            m.loop = true;
            m.playOnAwake = true;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f, 0.9f), new Color(0.75f, 1f, 0.55f, 0.8f));
            ParticleSystem.EmissionModule e = ff.emission;
            e.enabled = true;
            e.rateOverTime = 2.5f;
            ParticleSystem.ShapeModule sh = ff.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(28f, 4.5f, 0f);
            ParticleSystem.NoiseModule nz = ff.noise;
            nz.enabled = true;
            nz.strength = 0.7f;
            nz.frequency = 0.35f;
            ParticleSystem.SizeOverLifetimeModule so = ff.sizeOverLifetime;
            so.enabled = false;
            ParticleSystem.ColorOverLifetimeModule col = ff.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.25f, 0.45f),
                    new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f)
                });
            col.color = g;
            ff.Play();

            // Petals: a few slowly falling across the whole view.
            ParticleSystem pt = FxUtil.CreateSystem("Petals", amb, FxMaterials.Alpha("FX/petal"), -20, 40);
            pt.transform.localPosition = new Vector3(0f, 8.5f, 0f);
            ParticleSystem.MainModule pm = pt.main;
            pm.loop = true;
            pm.playOnAwake = true;
            pm.prewarm = true;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(14f, 18f);
            pm.startSpeed = 0f;
            pm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
            pm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.55f, 0.65f, 0.75f), new Color(0.55f, 0.42f, 0.62f, 0.7f));
            ParticleSystem.EmissionModule pe = pt.emission;
            pe.enabled = true;
            pe.rateOverTime = 1.1f;
            ParticleSystem.ShapeModule ps = pt.shape;
            ps.enabled = true;
            ps.shapeType = ParticleSystemShapeType.Box;
            ps.scale = new Vector3(32f, 0f, 0f);
            ParticleSystem.VelocityOverLifetimeModule vo = pt.velocityOverLifetime;
            vo.enabled = true;
            vo.space = ParticleSystemSimulationSpace.World;
            vo.x = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            vo.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.6f);
            vo.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.RotationOverLifetimeModule ro = pt.rotationOverLifetime;
            ro.enabled = true;
            ro.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            ParticleSystem.NoiseModule pn = pt.noise;
            pn.enabled = true;
            pn.strength = 0.5f;
            pn.frequency = 0.25f;
            ParticleSystem.SizeOverLifetimeModule pso = pt.sizeOverLifetime;
            pso.enabled = false;
            pt.Play();

            // Faint fog bands low in the view, just in front of the parallax forest.
            Fog(amb, "Fog_0", new Vector3(0f, -1.2f, 0f), new Vector2(46f, 3f), 0.2f, 0f, 50f);
            Fog(amb, "Fog_1", new Vector3(0f, -2.8f, 0f), new Vector2(40f, 3f), 0.12f, 2.1f, 70f);
        }

        private static void Fog(Transform parent, string name, Vector3 pos, Vector2 scale, float alpha, float phase, float period)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale.x * 2f, scale.y * 2f, 1f); // soft_dot is 0.5 units wide
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrefabFactory.Sprite("FX/soft_dot");
            sr.color = new Color(0.25f, 0.32f, 0.55f, alpha);
            sr.sortingOrder = -60;
            var fog = go.AddComponent<FogBand>();
            fog.phase = phase;
            fog.period = period;
        }

        private static GlowPulse Glow(Transform parent, Vector2 pos, int order, Color color, float scale, float speed)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrefabFactory.Sprite("World/glow");
            sr.sharedMaterial = FxMaterials.Additive("World/glow");
            sr.sortingOrder = order;
            var gp = go.AddComponent<GlowPulse>();
            gp.color = color;
            gp.baseScale = scale;
            gp.speed = speed;
            return gp;
        }
    }
}
