#nullable enable
using System.Collections.Generic;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The arithmetic of getting from one floor of a zone to the next.
    /// </summary>
    /// <remarks>
    /// A staircase is two characters, <c>&lt;</c> on the floor it leaves from and <c>&gt;</c> on the
    /// floor above it, at the same column and row. Walking onto one puts the squad on a free cell
    /// next to the other. Kept apart from the scene builder because it is pure map arithmetic and
    /// has to be testable without opening the editor.
    /// </remarks>
    public static class ZoneStairs
    {
        /// <summary>Stairs going up. Their other half, on the floor above, is <see cref="Down"/>.</summary>
        public const char Up = '<';

        /// <summary>Stairs going down. Their other half, on the floor below, is <see cref="Up"/>.</summary>
        public const char Down = '>';

        /// <summary>Whether a map character is either half of a staircase.</summary>
        public static bool IsStair(char marker) => marker == Up || marker == Down;

        /// <summary>The character the other end of a staircase is drawn with.</summary>
        public static char Opposite(char stair) => stair == Up ? Down : Up;

        /// <summary>The floor a staircase leads to, which may not exist.</summary>
        public static int TargetFloor(char stair, int floor) => stair == Up ? floor + 1 : floor - 1;

        /// <summary>
        /// Whether somebody can stand on this character: not a wall, not a prop that stops people,
        /// and not the nothing outside a floor's footprint.
        /// </summary>
        public static bool IsWalkable(char marker) => marker != ' ' && !ZoneGround.IsSolid(marker);

        /// <summary>
        /// Where the squad is put down when it comes out of a staircase: the first free cell
        /// beside it, trying south, east, west and then north.
        /// </summary>
        /// <remarks>
        /// Never another staircase cell. Landing on one would send the squad straight back the way
        /// it came, so a flight of four steps side by side would be four cells of ping-pong.
        /// </remarks>
        /// <param name="rows">The floor the squad arrives on.</param>
        /// <returns>False when the staircase has no free cell next to it.</returns>
        public static bool TryLanding(
            string[] rows, int column, int row, out int landingColumn, out int landingRow)
        {
            // Rows are written downwards, so south is the next row.
            int[] across = { 0, 1, -1, 0 };
            int[] down = { 1, 0, 0, -1 };

            for (int side = 0; side < 4; side++)
            {
                int nextColumn = column + across[side];
                int nextRow = row + down[side];
                if (nextRow < 0 || nextRow >= rows.Length
                    || nextColumn < 0 || nextColumn >= rows[nextRow].Length)
                {
                    continue;
                }

                char cell = rows[nextRow][nextColumn];
                if (IsWalkable(cell) && !IsStair(cell))
                {
                    landingColumn = nextColumn;
                    landingRow = nextRow;
                    return true;
                }
            }

            landingColumn = -1;
            landingRow = -1;
            return false;
        }

        /// <summary>
        /// Whether the staircase drawn at this cell has its other half, on the right floor, at
        /// the same column and row.
        /// </summary>
        public static bool HasCounterpart(
            IReadOnlyList<string[]> floors, int floor, int column, int row)
        {
            char stair = floors[floor][row][column];
            if (!IsStair(stair))
            {
                return false;
            }

            int other = TargetFloor(stair, floor);
            if (other < 0 || other >= floors.Count)
            {
                return false;
            }

            string[] rows = floors[other];
            return row < rows.Length && column < rows[row].Length && rows[row][column] == Opposite(stair);
        }
    }
}
