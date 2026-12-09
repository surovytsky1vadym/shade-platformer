using System.Collections;
using NUnit.Framework;
using Shade.Flow;
using Shade.Level;
using Shade.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>Smoke test of the real scenes: level loads, deaths are counted, pause works, the gate leads to the next scene.</summary>
    public class FlowTests
    {
        private static IEnumerator Seconds(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Level2_LoadsCountsDeathsPausesAndGateLoadsEndScene()
        {
            if (LevelCatalog.IndexOf("Level2") < 0 || LevelCatalog.IndexOf(LevelCatalog.EndScene) < 0)
                Assert.Ignore("Scenes are not in Build Settings: run Shade > Build Everything first.");

            GameSession.Instance.ResetRun();
            yield return SceneManager.LoadSceneAsync("Level2");
            yield return Seconds(0.5f);

            var flow = Object.FindFirstObjectByType<LevelFlow>();
            Assert.That(flow, Is.Not.Null, "level has a LevelFlow");
            Assert.That(PlayerController.Active, Is.Not.Null);
            Assert.That(GameSession.Instance.LevelNumber, Is.EqualTo(2));
            Assert.That(GameSession.Instance.TimerRunning);

            RespawnSystem.Instance.RespawnPlayer();
            Assert.That(GameSession.Instance.Deaths, Is.EqualTo(1));
            Assert.That(GameSession.Instance.LevelDeaths, Is.EqualTo(1));

            flow.Pause();
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            flow.Resume();
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            var goal = Object.FindFirstObjectByType<LevelGoal>();
            PlayerController.Active.Teleport(goal.transform.position + Vector3.up * 0.5f);
            yield return Seconds(0.4f);
            Assert.That(goal.IsReached, "gate reached");
            Assert.That(PlayerController.Active.InputEnabled, Is.False, "input frozen");
            yield return Seconds(2.5f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(LevelCatalog.EndScene));
            Assert.That(Object.FindFirstObjectByType<EndScreen>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Death_ShowsScreen_RetryRespawnsWithFullHearts_CountsOnce()
        {
            if (LevelCatalog.IndexOf("Level1") < 0) Assert.Ignore("Scenes are not in Build Settings: run Shade > Build Everything first.");

            GameSession.Instance.ResetRun();
            yield return SceneManager.LoadSceneAsync("Level1");
            yield return Seconds(0.5f);

            var flow = Object.FindFirstObjectByType<LevelFlow>();
            RespawnSystem respawn = RespawnSystem.Instance;
            PlayerController player = PlayerController.Active;
            Assert.That(respawn.deathScreenEnabled, "real scenes ask for the death screen");

            Vector2 checkpoint = respawn.RespawnPoint;
            var goal = Object.FindFirstObjectByType<LevelGoal>();
            player.Teleport(goal.transform.position + Vector3.up * 3f + Vector3.left * 6f);
            player.InputEnabled = false;
            yield return Seconds(0.3f);
            player.Health.TakeDamage(1, Vector2.zero);
            player.Die();
            yield return Seconds(player.Config.deathDuration + 0.5f);

            Assert.That(flow.IsDeathScreenOpen, "death screen shown after the death animation");
            Assert.That(respawn.AwaitingConfirmation);
            Assert.That(player.IsDead, "player stays dead until a choice is made");
            Assert.That(GameSession.Instance.Deaths, Is.EqualTo(0), "not counted before the retry");
            flow.Pause();
            Assert.That(flow.IsPaused, Is.False, "pause cannot open over the death screen");
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            flow.Retry();
            Assert.That(flow.IsDeathScreenOpen, Is.False);
            Assert.That(player.IsDead, Is.False);
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "full hearts");
            Assert.That(Vector2.Distance(player.transform.position, checkpoint), Is.LessThan(0.5f), "back at the checkpoint");
            Assert.That(GameSession.Instance.Deaths, Is.EqualTo(1));
            Assert.That(respawn.Deaths, Is.EqualTo(1));

            flow.Retry(); // a second confirm does nothing
            Assert.That(GameSession.Instance.Deaths, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TitleScene_Loads()
        {
            if (LevelCatalog.IndexOf(LevelCatalog.TitleScene) < 0) Assert.Ignore("Title scene is not in Build Settings.");
            yield return SceneManager.LoadSceneAsync(LevelCatalog.TitleScene);
            yield return Seconds(0.3f);
            Assert.That(Object.FindFirstObjectByType<TitleScreen>(), Is.Not.Null);
        }
    }
}
