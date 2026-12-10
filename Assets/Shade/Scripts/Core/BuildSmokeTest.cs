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
            int c = System.Array.IndexOf(args, "-shade-combatcapture");
            if (c >= 0 && c + 1 < args.Length)
            {
                var cgo = new GameObject("CombatCapture");
                DontDestroyOnLoad(cgo);
                cgo.AddComponent<BuildSmokeTest>()._combatDir = args[c + 1];
                return;
            }
            int i = System.Array.IndexOf(args, "-shade-smoketest");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("BuildSmokeTest");
            DontDestroyOnLoad(go);
            go.AddComponent<BuildSmokeTest>()._dir = args[i + 1];
        }

        // ---- combat capture: scripted run/jump/dash through enemies in Level1, a screenshot every ~0.1 s ----
        private string _combatDir;

        private sealed class ScriptInput : Shade.Player.PlayerInputSource
        {
            public void Move(float x) => MoveX = x;
            public void Jump() { LastJumpPressTime = Time.time; JumpHeld = true; }
            public void ReleaseJump() => JumpHeld = false;
            public void Dash() => LastDashPressTime = Time.time;
            public void Action() => LastActionPressTime = Time.time;
        }

        private IEnumerator CombatCapture()
        {
            Directory.CreateDirectory(_combatDir);
            _log = new StreamWriter(Path.Combine(_combatDir, "capture.log")) { AutoFlush = true };
            Application.logMessageReceived += OnLog;
            int shot = 0;
            float nextShot = 0f;
            float end = Time.realtimeSinceStartup + 22f;
            int round = 0;
            while (Time.realtimeSinceStartup < end)
            {
                SceneManager.LoadScene(1);
                yield return new WaitForSecondsRealtime(0.5f);
                var player = Shade.Player.PlayerController.Active;
                if (player == null) { _log.WriteLine("no player"); break; }
                var kb = player.GetComponent<Shade.Player.PlayerInputSource>();
                var input = player.gameObject.AddComponent<ScriptInput>();
                typeof(Shade.Player.PlayerController).GetProperty("Input").SetValue(player, input);
                if (kb != null) kb.enabled = false;
                var enemies = new System.Collections.Generic.List<Shade.Enemies.BaseEnemy>(FindObjectsByType<Shade.Enemies.BaseEnemy>(FindObjectsSortMode.None));
                enemies.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
                foreach (var e in enemies)
                {
                    if (e == null || Time.realtimeSinceStartup > end) break;
                    bool fromFront = (round + enemies.IndexOf(e)) % 2 == 0;
                    Vector2 ep = e.transform.position;
                    float side = fromFront ? -1f : 1f; // from the left (running right), or from the right (running left)
                    player.Teleport(ep + new Vector2(side * 4f, 0.5f));
                    float runDir = -side;
                    float t = 0f;
                    bool dashed = false;
                    while (t < 2.2f && Time.realtimeSinceStartup < end)
                    {
                        float dist = (e.transform.position.x - player.transform.position.x) * runDir;
                        input.Move(runDir);
                        if (t > 0.9f && t < 1.0f) input.Jump(); else if (t >= 1.0f) input.ReleaseJump();
                        if (!dashed && dist < 2.2f) { input.Dash(); dashed = true; }
                        if (dashed && t > 1.7f && round % 2 == 1) input.Action();
                        t += Time.unscaledDeltaTime;
                        if (Time.realtimeSinceStartup >= nextShot)
                        {
                            nextShot = Time.realtimeSinceStartup + 0.1f;
                            ScreenCapture.CaptureScreenshot(Path.Combine(_combatDir, $"f{shot++:D4}.png"));
                        }
                        yield return null;
                    }
                    input.Move(0f);
                }
                round++;
            }
            _log.WriteLine($"frames {shot} errors {_errors}");
            Application.logMessageReceived -= OnLog;
            _log.Close();
            Application.Quit();
        }

        private IEnumerator Start()
        {
            if (_combatDir != null) { yield return CombatCapture(); yield break; }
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
