#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieGame.Core.Rendering;
using ZombieGame.Editor.Art;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Puts furniture in the rooms a zone's map drew.
    /// </summary>
    /// <remarks>
    /// An empty room with one cupboard in it does not read as a room somebody lived in, and the
    /// answer is not to draw a bed into the map: a map is a decision about where people can walk,
    /// and furniture is not. So the dressing is worked out from the room list instead — the same
    /// list that already says what a room is for — and the drawing is left to mean what it means.
    /// Three rules keep it from looking generated. A room gets a **budget** by its size, so a
    /// gallery is furnished and a cell is not; the palette comes from what the room is **for**,
    /// so a kitchen gets a counter and a bedchamber a bed; and the pieces that would be absurd
    /// repeated — a bed, above all — are allowed **once a room**, which is why no chamber in the
    /// castle has three of them.
    /// Furniture is drawn, not solid. What stops people is the drawn map and nothing else, so a
    /// table cannot shut a doorway, trap a squad in a corner or break the way the horde reads the
    /// walls. It stands against a wall wherever there is a wall to stand against, which is both
    /// where furniture goes and where nobody walks.
    /// </remarks>
    internal static class ZoneFurnishing
    {
        /// <summary>What a room may hold at most, however big it is.</summary>
        private const int Most = 5;

        /// <summary>How many cells of floor buy one piece of furniture.</summary>
        private const int CellsPerPiece = 9;

        /// <summary>Pieces that look ridiculous repeated in one room.</summary>
        private static readonly HashSet<string> Once = new()
        {
            "ruins_bed_double", "ruins_bed_bunk", "ruins_bed_hospital", "ruins_counter_wood",
            "ruins_computer_desk", "ruins_lab_bench", "ruins_wheelchair", "ruins_planter",
        };

        /// <summary>
        /// Dresses every room of a zone, and returns how many pieces it put down.
        /// </summary>
        internal static int Dress(Scene scene, ZoneMap map, ZoneLayout layout)
        {
            if (!RuinsArt.IsInstalled || layout.Rooms.Count == 0)
            {
                return 0;
            }

            GameObject parent = SceneBuilder.CreateObject(scene, "Furniture");
            int placed = 0;

            foreach (ZoneRoom room in layout.Rooms)
            {
                if (room.Floor < 0 || room.Floor >= layout.Floors.Count
                    || room.Floor >= map.Floors.Count)
                {
                    continue;
                }

                placed += room.Theme switch
                {
                    "Banquet" => LayTheFeast(parent.transform, map, layout, room),
                    "Throne" => SeatTheThrone(parent.transform, map, layout, room)
                        + DressRoom(parent.transform, map, layout, room),
                    _ => DressRoom(parent.transform, map, layout, room),
                };
            }

            if (placed == 0)
            {
                Object.DestroyImmediate(parent);
            }

            return placed;
        }

        private static int DressRoom(
            Transform parent, ZoneMap map, ZoneLayout layout, ZoneRoom room)
        {
            string[] rows = layout.Floors[room.Floor];
            ZoneFloor floor = map.Floors[room.Floor];

            var againstAWall = new List<Vector2Int>();
            var inTheOpen = new List<Vector2Int>();
            for (int row = room.Top; row <= room.Bottom; row++)
            {
                for (int column = room.Left; column <= room.Right; column++)
                {
                    if (!IsBareFloor(rows, column, row))
                    {
                        continue;
                    }

                    // Not beside a doorway: furniture in a doorway is the one place it reads as
                    // a mistake rather than as a room, and it is where everybody walks.
                    if (NextToADoor(rows, column, row))
                    {
                        continue;
                    }

                    (NextToAWall(rows, column, row) ? againstAWall : inTheOpen)
                        .Add(new Vector2Int(column, row));
                }
            }

            int cells = againstAWall.Count + inTheOpen.Count;
            if (cells == 0)
            {
                return 0;
            }

            int budget = Mathf.Clamp(cells / CellsPerPiece, 1, Most);
            string[] palette = PaletteFor(room);
            var used = new HashSet<string>();
            int placed = 0;

            for (int n = 0; n < budget; n++)
            {
                List<Vector2Int> from = againstAWall.Count > 0 ? againstAWall : inTheOpen;
                if (from.Count == 0)
                {
                    break;
                }

                // Spread along the wall rather than taken in order, so a room is not furnished
                // down one side with the rest of it bare.
                int step = Mathf.Max(1, from.Count / budget);
                int index = Mathf.Min(from.Count - 1, n * step);
                Vector2Int cell = from[index];
                from.RemoveAt(index);

                string? piece = Choose(palette, used, cell, n);
                if (piece is null)
                {
                    continue;
                }

                if (Once.Contains(piece))
                {
                    used.Add(piece);
                }

                Place(parent, piece, floor.Centre(cell.x, cell.y), room.Name);
                placed++;
            }

            return placed;
        }

        /// <summary>
        /// Lays a banquet down both sides of the carpet that runs through the room.
        /// </summary>
        /// <remarks>
        /// The scattering pass above is wrong for a hall, and not by a little: it caps a room
        /// at five pieces and pushes all five against a wall, so the grandest room in the game
        /// came out as four chairs in the corners of an empty floor. A feast is the one piece of
        /// dressing that is an arrangement rather than a scatter — it is laid out along
        /// something, and what it is laid out along is already in the map, because the carpet is.
        /// So the carpet is read back out of the drawing row by row and the tables are set two
        /// cells off it, with seats a cell further out and braziers against the walls. Nothing
        /// here is a hardcoded column: move the carpet in the map and the feast moves with it.
        /// </remarks>
        private static int LayTheFeast(
            Transform parent, ZoneMap map, ZoneLayout layout, ZoneRoom room)
        {
            string[] rows = layout.Floors[room.Floor];
            ZoneFloor floor = map.Floors[room.Floor];
            int placed = 0;

            for (int row = room.Top; row <= room.Bottom; row++)
            {
                if (!CarpetIn(rows, room, row, out int left, out int right))
                {
                    continue;
                }

                // Down the length of the hall: table, table, seat, and round again, so the two
                // sides read as long boards with somebody sat between them rather than as a
                // row of identical objects.
                int along = row - room.Top;
                string[] set = along % 3 == 2 ? RuinsArt.Seats : RuinsArt.Tables;

                placed += PlaceAt(parent, rows, floor, room, set, left - 2, row, 61);
                placed += PlaceAt(parent, rows, floor, room, set, right + 2, row, 62);

                // Light, every fourth row, as far out as the hall goes.
                if (along % 4 == 1)
                {
                    placed += PlaceAt(parent, rows, floor, room, Braziers, left - 5, row, 63);
                    placed += PlaceAt(parent, rows, floor, room, Braziers, right + 5, row, 64);
                }
            }

            return placed;
        }

        /// <summary>
        /// Puts the throne at the head of the carpet, with a light either side of it.
        /// </summary>
        /// <remarks>
        /// The head is the far end from the way in, which on this floor is the end furthest
        /// from the door the carpet comes through — the last row of the room that still has
        /// carpet on it. The ordinary dressing runs afterwards and fills the rest of the hall.
        /// </remarks>
        private static int SeatTheThrone(
            Transform parent, ZoneMap map, ZoneLayout layout, ZoneRoom room)
        {
            string[] rows = layout.Floors[room.Floor];
            ZoneFloor floor = map.Floors[room.Floor];

            int head = -1, left = 0, right = 0;
            for (int row = room.Top; row <= room.Bottom; row++)
            {
                if (CarpetIn(rows, room, row, out int l, out int r))
                {
                    head = row;
                    left = l;
                    right = r;
                }
            }

            if (head < 0)
            {
                return 0;
            }

            int placed = PlaceAt(parent, rows, floor, room, Throne, (left + right) / 2, head, 71);
            placed += PlaceAt(parent, rows, floor, room, Braziers, left - 2, head, 72);
            placed += PlaceAt(parent, rows, floor, room, Braziers, right + 2, head, 73);
            return placed;
        }

        /// <summary>The run of carpet in one row of a room, if it has one.</summary>
        private static bool CarpetIn(
            string[] rows, ZoneRoom room, int row, out int left, out int right)
        {
            left = -1;
            right = -1;
            for (int column = room.Left; column <= room.Right; column++)
            {
                if (At(rows, column, row) != ZoneGround.Carpet)
                {
                    continue;
                }

                if (left < 0)
                {
                    left = column;
                }

                right = column;
            }

            return left >= 0;
        }

        /// <summary>
        /// Stands one piece on a named cell, if the cell is inside the room and free.
        /// </summary>
        /// <returns>One when something was put down, zero otherwise.</returns>
        private static int PlaceAt(
            Transform parent,
            string[] rows,
            ZoneFloor floor,
            ZoneRoom room,
            string[] palette,
            int column,
            int row,
            int salt)
        {
            if (column < room.Left || column > room.Right
                || !IsBareFloor(rows, column, row) || NextToADoor(rows, column, row))
            {
                return 0;
            }

            string? piece = RuinsArt.Variant(palette, column, row, salt);
            if (piece is null)
            {
                return 0;
            }

            Place(parent, piece, floor.Centre(column, row), room.Name);
            return 1;
        }

        /// <summary>What a hall is lit by.</summary>
        private static readonly string[] Braziers = { "ruins_brazier", "ruins_firepit" };

        /// <summary>What a king sits on. The closest thing the set has to a throne.</summary>
        private static readonly string[] Throne = { "ruins_chair_padded" };

        /// <summary>One piece of the palette that this room has not had already.</summary>
        private static string? Choose(
            string[] palette, HashSet<string> used, Vector2Int cell, int salt)
        {
            for (int tries = 0; tries < palette.Length; tries++)
            {
                string? piece = RuinsArt.Variant(palette, cell.x, cell.y, 47 + salt + tries);
                if (piece is not null && !used.Contains(piece))
                {
                    return piece;
                }
            }

            return null;
        }

        /// <summary>
        /// What belongs in a room, from what the room is for.
        /// </summary>
        /// <remarks>
        /// The room's loot table is the only thing a room says about itself, so it is what the
        /// palette is read from. A room with no table is somewhere nobody has named — a corridor,
        /// a hall — and gets the things that end up in one: a chair, a table, and whatever came
        /// off the ceiling.
        /// </remarks>
        private static string[] PaletteFor(ZoneRoom room) => room.Theme switch
        {
            "Bedchamber" => Mix(RuinsArt.Beds, RuinsArt.Fittings, RuinsArt.Seats),
            "Infirmary" => Mix(RuinsArt.Beds, RuinsArt.Fittings),
            "Kitchen" or "Pantry" => Mix(RuinsArt.Tables, RuinsArt.Seats),
            "Library" => Mix(RuinsArt.Tables, RuinsArt.Seats),
            "Throne" or "Chapel" => Mix(RuinsArt.Seats, RuinsArt.Tables),
            "Workshop" => Mix(RuinsArt.Tables, RuinsArt.Wreckage),
            "Armoury" or "Guardroom" => Mix(RuinsArt.Tables, RuinsArt.Seats, RuinsArt.Wreckage),
            "Dungeon" => RuinsArt.Wreckage,
            // Pumps only, and no street furniture mixed in: the forecourt is small, so it gets
            // one or two pieces, and a filling station whose two pieces came out a lamp post and
            // a traffic cone is a car park.
            "Pumps" => RuinsArt.Pumps,
            _ => Mix(RuinsArt.Seats, RuinsArt.Tables, RuinsArt.Wreckage),
        };

        private static string[] Mix(params string[][] sets)
        {
            var all = new List<string>();
            foreach (string[] set in sets)
            {
                all.AddRange(set);
            }

            return all.ToArray();
        }

        private static void Place(Transform parent, string piece, Vector2 at, string room)
        {
            Sprite? drawing = RuinsArt.Named(piece);
            if (drawing is null)
            {
                return;
            }

            var thing = new GameObject($"{room}: {piece}", typeof(SpriteRenderer));
            thing.transform.SetParent(parent, worldPositionStays: false);

            // The sprite is pivoted at its foot, so the object stands on the cell rather than
            // hovering with its middle on it.
            float foot = drawing.pivot.y / drawing.pixelsPerUnit;
            float middle = drawing.rect.height / drawing.pixelsPerUnit / 2f;
            thing.transform.position = new Vector3(at.x, at.y + foot - middle, 0f);

            SpriteRenderer renderer = thing.GetComponent<SpriteRenderer>();
            renderer.sprite = drawing;
            renderer.sortingOrder = SortingBands.ForGround(at.y);
            thing.AddComponent<GroundSorting>();
        }

        /// <summary>
        /// Floor a piece of furniture can stand on, with nothing already standing there.
        /// </summary>
        /// <remarks>
        /// Indoors, carpet, and paving. Paving is in because a forecourt is a room with no roof:
        /// the filling station of every zone is drawn as paved ground, and the pumps standing
        /// about on it are what makes it read as one rather than as a wide pavement. Grass and
        /// road are out — a room is always a drawn rectangle somebody decided on, but furniture
        /// in the middle of a field or a carriageway reads as a fault whatever the rectangle says.
        /// </remarks>
        private static bool IsBareFloor(string[] rows, int column, int row)
        {
            char cell = At(rows, column, row);
            return cell == ZoneGround.Indoors || cell == ZoneGround.Carpet
                || cell == ZoneGround.Pavement;
        }

        private static bool NextToAWall(string[] rows, int column, int row) =>
            ZoneGround.IsSolid(At(rows, column - 1, row))
            || ZoneGround.IsSolid(At(rows, column + 1, row))
            || ZoneGround.IsSolid(At(rows, column, row - 1))
            || ZoneGround.IsSolid(At(rows, column, row + 1));

        private static bool NextToADoor(string[] rows, int column, int row)
        {
            for (int down = -1; down <= 1; down++)
            {
                for (int across = -1; across <= 1; across++)
                {
                    char cell = At(rows, column + across, row + down);
                    if (cell == ZoneGround.Doorway || cell == ZoneGround.Steps
                        || ZoneStairs.IsStair(cell))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static char At(string[] rows, int column, int row) =>
            row >= 0 && row < rows.Length && column >= 0 && column < rows[row].Length
                ? rows[row][column]
                : '#';
    }
}
