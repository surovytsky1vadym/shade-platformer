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
