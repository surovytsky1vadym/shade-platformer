using System;

namespace Shade.Core
{
    /// <summary>
    /// Base class for every gameplay state (player or enemy).
    /// Lifecycle: Enter → (Tick every frame, FixedTick every physics step; TimeInState advances in FixedTick) → Exit.
    /// </summary>
    public abstract class State<TOwner>
    {
        protected readonly TOwner Owner;

        protected State(TOwner owner) => Owner = owner;

        /// <summary>Seconds since this state was entered.</summary>
        public float TimeInState { get; internal set; }

        /// <summary>Name shown in debug overlays and sent to the animation layer (cached: read every frame by the animation drivers).</summary>
        public virtual string Name => _name ??= DefaultName();

        private string _name;

        private string DefaultName()
        {
            string n = GetType().Name;
            if (n.EndsWith("State")) n = n.Substring(0, n.Length - 5);
            if (n.StartsWith("Player")) n = n.Substring(6);
            else if (n.StartsWith("Enemy")) n = n.Substring(5);
            return n;
        }

        public virtual void Enter() { }
        public virtual void Exit() { }
        public virtual void Tick(float dt) { }
        public virtual void FixedTick(float dt) { }
    }

    /// <summary>
    /// Minimal finite state machine shared by Player and Enemy systems.
    /// States decide transitions themselves by calling <see cref="ChangeState"/>.
    /// </summary>
    public sealed class StateMachine<TOwner>
    {
        public State<TOwner> Current { get; private set; }
        public State<TOwner> Previous { get; private set; }

        /// <summary>(previous, next) — raised after the new state's Enter.</summary>
        public event Action<State<TOwner>, State<TOwner>> Changed;

        public void ChangeState(State<TOwner> next)
        {
            if (next == null || next == Current) return;
            Current?.Exit();
            Previous = Current;
            Current = next;
            next.TimeInState = 0f;
            next.Enter();
            Changed?.Invoke(Previous, next);
        }

        public void Tick(float dt)
        {
            if (Current == null) return;
            Current.Tick(dt);
        }

        public void FixedTick(float dt)
        {
            if (Current == null) return;
            Current.TimeInState += dt; // advanced per physics step: timing checks run in FixedTick
            Current.FixedTick(dt);
        }
    }
}
