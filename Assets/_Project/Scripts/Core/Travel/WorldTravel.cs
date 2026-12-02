#nullable enable

namespace ZombieGame.Core.Travel
{
    /// <summary>
    /// Where the colony has decided to go, for the scene that loads next to read.
    /// </summary>
    /// <remarks>
    /// The map and the zone never meet: the map picks a place and unloads, and the zone that
    /// opens has to know which place it is. One service carries that across, the same way the
    /// roster carries who the player is.
    /// It holds the node's id and not the node, which is what lets it live in Core: a service
    /// that knew what a map node was would drag the whole world domain under everything. A run
    /// written to disk and read back on a build where the map has been edited then either still
    /// means something or means nothing honestly.
    /// Registered with <see cref="GameServices"/> at boot. A zone opened straight from the
    /// editor finds nothing here and plays as itself.
    /// </remarks>
    public sealed class WorldTravel
    {
        /// <summary>The id of the place the squad is going to, or empty while nowhere is.</summary>
        public string Destination { get; private set; } = string.Empty;

        /// <summary>True once somewhere has been picked.</summary>
        public bool HasDestination => !string.IsNullOrEmpty(Destination);

        /// <summary>Takes the place the player picked on the map.</summary>
        public void GoTo(string? id) => Destination = id ?? string.Empty;

        /// <summary>Forgets it, for coming home and for tests.</summary>
        public void Clear() => Destination = string.Empty;
    }
}
