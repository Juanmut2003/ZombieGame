#nullable enable
using ZombieGame.Core.Events;

namespace ZombieGame.Base
{
    /// <summary>The wave is through something the colony built.</summary>
    /// <remarks>
    /// What it was called is on the event for the same reason a survivor's name is: every
    /// listener — the morning report, the line across the top of the night — wants to say which
    /// fence went, and a number would send each of them back to a plot where it no longer
    /// stands.
    /// </remarks>
    public readonly struct StructureBrokenEvent : IEvent
    {
        public StructureBrokenEvent(int buildingId, string name, bool atNight)
        {
            BuildingId = buildingId;
            Name = name;
            AtNight = atNight;
        }

        /// <summary>Its number on the plot. The rubble keeps standing under it.</summary>
        public int BuildingId { get; }

        /// <summary>What the colony called it.</summary>
        public string Name { get; }

        /// <summary>True when the wave took it, as against anything else that may come later.</summary>
        public bool AtNight { get; }
    }
}
