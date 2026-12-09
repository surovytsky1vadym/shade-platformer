using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Shade.Core;
using Shade.Level;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>Timed spike trap, crumbling platform and saw behave as designed.</summary>
    public class ObstacleTests
    {
        private TestWorld _w;
        private readonly List<GameObject> _objects = new List<GameObject>();

        [SetUp] public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown()
        {
            _w.Dispose();
            foreach (GameObject go in _objects) if (go != null) Object.Destroy(go);
            _objects.Clear();
        }

        private static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return new WaitForFixedUpdate();
        }

        private GameObject Make(string name, string layer, Vector2 pos)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };
            go.transform.position = pos;
            _objects.Add(go);
            return go;
        }

        [UnityTest]
        public IEnumerator SpikeTrap_IsDangerousOnlyWhileExtended()
        {
            GameObject go = Make("Trap", Layers.Hazard, new Vector2(40f, 0f));
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 1f);
            box.offset = new Vector2(0f, 0.5f);
            var trap = go.AddComponent<TimedSpikeTrap>();
            var seen = new HashSet<TrapPhase>();
            float extendedTime = 0f;
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = Layers.HazardMask };
            var hits = new List<Collider2D>();

            for (float t = 0f; t < trap.period * 2.2f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                seen.Add(trap.Phase);
                hits.Clear();
                bool overlapped = Physics2D.OverlapPoint(new Vector2(40f, 0.5f), filter, hits) > 0;
                Assert.That(box.enabled, Is.EqualTo(trap.IsDangerous), $"collider follows phase ({trap.Phase})");
                Assert.That(overlapped, Is.EqualTo(trap.IsDangerous), $"hazard query hits only when extended ({trap.Phase})");
                if (trap.IsDangerous) extendedTime += Time.fixedDeltaTime;
            }
            Assert.That(seen, Is.EquivalentTo(new[] { TrapPhase.Retracted, TrapPhase.Warning, TrapPhase.Extended, TrapPhase.Retracting }));
            Debug.Log($"[Measure] trap extended time over 2.2 cycles {extendedTime:0.00}s (config {trap.extendedTime})");
            Assert.That(extendedTime, Is.InRange(trap.extendedTime * 2f - 0.2f, trap.extendedTime * 3f));
        }

        [Test]
        public void SpikeTrap_OffsetShiftsTheCycle()
        {
            var a = Make("A", Layers.Hazard, new Vector2(60f, 0f)).AddComponent<TimedSpikeTrap>();
            Assert.That(a.PhaseAt(0f), Is.EqualTo(TrapPhase.Retracted));
            float tail = a.warningTime + a.extendedTime + a.retractTime;
            float firstExtended = a.period - tail + a.warningTime + 0.01f;
            Assert.That(a.PhaseAt(firstExtended), Is.EqualTo(TrapPhase.Extended));
            Assert.That(a.PhaseAt(a.period - tail + 0.01f), Is.EqualTo(TrapPhase.Warning), "warning comes first");
        }

        [UnityTest]
        public IEnumerator CrumblingPlatform_FallsAfterStandingAndComesBack()
        {
            GameObject go = Make("Crumble", Layers.Solid, new Vector2(0f, -0.25f));
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(6f, 0.5f);
            var platform = go.AddComponent<CrumblingPlatform>();
            platform.shakeTime = 0.5f;
            platform.respawnDelay = 2.0f;
            bool fell = false, restored = false;
            platform.Fell += () => fell = true;
            platform.Restored += () => restored = true;

            Assert.That(platform.State, Is.EqualTo(CrumbleState.Solid));
            var (p, _) = _w.Player(new Vector2(0f, 0.05f));
            yield return Seconds(0.25f);
            Assert.That(platform.State, Is.EqualTo(CrumbleState.Shaking), "stepping on it starts the shake");
            Assert.That(box.enabled, "still solid while shaking");

            yield return Seconds(0.6f);
            Assert.That(platform.State, Is.EqualTo(CrumbleState.Fallen));
            Assert.That(fell);
            Assert.That(box.enabled, Is.False, "collider off after falling");
            Assert.That(p.Sensor.Grounded, Is.False, "player drops through");

            yield return Seconds(2.3f);
            Assert.That(platform.State, Is.EqualTo(CrumbleState.Solid), "comes back");
            Assert.That(restored);
            Assert.That(box.enabled, "solid again");
        }

        [UnityTest]
        public IEnumerator CrumblingPlatform_IgnoresPlayerNotStandingOnIt()
        {
            GameObject go = Make("Crumble", Layers.Solid, new Vector2(30f, -0.25f));
            go.AddComponent<BoxCollider2D>().size = new Vector2(4f, 0.5f);
            var platform = go.AddComponent<CrumblingPlatform>();
            _w.Box(new Vector2(0f, -0.5f), new Vector2(20f, 1f));
            _w.Player(new Vector2(0f, 0.05f));
            yield return Seconds(1f);
            Assert.That(platform.State, Is.EqualTo(CrumbleState.Solid));
        }

        [UnityTest]
        public IEnumerator Saw_MovesAlongItsPathAndBack()
        {
            GameObject go = Make("Saw", Layers.Hazard, new Vector2(0f, 20f));
            go.AddComponent<Rigidbody2D>();
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.8f;
            var saw = go.AddComponent<Saw>();
            saw.points = new[] { Vector2.zero, new Vector2(4f, 0f) };
            saw.speed = 4f;

            float maxX = 0f, returnedTo = float.MaxValue;
            for (float t = 0f; t < 4f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                float x = go.transform.position.x;
                if (x > maxX) maxX = x;
                else if (maxX > 3.9f) returnedTo = Mathf.Min(returnedTo, x);
            }
            Debug.Log($"[Measure] saw max x {maxX:0.00}, came back to {returnedTo:0.00}");
            Assert.That(maxX, Is.InRange(3.8f, 4.1f), "reaches the far end of its path");
            Assert.That(returnedTo, Is.LessThan(3f), "turns around");
            Assert.That(go.transform.position.y, Is.EqualTo(20f).Within(0.01f));
            Assert.That(go.layer, Is.EqualTo(LayerMask.NameToLayer(Layers.Hazard)));
        }
    }
}
