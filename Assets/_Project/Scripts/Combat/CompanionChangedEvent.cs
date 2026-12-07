#nullable enable
using ZombieGame.Core.Events;

namespace ZombieGame.Combat
{
    /// <summary>What the companion row is showing, or that there is nobody to show.</summary>
    /// <remarks>
    /// PROJECT.md §9. The same shape as <see cref="BossChangedEvent"/> and here for the same
    /// reason: the HUD must not reference the character or AI assemblies to draw a row, and this
    /// is the lowest assembly both the companion and the HUD can see.
    /// Published only when something it carries has changed, so a quiet run costs one event at
    /// the start and nothing after it.
    /// </remarks>
    public readonly struct CompanionChangedEvent : IEvent
    {
        public CompanionChangedEvent(string name, float fraction, bool shown)
        {
            Name = name;
            Fraction = fraction;
            Shown = shown;
        }

        /// <summary>What to call them.</summary>
        public string Name { get; }

        /// <summary>How much of them is left, from one down to zero once they are down.</summary>
        public float Fraction { get; }

        /// <summary>Whether the row belongs on screen at all.</summary>
        public bool Shown { get; }
    }
}
