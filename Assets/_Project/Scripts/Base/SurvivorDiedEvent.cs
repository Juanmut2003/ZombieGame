#nullable enable
using ZombieGame.Core.Events;

namespace ZombieGame.Base
{
    /// <summary>Somebody at the base is dead. Carries who, and what they were doing.</summary>
    /// <remarks>
    /// The name is on the event because every single thing that will ever listen for this wants
    /// it: the morning report, the line in the log, the grief a friend carries. A number alone
    /// would send each of them back to a colony that has already forgotten them.
    /// </remarks>
    public readonly struct SurvivorDiedEvent : IEvent
    {
        public SurvivorDiedEvent(int survivorId, string name, int workplace, bool atNight)
        {
            SurvivorId = survivorId;
            Name = name;
            Workplace = workplace;
            AtNight = atNight;
        }

        /// <summary>The number the colony knew them by. Never handed out again.</summary>
        public int SurvivorId { get; }

        /// <summary>What they were called.</summary>
        public string Name { get; }

        /// <summary>The building they worked in, or zero if they had no job.</summary>
        public int Workplace { get; }

        /// <summary>True when the wave took them, as against anything else that may come later.</summary>
        public bool AtNight { get; }
    }
}
