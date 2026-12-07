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
        /// down the side of a window on anything wider than the drawing. For a zone with several
        /// floors this is the ground of the floor the squad starts on.
        /// </remarks>
        public Rect Ground { get; set; }

        /// <summary>Every container the map asked for.</summary>
        public List<Vector2> Loot { get; } = new();

        /// <summary>
        /// The room each container stands in, in the same order as <see cref="Loot"/>. Null for
        /// a container outside every room.
        /// </summary>
        public List<string?> LootRooms { get; } = new();

        /// <summary>Every spot the map wants zombies around.</summary>
        public List<Vector2> ZombieNests { get; } = new();

        /// <summary>Where the zone's boss stands. One body, placed, never a nest.</summary>
        public List<Vector2> Bosses { get; } = new();

        /// <summary>Where each floor of the zone sits in the world. One entry for a plain zone.</summary>
        public List<ZoneFloor> Floors { get; } = new();

        /// <summary>Every staircase, with where it puts the squad down.</summary>
        public List<StairSpot> Stairs { get; } = new();
    }

    /// <summary>
    /// One floor of a zone, placed in the world.
    /// </summary>
    /// <remarks>
    /// Floors are laid side by side in the same scene, far enough apart that nothing on one can
    /// see or hear anything on another. That is what keeps zombies on their own floor without any
    /// code telling them to.
    /// </remarks>
    internal sealed class ZoneFloor
    {
        public ZoneFloor(string name, int width, int height, int originX, int originY, Rect ground)
        {
            Name = name;
            Width = width;
            Height = height;
            OriginX = originX;
            OriginY = originY;
            Ground = ground;
        }

        /// <summary>What the floor is called.</summary>
        public string Name { get; }

        /// <summary>Columns in the drawing.</summary>
        public int Width { get; }

        /// <summary>Rows in the drawing.</summary>
        public int Height { get; }

        /// <summary>How far this floor is shifted from the middle of its own drawing, in cells.</summary>
        public int OriginX { get; }

        /// <summary>See <see cref="OriginX"/>.</summary>
        public int OriginY { get; }

        /// <summary>The ground the camera is held inside while the squad is on this floor.</summary>
        public Rect Ground { get; }

        /// <summary>The middle of a cell of this floor's drawing, in world units.</summary>
        public Vector2 Centre(int column, int row) => new(
            column - (Width / 2) + OriginX,
            ((Height - 1 - row) - (Height / 2)) + OriginY);
    }

    /// <summary>One staircase: where it stands, and where it puts the squad down.</summary>
    internal readonly struct StairSpot
    {
        public StairSpot(Vector2 at, Vector2 landing, int floor, int targetFloor, Rect targetGround)
        {
            At = at;
            Landing = landing;
            Floor = floor;
            TargetFloor = targetFloor;
            TargetGround = targetGround;
        }

        /// <summary>The middle of the staircase cell.</summary>
        public Vector2 At { get; }

        /// <summary>The free cell beside its other half.</summary>
        public Vector2 Landing { get; }

        /// <summary>The floor it is on.</summary>
        public int Floor { get; }

        /// <summary>The floor it leads to.</summary>
        public int TargetFloor { get; }

        /// <summary>The ground the camera should be held inside once the squad is there.</summary>
        public Rect TargetGround { get; }
    }
}
