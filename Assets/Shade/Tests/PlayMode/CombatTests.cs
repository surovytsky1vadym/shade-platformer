using System.Collections;
using NUnit.Framework;
using Shade.Core;
using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>Hearts (Health component), contact damage, instant hazards and the one-hit / front-armor katana combat.</summary>
    public class CombatTests
    {
        private TestWorld _w;
        private GameObject _respawn;

        [SetUp] public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown()
        {
            _w.Dispose();
            if (_respawn != null) Object.Destroy(_respawn);
        }

        private static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return new WaitForFixedUpdate();
        }

        private (PlayerController, ScriptedInput) OnGround()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            return _w.Player(new Vector2(0f, 0.05f));
        }

        private static EnemyConfig Still(bool armored)
        {
            var c = ScriptableObject.CreateInstance<EnemyConfig>();
            c.patrolSpeed = 0f;
            c.frontArmored = armored;
            return c;
        }

        private PatrolEnemy EnemyAt(float x, int facing, bool armored)
        {
            var e = _w.Enemy<PatrolEnemy>(new Vector2(x, 0f), new Vector2(0.7f, 1.3f), Still(armored));
            e.SetFacing(facing);
            return e;
        }

        /// <summary>Starts a swing and delivers the animation event (one log per swing).</summary>
        private static IEnumerator Swing(PlayerController p, ScriptedInput input, PlayerCombat combat)
        {
            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);
            LogAssert.Expect(LogType.Log, "[Action] Katana Slash");
            combat.OnActionEvent("Katana Slash");
            combat.OnActionEvent("Katana Slash");
        }

        // ---- Health ---------------------------------------------------------------------------

        [Test]
        public void Health_RaisesEvents_AndNeverGoesBelowZeroOrAboveMax()
        {
            var go = new GameObject("H");
            var h = go.AddComponent<Health>();
            h.Init(3);
            int damaged = 0, died = 0, healed = 0;
            h.Damaged += (_, _) => damaged++;
            h.Died += _ => died++;
            h.Healed += _ => healed++;

            Assert.IsTrue(h.TakeDamage(1, Vector2.zero));
            Assert.AreEqual(2, h.Current);
            h.Heal(5);
            Assert.AreEqual(3, h.Current);
            Assert.IsTrue(h.Kill(Vector2.zero));
            Assert.AreEqual(0, h.Current);
            Assert.IsTrue(h.IsDead);
            Assert.IsFalse(h.TakeDamage(1, Vector2.zero), "dead stays dead");
            h.ResetFull();
            Assert.AreEqual(3, h.Current);
            Assert.AreEqual(2, damaged);
            Assert.AreEqual(1, died);
            Assert.AreEqual(2, healed);
            Object.Destroy(go);
        }

        // ---- Player hearts --------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Player_StartsWithThreeHearts_AndHurtRemovesOne()
        {
            var (p, _) = OnGround();
            yield return Seconds(0.3f);
            Assert.AreEqual(3, p.Health.Max);
            Assert.AreEqual(3, p.Health.Current);
            Assert.IsTrue(p.TryHurt(new Vector2(-1f, 0.5f)));
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(2, p.Health.Current);
            Assert.AreEqual("Hurt", p.StateName);
            Assert.IsFalse(p.IsDead);
        }

        [UnityTest]
        public IEnumerator EnemyContact_RemovesOneHeart()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            _w.Enemy<PatrolEnemy>(new Vector2(0f, 0.05f), new Vector2(0.7f, 1.3f), Still(false));
            var (p, _) = _w.Player(new Vector2(0f, 0.05f));
            p.gameObject.AddComponent<PlayerContactSensor>();
            p.gameObject.AddComponent<PlayerReactions>();
            yield return Seconds(0.2f);
            Assert.AreEqual(2, p.Health.Current, "exactly one heart per contact");
            Assert.IsTrue(p.IsInvulnerable);
        }

        [UnityTest]
        public IEnumerator ThreeHits_Die_AndRespawnWithFullHearts()
        {
            _respawn = new GameObject("Respawn");
            _respawn.transform.position = new Vector3(6f, 0.05f, 0f);
            _respawn.AddComponent<RespawnSystem>();
            var (p, _) = OnGround();
            yield return Seconds(0.3f);

            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(p.TryHurt(new Vector2(-1f, 0.5f)));
                Assert.AreEqual(3 - (i + 1), p.Health.Current);
                yield return Seconds(p.Config.hurtDuration + p.Config.invulnerabilityTime + 0.1f);
                Assert.IsFalse(p.IsInvulnerable);
            }

            Assert.IsTrue(p.TryHurt(new Vector2(-1f, 0.5f)), "third hit");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, p.Health.Current);
            Assert.IsTrue(p.IsDead);
            Assert.AreEqual("Death", p.StateName);

            yield return Seconds(p.Config.deathDuration + 0.5f);
            Assert.IsFalse(p.IsDead);
            Assert.AreEqual(3, p.Health.Current, "full hearts after the respawn");
            Assert.That(p.transform.position.x, Is.EqualTo(6f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator Hazard_KillsInstantlyWithFullHearts()
        {
            var (p, _) = OnGround();
            yield return Seconds(0.2f);
            Assert.AreEqual(3, p.Health.Current);
            p.Die();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, p.Health.Current);
            Assert.AreEqual("Death", p.StateName);
        }

        [UnityTest]
        public IEnumerator Respawn_RestoresFullHearts()
        {
            _respawn = new GameObject("Respawn");
            _respawn.transform.position = new Vector3(4f, 0.05f, 0f);
            _respawn.AddComponent<RespawnSystem>();
            var (p, _) = OnGround();
            yield return Seconds(0.2f);
            p.TryHurt(Vector2.zero);
            Assert.AreEqual(2, p.Health.Current);
            p.Teleport(new Vector2(0f, -30f)); // what the respawn system does after a pit or a death
            Assert.AreEqual(3, p.Health.Current);
        }

        // ---- Katana: one hit, front armor ----------------------------------------------------

        [UnityTest]
        public IEnumerator Slash_FromFront_IsBlockedByArmor_AndCostsAHeart()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            PatrolEnemy armored = EnemyAt(1.2f, -1, armored: true); // faces the player
            int blocked = 0, killed = 0;
            combat.SlashBlocked += _ => blocked++;
            combat.EnemyKilled += _ => killed++;
            yield return Seconds(0.3f);

            yield return Swing(p, input, combat);
            Assert.IsFalse(armored.IsDead, "frontal hit does not kill");
            Assert.AreNotEqual("Hurt", armored.StateName, "and does not even stun");
            Assert.AreEqual(armored.Health.Max, armored.Health.Current);
            Assert.AreEqual(1, blocked);
            Assert.AreEqual(0, killed);
            Assert.AreEqual(p.Health.Max - 1, p.Health.Current, "the armored front costs the player exactly one heart");
            Assert.AreEqual("Hurt", p.StateName);
            Assert.That(p.Body.linearVelocity.x, Is.LessThan(-1f), "player is knocked back, away from the enemy");
        }

        [UnityTest]
        public IEnumerator Slash_FromBehind_KillsArmoredEnemy()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            PatrolEnemy armored = EnemyAt(1.2f, 1, armored: true); // faces away from the player
            int killed = 0;
            combat.EnemyKilled += _ => killed++;
            yield return Seconds(0.3f);

            yield return Swing(p, input, combat);
            Assert.IsTrue(armored.IsDead);
            Assert.AreEqual("Death", armored.StateName);
            Assert.AreEqual(1, killed);
        }

        [UnityTest]
        public IEnumerator Slash_OnEnemyWithTwoColliders_BlocksOnlyOncePerSwing()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            PatrolEnemy armored = EnemyAt(1.2f, -1, armored: true);
            var second = armored.gameObject.AddComponent<BoxCollider2D>();
            second.size = new Vector2(0.5f, 0.5f);
            second.offset = new Vector2(0f, 0.6f);
            int blocked = 0;
            combat.SlashBlocked += _ => blocked++;
            yield return Seconds(0.3f);

            yield return Swing(p, input, combat);
            Assert.AreEqual(1, blocked);
        }

        [UnityTest]
        public IEnumerator Slash_Kills_NonArmoredEnemy_FromTheFront_InOneHit()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            PatrolEnemy plain = EnemyAt(1.2f, -1, armored: false);
            yield return Seconds(0.3f);

            yield return Swing(p, input, combat);
            Assert.IsTrue(plain.IsDead);
        }

        [UnityTest]
        public IEnumerator EachSwing_LogsExactlyOnce()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            yield return Seconds(0.3f);
            for (int i = 0; i < 2; i++)
            {
                yield return Swing(p, input, combat); // Swing expects exactly one log and fires the event twice
                yield return Seconds(p.Config.attackDuration + 0.2f);
            }
        }

        [UnityTest]
        public IEnumerator Slash_WorksInTheAir_AndKills()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            PatrolEnemy plain = EnemyAt(1.2f, 1, armored: false);
            yield return Seconds(0.3f);
            input.PressJump();
            yield return Seconds(0.2f);
            while (p.Body.linearVelocity.y > 0f || p.transform.position.y > 1.4f) yield return new WaitForFixedUpdate(); // on the way down, level with the enemy
            Assert.IsFalse(p.Sensor.Grounded);
            yield return Swing(p, input, combat);
            Assert.IsTrue(plain.IsDead, "air slash reaches the enemy");
        }

        // ---- Dash is the attack ----------------------------------------------------------------

        private (PlayerController, ScriptedInput, PlayerCombat) DashWorld()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            p.gameObject.AddComponent<PlayerContactSensor>();
            p.gameObject.AddComponent<PlayerReactions>();
            return (p, input, combat);
        }

        [UnityTest]
        public IEnumerator Dash_ThroughToad_KillsIt_WithoutContactDamage()
        {
            var (p, input, combat) = DashWorld();
            PatrolEnemy toad = EnemyAt(2.5f, -1, armored: false);
            int killed = 0;
            combat.EnemyKilled += _ => killed++;
            yield return Seconds(0.3f);

            input.PressDash();
            yield return Seconds(0.4f);
            Assert.IsTrue(toad.IsDead, "the dash slashes what it sweeps through");
            Assert.AreEqual(1, killed, "resolved once per dash");
            Assert.AreEqual(p.Health.Max, p.Health.Current, "no contact damage from a killed enemy");
            Assert.IsFalse(p.IsInvulnerable);
        }

        [UnityTest]
        public IEnumerator Dash_IntoArmoredFront_CostsExactlyOneHeart_EnemyAlive()
        {
            var (p, input, combat) = DashWorld();
            PatrolEnemy armored = EnemyAt(2.5f, -1, armored: true); // faces the player
            int blocked = 0, killed = 0;
            combat.SlashBlocked += _ => blocked++;
            combat.EnemyKilled += _ => killed++;
            yield return Seconds(0.3f);

            input.PressDash();
            yield return Seconds(0.2f);
            Assert.AreNotEqual("Dash", p.StateName, "the clang interrupts the dash");
            yield return Seconds(0.6f);
            Assert.IsFalse(armored.IsDead);
            Assert.AreEqual(armored.Health.Max, armored.Health.Current);
            Assert.AreEqual(1, blocked);
            Assert.AreEqual(0, killed);
            Assert.AreEqual(p.Health.Max - 1, p.Health.Current, "exactly one heart: block and contact are not counted twice");
        }

        [UnityTest]
        public IEnumerator Dash_IntoArmoredFront_OnLastHeart_Dies()
        {
            var (p, input, combat) = DashWorld();
            EnemyAt(2.5f, -1, armored: true);
            yield return Seconds(0.3f);
            p.Health.TakeDamage(2, Vector2.zero);
            yield return Seconds(p.Config.hurtDuration + p.Config.invulnerabilityTime + 0.1f);
            Assert.AreEqual(1, p.Health.Current);

            input.PressDash();
            yield return Seconds(0.3f);
            Assert.IsTrue(p.IsDead);
            Assert.AreEqual("Death", p.StateName);
        }

        [UnityTest]
        public IEnumerator Dash_IntoArmoredBack_KillsIt()
        {
            var (p, input, combat) = DashWorld();
            PatrolEnemy armored = EnemyAt(2.5f, 1, armored: true); // faces away from the player
            yield return Seconds(0.3f);

            input.PressDash();
            yield return Seconds(0.4f);
            Assert.IsTrue(armored.IsDead);
            Assert.AreEqual(p.Health.Max, p.Health.Current);
        }

        [UnityTest]
        public IEnumerator EachDash_LogsDashSlashExactlyOnce()
        {
            var (p, input, combat) = DashWorld();
            yield return Seconds(0.3f);
            for (int i = 0; i < 2; i++)
            {
                input.PressDash();
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.AreEqual("Dash", p.StateName);
                LogAssert.Expect(LogType.Log, "[Action] Dash Slash");
                combat.OnActionEvent("Dash Slash"); // what the clip's animation event does
                combat.OnActionEvent("Dash Slash");
                yield return Seconds(p.Config.dashDuration + p.Config.dashHangTime + p.Config.dashCooldown + 0.3f);
                p.CanDash = true;
            }
            combat.OnActionEvent("Dash Slash"); // outside a dash: ignored, no log
        }

        [UnityTest]
        public IEnumerator Dash_SlashesEnemyOnlyOncePerDash_EvenWithTwoColliders()
        {
            var (p, input, combat) = DashWorld();
            PatrolEnemy armored = EnemyAt(2.5f, 1, armored: false);
            var second = armored.gameObject.AddComponent<BoxCollider2D>();
            second.size = new Vector2(0.5f, 0.5f);
            second.offset = new Vector2(0f, 0.6f);
            int killed = 0;
            combat.EnemyKilled += _ => killed++;
            yield return Seconds(0.3f);
            input.PressDash();
            yield return Seconds(0.4f);
            Assert.AreEqual(1, killed);
        }

        [UnityTest]
        public IEnumerator Dash_CanCancelAttack_AfterTheSlash_ButNotBefore()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            yield return Seconds(0.3f);
            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);

            input.PressDash();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName, "no dash before the slash happened");

            LogAssert.Expect(LogType.Log, "[Action] Katana Slash");
            combat.OnActionEvent("Katana Slash");
            input.PressDash();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Dash", p.StateName, "dash cancels the recovery");
        }
    }
}
