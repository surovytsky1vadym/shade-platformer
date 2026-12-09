using System.IO;
using Shade.CameraSystem;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shade.EditorTools
{
    /// <summary>Command-line entry points: Unity -batchmode -executeMethod Shade.EditorTools.BatchTools.X</summary>
    public static class BatchTools
    {
        [MenuItem("Shade/Build Everything")]
        public static void BuildEverything()
        {
            ProjectSetup.Run();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            UiThemeBuilder.Build();
            AnimatorBuilder.BuildAll(); // clips/controllers first: prefab hooks reference them
            PrefabFactory.BuildAll();
            LevelBuilder.BuildAllLevels();
            AssetDatabase.SaveAssets();
        }

        public static void BuildMac()
        {
            BuildEverything();
            string path = "Builds/macOS/Shade.app";
            var options = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Shade] Build result: {report.summary.result}, size {report.summary.totalSize / (1024 * 1024)} MB, errors {report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Renders overview screenshots of every level (for reviewing layouts without playing).</summary>
        public static void Screenshots()
        {
            Directory.CreateDirectory("Screenshots");
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.path.Contains("Level")) continue;
                EditorSceneManager.OpenScene(s.path);
                Camera cam = Camera.main;
                var follow = cam.GetComponent<CameraFollow>();
                Rect b = follow.bounds;
                string name = Path.GetFileNameWithoutExtension(s.path);

                // Overview strip: tiles of the whole level with a wider camera.
                cam.orthographicSize = b.height * 0.5f;
                int shots = Mathf.CeilToInt(b.width / (b.height * 16f / 9f));
                for (int i = 0; i < shots; i++)
                {
                    float x = b.xMin + (i + 0.5f) * (b.width / shots);
                    cam.transform.position = new Vector3(x, b.center.y, -10f);
                    Capture(cam, $"Screenshots/{name}_overview_{i}.png", 1600, 900);
                }

                // Gameplay-size shot at the spawn.
                cam.orthographicSize = 7f;
                var player = GameObject.Find("Player");
                if (player != null)
                {
                    cam.transform.position = player.transform.position + new Vector3(4f, 1.5f, -10f);
                    Capture(cam, $"Screenshots/{name}_start.png", 1600, 900);
                }
            }
            Debug.Log("[Shade] Screenshots saved.");
        }

        public static void Capture(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
