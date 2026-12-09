using System.Collections;
using NUnit.Framework;
using Shade.Enemies;
using Shade.Level;
using Shade.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>Hurt, death, katana attack and enemy reactions. Animation is not needed: gameplay never depends on it.</summary>
    public class ReactionTests
    {
        private TestWorld _w;
        private GameObject _respawn;

        [SetUp] public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown()
        {
            _w.Dispose();
            if (_respawn != null) Object.Destroy(_respawn);
            if (_spawned != null) Object.Destroy(_spawned);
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

        private static EnemyConfig StillEnemy()
        {
            var c = ScriptableObject.CreateInstance<EnemyConfig>();
            c.patrolSpeed = 0f;
            return c;
        }

        [UnityTest]
        public IEnumerator Hurt_KnocksBack_ThenReturnsControl()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.3f);

            Assert.IsTrue(p.TryHurt(new Vector2(-1f, 0.5f)));
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Hurt", p.StateName);
            Assert.That(p.Body.linearVelocity.x, Is.GreaterThan(1f), "pushed away from the source");
            Assert.IsTrue(p.IsInvulnerable);
            Assert.IsFalse(p.TryHurt(Vector2.zero), "no second hit while invulnerable");

            yield return Seconds(p.Config.hurtDuration + 0.4f);
            Assert.That(p.StateName, Is.EqualTo("Idle").Or.EqualTo("Run"), "control returned");
            Assert.IsTrue(p.IsInvulnerable, "still invulnerable after the stun");

            float x = p.transform.position.x;
            input.SetMove(1f);
            yield return Seconds(0.5f);
            Assert.That(p.transform.position.x - x, Is.GreaterThan(1.5f), "can move again");

            yield return Seconds(p.Config.invulnerabilityTime);
            Assert.IsFalse(p.IsInvulnerable);
        }

        [UnityTest]
        public IEnumerator Death_AwaitingConfirmation_HoldsStill_ThenRespawnRestoresPhysics()
        {
            _respawn = new GameObject("Respawn");
            _respawn.transform.position = new Vector3(6f, 0.05f, 0f);
            var rs = _respawn.AddComponent<RespawnSystem>();
            rs.deathScreenEnabled = true;
            var (p, _) = OnGround();
            yield return Seconds(0.3f);
            // Remove the floor so a body that keeps its gravity would fall away.
            foreach (var c in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
                if (c.gameObject != p.gameObject) c.enabled = false;

            p.Die();
            yield return Seconds(p.Config.deathDuration + 0.3f);
            Assert.IsTrue(rs.AwaitingConfirmation);
            float y = p.transform.position.y;
            yield return Seconds(1f);
            Assert.That(p.transform.position.y, Is.EqualTo(y).Within(0.01f), "dead body does not fall while waiting");

            rs.ConfirmRespawn();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(p.IsDead);
            Assert.That(p.Body.gravityScale, Is.GreaterThan(0f), "gravity restored after respawn");
        }

        [UnityTest]
        public IEnumerator Death_RespawnsAtRespawnPoint()
        {
            _respawn = new GameObject("Respawn");
            _respawn.transform.position = new Vector3(6f, 0.05f, 0f);
            _respawn.AddComponent<RespawnSystem>();
            var (p, _) = OnGround();
            yield return Seconds(0.3f);

            p.Die();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Death", p.StateName);
            Assert.IsTrue(p.IsDead);
            Assert.IsFalse(p.TryHurt(Vector2.zero), "dead players cannot be hurt");

            yield return Seconds(p.Config.deathDuration * 0.5f);
            Assert.AreEqual("Death", p.StateName, "still dying");
            Assert.That(p.transform.position.x, Is.LessThan(1f));

            yield return Seconds(p.Config.deathDuration * 0.5f + 0.5f);
            Assert.IsFalse(p.IsDead);
            Assert.That(p.transform.position.x, Is.EqualTo(6f).Within(0.5f), "teleported to the respawn point");
        }

        [UnityTest]
        public IEnumerator Attack_LogsOncePerSwing_AndKillsEnemyInFrontInOneHit()
        {
            var (p, input) = OnGround();
            var combat = p.gameObject.AddComponent<PlayerCombat>();
            var front = _w.Enemy<PatrolEnemy>(new Vector2(1.2f, 0f), new Vector2(0.7f, 1.3f), StillEnemy());
            var behind = _w.Enemy<PatrolEnemy>(new Vector2(-1.2f, 0f), new Vector2(0.7f, 1.3f), StillEnemy());
            yield return Seconds(0.3f);

            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);

            // The animation event: called twice, must act once.
            LogAssert.Expect(LogType.Log, "[Action] Katana Slash");
            combat.OnActionEvent("Katana Slash");
            combat.OnActionEvent("Katana Slash");
            combat.OnActionEvent("Something Else");
            Assert.IsTrue(front.IsDead, "a normal enemy dies from one slash");
            Assert.AreEqual("Death", front.StateName);
            Assert.AreEqual(0, front.Health.Current);
            Assert.IsFalse(behind.IsDead, "enemy behind the player is not hit");
            Assert.AreEqual(behind.Health.Max, behind.Health.Current);

            input.PressAction(); // cannot re-trigger while the swing is active
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);
            Assert.IsTrue(p.AttackState.ActionFired);

            yield return Seconds(p.Config.attackDuration + 0.2f);
            Assert.That(p.StateName, Is.EqualTo("Idle").Or.EqualTo("Run"));
        }

        [UnityTest]
        public IEnumerator Attack_WorksInTheAir()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.3f);
            input.PressJump();
            yield return Seconds(0.25f);
            Assert.IsFalse(p.Sensor.Grounded);
            input.PressAction();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);
            yield return Seconds(p.Config.attackDuration + 1.2f);
            Assert.That(p.StateName, Is.EqualTo("Idle").Or.EqualTo("Run"), "lands and returns to normal movement");
        }

        [UnityTest]
        public IEnumerator Enemy_Hurt_Stuns_ThenRecovers()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var e = _w.Enemy<PatrolEnemy>(new Vector2(0f, 0.05f), new Vector2(0.7f, 1.3f), StillEnemy());
            yield return Seconds(0.3f);
            e.Hurt(new Vector2(-1f, 0f));
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Hurt", e.StateName);
            yield return Seconds(0.5f);
            Assert.AreNotEqual("Hurt", e.StateName);
            Assert.IsFalse(e.IsDead);
        }

        [UnityTest]
        public IEnumerator DeadEnemy_NoLongerTriggersContact_AndDeactivates()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var dead = _w.Enemy<PatrolEnemy>(new Vector2(0f, 0.05f), new Vector2(0.7f, 1.3f), StillEnemy());
            dead.Kill();
            var (p, _) = _w.Player(new Vector2(0f, 0.05f));
            p.gameObject.AddComponent<PlayerContactSensor>();
            p.gameObject.AddComponent<PlayerReactions>();

            yield return Seconds(0.6f);
            Assert.IsTrue(dead.IsDead);
            Assert.AreNotEqual("Hurt", p.StateName, "dead enemy is harmless");
            Assert.IsFalse(p.IsInvulnerable);

            yield return Seconds(1.2f);
            Assert.IsFalse(dead.gameObject.activeSelf, "deactivated after the death animation");
        }

        [UnityTest]
        public IEnumerator LiveEnemy_Contact_HurtsPlayer()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            _w.Enemy<PatrolEnemy>(new Vector2(0f, 0.05f), new Vector2(0.7f, 1.3f), StillEnemy());
            var (p, _) = _w.Player(new Vector2(0f, 0.05f));
            p.gameObject.AddComponent<PlayerContactSensor>();
            p.gameObject.AddComponent<PlayerReactions>();
            yield return Seconds(0.2f);
            Assert.IsTrue(p.IsInvulnerable, "contact caused a hurt");
        }

