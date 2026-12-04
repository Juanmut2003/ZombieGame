#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using ZombieGame.AI;
using ZombieGame.Editor.Scenes;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The Dead King: that there is exactly one of him, that he is standing where the hall leads,
    /// and that nothing else in the castle can turn into him.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §8. Every one of these guards a failure that looks like nothing in the editor.
    /// A second <c>K</c> in the drawing is two kings and no boss fight. A king left in the random
    /// draw is a castle with twenty of him in it, which reads as a bug in the spawner rather than
    /// as a design decision. And a king whose numbers are an ordinary zombie's is a boss the
    /// player kills in four swings without noticing he was one.
    /// </remarks>
    [TestFixture]
    public sealed class BossTests
    {
        private const string ZombieFolder = "Assets/_Project/Data/Zombies";

        private static ZoneLayout Castle => ZoneMaps.Castle;

        private static ZombieDefinition Load(string name)
        {
            var kind = AssetDatabase.LoadAssetAtPath<ZombieDefinition>(
                $"{ZombieFolder}/{name}.asset");
            Assert.That(kind, Is.Not.Null, $"{name}.asset is missing");
            return kind!;
        }

        private static IEnumerable<ZombieDefinition> EveryKind() =>
            AssetDatabase.FindAssets("t:ZombieDefinition", new[] { ZombieFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<ZombieDefinition>)
                .Where(kind => kind != null)!;

        /// <summary>Every cell of the castle that carries the boss marker.</summary>
        private static List<(int Floor, int Column, int Row)> Marks()
        {
            var found = new List<(int, int, int)>();
            IReadOnlyList<string[]> floors = Castle.Floors;
            for (int floor = 0; floor < floors.Count; floor++)
            {
                for (int row = 0; row < floors[floor].Length; row++)
                {
                    for (int column = 0; column < floors[floor][row].Length; column++)
                    {
                        if (floors[floor][row][column] == 'K')
                        {
                            found.Add((floor, column, row));
                        }
                    }
                }
            }

            return found;
        }

        [Test]
        public void TheCastleNamesItsBossAndMarksOneSpotForHim()
        {
            Assert.That(Castle.Boss, Is.EqualTo("King"));

            List<(int Floor, int Column, int Row)> marks = Marks();
            Assert.That(marks, Has.Count.EqualTo(1), "a boss fight wants exactly one boss");
            Assert.That(
                marks[0].Floor,
                Is.EqualTo(Castle.Floors.Count - 1),
                "the King is on the top floor");
        }

        [Test]
        public void AnOrdinaryZoneHasNoBossAndNoMarkForOne()
        {
            Assert.That(ZoneMaps.TownZone.Boss, Is.Null);
            Assert.That(
                ZoneMaps.TownZone.Floors.SelectMany(rows => rows).Any(row => row.Contains('K')),
                Is.False);
        }

        [Test]
        public void TheKingStandsOnTheCarpetInTheThroneHall()
        {
            (int floor, int column, int row) = Marks()[0];
            string[] rows = Castle.Floors[floor];

            ZoneRoom? room = Castle.RoomAt(floor, column, row);
            Assert.That(room?.Name, Is.EqualTo("Thronsaal"));

            // The cell itself is the marker, so the carpet is checked on the cells around it: he
            // is standing in the middle of the runner, not beside it.
            Assert.That(rows[row][column - 1], Is.EqualTo(ZoneGround.Carpet));
            Assert.That(rows[row][column + 1], Is.EqualTo(ZoneGround.Carpet));
            Assert.That(rows[row - 1][column], Is.EqualTo(ZoneGround.Carpet));
            Assert.That(rows[row + 1][column], Is.EqualTo(ZoneGround.Carpet));
        }

        [Test]
        public void OneCarpetRunsFromTheBanquetHallThroughTheDoorToTheThrone()
        {
            ZoneRoom banquet = Castle.Rooms.Single(room => room.Name == "Bankettsaal");
            ZoneRoom throne = Castle.Rooms.Single(room => room.Name == "Thronsaal");
            Assert.That(banquet.Theme, Is.EqualTo("Banquet"));
            Assert.That(banquet.Floor, Is.EqualTo(throne.Floor));

            string[] rows = Castle.Floors[banquet.Floor];
            for (int row = banquet.Top; row <= throne.Bottom; row++)
            {
                string line = rows[row];
                int carpet = line.Count(cell => cell == ZoneGround.Carpet);
                int stairsOrKing = line.Count(cell => ZoneStairs.IsStair(cell) || cell == 'K');

                // Four cells of carpet on every row of the hall, the stairhead and the King's own
                // cell included: both are standing on the runner rather than interrupting it.
                Assert.That(
                    carpet + stairsOrKing,
                    Is.GreaterThanOrEqualTo(4),
                    $"row {row} of the hall breaks the carpet");
            }
        }

        [Test]
        public void TheBanquetHallHoldsNothingWorthOpening()
        {
            ZoneRoom banquet = Castle.Rooms.Single(room => room.Name == "Bankettsaal");
            Assert.That(banquet.LootTable, Is.Null, "the reward is the room past it");

            string[] rows = Castle.Floors[banquet.Floor];
            for (int row = banquet.Top; row <= banquet.Bottom; row++)
            {
                for (int column = banquet.Left; column <= banquet.Right; column++)
                {
                    Assert.That(rows[row][column], Is.Not.EqualTo('L'));
                }
            }
        }

        [Test]
        public void TheKingIsTheOnlyKindACrowdWillNotDraw()
        {
            foreach (ZombieDefinition kind in EveryKind())
            {
                Assert.That(
                    kind.InTheCrowd,
                    Is.EqualTo(kind.DisplayName != "King"),
                    $"{kind.DisplayName} is on the wrong side of the crowd");
            }
        }

        [Test]
        public void TheKingOutlastsAndOutreachesEverythingElse()
        {
            ZombieDefinition king = Load("King");

            foreach (ZombieDefinition kind in EveryKind())
            {
                if (kind.DisplayName == "King")
                {
                    continue;
                }

                Assert.That(
                    king.MaxHealth,
                    Is.GreaterThan(kind.MaxHealth * 3f),
                    $"the King should outlast three {kind.DisplayName}s");
                Assert.That(king.Bite.Damage, Is.GreaterThan(kind.Bite.Damage));
                Assert.That(king.Bite.Reach, Is.GreaterThan(kind.Bite.Reach));
                Assert.That(
                    king.MoveSpeed,
                    Is.LessThan(kind.MoveSpeed),
                    "the whole fight is that there is time to back away from him");
            }
        }

        [Test]
        public void TheKingHasAFaceForEveryWayHeCanTurn()
        {
            ZombieDefinition king = Load("King");
            Assert.That(king.SkinCount, Is.GreaterThan(0), "the King is invisible");

            foreach (ZombieFacing facing in new[]
                     { ZombieFacing.Front, ZombieFacing.Left, ZombieFacing.Right })
            {
                Assert.That(king.SpriteFor(facing), Is.Not.Null, $"{facing}, calm");
                Assert.That(king.SpriteFor(facing, alerted: true), Is.Not.Null, $"{facing}, alerted");
            }
        }

        [Test]
        public void HeIsDrawnTallerThanTheRestOfTheDead()
        {
            float king = Load("King").SpriteFor(ZombieFacing.Front)!.rect.height;

            foreach (ZombieDefinition kind in EveryKind())
            {
                if (kind.DisplayName == "King" || kind.SpriteFor(ZombieFacing.Front) is not { } drawn)
                {
                    continue;
                }

                Assert.That(
                    king,
                    Is.GreaterThan(drawn.rect.height),
                    $"the King is no bigger than a {kind.DisplayName}");
            }
        }
    }
}
