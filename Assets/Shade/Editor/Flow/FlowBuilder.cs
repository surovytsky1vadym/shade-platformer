using System.Collections.Generic;
using Shade.Flow;
using Shade.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>
    /// Builds the Title and End scenes and adds the game-loop object (<see cref="LevelFlow"/>) to every level.
    /// Registered through the LevelBuilder / PrefabFactory extension points, so no existing editor code changes.
    /// </summary>
    [InitializeOnLoad]
    public static class FlowBuilder
    {
        /// <summary>Level name -> title shown on the intro card. Unlisted levels use their file name.</summary>
        private static readonly Dictionary<string, string> LevelTitles = new Dictionary<string, string>
        {
            { "level1", "Контроль" },
            { "level2", "Бамбукова гонитва" },
        };

        static FlowBuilder()
        {
            if (!LevelBuilder.ExtraScenesBefore.Contains(LevelCatalog.TitleScene)) LevelBuilder.ExtraScenesBefore.Add(LevelCatalog.TitleScene);
            if (!LevelBuilder.ExtraScenesAfter.Contains(LevelCatalog.EndScene)) LevelBuilder.ExtraScenesAfter.Add(LevelCatalog.EndScene);
            LevelBuilder.SceneHooks.Add(AddFlowToLevel);
            PrefabFactory.ExtraBuilders.Add(BuildMenuScenes);
        }

        private static void AddFlowToLevel(string levelName, LevelBuilder.LevelData data, Transform root)
        {
            var go = new GameObject("LevelFlow");
            var flow = go.AddComponent<LevelFlow>();
            flow.levelTitle = LevelTitles.TryGetValue(levelName, out string title) ? title : levelName;
        }

        [MenuItem("Shade/Build Menu Scenes")]
        public static void BuildMenuScenes()
        {
            BuildScene(LevelCatalog.TitleScene, false);
            BuildScene(LevelCatalog.EndScene, true);
            Debug.Log("[Shade] Title and End scenes built.");
        }

        private static void BuildScene(string name, bool ending)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.1f);
            camGo.transform.position = new Vector3(0f, 5f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraDrift>();

            var sky = new GameObject("Sky");
            sky.transform.SetParent(camGo.transform, false);
            sky.transform.localPosition = new Vector3(0f, 0f, 20f);
            sky.transform.localScale = Vector3.one * 3.2f;
            var sr = sky.AddComponent<SpriteRenderer>();
            sr.sprite = PrefabFactory.Sprite("Background/sky");
            sr.sortingOrder = -100;

            BuildParallax();
            BuildStage(ending);

            var logic = new GameObject(ending ? "EndScreen" : "TitleScreen");
            if (ending) logic.AddComponent<EndScreen>(); else logic.AddComponent<TitleScreen>();

            EditorSceneManager.SaveScene(scene, LevelBuilder.SceneDir + name + ".unity");
        }

        private static void BuildParallax()
        {
            (string sprite, float fx, float y, float scale, int order, Color fill)[] layers =
            {
                ("mountains", 0.85f, 1.5f, 2.2f, -90, new Color32(40, 26, 60, 255)),
                ("hills", 0.65f, 0.5f, 1.8f, -80, new Color32(24, 16, 38, 255)),
                ("forest", 0.4f, -0.5f, 1.6f, -70, new Color32(14, 10, 24, 255)),
            };
            foreach (var l in layers)
            {
                var go = new GameObject("Parallax_" + l.sprite);
                go.transform.position = new Vector3(0f, l.y, 10f);
                go.transform.localScale = Vector3.one * l.scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PrefabFactory.Sprite("Background/" + l.sprite);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(120f / l.scale, sr.sprite.bounds.size.y);
                sr.sortingOrder = l.order;
                var par = go.AddComponent<ParallaxLayer>();
                par.factorX = l.fx;
                par.factorY = 0.8f;

                var fill = new GameObject("Fill");
                fill.transform.SetParent(go.transform, false);
                var fsr = fill.AddComponent<SpriteRenderer>();
                fsr.sprite = PrefabFactory.Sprite("FX/pixel");
                fsr.color = l.fill;
                fsr.sortingOrder = l.order;
                fill.transform.localScale = new Vector3(120f / l.scale * 8f, 30f * 8f, 1f);
                fill.transform.localPosition = new Vector3(0f, -15f, 0f);
            }
        }

        /// <summary>Ground strip with the ninja and a torii: facing the gate on the title, standing before it at the end.</summary>
        private static void BuildStage(bool ending)
        {
            var stage = new GameObject("Stage").transform;
            for (int x = -16; x <= 16; x++)
            {
                for (int y = 0; y >= -2; y--)
                {
                    var t = new GameObject($"T{x}_{y}");
                    t.transform.SetParent(stage, false);
                    t.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = PrefabFactory.Sprite(y == 0 ? "World/tile_top_" + (Mathf.Abs(x) % 3) : "World/tile_inner_" + (Mathf.Abs(x) % 3));
                    sr.sortingOrder = 0;
                }
            }
            Sprite player = PrefabFactory.Sprite("Characters/Player/idle_0");
            var p = new GameObject("Ninja");
            p.transform.SetParent(stage, false);
            p.transform.position = new Vector3(ending ? 5f : -7f, 1f, 0f);
            var psr = p.AddComponent<SpriteRenderer>();
            psr.sprite = player;
            psr.sortingOrder = 10;

            var gate = new GameObject("Torii");
            gate.transform.SetParent(stage, false);
            gate.transform.position = new Vector3(ending ? 8f : 9f, 1f, 0f);
            var gsr = gate.AddComponent<SpriteRenderer>();
            gsr.sprite = PrefabFactory.Sprite("World/torii");
            gsr.sortingOrder = -3;

            foreach (float x in new[] { -12f, -3f, 13f })
            {
                var l = new GameObject("Lantern");
                l.transform.SetParent(stage, false);
                l.transform.position = new Vector3(x, 1f, 0f);
                var lsr = l.AddComponent<SpriteRenderer>();
                lsr.sprite = PrefabFactory.Sprite("World/lantern_0");
                lsr.sortingOrder = -2;
            }
        }
    }
}