#if UNITY_EDITOR
        // ---- integration with the real prefab and Animator ----------------------------------------

        private const string PlayerPrefab = "Assets/Shade/Prefabs/Player.prefab";

        private PlayerController SpawnPlayerPrefab(out Animator animator)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (prefab == null || prefab.GetComponentInChildren<Animator>() == null)
                Assert.Ignore("Player prefab with Animator is not built yet (run Shade > Build Everything).");
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            var go = Object.Instantiate(prefab, new Vector3(0f, 0.05f, 0f), Quaternion.identity);
            _spawned = go;
            animator = go.GetComponentInChildren<Animator>();
            return go.GetComponent<PlayerController>();
        }

        private GameObject _spawned;

        [UnityTest]
        public IEnumerator Prefab_DashAnimationEvent_LogsDashSlashOnce()
        {
            var p = SpawnPlayerPrefab(out Animator anim);
            var key = p.GetComponent<KeyboardInputSource>();
            yield return Seconds(0.4f);
            for (int i = 0; i < 3; i++) yield return null;

            LogAssert.Expect(LogType.Log, "[Action] Dash Slash"); // exactly one, from the dash clip's Animation Event
            typeof(PlayerInputSource).GetProperty("LastDashPressTime").GetSetMethod(true).Invoke(key, new object[] { Time.time });
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Dash", p.StateName);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Dash"), "animator plays Dash");
            yield return Seconds(0.5f);
        }

        [UnityTest]
        public IEnumerator Prefab_AttackAnimationEvent_LogsOnce_AndAnimatorFollowsState()
        {
            var p = SpawnPlayerPrefab(out Animator anim);
            var key = p.GetComponent<KeyboardInputSource>();
            yield return Seconds(0.4f);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "idle on the ground");

            LogAssert.Expect(LogType.Log, "[Action] Katana Slash"); // exactly one, from the Animation Event
            typeof(PlayerInputSource).GetProperty("LastActionPressTime").GetSetMethod(true).Invoke(key, new object[] { Time.time });
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("Attack", p.StateName);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Attack"), "animator plays Attack");

            yield return Seconds(0.7f);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "back to idle after the swing");

            p.TryHurt(new Vector2(-1f, 0.5f));
            yield return null; yield return null; yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Hurt"), "animator plays Hurt");
            p.Die();
            yield return null; yield return null; yield return null;
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Death"), "animator plays Death");
        }
#endif
    }
}
