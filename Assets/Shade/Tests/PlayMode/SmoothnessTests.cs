using System.Collections;
using NUnit.Framework;
using Shade.CameraSystem;
using Shade.Level;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shade.Tests
{
    /// <summary>
    /// Regression tests for the "stutter on dash / jump while running" report: rendered positions must advance
    /// smoothly (Rigidbody2D interpolation) and background layers must read the camera after it moved.
    /// </summary>
    public class SmoothnessTests
    {
        private TestWorld _w;
        private GameObject _cam, _bg;
        private readonly System.Collections.Generic.List<GameObject> _disabled = new System.Collections.Generic.List<GameObject>();

        [SetUp] public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown()
        {
            _w.Dispose();
            if (_cam != null) Object.Destroy(_cam);
            if (_bg != null) Object.Destroy(_bg);
            foreach (GameObject go in _disabled) if (go != null) go.SetActive(true);
            _disabled.Clear();
        }

        [UnityTest]
        public IEnumerator Player_BodyIsInterpolated_AndMovesMonotonicallyThroughDash()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(120f, 1f));
            var (p, input) = _w.Player(new Vector2(0f, 0.05f));
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, p.Body.interpolation);
            yield return new WaitForSeconds(0.3f);

            input.SetMove(1f);
            float last = p.transform.position.x;
            int frames = 0;
            float maxStep = 0f;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                if (frames == 30) input.PressDash();
                if (frames == 70) input.PressJump();
                yield return null;
                float x = p.transform.position.x;
                Assert.GreaterOrEqual(x, last - 1e-4f, $"rendered x went backwards at frame {frames}");
                maxStep = Mathf.Max(maxStep, x - last);
                last = x;
                frames++;
            }
            Debug.Log($"[Measure] largest rendered step {maxStep:0.000} u over {frames} frames");
        }

        /// <summary>Measures how smoothly the player moves across the screen (player minus camera) at a 60 fps cap.</summary>
        [UnityTest]
        public IEnumerator PlayerOnScreen_MovesSmoothlyAt60Fps()
        {
            int oldRate = Application.targetFrameRate;
            int oldVsync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            foreach (Camera other in Camera.allCameras)
                if (other.CompareTag("MainCamera")) { other.gameObject.SetActive(false); _disabled.Add(other.gameObject); }
            _w.Box(new Vector2(0f, -0.5f), new Vector2(200f, 1f));
            var (p, input) = _w.Player(new Vector2(0f, 0.05f));
            _cam = new GameObject("Cam") { tag = "MainCamera" };
            _cam.AddComponent<Camera>().orthographic = true;
            _cam.transform.position = new Vector3(0f, 1.5f, -10f);
            _cam.AddComponent<CameraFollow>().target = p.transform;
            yield return new WaitForSeconds(0.5f);

            input.SetMove(1f);
            var rel = new System.Collections.Generic.List<float>();
            var tag = new System.Collections.Generic.List<string>();
            float end = Time.realtimeSinceStartup + 2.4f;
            int f = 0;
            while (Time.realtimeSinceStartup < end)
            {
                if (f == 60) input.PressDash();
                if (f == 100) input.PressJump();
                yield return null;
                rel.Add(p.transform.position.x - _cam.transform.position.x);
                tag.Add(p.StateName);
                f++;
            }
            float worst = 0f; int at = 0;
            for (int i = 2; i < rel.Count; i++)
            {
                float a = Mathf.Abs((rel[i] - rel[i - 1]) - (rel[i - 1] - rel[i - 2]));
                if (a > worst) { worst = a; at = i; }
            }
            Debug.Log($"[Measure] on-screen jerk max {worst:0.000} u/frame2 at frame {at} ({tag[at]}), {rel.Count} frames");
            Application.targetFrameRate = oldRate;
            QualitySettings.vSyncCount = oldVsync;
            // The dash itself changes speed by ~14 u/s in one step (0.24 u/frame at 60 fps); anything above means a hitch.
            Assert.That(worst, Is.LessThan(0.35f), "player must not jump or freeze on screen");
        }

        [UnityTest]
        public IEnumerator Parallax_FollowsTheFinalCameraPosition_InTheSameFrame()
        {
            _w.Box(new Vector2(0f, -0.5f), new Vector2(120f, 1f));
            var (p, input) = _w.Player(new Vector2(0f, 0.05f));

            foreach (Camera other in Camera.allCameras) // a stray Main Camera in the test scene would win Camera.main
                if (other.CompareTag("MainCamera")) { other.gameObject.SetActive(false); _disabled.Add(other.gameObject); }
            _cam = new GameObject("Cam") { tag = "MainCamera" };
            var cam = _cam.AddComponent<Camera>();
            cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, 1.5f, -10f);
            _cam.AddComponent<CameraFollow>().target = p.transform;

            _bg = new GameObject("Bg");
            var layer = _bg.AddComponent<ParallaxLayer>();
            layer.factorX = 0.5f;
            layer.factorY = 0.5f;

            yield return new WaitForSeconds(0.3f);
            yield return null;
            // Constant offset between the layer and half the camera position (depends on where the camera started).
            Vector3 k = _bg.transform.position - _cam.transform.position * 0.5f;
            float worst = 0f;
            input.SetMove(1f);
            for (int i = 0; i < 90; i++)
            {
                if (i == 20) input.PressDash();
                if (i == 50) input.PressJump();
                yield return null; // start of the next frame: all LateUpdates of the previous one are done
                Vector3 expected = k + _cam.transform.position * 0.5f;
                worst = Mathf.Max(worst, Mathf.Abs(_bg.transform.position.x - expected.x), Mathf.Abs(_bg.transform.position.y - expected.y));
            }
            Debug.Log($"[Measure] parallax lag behind camera {worst:0.0000} u");
            Assert.That(worst, Is.LessThan(0.001f), "background must be positioned from this frame's camera position");
        }
    }
}
