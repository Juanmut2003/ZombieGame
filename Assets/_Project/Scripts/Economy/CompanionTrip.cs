#nullable enable

namespace ZombieGame.Economy
{
    /// <summary>
    /// The survivor the squad took with them, as far as the base and the zone both need to know.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. A number and a name rather than a <c>Survivor</c>: the zone has no idea
    /// what a colony is and must not learn, which is the same rule the haul and the medkits
    /// follow. The colony looks the person back up by id on the way in.
    /// Immutable, and replaced rather than edited, so that "who went out" and "who came back"
    /// are two values a test can hold side by side instead of one that quietly changed.
    /// </remarks>
    public readonly struct CompanionTrip
    {
        public CompanionTrip(int id, string name, int rounds, bool cameHome)
        {
            Id = id;
            Name = name ?? string.Empty;
            Rounds = rounds < 0 ? 0 : rounds;
            CameHome = cameHome;
        }

        /// <summary>Their number in the colony, or zero when nobody came along.</summary>
        public int Id { get; }

        /// <summary>What everybody calls them, for the lines the HUD and the debrief show.</summary>
        public string Name { get; }

        /// <summary>Rounds in their own pockets: packed at the yard, left over on the way in.</summary>
        public int Rounds { get; }

        /// <summary>
        /// False once they have been left in the zone, which costs the colony the person.
        /// </summary>
        /// <remarks>
        /// True on the way out, because a trip that never reports — the game closed mid-run —
        /// must not be read as a death. A zone says otherwise only when it has watched one.
        /// </remarks>
        public bool CameHome { get; }

        /// <summary>True when somebody actually came along.</summary>
        public bool Exists => Id > 0;

        /// <summary>The same person, with what the zone has to say about them.</summary>
        public CompanionTrip AsReported(int roundsLeft, bool cameHome) =>
            new(Id, Name, roundsLeft, cameHome);
    }
}
