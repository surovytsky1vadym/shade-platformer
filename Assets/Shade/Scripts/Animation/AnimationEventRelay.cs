using UnityEngine;

namespace Shade.Animation
{
    /// <summary>
    /// Lives on the same GameObject as the Animator (the "Visual" child), because animation events are
    /// delivered to components on that object. Forwards <c>OnActionEvent(name)</c> to the gameplay component
    /// (first <see cref="IActionEventReceiver"/> in the parents). Without a receiver the event is ignored.
    /// </summary>
    public class AnimationEventRelay : MonoBehaviour
    {
        private IActionEventReceiver _receiver;

        private void Awake() => _receiver = GetComponentInParent<IActionEventReceiver>();

        /// <summary>Called by AnimationEvents (string parameter = action name).</summary>
        public void OnActionEvent(string action) => _receiver?.OnActionEvent(action);
    }
}
