namespace Shade.Animation
{
    /// <summary>Gameplay component that reacts to named animation events (e.g. "Katana Slash").</summary>
    public interface IActionEventReceiver
    {
        void OnActionEvent(string action);
    }
}
