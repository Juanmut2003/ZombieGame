#nullable enable
using UnityEngine;

namespace ZombieGame.Base
{
    /// <summary>One building standing on the site.</summary>
    public readonly struct PlacedBuilding
    {
        public PlacedBuilding(
            int id,
            Vector2Int cell,
            BuildingFootprint footprint,
            BuildingDefinition? definition,
            int level = 1,
            int damage = 0)
        {
            Id = id;
            Cell = cell;
            Footprint = footprint;
            Definition = definition;
            Level = level < 1 ? 1 : level;
            Damage = damage < 0 ? 0 : damage;
        }

        /// <summary>
        /// Its number on this site. Counts from one, so that zero means "nothing here".
        /// </summary>
        public int Id { get; }

        /// <summary>The cell its bottom-left corner stands on.</summary>
        public Vector2Int Cell { get; }

        /// <summary>
        /// How much ground it covers, as it stands — already turned if it was turned.
        /// </summary>
        public BuildingFootprint Footprint { get; }

        /// <summary>What it is, when it was placed as something rather than as a shape.</summary>
        public BuildingDefinition? Definition { get; }

        /// <summary>Which rung of its ladder it is standing on. Counts from one.</summary>
        public int Level { get; }

        /// <summary>
        /// How much chewing it has already taken. Survives the night it was done in.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.2.4: a fence that held last night at a quarter of its hit points is
        /// still at a quarter this morning. Damage that healed at dawn would make the first
        /// night the only one that ever mattered.
        /// </remarks>
        public int Damage { get; }

        /// <summary>What it is to anything trying to walk through it.</summary>
        public BuildingShape Shape =>
            Definition == null ? BuildingShape.Room : Definition.Shape;

        /// <summary>True when it is a room with a doorway rather than a solid slab.</summary>
        public bool HasDoor => Shape == BuildingShape.Room;

        /// <summary>True when the colony walks through it and the wave does not.</summary>
        public bool IsGate => Shape == BuildingShape.Gate;

        /// <summary>What it is now, at the level it has reached.</summary>
        public BuildingLevel? Rung => Definition == null ? null : Definition.Level(Level);

        /// <summary>How much chewing it takes in all, or zero for anything the wave walks round.</summary>
        public int HitPoints => Rung is null ? 0 : Rung.HitPoints;

        /// <summary>True for something the wave stops to attack rather than walking round.</summary>
        public bool TakesDamage => HitPoints > 0;

        /// <summary>How much of it is left, as a fraction. One when untouched.</summary>
        public float Standing =>
            HitPoints <= 0 ? 1f : Mathf.Clamp01((HitPoints - Damage) / (float)HitPoints);

        /// <summary>True once the wave is through it.</summary>
        public bool IsRubble => TakesDamage && Damage >= HitPoints;

        /// <summary>The same building, having taken a hit.</summary>
        public PlacedBuilding Hurt(int amount) =>
            new(Id, Cell, Footprint, Definition, Level, Damage + Mathf.Max(0, amount));

        /// <summary>The same building, mended.</summary>
        public PlacedBuilding Mended() => new(Id, Cell, Footprint, Definition, Level);
    }
}
