#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ZombieGame.Editor.Scenes;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Schloss Schwanstein, checked as a drawing, a graph and a list of rooms.
    /// </summary>
    /// <remarks>
    /// Three floors of eighty by sixty-four characters is too many to proof-read, and the faults
    /// that matter are the ones a reader does not see: a staircase whose other half is one column
    /// out, a vault the squad can never get into, a room that was given a loot table and no
    /// crate. These walk the text the way the squad will.
    /// </remarks>
    [TestFixture]
    public sealed class CastleZoneTests
    {
        private static ZoneLayout Castle => ZoneMaps.Castle;

        private static IReadOnlyList<string[]> Floors => Castle.Floors;

        private static bool Walkable(char marker) => ZoneStairs.IsWalkable(marker);

        private static IEnumerable<(int Floor, int Column, int Row, char Marker)> Cells()
        {
            for (int floor = 0; floor < Floors.Count; floor++)
            {
                for (int row = 0; row < Floors[floor].Length; row++)
                {
                    for (int column = 0; column < Floors[floor][row].Length; column++)
                    {
                        yield return (floor, column, row, Floors[floor][row][column]);
                    }
                }
            }
        }

        private static int CountIn(ZoneRoom room, char marker)
        {
            string[] rows = Floors[room.Floor];
            int count = 0;
            for (int row = room.Top; row <= room.Bottom; row++)
            {
                for (int column = room.Left; column <= room.Right; column++)
                {
                    if (rows[row][column] == marker)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Every cell the squad can be put on, found by walking from the start and taking every
        /// staircase on the way, the way the squad does.
        /// </summary>
        private static HashSet<(int Floor, int Column, int Row)> Reachable()
        {
            (int Floor, int Column, int Row) start = default;
            bool found = false;
            foreach ((int floor, int column, int row, char marker) in Cells())
            {
                if (marker == 'P')
                {
                    start = (floor, column, row);
                    found = true;
                }
            }

            Assert.That(found, Is.True, "the castle has no start");

            var seen = new HashSet<(int, int, int)> { start };
            var queue = new Queue<(int Floor, int Column, int Row)>();
            queue.Enqueue(start);
            int[] across = { 1, -1, 0, 0 };
            int[] down = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                (int floor, int column, int row) = queue.Dequeue();
                string[] rows = Floors[floor];
                var next = new List<(int, int, int)>();

                for (int side = 0; side < 4; side++)
                {
                    int nextColumn = column + across[side];
                    int nextRow = row + down[side];
                    if (nextRow >= 0 && nextRow < rows.Length
                        && nextColumn >= 0 && nextColumn < rows[nextRow].Length
                        && Walkable(rows[nextRow][nextColumn]))
                    {
                        next.Add((floor, nextColumn, nextRow));
                    }
                }

                char here = rows[row][column];
                if (ZoneStairs.IsStair(here))
                {
                    int other = ZoneStairs.TargetFloor(here, floor);
                    if (other >= 0 && other < Floors.Count
                        && ZoneStairs.TryLanding(Floors[other], column, row, out int lc, out int lr))
                    {
                        next.Add((other, lc, lr));
                    }
                }

                foreach ((int, int, int) cell in next)
                {
                    if (seen.Add(cell))
                    {
                        queue.Enqueue(cell);
                    }
                }
            }

            return seen;
        }

        [Test]
        public void EveryFloorIsTheSameSizeAndEveryRowTheSameLength()
        {
            int width = Floors[0][0].Length;
            int height = Floors[0].Length;

            for (int floor = 0; floor < Floors.Count; floor++)
            {
                Assert.That(Floors[floor], Has.Length.EqualTo(height), $"floor {floor} is a different height");
                for (int row = 0; row < Floors[floor].Length; row++)
                {
                    Assert.That(
                        Floors[floor][row],
                        Has.Length.EqualTo(width),
                        $"floor {floor} row {row} is a different length");
                }
            }
        }

        [Test]
        public void ThereAreThreeFloorsAndTheSquadStartsOnTheMiddleOne()
        {
            Assert.That(Floors.Count, Is.EqualTo(3));
            Assert.That(Castle.FloorNames.Count, Is.EqualTo(3));
            Assert.That(Castle.EntryFloor, Is.EqualTo(1));
            Assert.That(Castle.Entry, Is.SameAs(Floors[1]));
        }

        [Test]
        public void NothingYouCanWalkOnTouchesTheEdgeOfAFloorOrTheNothingBeyondIt()
        {
            int[] across = { 1, -1, 0, 0 };
            int[] down = { 0, 0, 1, -1 };

            foreach ((int floor, int column, int row, char marker) in Cells())
            {
                if (!Walkable(marker))
                {
                    continue;
                }

                for (int side = 0; side < 4; side++)
                {
                    int nextColumn = column + across[side];
                    int nextRow = row + down[side];
                    bool outside = nextRow < 0 || nextRow >= Floors[floor].Length
                        || nextColumn < 0 || nextColumn >= Floors[floor][nextRow].Length;
                    Assert.That(outside, Is.False, $"floor {floor} ({column},{row}) is open at the edge");
                    Assert.That(
                        Floors[floor][nextRow][nextColumn],
                        Is.Not.EqualTo(' '),
                        $"floor {floor} ({column},{row}) opens onto the void");
                }
            }
        }

        [Test]
        public void ThereIsOneStartAndAWayOutAndBothAreOnTheGroundFloor()
        {
            int starts = Cells().Count(c => c.Marker == 'P');
            Assert.That(starts, Is.EqualTo(1), "exactly one place to start");
            Assert.That(
                Castle.Entry.Sum(r => r.Count(c => c == 'P')), Is.EqualTo(1), "and it is on the entry floor");
            Assert.That(
                Castle.Entry.Sum(r => r.Count(c => c == 'X')), Is.GreaterThanOrEqualTo(1), "a way out outside");
        }

        [Test]
        public void EveryStairHasItsOtherHalfAtTheSameCellOnTheNextFloor()
        {
            int stairs = 0;
            foreach ((int floor, int column, int row, char marker) in Cells())
            {
                if (!ZoneStairs.IsStair(marker))
                {
                    continue;
                }

                stairs++;
                Assert.That(
                    ZoneStairs.HasCounterpart(Floors, floor, column, row),
                    Is.True,
                    $"the stair at floor {floor} ({column},{row}) has no other half");
            }

            Assert.That(stairs, Is.GreaterThan(0));
        }

        [Test]
        public void EveryStairPutsYouDownOnAWalkableCellThatIsNotAStair()
        {
            foreach ((int floor, int column, int row, char marker) in Cells())
            {
                if (!ZoneStairs.IsStair(marker))
                {
                    continue;
                }

                int other = ZoneStairs.TargetFloor(marker, floor);
                Assert.That(
                    ZoneStairs.TryLanding(Floors[other], column, row, out int landingColumn, out int landingRow),
                    Is.True,
                    $"the stair at floor {floor} ({column},{row}) has nowhere to put you down");

                char landing = Floors[other][landingRow][landingColumn];
                Assert.That(Walkable(landing), Is.True, $"it lands on '{landing}'");
                Assert.That(ZoneStairs.IsStair(landing), Is.False, "and not on another stair");
            }
        }

        [Test]
        public void StairsGoUpAndDownByTheMainStairAndByTheTowersAndTheCellar()
        {
            // Four kinds of staircase, found by what they are in rather than by where they are
            // drawn: a main stair in the great hall, a spiral in each of two towers, and ways down
            // into the cellar.
            int hall = CountStairs(1, ZoneStairs.Up, "Rittersaal");
            int west = CountStairs(1, ZoneStairs.Up, "Westturm");
            int east = CountStairs(1, ZoneStairs.Up, "Ostturm");
            Assert.That(hall, Is.GreaterThan(0), "no main stair up from the great hall");
            Assert.That(west, Is.GreaterThan(0), "no spiral stair in the west tower");
            Assert.That(east, Is.GreaterThan(0), "no spiral stair in the east tower");

            int cellar = Cells().Count(c => c.Floor == 1 && c.Marker == ZoneStairs.Down);
            Assert.That(cellar, Is.GreaterThan(0), "no stair down to the cellar");
            Assert.That(
                Cells().Count(c => c.Floor == 0 && c.Marker == ZoneStairs.Up),
                Is.EqualTo(cellar),
                "the cellar has as many ways up as the ground floor has ways down");
        }

        private static int CountStairs(int floor, char stair, string roomName)
        {
            ZoneRoom? room = Castle.Rooms.FirstOrDefault(r => r.Name == roomName && r.Floor == floor);
            Assert.That(room, Is.Not.Null, $"no room called {roomName}");
            return room == null ? 0 : CountIn(room, stair);
        }

        [Test]
        public void TheSquadCanWalkFromTheStartToTheWayOutAndToEveryContainer()
        {
            HashSet<(int Floor, int Column, int Row)> seen = Reachable();

            foreach ((int floor, int column, int row, char marker) in Cells())
            {
                if (marker == 'X' || marker == 'L')
                {
                    Assert.That(
                        seen.Contains((floor, column, row)),
                        Is.True,
                        $"'{marker}' on floor {floor} at ({column},{row}) cannot be reached from the start");
                }
            }
        }

        [Test]
        public void TheSquadCanWalkToEveryRoomOnEveryFloor()
        {
            HashSet<(int Floor, int Column, int Row)> seen = Reachable();

            foreach (ZoneRoom room in Castle.Rooms)
            {
                string[] rows = Floors[room.Floor];
                bool any = false;
                for (int row = room.Top; row <= room.Bottom && !any; row++)
                {
                    for (int column = room.Left; column <= room.Right && !any; column++)
                    {
                        any = Walkable(rows[row][column]) && seen.Contains((room.Floor, column, row));
                    }
                }

                Assert.That(any, Is.True, $"{room.Name} cannot be reached from the start");
            }
        }

        [Test]
        public void EveryCellInsideARoomThatCanBeStoodOnCanBeReached()
        {
            HashSet<(int Floor, int Column, int Row)> seen = Reachable();

            foreach (ZoneRoom room in Castle.Rooms)
            {
                string[] rows = Floors[room.Floor];
                for (int row = room.Top; row <= room.Bottom; row++)
                {
                    for (int column = room.Left; column <= room.Right; column++)
                    {
                        if (Walkable(rows[row][column]))
                        {
                            Assert.That(
                                seen.Contains((room.Floor, column, row)),
                                Is.True,
                                $"{room.Name} has a pocket nobody can get to at ({column},{row})");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryRoomWithALootTableHasAContainerAndEveryOtherRoomHasNone()
        {
            foreach (ZoneRoom room in Castle.Rooms)
            {
                int crates = CountIn(room, 'L');
                if (room.LootTable is null)
                {
                    Assert.That(crates, Is.Zero, $"{room.Name} has a container and no table to fill it from");
                }
                else
                {
                    Assert.That(crates, Is.GreaterThanOrEqualTo(1), $"{room.Name} has a table and no container");
                }
            }
        }

        [Test]
        public void EveryTableARoomNamesIsOneThereIsASeedFor()
        {
            foreach (ZoneRoom room in Castle.Rooms.Where(r => r.LootTable is not null))
            {
                Assert.That(
                    LootTables.Has(room.LootTable!),
                    Is.True,
                    $"{room.Name} names the table '{room.LootTable}' and there is no such table");
            }

            foreach (string id in LootTables.Ids)
            {
                Assert.That(LootTables.SeedRolls(id), Is.GreaterThan(0), $"the table '{id}' starts empty");
            }
        }

        [Test]
        public void TheRoomsThatAreAskedForExist()
        {
            string[] wanted =
            {
                "Waffenkammer", "Kueche", "Krankenfluegel", "Bibliothek", "Schatzkammer", "Wachstube",
                "Kemenate", "Kapelle", "Schmiede", "Thronsaal",
            };

            foreach (string name in wanted)
            {
                Assert.That(Castle.Rooms.Any(r => r.Name == name), Is.True, $"no room called {name}");
            }
        }

        [Test]
        public void RoomsHaveUniqueNamesStayOnTheMapAndDoNotOverlap()
        {
            Assert.That(
                Castle.Rooms.Select(r => r.Name).Distinct().Count(),
                Is.EqualTo(Castle.Rooms.Count),
                "two rooms share a name");

            int width = Floors[0][0].Length;
            int height = Floors[0].Length;
            foreach (ZoneRoom room in Castle.Rooms)
            {
                Assert.That(room.Floor, Is.InRange(0, Floors.Count - 1), $"{room.Name} is on no floor");
                Assert.That(room.Left, Is.InRange(0, room.Right), $"{room.Name} has its edges the wrong way round");
                Assert.That(room.Top, Is.InRange(0, room.Bottom), $"{room.Name} has its edges the wrong way round");
                Assert.That(room.Right, Is.LessThan(width), $"{room.Name} runs off the map");
                Assert.That(room.Bottom, Is.LessThan(height), $"{room.Name} runs off the map");

                foreach (ZoneRoom other in Castle.Rooms)
                {
                    if (ReferenceEquals(room, other) || room.Floor != other.Floor)
                    {
                        continue;
                    }

                    bool apart = other.Right < room.Left || other.Left > room.Right
                        || other.Bottom < room.Top || other.Top > room.Bottom;
                    Assert.That(apart, Is.True, $"{room.Name} and {other.Name} overlap");
                }
            }
        }

        [Test]
        public void ContainersOutsideEveryRoomAreOnlyTheCarsByTheRoad()
        {
            var strays = Cells()
                .Where(c => c.Marker == 'L' && Castle.RoomAt(c.Floor, c.Column, c.Row) is null)
                .ToList();

            Assert.That(strays, Has.Count.LessThanOrEqualTo(2));
            foreach ((int floor, int column, int row, _) in strays)
            {
                Assert.That(floor, Is.EqualTo(Castle.EntryFloor));
                Assert.That(row, Is.GreaterThan(48), $"a container at ({column},{row}) is in no room");
            }
        }

        [Test]
        public void ThePalasIsALoopOfRoomsAndNotATree()
        {
            // Rooms and doorway cells are the nodes, two cells side by side in different nodes an
            // edge. A tree has one fewer edge than it has nodes; every edge more is a loop.
            string[] rows = Floors[Castle.EntryFloor];
            var parent = new Dictionary<string, string>();

            string Find(string node)
            {
                while (parent[node] != node)
                {
                    parent[node] = parent[parent[node]];
                    node = parent[node];
                }

                return node;
            }

            string NodeAt(int column, int row) =>
                Castle.RoomAt(Castle.EntryFloor, column, row)?.Name ?? $"doorway {column},{row}";

            bool InPalas(int column, int row) => column >= 16 && column <= 63 && row >= 6 && row <= 25;

            var edges = new HashSet<string>();
            for (int row = 6; row <= 25; row++)
            {
                for (int column = 16; column <= 63; column++)
                {
                    if (!Walkable(rows[row][column]))
                    {
                        continue;
                    }

                    string node = NodeAt(column, row);
                    parent.TryAdd(node, node);

                    foreach ((int nextColumn, int nextRow) in new[] { (column + 1, row), (column, row + 1) })
                    {
                        if (!InPalas(nextColumn, nextRow) || !Walkable(rows[nextRow][nextColumn]))
                        {
                            continue;
                        }

                        string other = NodeAt(nextColumn, nextRow);
                        if (other != node)
                        {
                            edges.Add(string.CompareOrdinal(node, other) < 0 ? $"{node}|{other}" : $"{other}|{node}");
                        }
                    }
                }
            }

            foreach (string edge in edges)
            {
                string[] ends = edge.Split('|');
                parent.TryAdd(ends[1], ends[1]);
                parent[Find(ends[0])] = Find(ends[1]);
            }

            int components = parent.Keys.ToList().Select(Find).Distinct().Count();
            int rank = edges.Count - parent.Count + components;

            Assert.That(components, Is.EqualTo(1), "the palas falls into pieces");
            Assert.That(rank, Is.GreaterThanOrEqualTo(1), "the palas is a tree: no way round, only there and back");
        }

        [Test]
        public void TheThroneRoomHasTheStrongestGarrison()
        {
            ZoneRoom throne = Castle.Rooms.First(r => r.Name == "Thronsaal");
            int guards = CountIn(throne, 'Z');

            foreach (ZoneRoom room in Castle.Rooms.Where(r => r != throne))
            {
                Assert.That(CountIn(room, 'Z'), Is.LessThan(guards), $"{room.Name} is guarded as hard as the throne room");
            }
        }

        [Test]
        public void EveryFloorHasZombiePostsAndContainers()
        {
            for (int floor = 0; floor < Floors.Count; floor++)
            {
                Assert.That(Cells().Count(c => c.Floor == floor && c.Marker == 'Z'), Is.GreaterThanOrEqualTo(3));
                Assert.That(Cells().Count(c => c.Floor == floor && c.Marker == 'L'), Is.GreaterThanOrEqualTo(3));
            }
        }

        [Test]
        public void TheBestLootLiesDeeperAndHigher()
        {
            // Not a rule the code enforces, a rule the table has to keep: the throne room and the
            // vault are worth more rounds and salvage than the gatehouse.
            int Worth(string room) => CountIn(Castle.Rooms.First(r => r.Name == room), 'L');
            Assert.That(Worth("Thronsaal"), Is.GreaterThanOrEqualTo(Worth("Wachstube")));
            Assert.That(Worth("Schatzkammer"), Is.GreaterThanOrEqualTo(Worth("Wachstube")));
        }

        [Test]
        public void AFloorsCheckerednessIsOnlyAskedForOfFloorsThatExist()
        {
            Assert.That(Castle.IsCheckered(0), Is.False);
            Assert.That(Castle.IsCheckered(1), Is.True);
            Assert.That(Castle.IsCheckered(2), Is.True);
            Assert.That(Castle.IsCheckered(-1), Is.False);
            Assert.That(Castle.IsCheckered(3), Is.False);
        }

        [Test]
        public void TheDirectorStandsInTheCourtyardOnAFreeCell()
        {
            Assert.That(Castle.HasHordeSpot, Is.True);
            char cell = Castle.Entry[Castle.HordeRow][Castle.HordeColumn];
            Assert.That(Walkable(cell) || cell == ZoneGround.Fountain, Is.True);
        }

        [Test]
        public void AnOrdinaryZoneIsALayoutOfOneFloorAndNoRooms()
        {
            string[] rows = { "###", "#P#", "###" };
            ZoneLayout single = ZoneLayout.Single(rows);

            Assert.That(single.Floors.Count, Is.EqualTo(1));
            Assert.That(single.Entry, Is.SameAs(rows));
            Assert.That(single.Rooms, Is.Empty);
            Assert.That(single.HasHordeSpot, Is.False);
            Assert.That(single.RoomAt(0, 1, 1), Is.Null);
        }

        [Test]
        public void ARoomIsFoundByAnyCellInsideItAndOnlyOnItsOwnFloor()
        {
            var room = new ZoneRoom("Test", 1, 2, 3, 5, 6, "Armoury");
            var layout = new ZoneLayout(
                "Test",
                new[] { new[] { "." }, new[] { "." } },
                new[] { "A", "B" },
                0,
                new[] { room });

            Assert.That(layout.RoomAt(1, 2, 3), Is.SameAs(room));
            Assert.That(layout.RoomAt(1, 5, 6), Is.SameAs(room));
            Assert.That(layout.RoomAt(0, 3, 4), Is.Null);
            Assert.That(layout.RoomAt(1, 6, 6), Is.Null);
        }

        [Test]
        public void TheLandingBesideAStairIsTriedSouthEastWestNorth()
        {
            string[] rows =
            {
                "SSSSS",
                "S.<.S",
                "SSSSS",
            };

            Assert.That(ZoneStairs.TryLanding(rows, 2, 1, out int column, out int row), Is.True);
            Assert.That((column, row), Is.EqualTo((3, 1)), "south is a wall, so the first free side is east");

            string[] boxedIn = { "SSS", "S<S", "SSS" };
            Assert.That(ZoneStairs.TryLanding(boxedIn, 1, 1, out _, out _), Is.False);
        }

        [Test]
        public void ALandingIsNeverAnotherStair()
        {
            string[] rows =
            {
                "SSSSSS",
                "S<<..S",
                "SSSSSS",
            };

            Assert.That(
                ZoneStairs.TryLanding(rows, 1, 1, out _, out _),
                Is.False,
                "the only free side of the first step is the next step, which is no way out");
            Assert.That(ZoneStairs.TryLanding(rows, 2, 1, out int column, out _), Is.True);
            Assert.That(column, Is.EqualTo(3));
        }
    }
}
