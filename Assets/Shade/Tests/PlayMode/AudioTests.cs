using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Shade.Audio;
using Shade.Enemies;
using Shade.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>Audio reacts to gameplay events only: gameplay objects are built without any audio dependency.</summary>
    public class AudioTests
    {
        private TestWorld _w;
        private readonly List<SoundId> _requests = new List<SoundId>();

        private void Record(SoundId id, Vector3 _) => _requests.Add(id);

        [SetUp]
        public void SetUp()
        {
            _w = new TestWorld();
            _requests.Clear();
            AudioService.PlayRequested += Record;
        }

        [TearDown]
        public void TearDown()
        {
            AudioService.PlayRequested -= Record;
            _w.Dispose();
        }

        private static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator Jump_And_DoubleJump_RequestSounds()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var (p, input) = _w.Player(new Vector2(0f, 0.05f));
            p.gameObject.AddComponent<PlayerAudio>();
            yield return Seconds(0.3f);

            input.PressJump();
            yield return Seconds(0.15f);
            Assert.Contains(SoundId.Jump, _requests, "ground jump asks for the jump sound");

            input.ReleaseJump();
            yield return Seconds(0.05f);
            input.PressJump();
            yield return Seconds(0.1f);
            Assert.Contains(SoundId.DoubleJump, _requests, "air jump asks for the double jump sound");
        }

        [UnityTest]
        public IEnumerator EnemyHurt_RequestsHitSound()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var cfg = ScriptableObject.CreateInstance<EnemyConfig>();
            cfg.patrolSpeed = 0f;
            var enemy = _w.Enemy<PatrolEnemy>(new Vector2(3f, 0.05f), new Vector2(0.7f, 1.3f), cfg);
            enemy.gameObject.AddComponent<EnemyAudio>();
            yield return Seconds(0.2f);
            enemy.Hurt(Vector2.right);
            yield return Seconds(0.1f);
            Assert.Contains(SoundId.EnemyHit, _requests);
        }

        private (PlayerController, ScriptedInput, PlayerCombat) CombatPlayer()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var (p, input) = _w.Player(new Vector2(0f, 0.05f));
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            p.gameObject.AddComponent<PlayerAudio>();
            return (p, input, combat);
        }

        [UnityTest]
        public IEnumerator LostHeart_RequestsHeartLost_ButDeathDoesNot()
        {
            var (p, _, _) = CombatPlayer();
            yield return Seconds(0.3f);
            p.TryHurt(new Vector2(-1f, 0.5f));
            yield return Seconds(0.1f);
            Assert.Contains(SoundId.HeartLost, _requests, "a lost heart asks for the heart sound");

            _requests.Clear();
            yield return Seconds(p.Config.hurtDuration + p.Config.invulnerabilityTime + 0.2f);
            p.Die();
            yield return Seconds(0.1f);
            Assert.Contains(SoundId.PlayerDeath, _requests);
            Assert.IsFalse(_requests.Contains(SoundId.HeartLost), "dying is not a lost heart");
        }

        [UnityTest]
        public IEnumerator Slash_RequestsKillAndBlockSounds()
        {
            var (p, input, combat) = CombatPlayer();
            var plain = ScriptableObject.CreateInstance<EnemyConfig>();
            plain.patrolSpeed = 0f;
            var armored = ScriptableObject.CreateInstance<EnemyConfig>();
            armored.patrolSpeed = 0f;
            armored.frontArmored = true;
            var weak = _w.Enemy<PatrolEnemy>(new Vector2(0.9f, 0f), new Vector2(0.7f, 1.3f), plain);
            yield return Seconds(0.3f);

            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            LogAssert.Expect(LogType.Log, "[Action] Katana Slash");
            combat.OnActionEvent("Katana Slash");
            Assert.Contains(SoundId.EnemyKill, _requests, "a kill asks for the kill sound");
            Assert.IsFalse(_requests.Contains(SoundId.Block));

            yield return Seconds(p.Config.attackDuration + 0.3f);
            _requests.Clear();
            var shield = _w.Enemy<PatrolEnemy>(new Vector2(p.transform.position.x + 0.9f, 0f), new Vector2(0.7f, 1.3f), armored);
            shield.SetFacing(-1); // faces the player: armored front
            yield return Seconds(0.1f);
            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            LogAssert.Expect(LogType.Log, "[Action] Katana Slash");
            combat.OnActionEvent("Katana Slash");
            Assert.Contains(SoundId.Block, _requests, "an armored block asks for the block sound");
            Assert.IsFalse(_requests.Contains(SoundId.EnemyKill));
        }

        [Test]
        public void SoundBank_EveryId_HasClips()
        {
            SoundBank bank = AudioService.Bank;
            Assert.IsNotNull(bank, "Resources/SoundBank exists");
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
            {
                if (id == SoundId.None) continue;
                SoundBank.Entry e = bank.Get(id);
                Assert.IsNotNull(e, id + " has a bank entry");
                Assert.That(e.clips.Length, Is.GreaterThan(0), id + " has clips");
            }
        }
    }
}
