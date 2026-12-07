#nullable enable

namespace ZombieGame.World
{
    /// <summary>
    /// What kind of place a node on the map is, PROJECT.md §7.
    /// </summary>
    /// <remarks>
    /// The kind is what the map draws and what a player reads off it at a glance: a hospital is
    /// worth a trip for different reasons than a farm. It says nothing about what is inside —
    /// that is the node's zone — so a second hospital can be a different mission entirely.
    /// </remarks>
    public enum NodeKind
    {
        /// <summary>The colony's own site. There is exactly one, and it is where travel starts.</summary>
        Home = 0,
        Town = 1,
        Factory = 2,
        Hospital = 3,
        Farm = 4,
        Checkpoint = 5,
        FactionCamp = 6,
    }

    /// <summary>What the map writes next to a node.</summary>
    public static class NodeKinds
    {
        /// <summary>The word for a kind, as the map shows it.</summary>
        public static string Label(NodeKind kind) => kind switch
        {
            NodeKind.Home => "HOME",
            NodeKind.Town => "TOWN",
            NodeKind.Factory => "FACTORY",
            NodeKind.Hospital => "HOSPITAL",
            NodeKind.Farm => "FARM",
            NodeKind.Checkpoint => "CHECKPOINT",
            NodeKind.FactionCamp => "CAMP",
            _ => kind.ToString().ToUpperInvariant(),
        };
    }
}
