#nullable enable
using NUnit.Framework;
using ZombieGame.Editor.Scenes;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// What the map says a cell is standing on.
    /// </summary>
    /// <remarks>
    /// Written after a play-test: every zombie nest and every crate came out painted as indoor
    /// floor, so the town had lone grey squares lying in the middle of its roads and gardens. The
    /// map was right and the reading of it was wrong, which is exactly the kind of fault a picture
    /// shows and a scene file hides.
    /// </remarks>
    [TestFixture]
    public sealed class ZoneGroundTests
    {
        [Test]
        public void GroundIsWhatTheMapSaysItIs()
        {
            string[] map =
            {
                "grp",
                "grp",
            };

            Assert.That(ZoneGround.Under(map, 0, 0), Is.EqualTo(ZoneGround.Grass));
            Assert.That(ZoneGround.Under(map, 1, 0), Is.EqualTo(ZoneGround.Road));
            Assert.That(ZoneGround.Under(map, 2, 0), Is.EqualTo(ZoneGround.Pavement));
        }

        [Test]
        public void ANestInTheRoadIsStandingOnRoad()
        {
            string[] map =
            {
                "rrrrr",
                "rrZrr",
                "rrrrr",
            };

            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Road));
        }

        [Test]
        public void ACrateInAGardenIsStandingOnGrass()
        {
            string[] map =
            {
                "ggggg",
                "ggLgg",
                "ggggg",
            };

            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Grass));
        }

        [Test]
        public void ACrateOnThePavementDoesNotStandInTheRoad()
        {
            // The awkward case: a pavement cell has a road on one side, so picking the first
            // ground found would put the crate in the carriageway.
            string[] map =
            {
                "rrppg",
                "rrLpg",
                "rrppg",
            };

            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Pavement));
        }

        [Test]
        public void AStartOnANarrowPavementStaysOnThePavement()
        {
            // The town's own layout: one cell of pavement between the road and a terrace. Count
            // all eight neighbours evenly and the diagonals put the squad in the road.
            string[] map =
            {
                "rrrrr",
                "ppPpp",
                "##.##",
            };

            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Pavement));
        }

        [Test]
        public void ACrateInARoomStaysIndoors()
        {
            string[] map =
            {
                "#####",
                "#...#",
                "#.L.#",
                "#...#",
                "#####",
            };

            Assert.That(ZoneGround.Under(map, 2, 2), Is.EqualTo(ZoneGround.Indoors));
        }

        [Test]
        public void AGapInAWallIsADoorway()
        {
            string[] map =
            {
                "ppppp",
                "##.##",
                "#...#",
            };

            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Doorway));
            Assert.That(ZoneGround.Under(map, 2, 2), Is.EqualTo(ZoneGround.Indoors));
        }

        [Test]
        public void OnlyTheSideYouCanSeeGetsAHouseFront()
        {
            string[] map =
            {
                "ppppp",
                "#####",
                "#...#",
                "#####",
                "ppppp",
            };

            // The bottom wall faces the street: that is the frontage.
            Assert.That(ZoneGround.IsFrontWall(map, 2, 3), Is.True);

            // The top wall has the pavement on the wrong side of it.
            Assert.That(ZoneGround.IsFrontWall(map, 2, 1), Is.False);
        }

        [Test]
        public void AGardenWallIsNobodysFrontage()
        {
            // Open on both sides, so there is no building behind it. A house front here would
            // stand in a field with nothing to belong to.
            string[] map =
            {
                "ggggg",
                "#####",
                "ggggg",
            };

            Assert.That(ZoneGround.IsFrontWall(map, 2, 1), Is.False);
        }

        [Test]
        public void TheMiddleOfAStreetCarriesTheLine()
        {
            string[] map =
            {
                "ggrrrgg",
                "ggrrrgg",
                "ggrrrgg",
                "ggrrrgg",
                "ggrrrgg",
            };

            Assert.That(ZoneGround.IsStreetCentre(map, 3, 2, out bool vertical), Is.True);
            Assert.That(vertical, Is.True, "a street running down the map");
            Assert.That(ZoneGround.IsStreetCentre(map, 2, 2, out _), Is.False, "the kerb side");
        }

        [Test]
        public void ACrossingCarriesNoLineAtAll()
        {
            string[] map =
            {
                "ggrrrgg",
                "rrrrrrr",
                "rrrrrrr",
                "rrrrrrr",
                "ggrrrgg",
            };

            // Both readings hold at once in a junction, and a line painted through one reads as
            // two streets drawn over each other.
            Assert.That(ZoneGround.IsStreetCentre(map, 3, 2, out _), Is.False);
        }

        [Test]
        public void ACrossingIsRoadAndStepsArePavement()
        {
            string[] map =
            {
                "#####",
                "pcpsp",
                "#####",
            };

            Assert.That(ZoneGround.Under(map, 1, 1), Is.EqualTo(ZoneGround.Road));
            Assert.That(ZoneGround.Under(map, 3, 1), Is.EqualTo(ZoneGround.Pavement));
        }

        [Test]
        public void ACrateBesideACrossingStandsInTheRoad()
        {
            string[] map =
            {
                "#####",
                "rcLcr",
                "#####",
            };

            // The point of GroundOf: without it the painted crossing says nothing and the crate
            // falls back to indoor floor, in the middle of a street.
            Assert.That(ZoneGround.Under(map, 2, 1), Is.EqualTo(ZoneGround.Road));
        }

        [Test]
        public void ATimberHouseHasAFrontLikeABrickOne()
        {
            string[] map =
            {
                "wwww",
                "wwww",
                "gggg",
            };

            Assert.That(ZoneGround.IsFrontWall(map, 1, 1), Is.True);
            Assert.That(ZoneGround.MaterialAt(map, 1, 1), Is.EqualTo(ZoneGround.Timber));
            Assert.That(ZoneGround.MaterialAt(map, 1, 1), Is.Not.EqualTo(ZoneGround.Brick));
        }

        [Test]
        public void AGarageAndAWeatheredRoofAreStillTheBuilding()
        {
            string[] map =
            {
                "#O##",
                "#A##",
                "gggg",
            };

            Assert.That(ZoneGround.IsWall(map, 1, 0), Is.True);
            Assert.That(ZoneGround.IsWall(map, 1, 1), Is.True);

            // A garage door is not a window, so it is not painted as one.
            Assert.That(ZoneGround.IsFrontWall(map, 1, 1), Is.False);
        }

        [Test]
        public void TheEndsOfAFrontGetAPostAndTheLeftOneIsMirrored()
        {
            string[] map =
            {
                "#####",
                "#####",
                "ggggg",
            };

            Assert.That(ZoneGround.IsFrontEnd(map, 0, 1, out bool leftMirrored), Is.True);
            Assert.That(leftMirrored, Is.True);

            Assert.That(ZoneGround.IsFrontEnd(map, 4, 1, out bool rightMirrored), Is.True);
            Assert.That(rightMirrored, Is.False);

            Assert.That(ZoneGround.IsFrontEnd(map, 2, 1, out _), Is.False);
        }

        [Test]
        public void AFrontWallNeedsSomethingBehindIt()
        {
            string[] map =
            {
                "ggggg",
                "g###g",
                "ggggg",
            };

            // A garden wall one cell thick is open on both sides. A house front painted on it
            // would be a facade standing in a field.
            Assert.That(ZoneGround.IsFrontWall(map, 2, 1), Is.False);
        }

        [Test]
        public void TheOutsideLaneOfAStreetGetsAKerb()
        {
            string[] map =
            {
                "ggrrrpp",
                "ggrrrpp",
                "ggrrrpp",
            };

            // Turns count quarter turns anticlockwise, and the art is drawn with its verge to
            // the east: no turn on the eastern lane, half a turn back on the western one.
            Assert.That(
                ZoneGround.EdgeOfRoad(map, 4, 1, out int east),
                Is.EqualTo(ZoneGround.RoadEdge.KerbLine));
            Assert.That(east, Is.EqualTo(0));

            Assert.That(
                ZoneGround.EdgeOfRoad(map, 2, 1, out int west),
                Is.EqualTo(ZoneGround.RoadEdge.KerbGrass));
            Assert.That(west, Is.EqualTo(2));

            // The middle of the carriageway is not an edge of anything.
            Assert.That(
                ZoneGround.EdgeOfRoad(map, 3, 1, out _),
                Is.EqualTo(ZoneGround.RoadEdge.None));
        }

        [Test]
        public void TheCornersOfAStreetAreKerbsTurning()
        {
            string[] map =
            {
                "ggggg",
                "grrrg",
                "grrrg",
                "ggggg",
            };

            // The curve is drawn with its corner to the north-west, which is where this one is.
            Assert.That(
                ZoneGround.EdgeOfRoad(map, 1, 1, out int northWest),
                Is.EqualTo(ZoneGround.RoadEdge.Curve));
            Assert.That(northWest, Is.EqualTo(0));

            Assert.That(
                ZoneGround.EdgeOfRoad(map, 3, 1, out int northEast),
                Is.EqualTo(ZoneGround.RoadEdge.Curve));
            Assert.That(northEast, Is.EqualTo(3));
        }

        [Test]
        public void AZebraCrossingKeepsItsOwnDrawing()
        {
            string[] map =
            {
                "ggrrrpp",
                "ggcccpp",
                "ggrrrpp",
            };

            // A kerb painted over the stripes would rub them out.
            Assert.That(
                ZoneGround.EdgeOfRoad(map, 4, 1, out _),
                Is.EqualTo(ZoneGround.RoadEdge.None));
        }

        [Test]
        public void TwoLanesOneCellWideMeetAtAJunction()
        {
            string[] map =
            {
                "ggrgg",
                "ggrgg",
                "rrrrr",
                "ggrgg",
                "ggrgg",
            };

            Assert.That(
                ZoneGround.EdgeOfRoad(map, 2, 2, out _),
                Is.EqualTo(ZoneGround.RoadEdge.Junction));
        }

        [Test]
        public void AWallOneCellThickIsAllEaveAndItFacesOutdoors()
        {
            string[] map =
            {
                "ggggg",
                "g###g",
                "g...g",
            };

            Assert.That(
                ZoneGround.ShapeOfRoof(map, 2, 1, out int turns),
                Is.EqualTo(ZoneGround.RoofPiece.Eave));

            // The gutter is drawn to the south, so facing it north is half a turn. Hanging it
            // over the room instead is the one way to get this plainly wrong.
            Assert.That(turns, Is.EqualTo(2));
        }

        [Test]
        public void ABlockWiderThanItIsDeepGetsARidgeAlongIt()
        {
            string[] map =
            {
                "ggggggg",
                "g#####g",
                "g#####g",
                "g#####g",
                "ggggggg",
            };

            Assert.That(
                ZoneGround.ShapeOfRoof(map, 3, 2, out int ridge),
                Is.EqualTo(ZoneGround.RoofPiece.Ridge));
            Assert.That(ridge, Is.EqualTo(1), "a ridge across is the drawn one turned");

            // Where the ridge runs out, the roof is hipped down to a point.
            Assert.That(
                ZoneGround.ShapeOfRoof(map, 2, 2, out int gable),
                Is.EqualTo(ZoneGround.RoofPiece.Gable));
            Assert.That(gable, Is.EqualTo(3));

            // And the outside row is the lower edge of the roof.
            Assert.That(
                ZoneGround.ShapeOfRoof(map, 3, 1, out _),
                Is.EqualTo(ZoneGround.RoofPiece.Eave));
        }

        [Test]
        public void ASquareBlockFoldsDiagonallyFromItsCorners()
        {
            string[] map =
            {
                "ggggggg",
                "g#####g",
                "g#####g",
                "g#####g",
                "g#####g",
                "g#####g",
                "ggggggg",
            };

            Assert.That(
                ZoneGround.ShapeOfRoof(map, 2, 2, out int hip),
                Is.EqualTo(ZoneGround.RoofPiece.Hip));
            Assert.That(hip, Is.EqualTo(0), "the hip is drawn from the north-west corner");

            Assert.That(
                ZoneGround.ShapeOfRoof(map, 4, 2, out int other),
                Is.EqualTo(ZoneGround.RoofPiece.Hip));
            Assert.That(other, Is.EqualTo(3));
        }

        [Test]
        public void ACastleWallIsAWallThatStopsPeopleAndIsDrawnInStone()
        {
            string[] map =
            {
                "ggggg",
                "gSSSg",
                "gSSSg",
                "gSSSg",
                "ggggg",
            };

            Assert.That(ZoneGround.IsWall(map, 2, 2), Is.True);
            Assert.That(ZoneGround.IsSolid(ZoneGround.Stone), Is.True);
            Assert.That(ZoneGround.MaterialAt(map, 2, 2), Is.EqualTo(ZoneGround.Stone));
        }

        [Test]
        public void BrickAndTimberKeepTheirOwnMaterialNextToStone()
        {
            string[] map =
            {
                "gggggg",
                "g##SSg",
                "g##SSg",
                "gggggg",
            };

            Assert.That(ZoneGround.MaterialAt(map, 1, 1), Is.EqualTo(ZoneGround.Brick));
            Assert.That(ZoneGround.MaterialAt(map, 3, 1), Is.EqualTo(ZoneGround.Stone));
        }

        [Test]
        public void ACarpetIsWalkedOverAndLiesOnTheFloorOfItsRoom()
        {
            string[] map =
            {
                "SSSSS",
                "S...S",
                "S.~.S",
                "S...S",
                "SSSSS",
            };

            Assert.That(ZoneGround.IsSolid(ZoneGround.Carpet), Is.False);
            Assert.That(ZoneGround.Under(map, 2, 2), Is.EqualTo(ZoneGround.Indoors));
        }

        [Test]
        public void AFountainStopsPeopleAndStairsDoNot()
        {
            Assert.That(ZoneGround.IsSolid(ZoneGround.Fountain), Is.True);
            Assert.That(ZoneGround.IsSolid(ZoneStairs.Up), Is.False);
            Assert.That(ZoneGround.IsSolid(ZoneStairs.Down), Is.False);
            Assert.That(ZoneGround.IsSolid(ZoneGround.Indoors), Is.False);
            Assert.That(ZoneGround.IsSolid(ZoneGround.Pavement), Is.False);
        }

        [Test]
        public void AStairInARoomStandsOnTheRoomsFloor()
        {
            string[] map =
            {
                "SSSSS",
                "S...S",
                "S.<.S",
                "S...S",
                "SSSSS",
            };

            Assert.That(ZoneGround.Under(map, 2, 2), Is.EqualTo(ZoneGround.Indoors));
        }

        /// <remarks>
        /// The King is drawn as a marker standing in the middle of a four-cell runner. Taking
        /// the ground from the room instead of from the carpet cut a square of bare floor out
        /// of the carpet exactly where the player is meant to be looking.
        /// </remarks>
        [Test]
        public void SomethingStandingOnACarpetKeepsTheCarpet()
        {
            string[] map =
            {
                "SSSSSSS",
                "S.~~~.S",
                "S.~K~.S",
                "S.~~~.S",
                "SSSSSSS",
            };

            Assert.That(ZoneGround.Under(map, 3, 2), Is.EqualTo(ZoneGround.Carpet));

            // And a marker on the bare floor beside it still stands on the floor.
            Assert.That(ZoneGround.Under(map, 1, 2), Is.EqualTo(ZoneGround.Indoors));
        }
    }
}
