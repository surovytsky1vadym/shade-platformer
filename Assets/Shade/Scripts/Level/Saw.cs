using UnityEngine;

namespace Shade.Level
{
    /// <summary>
    /// A spinning blade that patrols a <see cref="PathMover"/> path. The circular trigger sits on the
    /// Hazard layer, so the player's contact sensor treats any touch as deadly.
    /// </summary>
    public class Saw : PathMover
    {
        [Tooltip("Child that visually rotates; the collider stays put.")]
        public Transform blade;
        [Tooltip("Degrees per second.")]
        public float spinSpeed = 540f;

        private void Update()
        {
            if (blade != null) blade.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
        }
    }
}
