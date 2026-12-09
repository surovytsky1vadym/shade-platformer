using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shade.Core
{
    /// <summary>
    /// Build verification: run the player with <c>-shade-smoketest &lt;dir&gt;</c> and it opens every scene,
    /// lets it run for a moment, saves a screenshot and a log of errors/exceptions, then quits.
    /// Does nothing in normal play.
    /// </summary>
    public class BuildSmokeTest : MonoBehaviour
    {
        private string _dir;
        private int _errors;
        private StreamWriter _log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-shade-smoketest");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("BuildSmokeTest");
            DontDestroyOnLoad(go);
            go.AddComponent<BuildSmokeTest>()._dir = args[i + 1];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            _log = new StreamWriter(Path.Combine(_dir, "smoketest.log")) { AutoFlush = true };
            Application.logMessageReceived += OnLog;

            for (int s = 0; s < SceneManager.sceneCountInBuildSettings; s++)
            {
                SceneManager.LoadScene(s);
                yield return new WaitForSecondsRealtime(1.2f); // level title card is fully visible here
                string name = SceneManager.GetActiveScene().name;
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{s}_{name}_card.png"));
                yield return new WaitForSecondsRealtime(1.8f);
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{s}_{name}.png"));
                var flow = FindFirstObjectByType<Shade.Flow.LevelFlow>();
                if (flow != null && s == 1) // also check the pause menu once
                {
                    yield return new WaitForSecondsRealtime(0.5f);
                    flow.Pause();
                    yield return new WaitForSecondsRealtime(0.4f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{s}_{name}_pause.png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                    flow.Resume();
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (Shade.Player.PlayerController.Active != null) Shade.Player.PlayerController.Active.Die(); // death screen after the death animation
                    yield return new WaitForSecondsRealtime(2.0f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{s}_{name}_death.png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                    flow.Retry();
                }
                yield return new WaitForSecondsRealtime(0.5f);
                _log.WriteLine($"scene {s} {name} ok");
            }

            Application.logMessageReceived -= OnLog;
            _log.WriteLine($"errors {_errors}");
            _log.Close();
            Application.Quit();
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
                _log.WriteLine($"{type}: {message}\n{stack}");
            }
        }
    }
}
