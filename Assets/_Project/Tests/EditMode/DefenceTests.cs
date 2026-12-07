#nullable enable
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Core.Physics;
using ZombieGame.Economy;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The walls: what they stop, what they cost, and how the wave gets through them.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4. A fence is the one building whose whole worth is a question the player
    /// cannot answer by looking at it — how long does this hold — and every one of these is a
    /// piece of that answer. A wall that lets the wave through on the first shove and a wall
    /// that never falls are the same mistake, and both look fine in a screenshot.
    /// </remarks>
    [TestFixture]
    public sealed class DefenceTests
    {
        /// <summary>A structure of one rung, with hit points and a shape.</summary>
        private static BuildingDefinition Structure(
            string name, int hitPoints, BuildingShape shape, int width = 1, int height = 1)
        {
            var what = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new SerializedObject(what);
            serialized.FindProperty("_displayName").stringValue = name;
            serialized.FindProperty("_shape").enumValueIndex = (int)shape;

            SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 1;
            SerializedProperty rung = levels.GetArrayElementAtIndex(0);
            rung.FindPropertyRelative("_width").intValue = width;
            rung.FindPropertyRelative("_height").intValue = height;
            rung.FindPropertyRelative("_hitPoints").intValue = hitPoints;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return what;
        }

        private static (BuildSite Site, int Id) Fenced(
            int hitPoints = 60, BuildingShape shape = BuildingShape.Barrier)
        {
            var site = new BuildSite(Vector2.zero, 8, 8);
            site.TryPlace(
                new BuildingFootprint(1, 1),
                new Vector2Int(2, 2),
                Structure("Wooden Fence", hitPoints, shape),
                out int id);

            return (site, id);
        }

        [Test]
        public void AFenceStartsWhole()
        {
            (BuildSite site, int id) = Fenced();
            PlacedBuilding fence = site.Find(id)!.Value;

            Assert.That(fence.TakesDamage, Is.True, "a fence is something the wave can chew");
            Assert.That(fence.Damage, Is.Zero);
            Assert.That(fence.Standing, Is.EqualTo(1f));
            Assert.That(fence.IsRubble, Is.False);
        }

        [Test]
        public void AFarmIsWalkedRoundRatherThanChewed()
        {
            (BuildSite site, int id) = Fenced(hitPoints: 0, shape: BuildingShape.Room);

            Assert.That(site.Find(id)!.Value.TakesDamage, Is.False);
            Assert.That(site.Hurt(id, 500), Is.False, "nothing with no hit points can fall");
            Assert.That(site.Find(id)!.Value.Damage, Is.Zero);
        }

        [Test]
        public void ChewingShowsAsWhatIsLeftStanding()
        {
            (BuildSite site, int id) = Fenced();

            Assert.That(site.Hurt(id, 15), Is.False, "fifteen of sixty is not through it");
            Assert.That(site.Find(id)!.Value.Standing, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void TheHitThatBreaksItSaysSoExactlyOnce()
        {
            (BuildSite site, int id) = Fenced();

            Assert.That(site.Hurt(id, 59), Is.False);
            Assert.That(site.Hurt(id, 1), Is.True, "that was the one that went through");
            Assert.That(site.Hurt(id, 40), Is.False, "rubble cannot fall twice");
            Assert.That(site.Find(id)!.Value.IsRubble, Is.True);
            Assert.That(site.Find(id)!.Value.Standing, Is.EqualTo(0f));
        }

        [Test]
        public void RubbleKeepsItsGroundUntilSomebodyClearsIt()
        {
            (BuildSite site, int id) = Fenced();
            site.Hurt(id, 100);

            // The cell is still claimed. A fence that quietly vanished when it fell would look
            // to the player like one they had never built, and the morning would have nothing
            // to mend.
            Assert.That(site.OccupantAt(2, 2), Is.EqualTo(id));
            Assert.That(
                site.Check(new BuildingFootprint(1, 1), new Vector2Int(2, 2)),
                Is.EqualTo(PlacementVerdict.SomethingIsThere));
        }

        [Test]
        public void MendingPutsItBackToFull()
        {
            (BuildSite site, int id) = Fenced();
            site.Hurt(id, 100);

            Assert.That(site.Mend(id), Is.True);
            Assert.That(site.Find(id)!.Value.Damage, Is.Zero);
            Assert.That(site.Find(id)!.Value.IsRubble, Is.False);
            Assert.That(site.Mend(id), Is.False, "nothing to mend twice");
        }

        [Test]
        public void ChewingCarriesTheFractionsItCannotSpend()
        {
            (BuildSite site, int id) = Fenced();
            var siege = new WallSiege(site);

            // A tenth of a hit point at a time, which is about what one zombie delivers in one
            // physics step. Rounded away it would be a fence nothing could ever hurt.
            for (int i = 0; i < 9; i++)
            {
                Assert.That(siege.Chew(id, 0.1f), Is.EqualTo(ChewResult.Nothing));
            }

            Assert.That(site.Find(id)!.Value.Damage, Is.Zero);
            Assert.That(siege.Chew(id, 0.1f), Is.EqualTo(ChewResult.Hurt));
            Assert.That(site.Find(id)!.Value.Damage, Is.EqualTo(1));
        }

        [Test]
        public void ACrowdGetsThroughAFenceAndIsCountedOnce()
        {
            (BuildSite site, int id) = Fenced();
            var siege = new WallSiege(site);

            ChewResult last = ChewResult.Nothing;
            for (int i = 0; i < 61; i++)
            {
                ChewResult what = siege.Chew(id, 1f);
                if (what == ChewResult.Broken)
                {
                    last = what;
                }
            }

            Assert.That(last, Is.EqualTo(ChewResult.Broken));
            Assert.That(siege.Broken, Is.EqualTo(1), "one fence, one hole");
            Assert.That(
                siege.Chew(id, 20f),
                Is.EqualTo(ChewResult.Nothing),
                "shoving through the gap is not chewing");
        }

        [Test]
        public void AFenceIsSolidRightAcrossItsCell()
        {
            (BuildSite site, int id) = Fenced();
            var grid = new WallGrid(site.Origin, site.Width, site.Height);
            SiteWalls.Fill(grid, site.Find(id)!.Value);

            Assert.That(grid.IsSolid(new Vector2(2.5f, 2.5f)), Is.True, "the middle of it");
            Assert.That(grid.IsSolid(new Vector2(2.1f, 2.1f)), Is.True, "its near corner");
            Assert.That(grid.IsSolid(new Vector2(3.5f, 2.5f)), Is.False, "the cell beside it");
        }

        [Test]
        public void ARoomKeepsItsDoorwayOpen()
        {
            var site = new BuildSite(Vector2.zero, 8, 8);
            site.TryPlace(
                new BuildingFootprint(3, 2),
                new Vector2Int(1, 1),
                Structure("Barracks", 0, BuildingShape.Room, 3, 2),
                out int id);

            var grid = new WallGrid(site.Origin, site.Width, site.Height);
            SiteWalls.Fill(grid, site.Find(id)!.Value);

            // The door is the middle cell of the front row, the one the colony walks in through.
            // Something hunting a survivor at work has to be able to follow them in.
            Assert.That(grid.IsSolid(new Vector2(2.5f, 1.5f)), Is.False, "the doorway");
            Assert.That(grid.IsSolid(new Vector2(1.5f, 1.5f)), Is.True, "beside the door");
            Assert.That(grid.IsSolid(new Vector2(2.5f, 2.5f)), Is.True, "inside the back wall");
        }

        [Test]
        public void AGateStopsTheWaveAndNotTheColony()
        {
            (BuildSite site, int id) = Fenced(hitPoints: 90, shape: BuildingShape.Gate);
            PlacedBuilding gate = site.Find(id)!.Value;
            var grid = new WallGrid(site.Origin, site.Width, site.Height);
            SiteWalls.Fill(grid, gate);

            Assert.That(gate.IsGate, Is.True);
            Assert.That(gate.HasDoor, Is.False, "a gate is a slab, not a room with a door in it");
            Assert.That(grid.IsSolid(new Vector2(2.5f, 2.5f)), Is.True, "the wave is stopped");
        }

        [Test]
        public void MendingCostsByTheHitPointAndIsNeverFree()
        {
            (BuildSite site, int id) = Fenced();
            site.Hurt(id, 20);

            ResourceAmount[] cost = BuildingMenu.MendCost(site.Find(id)!.Value, 0.25f);
            Assert.That(cost.Length, Is.EqualTo(1));
            Assert.That(cost[0].Kind, Is.EqualTo(ResourceKind.Materials));
            Assert.That(cost[0].Amount, Is.EqualTo(5));

            site.Mend(id);
            site.Hurt(id, 1);
            Assert.That(
                BuildingMenu.MendCost(site.Find(id)!.Value, 0.01f)[0].Amount,
                Is.EqualTo(1),
                "a scratch still costs something");
        }

        [Test]
        public void TheWheelOffersMendBeforeImproveWhileThereIsAHole()
        {
            (BuildSite site, int id) = Fenced();
            site.Hurt(id, 30);

            var stores = new Stockpile();
            stores.Add(ResourceKind.Materials, 100);

            BuildingChoice slice = SliceOf(site, id, stores);
            Assert.That(slice.Title, Is.EqualTo("MEND"));
            Assert.That(slice.Detail, Does.Contain("8"), "thirty hit points at a quarter each");
            Assert.That(slice.Allowed, Is.True);
        }

        [Test]
        public void AColonyWithNoMaterialsIsToldItCannotMend()
        {
            (BuildSite site, int id) = Fenced();
            site.Hurt(id, 60);

            BuildingChoice slice = SliceOf(site, id, new Stockpile());
            Assert.That(slice.Title, Is.EqualTo("MEND"));
            Assert.That(slice.Detail, Does.Contain("REBUILD"), "it is rubble, not a scratch");
            Assert.That(slice.Allowed, Is.False);
        }

        /// <summary>The slice of the wheel that improves, which is also the one that mends.</summary>
        private static BuildingChoice SliceOf(BuildSite site, int id, Stockpile stores)
        {
            foreach (BuildingChoice choice in
                     BuildingMenu.Describe(site, id, null, stores, 0.5f, 0.25f))
            {
                if (choice.Option == BuildingOption.Improve)
                {
                    return choice;
                }
            }

            Assert.Fail("the wheel had no slice for mending");
            return default;
        }
    }
}
