using Shade.Player;
using Shade.Presentation;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Builds the player / enemy feedback children and components onto a prefab root.</summary>
    public static class PlayerFxBuilder
    {
        public static void Player(GameObject root)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null || root.GetComponent<PlayerSquash>() != null) return;
            SpriteRenderer sr = visual.GetComponent<SpriteRenderer>();

            // Visual is re-parented under "Squash" (pivot at the feet), so squash & stretch never touches
            // the Visual's own localScale (facing flip / Animator).
            var squash = new GameObject("Squash").transform;
            squash.SetParent(root.transform, false);
            squash.SetSiblingIndex(0);
            visual.SetParent(squash, false);

            Material soft = FxMaterials.Alpha("FX/soft_dot");
            Material pixel = FxMaterials.Alpha("FX/pixel");

            ParticleSystem dust = FxUtil.CreateSystem("Fx_Dust", root.transform, soft, 12, 160);
            SizeCurve(dust, 0.6f, 1.4f);
            ParticleSystem.MainModule dm = dust.main;
            dm.gravityModifier = -0.05f;

            ParticleSystem streak = FxUtil.CreateSystem("Fx_Streak", root.transform, pixel, 11, 40);
            // Plain billboards (small pixels), never Stretch: a stretched 4x4 square became a ~2 unit wide pale bar,
            // and six of them stacked read as smeared horizontal strips over the player during every dash.

            ParticleSystem burst = Burst(root.transform, pixel, 14);

            var sq = root.AddComponent<PlayerSquash>();
            sq.player = root.GetComponent<PlayerController>();
            sq.squash = squash;

            var pd = root.AddComponent<PlayerDust>();
            pd.player = sq.player;
            pd.dust = dust;

            var dash = root.AddComponent<PlayerDashFx>();
            dash.player = sq.player;
            dash.source = sr;
            dash.streak = streak;

            // Soft cool halo behind the player (alpha 0.13, ~35% softer than 0.2): separates the dark silhouette from the dark forest.
            var halo = new GameObject("Backdrop");
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            halo.transform.localScale = Vector3.one * 4.2f;
            var hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = PrefabFactory.Sprite("FX/soft_dot");
            hsr.color = new Color(0.5f, 0.62f, 1f, 0.13f);
            hsr.sortingOrder = 3;

            Hurt(root, visual, sr, burst, 11, new Color(0.84f, 0.19f, 0.23f), 0.12f, 0.2f, 0.6f);
        }

        public static void Enemy(GameObject root)
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null || root.GetComponent<HurtDeathFx>() != null) return;
            SpriteRenderer sr = visual.GetComponent<SpriteRenderer>();
            ParticleSystem burst = Burst(root.transform, FxMaterials.Alpha("FX/pixel"), 12);
            Hurt(root, visual, sr, burst, sr.sortingOrder + 1, new Color(1f, 0.54f, 0.16f), 0f, 0.06f, 0.5f);
        }

        private static ParticleSystem Burst(Transform parent, Material pixel, int order)
        {
            ParticleSystem burst = FxUtil.CreateSystem("Fx_Burst", parent, pixel, order, 80);
            ParticleSystem.MainModule m = burst.main;
            m.gravityModifier = 1.2f;
            return burst;
        }

        private static void Hurt(GameObject root, Transform visual, SpriteRenderer sr, ParticleSystem burst, int flashOrder,
            Color accent, float hurtShake, float deathShake, float centerHeight)
        {
            var flashGo = new GameObject("Flash");
            flashGo.transform.SetParent(visual, false);
            var overlay = flashGo.AddComponent<SpriteRenderer>();
            overlay.sprite = sr.sprite;
            overlay.sortingOrder = flashOrder;
            overlay.enabled = false;

            var flash = root.AddComponent<SpriteFlash>();
            flash.source = sr;
            flash.overlay = overlay;

            var fx = root.AddComponent<HurtDeathFx>();
            fx.flash = flash;
            fx.burst = burst;
            fx.accentColor = accent;
            fx.hurtShake = hurtShake;
            fx.deathShake = deathShake;
            fx.centerHeight = centerHeight;
        }

        private static void SizeCurve(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
            s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to)));
        }
    }
}
