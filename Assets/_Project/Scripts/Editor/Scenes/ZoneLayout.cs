#nullable enable
using System;
using System.Collections.Generic;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// A named rectangle on one floor of a zone, and what its containers hold.
    /// </summary>
    /// <remarks>
    /// The text map says where things are and the room list says what they are for. Kept as data
    /// beside the map rather than as a character per room: a room is a decision about loot, not
    /// about ground, and moving a wall in the drawing should not mean re-lettering the room.
    /// Edges are inclusive and count in map cells, the way a person reading the text counts them:
    /// column from the left, row from the top.
    /// </remarks>
    public sealed class ZoneRoom
    {
        private readonly string? _theme;

        public ZoneRoom(
            string name,
            int floor,
            int left,
            int top,
            int right,
            int bottom,
            string? lootTable,
            string? theme = null)
        {
            _theme = theme;
            Name = name;
            Floor = floor;
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            LootTable = lootTable;
        }

        /// <summary>What the room is called, in the room list and on its containers.</summary>
        public string Name { get; }

        /// <summary>Which floor it is on, as an index into <see cref="ZoneLayout.Floors"/>.</summary>
        public int Floor { get; }

        /// <summary>The first column of the room.</summary>
        public int Left { get; }

        /// <summary>The first row of the room.</summary>
        public int Top { get; }

        /// <summary>The last column of the room.</summary>
        public int Right { get; }

        /// <summary>The last row of the room.</summary>
        public int Bottom { get; }

        /// <summary>
        /// The id of the loot table its containers draw from, or null for a room with none.
        /// </summary>
        /// <remarks>
        /// An id, not a reference: the table is an asset (<c>Data/Loot/{id}.asset</c>) that is
        /// tuned in the inspector, and the room list must be readable without the editor.
        /// </remarks>
        public string? LootTable { get; }

        /// <summary>
        /// Which set of furniture the room is dressed and its containers drawn from.
        /// </summary>
        /// <remarks>
        /// Separate from <see cref="LootTable"/>, and falling back to it, because what a room
        /// looks like and what a room pays are two decisions with two owners. A loot table is a
        /// zone's balance: the ordinary zones are tuned on the mission's table, dealt round every
        /// container, and giving the chemist a table of its own would change what a day out is
        /// worth as a side effect of wanting cabinets in it. A theme changes only the cabinets.
        /// A room that does carry its own table needs no theme, since the table names the same
        /// kind of room.
        /// </remarks>
        public string? Theme => _theme ?? LootTable;

        /// <summary>Whether a cell on a floor lies inside this room.</summary>
        public bool Contains(int floor, int column, int row) =>
            floor == Floor && column >= Left && column <= Right && row >= Top && row <= Bottom;
    }

    /// <summary>
    /// A zone drawn as one or more floors, one text map each.
    /// </summary>
    /// <remarks>
    /// Every floor is the same size, so a cell means the same place on all of them: that is what
    /// lets a staircase be two characters at the same column and row on two floors and nothing
    /// else. Floors are listed from the lowest up, and the zone starts on <see cref="EntryFloor"/>.
    /// An ordinary zone is a layout with one floor and no rooms, see <see cref="Single"/>.
    /// </remarks>
    public sealed class ZoneLayout
    {
        private readonly bool[] _checkered;

        public ZoneLayout(
            string name,
            IReadOnlyList<string[]> floors,
            IReadOnlyList<string> floorNames,
            int entryFloor,
            IReadOnlyList<ZoneRoom> rooms,
            IReadOnlyList<bool>? checkeredFloors = null,
            int hordeColumn = -1,
            int hordeRow = -1,
            float hordeAcross = 0f,
            float hordeDown = 0f,
            string? boss = null)
        {
            if (floors.Count == 0)
            {
                throw new ArgumentException("A layout needs at least one floor.", nameof(floors));
            }

            if (entryFloor < 0 || entryFloor >= floors.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(entryFloor));
            }

            Name = name;
            Floors = floors;
            FloorNames = floorNames;
            EntryFloor = entryFloor;
            Rooms = rooms;
            HordeColumn = hordeColumn;
            HordeRow = hordeRow;
            HordeAcross = hordeAcross;
            HordeDown = hordeDown;
            Boss = boss;

            _checkered = new bool[floors.Count];
            for (int i = 0; i < floors.Count && checkeredFloors is not null; i++)
            {
                _checkered[i] = i < checkeredFloors.Count && checkeredFloors[i];
            }
        }

        /// <summary>What the zone is called.</summary>
        public string Name { get; }

        /// <summary>
        /// Which kind the map's <c>K</c> marks stand for, or null when the zone has no boss.
        /// </summary>
        /// <remarks>
        /// The marker is deliberately not the kind. A map says where something stands, the way
        /// <c>Z</c> says where zombies stand without saying which; the zone's own list says what.
        /// </remarks>
        public string? Boss { get; }

        /// <summary>The floors, lowest first. Same width and height on all of them.</summary>
        public IReadOnlyList<string[]> Floors { get; }

        /// <summary>What each floor is called, in the same order.</summary>
        public IReadOnlyList<string> FloorNames { get; }

        /// <summary>The floor the squad starts on and the way out is on.</summary>
        public int EntryFloor { get; }

        /// <summary>The map of the floor the squad starts on.</summary>
        public string[] Entry => Floors[EntryFloor];

        /// <summary>Every room, on every floor.</summary>
        public IReadOnlyList<ZoneRoom> Rooms { get; }

        /// <summary>
        /// Where the zombie director stands, as a map cell on the entry floor, or -1 to leave
        /// it at the middle of the map.
        /// </summary>
        public int HordeColumn { get; }

        /// <summary>See <see cref="HordeColumn"/>.</summary>
        public int HordeRow { get; }

        /// <summary>How far the director's rim reaches across, in cells. Zero keeps the default.</summary>
        public float HordeAcross { get; }

        /// <summary>How far the director's rim reaches down, in cells. Zero keeps the default.</summary>
        public float HordeDown { get; }

        /// <summary>Whether the director has a place of its own in this layout.</summary>
        public bool HasHordeSpot => HordeColumn >= 0 && HordeRow >= 0 && HordeAcross > 0f && HordeDown > 0f;

        /// <summary>Whether indoor floor on this floor is drawn as a chequerboard.</summary>
        public bool IsCheckered(int floor) => floor >= 0 && floor < _checkered.Length && _checkered[floor];

        /// <summary>The room a cell is in, or null when it is in none.</summary>
        public ZoneRoom? RoomAt(int floor, int column, int row)
        {
            foreach (ZoneRoom room in Rooms)
            {
                if (room.Contains(floor, column, row))
                {
                    return room;
                }
            }

            return null;
        }

        /// <summary>An ordinary zone: one floor, no rooms.</summary>
        public static ZoneLayout Single(string[] rows) => Single(rows, Array.Empty<ZoneRoom>());

        /// <summary>A zone on one floor with a room list, which is most of them.</summary>
        public static ZoneLayout Single(string[] rows, IReadOnlyList<ZoneRoom> rooms) =>
            new("Zone", new[] { rows }, new[] { "Ground" }, 0, rooms);
    }
}
