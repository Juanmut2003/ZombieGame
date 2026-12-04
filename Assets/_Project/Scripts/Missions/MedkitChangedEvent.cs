#nullable enable
using ZombieGame.Core.Events;

namespace ZombieGame.Missions
{
    /// <summary>How many doses the squad has, and how far through using one they are.</summary>
    /// <remarks>
    /// The HUD is told rather than asked, the same as every other readout: nothing in the
    /// interface layer may hold a gameplay object, and a count the player reads a moment too
    /// late is a count they would have planned around if they had seen it.
    /// One number for the packed kits and the looted medicine together, because the player is
    /// deciding whether they can afford to patch up — not which pocket it comes out of.
    /// </remarks>
    public readonly struct MedkitChangedEvent : IEvent
    {
        public MedkitChangedEvent(int doses, float fraction, bool isUsing)
        {
            Doses = doses;
            Fraction = fraction;
            IsUsing = isUsing;
        }

        /// <summary>Doses within reach: packed kits plus medicine carried out of the zone.</summary>
        public int Doses { get; }

        /// <summary>How far through using one, 0 to 1.</summary>
        public float Fraction { get; }

        /// <summary>True while one is being used.</summary>
        public bool IsUsing { get; }
    }
}
