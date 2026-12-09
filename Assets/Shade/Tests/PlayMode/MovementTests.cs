using System.Collections;
using NUnit.Framework;
using Shade.Enemies;
using Shade.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>
    /// Automated checks of the movement feel targets. Measured values are logged with [Measure]
    /// so tuning changes can be compared run to run.
    /// </summary>
    public class PlayerMovementTests
    {
        private TestWorld _w;

        [SetUp] public void SetUp() => _w = new TestWorld();
        [TearDown] public void TearDown() => _w.Dispose();

        private static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return new WaitForFixedUpdate();
        }

        private (PlayerController, ScriptedInput) OnGround(PlayerMovementConfig cfg = null)
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(80f, 1f));
            return _w.Player(new Vector2(0f, 0.05f), cfg);
        }

        [UnityTest]
        public IEnumerator FullJump_ReachesConfiguredHeight()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.3f);
            float startY = p.transform.position.y, maxY = startY;
            input.PressJump();
            for (float t = 0; t < 1.2f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, p.transform.position.y);
            }
            float h = maxY - startY;
            Debug.Log($"[Measure] full jump height {h:0.00} (config {p.Config.jumpHeight})");
            Assert.That(h, Is.InRange(p.Config.jumpHeight - 0.15f, p.Config.jumpHeight + 0.6f));
            Assert.That(p.Sensor.Grounded, "lands again");
        }

        [UnityTest]
        public IEnumerator ReleasingJumpEarly_GivesShortHop()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.3f);
            float startY = p.transform.position.y, maxY = startY;
            input.PressJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            input.ReleaseJump();
            for (float t = 0; t < 1f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, p.transform.position.y);
            }
            float h = maxY - startY;
            Debug.Log($"[Measure] short hop height {h:0.00}");
            Assert.That(h, Is.LessThan(p.Config.jumpHeight * 0.6f));
            Assert.That(h, Is.GreaterThan(0.5f));
        }

        [UnityTest]
        public IEnumerator Run_AcceleratesAndStopsQuickly()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.2f);
            input.SetMove(1f);
            float t = 0f;
            while (p.Body.linearVelocity.x < p.Config.maxRunSpeed * 0.9f && t < 1f)
            {
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            Debug.Log($"[Measure] time to 90% run speed {t:0.000}s");
            Assert.That(t, Is.LessThan(0.15f));

            yield return Seconds(0.3f);
            input.SetMove(0f);
            float x0 = p.transform.position.x;
            yield return Seconds(0.5f);
            float stop = p.transform.position.x - x0;
            Debug.Log($"[Measure] stopping distance {stop:0.00}");
            Assert.That(stop, Is.LessThan(0.8f));
            Assert.That(Mathf.Abs(p.Body.linearVelocity.x), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator CoyoteTime_AllowsJumpJustAfterLeavingLedge()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            cfg.doubleJumpEnabled = false;
            _w.Box(new Vector2(-5f, -0.5f), new Vector2(10f, 1f));
            var (p, input) = _w.Player(new Vector2(-1f, 0.05f), cfg);
            yield return Seconds(0.2f);
            input.SetMove(1f);
            float guard = 0f;
            while (p.Sensor.Grounded && guard < 2f)
            {
                yield return new WaitForFixedUpdate();
                guard += Time.fixedDeltaTime;
            }
            yield return Seconds(0.05f);
            input.PressJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(p.Body.linearVelocity.y, Is.GreaterThan(10f), "coyote jump fired");
        }

        [UnityTest]
        public IEnumerator Teleport_ResetsFallSpeedAndRespectsDoubleJumpSetting()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            cfg.doubleJumpEnabled = false;
            var (p, _) = OnGround(cfg);
            float landedSpeed = -1f;
            p.Landed += v => landedSpeed = v;
            p.Teleport(new Vector2(0f, 25f));
            yield return Seconds(0.8f); // build up a high fall speed
            Assert.That(-p.Body.linearVelocity.y, Is.GreaterThan(8f), "was falling fast");
            p.Teleport(new Vector2(0f, 0.3f));
            Assert.That(p.CanDoubleJump, Is.False, "teleport respects doubleJumpEnabled");
            Assert.That(p.LastWallSide, Is.EqualTo(0));
            yield return Seconds(0.5f);
            Assert.That(landedSpeed, Is.GreaterThanOrEqualTo(0f), "landed");
            Assert.That(landedSpeed, Is.LessThan(6f), "stale fall speed was cleared");
            Object.Destroy(cfg);
        }

        [UnityTest]
        public IEnumerator JumpBuffer_JumpsOnLanding()
        {
            var (p, input) = OnGround();
            p.Teleport(new Vector2(0f, 1.2f));
            // Fall, then press jump shortly before touching the ground.
            while (p.transform.position.y > 0.35f) yield return new WaitForFixedUpdate();
            input.PressJump();
            float maxVy = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                maxVy = Mathf.Max(maxVy, p.Body.linearVelocity.y);
            }
            Assert.That(maxVy, Is.GreaterThan(10f), "buffered jump fired on landing");
        }

        [UnityTest]
        public IEnumerator DoubleJump_AddsHeight()
        {
            var (p, input) = OnGround();
            yield return Seconds(0.3f);
            float startY = p.transform.position.y, maxY = startY;
            input.PressJump();
            yield return Seconds(0.3f);
            input.PressJump();
            for (float t = 0; t < 1.2f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, p.transform.position.y);
            }
            float h = maxY - startY;
            Debug.Log($"[Measure] jump + double jump height {h:0.00}");
            Assert.That(h, Is.GreaterThan(p.Config.jumpHeight + 1.5f));
        }

        [UnityTest]
        public IEnumerator AirDash_IsHorizontalAndCoversDistance()
        {
            var (p, input) = _w.Player(new Vector2(0f, 20f));
            yield return new WaitForFixedUpdate();
            p.Body.linearVelocity = Vector2.zero;
            float x0 = p.transform.position.x, y0 = p.transform.position.y;
            input.PressDash();
            float maxDy = 0f;
            for (float t = 0; t < p.Config.dashDuration; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                maxDy = Mathf.Max(maxDy, Mathf.Abs(p.transform.position.y - y0));
            }
            yield return new WaitForFixedUpdate();
            float dx = p.transform.position.x - x0;
            Debug.Log($"[Measure] dash distance {dx:0.00}, vertical drift {maxDy:0.000}");
            Assert.That(dx, Is.InRange(3f, 4.6f));
            Assert.That(maxDy, Is.LessThan(0.1f));
            Assert.That(p.CanDash, Is.False, "air dash is spent until landing");
        }

        [UnityTest]
        public IEnumerator WallSlide_ThenWallJumpLaunchesAway()
        {
            _w.Box(new Vector2(1.5f, 5f), new Vector2(1f, 14f));
            var (p, input) = _w.Player(new Vector2(0.68f, 8f));
            input.SetMove(1f);
            yield return Seconds(0.5f);
            Assert.That(p.StateName, Is.EqualTo("WallSlide"));
            Assert.That(p.Body.linearVelocity.y, Is.GreaterThanOrEqualTo(-p.Config.wallSlideMaxSpeed - 0.2f));

            input.SetMove(0f);
            input.PressJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(p.Body.linearVelocity.x, Is.LessThan(-5f));
            Assert.That(p.Body.linearVelocity.y, Is.GreaterThan(5f));
            Assert.That(p.Facing, Is.EqualTo(-1));
        }
    }

    public class EnemyMovementTests
    {
        private TestWorld _w;

        [SetUp] public void SetUp() => _w = new TestWorld();
        [TearDown] public void TearDown() => _w.Dispose();

        [UnityTest]
        public IEnumerator Patrol_NeverWalksOffItsPlatform()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(6f, 1f));
            var e = _w.Enemy<PatrolEnemy>(new Vector2(0f, 0.02f), new Vector2(0.7f, 1.3f));
            float minX = 0, maxX = 0;
            for (float t = 0; t < 8f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                minX = Mathf.Min(minX, e.transform.position.x);
                maxX = Mathf.Max(maxX, e.transform.position.x);
                Assert.That(e.transform.position.y, Is.GreaterThan(-0.2f), "fell off");
            }
            Debug.Log($"[Measure] patrol range {minX:0.00}..{maxX:0.00}");
            Assert.That(maxX - minX, Is.GreaterThan(3.5f), "actually patrols the platform");
        }

        [UnityTest]
        public IEnumerator Charger_StopsAtEdgeWhenPlayerIsAcrossGap()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(8f, 1f));
            _w.Box(new Vector2(9f, -0.5f), new Vector2(4f, 1f));
            _w.Player(new Vector2(9f, 0.05f));
            var e = _w.Enemy<ChargerEnemy>(new Vector2(0f, 0.02f), new Vector2(1.3f, 0.75f));
            bool charged = false;
            for (float t = 0; t < 5f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                charged |= e.StateName == "Charge";
                Assert.That(e.transform.position.y, Is.GreaterThan(-0.2f), "charged off the edge");
            }
            Assert.That(charged, "noticed the player and charged");
        }

        [UnityTest]
        public IEnumerator Jumper_JumpsButStaysOnItsPlatform()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(6f, 1f));
            _w.Box(new Vector2(8f, -0.5f), new Vector2(4f, 1f));
            _w.Player(new Vector2(8f, 0.05f));
            var cfg = ScriptableObject.CreateInstance<EnemyConfig>();
            cfg.detectRange = 10f;
            var e = _w.Enemy<JumperEnemy>(new Vector2(-1f, 0.02f), new Vector2(0.9f, 0.6f), cfg);
            bool jumped = false;
            for (float t = 0; t < 6f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                jumped |= e.Body.linearVelocity.y > 3f;
                Assert.That(e.transform.position.y, Is.GreaterThan(-0.3f), "jumped off its platform");
            }
            Assert.That(jumped, "jumped toward the player");
            Assert.That(e.transform.position.x, Is.InRange(-3f, 3f));
        }
    }
}
