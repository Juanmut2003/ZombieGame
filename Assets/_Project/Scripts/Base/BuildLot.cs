#nullable enable
using UnityEngine;

namespace ZombieGame.Base
{
    /// <summary>
    /// One marked-out place on the site where a building may stand.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.6. A lot is a rectangle of cells and it holds one building. Every lot is
    /// the same size — the top level of the four main buildings — so the ground an upgrade will
    /// need is reserved from the moment something goes up, and no neighbour can take it away.
    /// A readonly struct with no behaviour beyond the arithmetic of where a building sits in it,
    /// so the awkward half of that arithmetic — a 3x5 farm centred in a 5x6 lot, growing to fill
    /// it — can be settled in tests rather than by dragging buildings around.
    /// </remarks>
    public readonly struct BuildLot
    {
        public BuildLot(int number, Vector2Int cell, BuildingFootprint footprint)
        {
            Number = number;
            Cell = cell;
            Footprint = footprint;
        }

        /// <summary>Its number on the site. Counts from one, so zero means "no lot".</summary>
        public int Number { get; }

        /// <summary>The cell its bottom-left corner sits on.</summary>
        public Vector2Int Cell { get; }

        /// <summary>How much ground it covers.</summary>
        public BuildingFootprint Footprint { get; }

        /// <summary>True when there is a lot here at all.</summary>
        public bool Exists => Number != 0;

        /// <summary>True when this cell is part of the lot.</summary>
        public bool Holds(int column, int row) =>
            column >= Cell.x && column < Cell.x + Footprint.Width
            && row >= Cell.y && row < Cell.y + Footprint.Height;

        /// <summary>
        /// Where a building of this shape stands when it is put on this lot.
        /// </summary>
        /// <remarks>
        /// The middle, rounded down on both axes. Centred rather than cornered because a lot is
        /// bigger than anything below its top level: a level-one farm cornered in a lot would
        /// leave a strip of bare ground along two sides and read as having been put down
        /// carelessly, where the same farm in the middle reads as a farm with room to grow.
        /// Something bigger than the lot gets the lot's own corner, which cannot happen through
        /// the build menu — a building is refused before it gets here — but would otherwise make
        /// this arithmetic hand back a cell outside the site.
        /// </remarks>
        public Vector2Int CornerFor(BuildingFootprint footprint) =>
            new(
                Cell.x + Mathf.Max(0, (Footprint.Width - footprint.Width) / 2),
                Cell.y + Mathf.Max(0, (Footprint.Height - footprint.Height) / 2));

        /// <summary>True when a building of this shape fits on the lot at all.</summary>
        public bool Fits(BuildingFootprint footprint) =>
            footprint.Width <= Footprint.Width && footprint.Height <= Footprint.Height;

        /// <summary>The middle of the lot in world units, for drawing something on it.</summary>
        public Vector2 CentreFrom(Vector2 origin) =>
            new(
                origin.x + Cell.x + (Footprint.Width * 0.5f),
                origin.y + Cell.y + (Footprint.Height * 0.5f));
    }
}
