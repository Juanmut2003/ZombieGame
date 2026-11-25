#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Where the things a map asked for ended up, in world coordinates.
    /// </summary>
    /// <remarks>
    /// Painting the tiles and placing what stands on them are two jobs. The painter reads the
    /// map, works out where every marker landed, and hands back this — so the builder places
    /// loot and a way out without doing the row-and-column arithmetic a second time.
    /// </remarks>
    internal sealed class ZoneMap
    {
        /// <summary>Where the squad starts.</summary>
        public Vector2 PlayerStart { get; set; }

        /// <summary>Where the way out is.</summary>
        public Vector2 Extraction { get; set; }

        /// <summary>
        /// Every cell the map painted, in world units.
        /// </summary>
        /// <remarks>
        /// What the camera is held inside. A zone is a drawing with an edge, and a camera that
        /// follows somebody standing at that edge shows the clear colour past it — black bars
        /// down the side of a window on anything wider than the drawing.
        /// </remarks>
        public Rect Ground { get; set; }

        /// <summary>Every container the map asked for.</summary>
        public List<Vector2> Loot { get; } = new();

        /// <summary>Every spot the map wants zombies around.</summary>
        public List<Vector2> ZombieNests { get; } = new();
    }
}
