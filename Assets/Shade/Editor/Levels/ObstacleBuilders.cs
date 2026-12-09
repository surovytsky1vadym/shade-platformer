using Shade.Core;
using Shade.Level;
using UnityEditor;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Registers the obstacle prefabs (Saw, SpikeTrap, CrumblingPlatform, Bamboo) and the level meta lines
    /// that place them:  saw / trap / crumble / bamboo  (see Tools/build_levels.py for the syntax).
    /// </summary>
    [InitializeOnLoad]
    public static class ObstacleBuilders
    {
        static ObstacleBuilders()
        {
            PrefabFactory.ExtraBuilders.Add(BuildPrefabs);
            LevelBuilder.MetaHandlers.Add(HandleMeta);
        }

        // ---- prefabs ----------------------------------------------------------------------------

        private static void BuildPrefabs()
        {
            BuildSaw();
            BuildTrap();
            BuildCrumble();
            BuildBamboo();
        }

        private static void BuildSaw()
        {
            var go = new GameObject("Saw") { layer = LayerMask.NameToLayer(Layers.Hazard) };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.8f; // blade sprite radius is ~0.94: the hitbox is slightly forgiving
            SpriteRenderer blade = PrefabFactory.AddVisual(go, PrefabFactory.Sprite("World/saw"), 3, "Blade");
            var saw = go.AddComponent<Saw>();
            saw.blade = blade.transform;
            saw.pauseAtPoints = 0.15f;
            PrefabFactory.Save(go, "Saw");
        }

        private static void BuildTrap()
        {
            var go = new GameObject("SpikeTrap") { layer = LayerMask.NameToLayer(Layers.Hazard) };
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.55f);
            col.offset = new Vector2(0f, 0.3f);
            SpriteRenderer sr = PrefabFactory.AddVisual(go, PrefabFactory.Sprite("World/trap_0"), 2);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = Vector2.one;
            var trap = go.AddComponent<TimedSpikeTrap>();

            var so = new SerializedObject(trap);
            so.FindProperty("hitbox").objectReferenceValue = col;
            so.FindProperty("visual").objectReferenceValue = sr;
            SerializedProperty frames = so.FindProperty("frames");
            frames.arraySize = 4;
            for (int i = 0; i < 4; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = PrefabFactory.Sprite("World/trap_" + i);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabFactory.Save(go, "SpikeTrap");
        }

        private static void BuildCrumble()
        {
            var go = new GameObject("CrumblingPlatform") { layer = LayerMask.NameToLayer(Layers.Solid) };
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3f, 0.4f);
            col.offset = new Vector2(0f, 0.05f);
            SpriteRenderer sr = PrefabFactory.AddVisual(go, PrefabFactory.Sprite("World2/crumble"), 1);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(3f, 0.5f);
            var platform = go.AddComponent<CrumblingPlatform>();
            var so = new SerializedObject(platform);
            so.FindProperty("body").objectReferenceValue = col;
            so.FindProperty("sprite").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabFactory.Save(go, "CrumblingPlatform");
        }

        private static void BuildBamboo()
        {
            var go = new GameObject("Bamboo");
            PrefabFactory.AddVisual(go, PrefabFactory.Sprite("World2/bamboo"), -5).transform.localPosition = new Vector3(0f, 2f, 0f);
            PrefabFactory.Save(go, "Bamboo");
        }

        // ---- meta lines -------------------------------------------------------------------------

        private static bool HandleMeta(string kind, string[] args, string rest, Transform parent)
        {
            switch (kind)
            {
                case "saw": // saw X Y DX DY SPEED [DELAY]   (X,Y = blade centre, X + 0.5 like crow)
                {
                    GameObject s = LevelBuilder.Spawn("Saw", new Vector3(F(args[0]) + 0.5f, F(args[1])), parent);
                    var saw = s.GetComponent<Saw>();
                    saw.points = new[] { Vector2.zero, new Vector2(F(args[2]), F(args[3])) };
                    saw.speed = F(args[4]);
                    saw.startDelay = args.Length > 5 ? F(args[5]) : 0f;
                    return true;
                }
                case "trap": // trap X Y PERIOD [OFFSET] [W]   (X = left tile, Y = floor height)
                {
                    float w = args.Length > 4 ? F(args[4]) : 1f;
                    GameObject t = LevelBuilder.Spawn("SpikeTrap", new Vector3(F(args[0]) + w * 0.5f, F(args[1])), parent);
                    var trap = t.GetComponent<TimedSpikeTrap>();
                    trap.period = F(args[2]);
                    trap.offset = args.Length > 3 ? F(args[3]) : 0f;
                    t.GetComponent<BoxCollider2D>().size = new Vector2(w - 0.1f, 0.55f);
                    t.GetComponentInChildren<SpriteRenderer>().size = new Vector2(w, 1f);
                    return true;
                }
                case "crumble": // crumble X Y W   (X = left tile, Y = top surface)
                {
                    float w = F(args[2]);
                    GameObject c = LevelBuilder.Spawn("CrumblingPlatform", new Vector3(F(args[0]) + w * 0.5f, F(args[1]) - 0.25f), parent);
                    c.GetComponent<BoxCollider2D>().size = new Vector2(w, 0.4f);
                    c.GetComponentInChildren<SpriteRenderer>().size = new Vector2(w, 0.5f);
                    return true;
                }
                case "bamboo": // bamboo X Y   (decoration standing on height Y)
                    LevelBuilder.Spawn("Bamboo", new Vector3(F(args[0]) + 0.5f, F(args[1])), parent);
                    return true;
            }
            return false;
        }

        private static float F(string s) => LevelBuilder.F(s);
    }
}
