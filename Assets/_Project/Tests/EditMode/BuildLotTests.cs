#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Base;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Building lots: where a building lands on one, and what a lot refuses.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.6. The plot used to be open ground, and where a building went was the
    /// player's problem for twenty levels — a barracks hemmed in on four sides could not be
    /// improved and there was no way to find that out beforehand. Lots trade that for a promise:
    /// the ground a building will need at level four is reserved the moment it goes up. These
    /// cover the arithmetic that promise rests on.
    /// </remarks>
    [TestFixture]
    public sealed class BuildLotTests
    {
        private static readonly BuildingFootprint LotSize = new(5, 6);

        /// <summary>A plot of three lots in a row, the way the base is laid out.</summary>
        private static BuildSite Plotted()
        {
            var site = new BuildSite(Vector2.zero, 19, 8);
            site.AddLot(new Vector2Int(1, 1), LotSize);
            site.AddLot(new Vector2Int(7, 1), LotSize);
            site.AddLot(new Vector2Int(13, 1), LotSize);
            return site;
        }

        private static BuildingDefinition Growing(params (int Width, int Height)[] rungs)
        {
            var what = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new UnityEditor.SerializedObject(what);
            serialized.FindProperty("_displayName").stringValue = "Barracks";

            UnityEditor.SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = rungs.Length;
            for (int i = 0; i < rungs.Length; i++)
            {
                UnityEditor.SerializedProperty rung = levels.GetArrayElementAtIndex(i);
                rung.FindPropertyRelative("_width").intValue = rungs[i].Width;
                rung.FindPropertyRelative("_height").intValue = rungs[i].Height;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return what;
        }

        [Test]
        public void ThePlotKnowsWhichLotACellBelongsTo()
        {
            BuildSite site = Plotted();

            Assert.That(site.Lots.Count, Is.EqualTo(3));
            Assert.That(site.LotAt(1, 1).Number, Is.EqualTo(1), "its own corner");
            Assert.That(site.LotAt(5, 6).Number, Is.EqualTo(1), "its far corner");
            Assert.That(site.LotAt(6, 3).Exists, Is.False, "the path between two lots");
            Assert.That(site.LotAt(7, 3).Number, Is.EqualTo(2));
            Assert.That(site.LotAt(0, 0).Exists, Is.False, "the edge of the plot");
        }

        [Test]
        public void TwoLotsCannotShareGround()
        {
            BuildSite site = Plotted();

            Assert.That(
                site.AddLot(new Vector2Int(4, 1), LotSize),
                Is.Zero,
                "that would overlap the first lot");

            Assert.That(
                site.AddLot(new Vector2Int(17, 1), LotSize),
                Is.Zero,
                "that would hang off the plot");

            Assert.That(site.Lots.Count, Is.EqualTo(3), "neither was marked out");
        }

        [Test]
        public void ASmallBuildingStandsInTheMiddleOfItsLot()
        {
            BuildSite site = Plotted();

            // A level-one building is 3x5 and the lot is 5x6, so there is a cell of margin each
            // side and none above or below.
            Vector2Int corner = site.Lot(1).CornerFor(new BuildingFootprint(3, 5));

            Assert.That(corner, Is.EqualTo(new Vector2Int(2, 1)));
        }

        [Test]
        public void ATopLevelBuildingFillsItsLotExactly()
        {
            BuildSite site = Plotted();

            Assert.That(
                site.Lot(2).CornerFor(new BuildingFootprint(5, 6)),
                Is.EqualTo(new Vector2Int(7, 1)),
                "at 5x6 there is no margin left to centre in");
        }

        [Test]
        public void ALotTakesOneBuildingAndThenRefuses()
        {
            BuildSite site = Plotted();
            BuildingDefinition barracks = Growing((3, 5));
            try
            {
                Assert.That(
                    site.CheckLot(1, barracks.Footprint), Is.EqualTo(PlacementVerdict.Ok));

                Assert.That(
                    site.TryPlaceOnLot(1, barracks.Footprint, barracks, out int id), Is.True);

                Assert.That(site.Find(id)!.Value.Cell, Is.EqualTo(new Vector2Int(2, 1)));
                Assert.That(site.StandingOn(1), Is.EqualTo(id));
                Assert.That(
                    site.CheckLot(1, barracks.Footprint),
                    Is.EqualTo(PlacementVerdict.SomethingIsThere));

                Assert.That(site.StandingOn(2), Is.Zero, "the lot beside it is still free");
            }
            finally
            {
                Object.DestroyImmediate(barracks);
            }
        }

        [Test]
        public void GroundThatIsNotALotIsNotAPlaceToBuild()
        {
            BuildSite site = Plotted();

            // Lot zero is what the placer hands in when the pointer is over no lot at all.
            Assert.That(
                site.CheckLot(0, new BuildingFootprint(3, 5)),
                Is.EqualTo(PlacementVerdict.NoLotHere));

            Assert.That(
                site.CheckLot(9, new BuildingFootprint(3, 5)),
                Is.EqualTo(PlacementVerdict.NoLotHere));
        }

        [Test]
        public void SomethingTooBigForALotIsToldSo()
        {
            BuildSite site = Plotted();

            Assert.That(
                site.CheckLot(1, new BuildingFootprint(6, 6)),
                Is.EqualTo(PlacementVerdict.TooBigForTheLot));
        }

        [Test]
        public void ABuildingGrowsOutwardsFromTheMiddleOfItsLot()
        {
            BuildSite site = Plotted();
            BuildingDefinition barracks = Growing((3, 5), (4, 5), (4, 6), (5, 6));
            try
            {
                site.TryPlaceOnLot(1, barracks.Footprint, barracks, out int id);
                Assert.That(site.Find(id)!.Value.Cell, Is.EqualTo(new Vector2Int(2, 1)));

                // Every rung stays centred, and the top one fills the lot. Growing up and to the
                // right instead would walk the building into the path beside it and, two levels
                // later, into the next lot.
                Assert.That(site.TryUpgrade(id, new BuildingFootprint(4, 5)), Is.True);
                Assert.That(site.Find(id)!.Value.Cell, Is.EqualTo(new Vector2Int(1, 1)));

                Assert.That(site.TryUpgrade(id, new BuildingFootprint(4, 6)), Is.True);
                Assert.That(site.Find(id)!.Value.Cell, Is.EqualTo(new Vector2Int(1, 1)));

                Assert.That(site.TryUpgrade(id, new BuildingFootprint(5, 6)), Is.True);
                Assert.That(site.Find(id)!.Value.Cell, Is.EqualTo(new Vector2Int(1, 1)));
                Assert.That(site.Find(id)!.Value.Level, Is.EqualTo(4));

                // And it is still the only thing on the lot, with its neighbour untouched.
                Assert.That(site.StandingOn(1), Is.EqualTo(id));
                Assert.That(site.OccupantAt(6, 3), Is.Zero, "the path is still a path");
                Assert.That(site.StandingOn(2), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(barracks);
            }
        }

        [Test]
        public void ANeighbourCanNeverBlockAnUpgrade()
        {
            BuildSite site = Plotted();
            BuildingDefinition barracks = Growing((3, 5), (5, 6));
            try
            {
                site.TryPlaceOnLot(1, barracks.Footprint, barracks, out int mine);
                site.TryPlaceOnLot(2, barracks.Footprint, barracks, out int theirs);

                Assert.That(
                    site.CheckUpgrade(mine, new BuildingFootprint(5, 6)),
                    Is.EqualTo(PlacementVerdict.Ok),
                    "the lot next door is somebody else's and still not in the way");

                Assert.That(site.TryUpgrade(mine, new BuildingFootprint(5, 6)), Is.True);
                Assert.That(site.Find(theirs)!.Value.Cell, Is.EqualTo(new Vector2Int(8, 1)));
            }
            finally
            {
                Object.DestroyImmediate(barracks);
            }
        }

        [Test]
        public void AFenceGoesAnywhereTheLotsDoNot()
        {
            BuildSite site = Plotted();
            var oneCell = new BuildingFootprint(1, 1);

            Assert.That(
                site.CheckOffTheLots(oneCell, new Vector2Int(6, 3)),
                Is.EqualTo(PlacementVerdict.Ok),
                "the path between two lots is where a fence goes");

            Assert.That(
                site.CheckOffTheLots(oneCell, new Vector2Int(3, 3)),
                Is.EqualTo(PlacementVerdict.GroundIsBlocked),
                "a fence inside a lot would wall in the ground a building grows into");

            Assert.That(
                site.CheckOffTheLots(oneCell, new Vector2Int(40, 3)),
                Is.EqualTo(PlacementVerdict.OutsideTheSite));
        }
    }
}
