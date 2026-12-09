using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Shade.CameraSystem;
using Shade.Core;
using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Builds a playable scene from an ASCII level file (see Tools/build_levels.py for the format).
    /// Level designers edit the text file and re-run Shade ▸ Build Levels; nothing in code changes.
    /// </summary>
    public static class LevelBuilder
    {
        public const string LevelDir = "Assets/Shade/Levels/";
        public const string SceneDir = "Assets/Shade/Scenes/";

        /// <summary>Hook for later systems (hazards, flow, presentation) to add objects per meta line.</summary>
        public delegate bool MetaHandler(string kind, string[] args, string rest, Transform root);
        public static readonly List<MetaHandler> MetaHandlers = new List<MetaHandler>();

        /// <summary>Hook for per-scene additions after the level is built.</summary>
        public delegate void SceneHook(string levelName, LevelData data, Transform root);
        public static readonly List<SceneHook> SceneHooks = new List<SceneHook>();

        public class LevelData
        {
            public string[] Rows;
            public List<string> Meta = new List<string>();
            public int Width => Rows.Max(r => r.Length);
            public int Height => Rows.Length;

            public char At(int x, int y)
            {
                if (y < 0 || y >= Height) return '.';
                string row = Rows[Height - 1 - y];
                return x >= 0 && x < row.Length ? row[x] : '.';
            }

            public bool Solid(int x, int y) => At(x, y) == '#';
        }

        public static LevelData Parse(string path)
        {
            var lines = File.ReadAllLines(path);
            int sep = System.Array.IndexOf(lines, "---");
            var data = new LevelData { Rows = (sep >= 0 ? lines.Take(sep) : lines).Where(l => l.Length > 0).ToArray() };
            if (sep >= 0) data.Meta.AddRange(lines.Skip(sep + 1).Where(l => !string.IsNullOrWhiteSpace(l)));
            return data;
        }

        public static string[] LevelNames() =>
            Directory.GetFiles(LevelDir, "level*.txt").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();

        [MenuItem("Shade/Build Levels")]
        public static void BuildAllLevels()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string name in ExtraScenesBefore) scenes.Add(new EditorBuildSettingsScene(SceneDir + name + ".unity", true));
            foreach (string name in LevelNames())
            {
                string scenePath = Build(name);
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }
            foreach (string name in ExtraScenesAfter) scenes.Add(new EditorBuildSettingsScene(SceneDir + name + ".unity", true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Shade] Levels built: " + string.Join(", ", scenes.Select(s => s.path)));
        }

        /// <summary>Scenes (menu, ending) registered by later systems.</summary>
        public static readonly List<string> ExtraScenesBefore = new List<string>();
        public static readonly List<string> ExtraScenesAfter = new List<string>();

        public static string Build(string levelName)
        {
            LevelData data = Parse(LevelDir + levelName + ".txt");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Level").transform;

            BuildCamera(data);
            BuildBackground(data);
            BuildSolids(data, root);
            Vector2 spawn = BuildGridObjects(data, root);
            BuildMeta(data, root);

            var respawn = new GameObject("RespawnSystem").AddComponent<RespawnSystem>();
            respawn.transform.position = spawn;
            respawn.killY = -4f;
            respawn.deathScreenEnabled = true;

            new GameObject("MovementDebugOverlay").AddComponent<MovementDebugOverlay>();

            foreach (SceneHook hook in SceneHooks) hook(levelName, data, root);

            string path = SceneDir + char.ToUpper(levelName[0]) + levelName.Substring(1) + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ---- camera & background ---------------------------------------------------------------

        private static void BuildCamera(LevelData data)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            follow.useBounds = true;
            follow.bounds = new Rect(0f, -3f, data.Width, data.Height + 3f);

            // Sky is glued to the camera.
            var sky = new GameObject("Sky");
            sky.transform.SetParent(camGo.transform, false);
            sky.transform.localPosition = new Vector3(0f, 0f, 20f);
            sky.transform.localScale = Vector3.one * 3.2f;
            var sr = sky.AddComponent<SpriteRenderer>();
            sr.sprite = PrefabFactory.Sprite("Background/sky");
            sr.sortingOrder = -100;
        }

        private static void BuildBackground(LevelData data)
        {
            var bg = new GameObject("Background").transform;
            (string sprite, float fx, float fy, float y, float scale, int order, Color fill)[] layers =
            {
                ("mountains", 0.85f, 0.9f, 1.5f, 2.2f, -90, new Color32(40, 26, 60, 255)),
                ("hills", 0.65f, 0.8f, 0.5f, 1.8f, -80, new Color32(24, 16, 38, 255)),
                ("forest", 0.4f, 0.6f, -0.5f, 1.6f, -70, new Color32(14, 10, 24, 255)),
            };
            foreach (var l in layers)
            {
                var go = new GameObject("Parallax_" + l.sprite);
                go.transform.SetParent(bg, false);
                go.transform.position = new Vector3(data.Width * 0.5f, l.y, 10f);
                go.transform.localScale = Vector3.one * l.scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PrefabFactory.Sprite("Background/" + l.sprite);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2((data.Width + 80f) / l.scale, sr.sprite.bounds.size.y);
                sr.sortingOrder = l.order;
                var par = go.AddComponent<ParallaxLayer>();
                par.factorX = l.fx;
                par.factorY = l.fy;

                // Solid fill below the ridge so no sky shows underneath.
                var fill = new GameObject("Fill");
                fill.transform.SetParent(go.transform, false);
                var fsr = fill.AddComponent<SpriteRenderer>();
                fsr.sprite = PrefabFactory.Sprite("FX/pixel");
                fsr.color = l.fill;
                fsr.sortingOrder = l.order;
                fill.transform.localScale = new Vector3((data.Width + 80f) / l.scale * 8f, 30f * 8f, 1f);
                fill.transform.localPosition = new Vector3(0f, -15f, 0f);
            }
        }

        // ---- tiles -------------------------------------------------------------------------------

        private static void BuildSolids(LevelData data, Transform root)
        {
            var solid = new GameObject("Solid") { layer = LayerMask.NameToLayer(Layers.Solid) };
            solid.transform.SetParent(root, false);
            var rb = solid.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var composite = solid.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.sharedMaterial = PrefabFactory.NoFriction();

            var tiles = new GameObject("Tiles").transform;
            tiles.SetParent(root, false);
            var rnd = new System.Random(42);

            for (int y = 0; y < data.Height; y++)
            {
                int runStart = -1;
                for (int x = 0; x <= data.Width; x++)
                {
                    bool s = x < data.Width && data.Solid(x, y);
                    if (s && runStart < 0) runStart = x;
                    if (!s && runStart >= 0)
                    {
                        var box = solid.AddComponent<BoxCollider2D>();
                        box.size = new Vector2(x - runStart, 1f);
                        box.offset = new Vector2(runStart + (x - runStart) * 0.5f, y + 0.5f);
                        box.compositeOperation = Collider2D.CompositeOperation.Merge;
                        runStart = -1;
                    }

                    if (!s) continue;
                    bool top = !data.Solid(x, y + 1);
                    // Only draw tiles that are visible (an edge or within 3 tiles of air) to keep the scene light.
                    if (!top && IsDeepInside(data, x, y)) continue;
                    var t = new GameObject($"T{x}_{y}");
                    t.transform.SetParent(tiles, false);
                    t.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = PrefabFactory.Sprite($"World/tile_{(top ? "top" : "inner")}_{rnd.Next(3)}");
                    sr.sortingOrder = 0;
                    if (top && rnd.NextDouble() < 0.45)
                    {
                        var g = new GameObject("Grass");
                        g.transform.SetParent(t.transform, false);
                        g.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                        var gsr = g.AddComponent<SpriteRenderer>();
                        gsr.sprite = PrefabFactory.Sprite("World/grass");
                        gsr.flipX = rnd.NextDouble() < 0.5;
                        gsr.sortingOrder = 1;
                    }
                }
            }

            BuildInteriorBacking(data, root);
        }

        private static bool IsDeepInside(LevelData data, int x, int y)
        {
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (!data.Solid(x + dx, y + dy) && y + dy >= 0)
                    return false;
            return true;
        }

        /// <summary>One dark quad per horizontal run of hidden interior tiles.</summary>
        private static void BuildInteriorBacking(LevelData data, Transform root)
        {
            var parent = new GameObject("InteriorFill").transform;
            parent.SetParent(root, false);
            Sprite px = PrefabFactory.Sprite("FX/pixel");
            for (int y = 0; y < data.Height; y++)
            {
                int start = -1;
                for (int x = 0; x <= data.Width; x++)
                {
                    bool deep = x < data.Width && data.Solid(x, y) && data.Solid(x, y + 1) && IsDeepInside(data, x, y);
                    if (deep && start < 0) start = x;
                    if (!deep && start >= 0)
                    {
                        var q = new GameObject("Fill");
                        q.transform.SetParent(parent, false);
                        q.transform.position = new Vector3(start + (x - start) * 0.5f, y + 0.5f, 0f);
                        q.transform.localScale = new Vector3((x - start) * 8f, 8f, 1f); // pixel sprite is 4px @32ppu = 0.125u
                        var sr = q.AddComponent<SpriteRenderer>();
                        sr.sprite = px;
                        sr.color = new Color32(12, 11, 20, 255);
                        sr.sortingOrder = 0;
                        start = -1;
                    }
                }
            }
        }

        // ---- grid objects ------------------------------------------------------------------------

        private static Vector2 BuildGridObjects(LevelData data, Transform root)
        {
            Vector2 spawn = new Vector2(2f, 4f);
            var parent = new GameObject("Objects").transform;
            parent.SetParent(root, false);
            var hazards = new GameObject("Spikes") { layer = LayerMask.NameToLayer(Layers.Hazard) }.transform;
            hazards.SetParent(root, false);

            for (int y = 0; y < data.Height; y++)
            for (int x = 0; x < data.Width; x++)
            {
                char c = data.At(x, y);
                var pos = new Vector3(x + 0.5f, y, 0f);
                switch (c)
                {
                    case 'P':
                        spawn = pos;
                        Spawn("Player", pos, null);
                        break;
                    case 'K': Spawn("Checkpoint", pos, parent); break;
                    case 'G': Spawn("Goal", pos, parent); break;
                    case 'E': Spawn("Ashigaru", pos, parent); break;
                    case 'B': Spawn("Boar", pos, parent); break;
                    case 'T': Spawn("Toad", pos, parent); break;
                    case '^':
                    {
                        var s = new GameObject($"Spike{x}_{y}") { layer = LayerMask.NameToLayer(Layers.Hazard) };
                        s.transform.SetParent(hazards, false);
                        s.transform.position = pos;
                        var sr = s.AddComponent<SpriteRenderer>();
                        sr.sprite = PrefabFactory.Sprite("World/spikes");
                        sr.sortingOrder = 2;
                        var bc = s.AddComponent<BoxCollider2D>();
                        bc.isTrigger = true;
                        bc.size = new Vector2(0.9f, 0.4f);
                        bc.offset = new Vector2(0f, 0.2f);
                        break;
                    }
                }
            }
            return spawn;
        }

        public static GameObject Spawn(string prefab, Vector3 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load(prefab));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        // ---- meta lines ---------------------------------------------------------------------------

        private static void BuildMeta(LevelData data, Transform root)
        {
            var parent = new GameObject("Meta").transform;
            parent.SetParent(root, false);
            foreach (string line in data.Meta)
            {
                string[] parts = line.Split(' ');
                string kind = parts[0];
                string[] args = parts.Skip(1).ToArray();
                string rest = string.Join(" ", parts.Skip(3));
                if (MetaHandlers.Any(h => h(kind, args, rest, parent))) continue;

                switch (kind)
                {
                    case "sign":
                    {
                        GameObject s = Spawn("Sign", new Vector3(F(args[0]) + 0.5f, F(args[1])), parent);
                        s.GetComponentInChildren<TextMesh>().text = Wrap(rest, 34);
                        break;
                    }
                    case "platform":
                    {
                        GameObject p = Spawn("MovingPlatform", new Vector3(F(args[0]) + F(args[2]) * 0.5f, F(args[1]) - 0.25f), parent);
                        float w = F(args[2]);
                        p.GetComponent<BoxCollider2D>().size = new Vector2(w, 0.4f);
                        p.GetComponentInChildren<SpriteRenderer>().size = new Vector2(w, 0.5f);
                        var mover = p.GetComponent<MovingPlatform>();
                        mover.points = new[] { Vector2.zero, new Vector2(F(args[3]), F(args[4])) };
                        mover.speed = F(args[5]);
                        mover.startDelay = args.Length > 6 ? F(args[6]) : 0f;
                        break;
                    }
                    case "crow":
                    {
                        GameObject c = Spawn("Crow", new Vector3(F(args[0]) + 0.5f, F(args[1])), parent);
                        c.GetComponent<FlyerEnemy>().route = new[]
                        {
                            new Vector2(F(args[2]), F(args[3])), new Vector2(F(args[4]), F(args[5]))
                        };
                        break;
                    }
                    case "lantern":
                        Spawn("PaperLantern", new Vector3(F(args[0]) + 0.5f, F(args[1]) + 1f), parent);
                        break;
                    default:
                        Debug.LogWarning($"[Shade] Unknown level meta '{kind}' — skipped.");
                        break;
                }
            }
        }

        public static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>Sign text: '|' forces a line break (phrase boundaries); longer lines are word-wrapped at <paramref name="width"/>.</summary>
        private static string Wrap(string text, int width)
        {
            if (text.Contains("|"))
                return string.Join("\n", text.Split('|').Select(part => Wrap(part.Trim(), width)));
            var words = text.Split(' ');
            var lines = new List<string>();
            string current = "";
            foreach (string w in words)
            {
                if (current.Length + w.Length + 1 > width && current.Length > 0)
                {
                    lines.Add(current);
                    current = w;
                }
                else current = current.Length == 0 ? w : current + " " + w;
            }
            if (current.Length > 0) lines.Add(current);
            return string.Join("\n", lines);
        }
    }
}
