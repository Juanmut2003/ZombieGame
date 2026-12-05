#nullable enable
using ZombieGame.Core.Events;

namespace ZombieGame.Combat
{
    /// <summary>What the boss bar is showing, or that there is nothing to show.</summary>
    /// <remarks>
    /// PROJECT.md §8. Published by the boss itself and read by the HUD, so no gameplay type knows
    /// the bar exists and the bar knows nothing about zombies: the view-and-presenter split
    /// CLAUDE.md requires, with a struct in the middle.
    /// Here rather than beside the boss for the same reason the stamina and ammunition events are
    /// here: a HUD that had to reference the AI assembly to draw a bar would be the UI knowing
    /// about gameplay, which is the thing the split is for.
    /// Published only when something it carries has changed. A boss fight is half a minute long
    /// and this would otherwise be sixty events a second saying the same thing.
    /// </remarks>
    public readonly struct BossChangedEvent : IEvent
    {
        public BossChangedEvent(string name, float fraction, bool shown)
        {
            Name = name;
            Fraction = fraction;
            Shown = shown;
        }

        /// <summary>What to call him.</summary>
        public string Name { get; }

        /// <summary>How much of him is left, from zero to one.</summary>
        public float Fraction { get; }

        /// <summary>Whether the bar belongs on screen at all.</summary>
        public bool Shown { get; }
    }
}
