#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame.Base
{
    /// <summary>
    /// A claimed plot: which ground can be built on, and what is standing on it.
    /// </summary>
    /// <remarks>
    /// Plain C# with no scene behind it, so the awkward half of base building — does this fit,
    /// what is under it, what happens when it comes down — can be settled in tests rather than
    /// by dragging a barn around with a mouse. PROJECT.md 4.2 asks for free placement on
    /// buildable tiles, which is two questions per cell: may anything stand here, and is
    /// something standing here already.
    /// A rectangle of cells, like every other grid in the game, one world unit to the cell.
    /// Real sites are not rectangles — a petrol station has a forecourt and a shop — but the
    /// parts that are not plot are blocked ground, which is the same answer by a shorter road.
    /// </remarks>
    public sealed class BuildSite
    {
        private readonly bool[] _blocked;
        private readonly int[] _occupant;
        private readonly List<PlacedBuilding> _buildings = new();
        private readonly List<BuildLot> _lots = new();
        private int _nextId = 1;

        /// <param name="origin">The world position of the bottom-left cell's corner.</param>
        /// <param name="width">How many cells across.</param>
        /// <param name="height">How many cells up.</param>
        public BuildSite(Vector2 origin, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(width), $"{width}x{height}", "A site has to have some ground in it.");
            }

            Origin = origin;
            Width = width;
            Height = height;
            _blocked = new bool[width * height];
            _occupant = new int[width * height];
        }

        /// <summary>The world position of the bottom-left corner.</summary>
        public Vector2 Origin { get; }

        /// <summary>The whole plot as a rectangle in world units, for measuring against.</summary>
        public Rect Ground => new Rect(Origin.x, Origin.y, Width, Height);

        /// <summary>How many cells across.</summary>
        public int Width { get; }

        /// <summary>How many cells up.</summary>
        public int Height { get; }

        /// <summary>Everything standing on the site, in the order it went up.</summary>
        public IReadOnlyList<PlacedBuilding> Buildings => _buildings;

        /// <summary>Every building lot on the site, in the order it was marked out.</summary>
        public IReadOnlyList<BuildLot> Lots => _lots;

        /// <summary>
        /// Marks out a place where a building may stand. PROJECT.md 4.2.6.
        /// </summary>
        /// <remarks>
        /// Lots are laid out when the site is, not while it is being played: a plot whose places
        /// to build could appear and vanish is a plot the player cannot plan on. Overlapping
        /// lots are refused rather than tidied, because two lots over the same ground means one
        /// building can take the other's room and the whole promise of a lot is that nothing can.
        /// </remarks>
        /// <returns>The lot's number, or zero when it does not fit or overlaps another.</returns>
        public int AddLot(Vector2Int cell, BuildingFootprint footprint)
        {
            for (int row = 0; row < footprint.Height; row++)
            {
                for (int column = 0; column < footprint.Width; column++)
                {
                    int x = cell.x + column;
                    int y = cell.y + row;
                    if (!Holds(x, y) || LotAt(x, y).Exists)
                    {
                        return 0;
                    }
                }
            }

            var lot = new BuildLot(_lots.Count + 1, cell, footprint);
            _lots.Add(lot);
            return lot.Number;
        }

        /// <summary>The lot this cell belongs to, or one whose <c>Exists</c> is false.</summary>
        public BuildLot LotAt(int column, int row)
        {
            foreach (BuildLot lot in _lots)
            {
                if (lot.Holds(column, row))
                {
                    return lot;
                }
            }

            return default;
        }

        /// <summary>One lot by its number, or one whose <c>Exists</c> is false.</summary>
        public BuildLot Lot(int number) =>
            number >= 1 && number <= _lots.Count ? _lots[number - 1] : default;

        /// <summary>Which building is standing on a lot, or zero while it is free.</summary>
        public int StandingOn(int number)
        {
            BuildLot lot = Lot(number);
            if (!lot.Exists)
            {
                return 0;
            }

            for (int row = 0; row < lot.Footprint.Height; row++)
            {
                for (int column = 0; column < lot.Footprint.Width; column++)
                {
                    int occupant = OccupantAt(lot.Cell.x + column, lot.Cell.y + row);
                    if (occupant != 0)
                    {
                        return occupant;
                    }
                }
            }

            return 0;
        }

        /// <summary>Whether what is being held may go on this lot.</summary>
        public PlacementVerdict CheckLot(int number, BuildingFootprint footprint)
        {
            BuildLot lot = Lot(number);
            if (!lot.Exists)
            {
                return PlacementVerdict.NoLotHere;
            }

            if (!lot.Fits(footprint))
            {
                return PlacementVerdict.TooBigForTheLot;
            }

            if (StandingOn(number) != 0)
            {
                return PlacementVerdict.SomethingIsThere;
            }

            // The ground itself still has the last word. A lot marked over a rock is a mistake
            // in the site's layout, and it should refuse rather than quietly build on the rock.
            return Check(footprint, lot.CornerFor(footprint));
        }

        /// <summary>Puts a building on a lot, in the middle of it.</summary>
        /// <returns>True when it went up; <paramref name="id"/> is zero when it did not.</returns>
        public bool TryPlaceOnLot(
            int number, BuildingFootprint footprint, BuildingDefinition? what, out int id)
        {
            id = 0;
            if (CheckLot(number, footprint) != PlacementVerdict.Ok)
            {
                return false;
            }

            return TryPlace(footprint, Lot(number).CornerFor(footprint), what, out id);
        }

        /// <summary>
        /// Whether something that is placed freely may stand here: on the site, but off the lots.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.4 and 4.2.6: the defence structures go anywhere the lots do not. A
        /// fence built across a lot would wall in the ground a building is going to grow into,
        /// and the player would find that out several levels later.
        /// </remarks>
        public PlacementVerdict CheckOffTheLots(BuildingFootprint footprint, Vector2Int cell)
        {
            for (int row = 0; row < footprint.Height; row++)
            {
                for (int column = 0; column < footprint.Width; column++)
                {
                    if (LotAt(cell.x + column, cell.y + row).Exists)
                    {
                        return PlacementVerdict.GroundIsBlocked;
                    }
                }
            }

            return Check(footprint, cell);
        }

        /// <summary>Marks ground nothing may stand on: rock, water, a road, a standing wall.</summary>
        public void Block(int column, int row, bool blocked = true)
        {
            if (!Holds(column, row))
            {
                return;
            }

            _blocked[Index(column, row)] = blocked;
        }

        /// <summary>True when the ground here is barred, or there is no ground here at all.</summary>
        public bool IsBlocked(int column, int row) =>
            !Holds(column, row) || _blocked[Index(column, row)];

        /// <summary>Which building stands on this cell, or zero for none.</summary>
        public int OccupantAt(int column, int row) =>
            Holds(column, row) ? _occupant[Index(column, row)] : 0;

        /// <summary>True when the site has a cell at these coordinates at all.</summary>
        public bool Holds(int column, int row) =>
            (uint)column < (uint)Width && (uint)row < (uint)Height;

        /// <summary>
        /// Whether a building of this shape may stand with its corner on this cell.
        /// </summary>
        /// <remarks>
        /// Every cell it would cover is checked, not only the corner. Checking one cell is the
        /// bug that lets a four-by-four warehouse hang off the plot by three quarters.
        /// </remarks>
        public PlacementVerdict Check(BuildingFootprint footprint, Vector2Int cell)
        {
            for (int row = 0; row < footprint.Height; row++)
            {
                for (int column = 0; column < footprint.Width; column++)
                {
                    int x = cell.x + column;
                    int y = cell.y + row;

                    if (!Holds(x, y))
                    {
                        return PlacementVerdict.OutsideTheSite;
                    }

                    if (_blocked[Index(x, y)])
                    {
                        return PlacementVerdict.GroundIsBlocked;
                    }

                    if (_occupant[Index(x, y)] != 0)
                    {
                        return PlacementVerdict.SomethingIsThere;
                    }
                }
            }

            return PlacementVerdict.Ok;
        }

        /// <summary>Puts a shape down, for tests and for anything with no asset behind it.</summary>
        public bool TryPlace(BuildingFootprint footprint, Vector2Int cell, out int id) =>
            TryPlace(footprint, cell, null, out id);

        /// <summary>Puts a building down if it fits.</summary>
        /// <returns>True when it went up; <paramref name="id"/> is zero when it did not.</returns>
        public bool TryPlace(
            BuildingFootprint footprint, Vector2Int cell, BuildingDefinition? what, out int id)
        {
            id = 0;
            if (Check(footprint, cell) != PlacementVerdict.Ok)
            {
                return false;
            }

            id = _nextId++;
            Fill(footprint, cell, id);
            _buildings.Add(new PlacedBuilding(id, cell, footprint, what));
            return true;
        }

        /// <summary>
        /// Puts a building back exactly as it stood, at the level it had reached.
        /// </summary>
        /// <remarks>
        /// For a colony coming home from a raid, where the plot is built fresh and what was on
        /// it has to go back on it. Separate from <see cref="TryPlace"/> because placing is
        /// always level one and always costs: a barracks that had been improved twice would
        /// otherwise come back as a hut, and the ladder would have to be climbed and paid for
        /// again every time the squad went out.
        /// The footprint handed in is the shape it had grown to, so the ground it claims is the
        /// ground it was standing on rather than the ground it started on.
        /// </remarks>
        /// <returns>True when it went back up; <paramref name="id"/> is zero when it did not.</returns>
        public bool TryRestore(
            BuildingFootprint footprint,
            Vector2Int cell,
            BuildingDefinition? what,
            int level,
            out int id)
        {
            id = 0;
            if (Check(footprint, cell) != PlacementVerdict.Ok)
            {
                return false;
            }

            id = _nextId++;
            Fill(footprint, cell, id);
            _buildings.Add(new PlacedBuilding(id, cell, footprint, what, level));
            return true;
        }

        /// <summary>
        /// Puts the wave's teeth into something standing on the plot.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.2.4. Only things with hit points can be hurt — a farm is walked round,
        /// a fence is chewed through — and the damage stays on the building rather than being
        /// forgotten at dawn.
        /// The building is not removed when it falls. A gap in a ring has to be a gap the
        /// player can see and pay to close, and a cell that quietly vanished would look like
        /// a fence they had never built.
        /// </remarks>
        /// <returns>True when that hit was the one that broke it.</returns>
        public bool Hurt(int id, int amount)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i].Id != id || !_buildings[i].TakesDamage)
                {
                    continue;
                }

                bool stood = !_buildings[i].IsRubble;
                _buildings[i] = _buildings[i].Hurt(amount);
                return stood && _buildings[i].IsRubble;
            }

            return false;
        }

        /// <summary>Puts one back to its full hit points.</summary>
        /// <returns>False when nothing of that number is standing, or it was never damaged.</returns>
        public bool Mend(int id)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i].Id != id || _buildings[i].Damage == 0)
                {
                    continue;
                }

                _buildings[i] = _buildings[i].Mended();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a building could grow into the shape its next level needs.
        /// </summary>
        /// <remarks>
        /// Its own ground does not count against it — a building growing from three cells wide
        /// to four is standing on three of the four it will need, and checking them as occupied
        /// would make every upgrade impossible.
        /// Growth is up and to the right from the corner it was put down on, so the corner never
        /// moves and a building cannot creep across the plot one level at a time.
        /// </remarks>
        public PlacementVerdict CheckUpgrade(int id, BuildingFootprint grown)
        {
            PlacedBuilding? standing = Find(id);
            if (standing is null)
            {
                return PlacementVerdict.OutsideTheSite;
            }

            Vector2Int cell = CornerForGrowth(standing.Value, grown);
            for (int row = 0; row < grown.Height; row++)
            {
                for (int column = 0; column < grown.Width; column++)
                {
                    int x = cell.x + column;
                    int y = cell.y + row;

                    if (!Holds(x, y))
                    {
                        return PlacementVerdict.OutsideTheSite;
                    }

                    if (_blocked[Index(x, y)])
                    {
                        return PlacementVerdict.GroundIsBlocked;
                    }

                    int occupant = _occupant[Index(x, y)];
                    if (occupant != 0 && occupant != id)
                    {
                        return PlacementVerdict.SomethingIsThere;
                    }
                }
            }

            return PlacementVerdict.Ok;
        }

        /// <summary>Grows a building onto the next rung of its ladder.</summary>
        public bool TryUpgrade(int id, BuildingFootprint grown)
        {
            if (CheckUpgrade(id, grown) != PlacementVerdict.Ok)
            {
                return false;
            }

            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i].Id != id)
                {
                    continue;
                }

                PlacedBuilding was = _buildings[i];
                Vector2Int cell = CornerForGrowth(was, grown);

                // The old shape is released first. Without that, a building that grew in one
                // direction and shrank in another would keep claiming ground it no longer
                // stands on, and nothing could ever be built there again.
                Fill(was.Footprint, was.Cell, 0);
                Fill(grown, cell, id);

                _buildings[i] = new PlacedBuilding(
                    id, cell, grown, was.Definition, was.Level + 1, was.Damage);
                return true;
            }

            return false;
        }

        /// <summary>Finds what is standing under a number.</summary>
        public PlacedBuilding? Find(int id)
        {
            foreach (PlacedBuilding building in _buildings)
            {
                if (building.Id == id)
                {
                    return building;
                }
            }

            return null;
        }

        /// <summary>Takes a building down and gives its ground back.</summary>
        public bool Remove(int id)
        {
            if (id == 0)
            {
                return false;
            }

            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i].Id != id)
                {
                    continue;
                }

                PlacedBuilding gone = _buildings[i];
                Fill(gone.Footprint, gone.Cell, 0);
                _buildings.RemoveAt(i);
                return true;
            }

            return false;
        }

        /// <summary>Which cell a point in the world falls on. May be off the site.</summary>
        public Vector2Int CellAt(Vector2 world) =>
            new(
                Mathf.FloorToInt(world.x - Origin.x),
                Mathf.FloorToInt(world.y - Origin.y));

        /// <summary>Where in the world the bottom-left corner of a cell is.</summary>
        public Vector2 CornerOf(Vector2Int cell) => new(Origin.x + cell.x, Origin.y + cell.y);

        /// <summary>Where in the world the middle of a building on this cell would be.</summary>
        public Vector2 CentreOf(Vector2Int cell, BuildingFootprint footprint) =>
            footprint.CentreFrom(CornerOf(cell));

        /// <summary>
        /// The cell to put a building's corner on so that its middle lands nearest a point.
        /// </summary>
        /// <remarks>
        /// What the mouse actually wants. Dragging a three-by-three shed around by its corner
        /// leaves it trailing a cell and a half behind the pointer, which reads as lag rather
        /// than as holding something.
        /// </remarks>
        public Vector2Int CornerUnder(Vector2 world, BuildingFootprint footprint) =>
            new(
                Mathf.FloorToInt(world.x - Origin.x - (footprint.Width * 0.5f) + 0.5f),
                Mathf.FloorToInt(world.y - Origin.y - (footprint.Height * 0.5f) + 0.5f));

        /// <summary>
        /// Which cell a building's corner moves to when it grows into its next level.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.6. On a lot it is the middle of the lot again, so a building grows
        /// outward from its own centre rather than up and to the right: a farm improved four
        /// times stays where it was put instead of creeping across the lot, and the level-four
        /// farm fills the lot exactly.
        /// Off the lots — a fence, a watchtower, anything placed freely — the corner does not
        /// move at all. It is the only fixed point such a thing has, and moving it would let a
        /// structure walk across the plot one level at a time.
        /// </remarks>
        private Vector2Int CornerForGrowth(PlacedBuilding building, BuildingFootprint grown)
        {
            BuildLot lot = LotAt(building.Cell.x, building.Cell.y);
            return lot.Exists && lot.Fits(grown) ? lot.CornerFor(grown) : building.Cell;
        }

        private void Fill(BuildingFootprint footprint, Vector2Int cell, int id)
        {
            for (int row = 0; row < footprint.Height; row++)
            {
                for (int column = 0; column < footprint.Width; column++)
                {
                    int x = cell.x + column;
                    int y = cell.y + row;
                    if (Holds(x, y))
                    {
                        _occupant[Index(x, y)] = id;
                    }
                }
            }
        }

        private int Index(int column, int row) => (row * Width) + column;
    }
}
