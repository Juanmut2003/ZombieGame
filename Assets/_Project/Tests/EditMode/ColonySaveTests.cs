#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Core.Roster;
using ZombieGame.Core.Saving;
using ZombieGame.Economy;
using ZombieGame.Editor.Content;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// A colony that survives being closed.
    /// </summary>
    /// <remarks>
    /// The save system itself was finished and tested long before anything used it. What is new,
    /// and what these cover, is the wiring: that the colony and the made character actually hand
    /// over everything they need to come back, and that what comes back is the same colony and
    /// not a near miss. The failures worth catching are quiet ones — a store that is not written,
    /// a building that comes back one cell over, a survivor who returns to the wrong job.
    /// </remarks>
    [TestFixture]
    public sealed class ColonySaveTests
    {
        private const string Slot = "test";

        /// <summary>The one shelf a test writes to and reads back from.</summary>
        private ISaveStore _store = null!;

        [SetUp]
        public void NewShelf() => _store = new InMemorySaveStore();

        /// <summary>A save system with nothing registered, over that same shelf.</summary>
        /// <remarks>
        /// Two of these per test, one writing and one reading, because a system that still
        /// holds the object it wrote would pass every one of these without a file being read
        /// at all. The shelf underneath is shared; the systems above it are not.
        /// </remarks>
        private SaveSystem Over() => new(new UnityJsonSerializer(), _store);

        /// <summary>A building of a kind, with a ladder of square rungs that grow by one.</summary>
        private static BuildingDefinition Building(string name, BuildingCategory kind, int beds = 0)
        {
            var building = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new UnityEditor.SerializedObject(building);
            serialized.FindProperty("_displayName").stringValue = name;
            serialized.FindProperty("_category").enumValueIndex = (int)kind;

            UnityEditor.SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                UnityEditor.SerializedProperty rung = levels.GetArrayElementAtIndex(i);
                rung.FindPropertyRelative("_width").intValue = 2 + i;
                rung.FindPropertyRelative("_height").intValue = 2 + i;
                rung.FindPropertyRelative("_workPosts").intValue = 2;
                rung.FindPropertyRelative("_beds").intValue = beds;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return building;
        }

        private static ColonyRun RunWithSomethingInIt()
        {
            var run = new ColonyRun(new ColonyLedger());

            run.Stores.Set(ResourceKind.Materials, 42);
            run.Stores.Set(ResourceKind.Food, 7);
            run.Stores.Set(ResourceKind.Water, 3);
            run.Stores.Set(ResourceKind.Fuel, 11);
            run.Stores.Set(ResourceKind.Medicine, 6);

            run.DayPassed();
            run.DayPassed();
            run.TrySpendTheDaysRaid();
            run.Bank(5);
            run.Wound.Record(healthLeft: 70f, fullHealth: 120f);

            return run;
        }

        [Test]
        public void AColonyComesBackAsTheSameColony()
        {
            SaveSystem saves = Over();
            ColonyRun written = RunWithSomethingInIt();
            saves.Register(written);
            saves.Save(Slot);

            var read = new ColonyRun(new ColonyLedger());
            SaveSystem reading = Over();
            reading.Register(read);

            Assert.That(reading.Load(Slot).IsSuccess, Is.True);

            Assert.That(read.DaysLived, Is.EqualTo(written.DaysLived));
            Assert.That(read.Hauled, Is.EqualTo(written.Hauled));
            Assert.That(read.LastRaidDay, Is.EqualTo(written.LastRaidDay));

            // A wound outlives the run, so it has to outlive the file too. A save that forgot
            // it would be a free recovery for anybody who quit and came back.
            Assert.That(read.Wound.Missing, Is.EqualTo(written.Wound.Missing));
            Assert.That(read.Wound.IsHurt, Is.True);

            // The trip is part of the day and has to come back spent. Otherwise closing the
            // game and opening it again is a second raid, every day, for free.
            Assert.That(read.CanRaid, Is.EqualTo(written.CanRaid));
            Assert.That(read.HasSnapshot, Is.True, "a restored colony has nothing to rebuild from");
        }

        [Test]
        public void EveryStoreIsWrittenDown()
        {
            SaveSystem saves = Over();
            ColonyRun written = RunWithSomethingInIt();
            saves.Register(written);
            saves.Save(Slot);

            var read = new ColonyRun(new ColonyLedger());
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            // All four, counted off the stockpile's own number of kinds. A save that wrote
            // three of four would look exactly like a colony that had spent the fourth.
            for (int kind = 0; kind < Stockpile.Kinds; kind++)
            {
                Assert.That(
                    read.Stores.AmountOf((ResourceKind)kind),
                    Is.EqualTo(written.Stores.AmountOf((ResourceKind)kind)),
                    $"store {kind} did not survive");
            }
        }

        [Test]
        public void RestoredStoresAreNotTakenForABrandNewColony()
        {
            SaveSystem saves = Over();
            ColonyRun written = RunWithSomethingInIt();
            saves.Register(written);
            saves.Save(Slot);

            var ledger = new ColonyLedger();
            var read = new ColonyRun(ledger);
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            // The base scene fills an unopened ledger from the balance config as it comes up,
            // which is how a new colony gets its starting materials. A ledger that came out of
            // a save file still looking new would have everything the player saved up over
            // forty days replaced by day one's amounts, silently, on the way back in.
            Assert.That(ledger.Opened, Is.True, "a restored colony looks like a new one");
        }

        [Test]
        public void ARestoredCharacterIsStillWorthWhatTheyWereWorth()
        {
            CreationCatalogue catalogue = CreationLibrary.Build();
            Assume.That(catalogue, Is.Not.Null);

            var sheet = new CharacterSheet(
                "Hedda",
                new CharacterBuild("legs_jeans", "body_flannel", "head_short"),
                AttributeSpread.Flat(4).With(CharacterAttribute.Strength, 9),
                null,
                null);

            var made = new CharacterCreation();
            made.Make(sheet, catalogue);
            Assume.That(made.Aptitude.IsOrdinary, Is.False, "the sheet was not worth anything");

            SaveSystem saves = Over();
            saves.Register(made);
            saves.Save(Slot);

            // Told once, before the load, which is the whole reason the service keeps the
            // catalogue rather than taking it with every sheet. A character read out of a file
            // arrives as six numbers and two ids; without this the colony would come back run
            // by somebody with the player's name and nobody's strength.
            var read = new CharacterCreation();
            read.Knows(catalogue);

            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            Assert.That(read.HasBuild, Is.True);
            Assert.That(
                read.Aptitude.MeleeDamage,
                Is.EqualTo(made.Aptitude.MeleeDamage).Within(0.0001f),
                "their strength stopped counting the moment the game was closed");
        }

        [Test]
        public void ThePlotGoesThroughAFileAndBackOntoTheGround()
        {
            BuildingDefinition barracks = Building("Barracks", BuildingCategory.Barracks, beds: 4);
            BuildingDefinition farm = Building("Farm", BuildingCategory.Farm);
            var catalogue = new List<BuildingDefinition> { barracks, farm };

            var plot = new BuildSite(Vector2.zero, 12, 12);
            plot.TryPlace(new BuildingFootprint(2, 2), new Vector2Int(1, 1), barracks, out int id);
            plot.TryPlace(new BuildingFootprint(3, 2), new Vector2Int(6, 4), farm, out _);
            plot.TryUpgrade(id, new BuildingFootprint(3, 3));

            ColonyRun written = RunWithSomethingInIt();
            written.Capture(plot, colony: null, written.DaysLived);

            SaveSystem saves = Over();
            saves.Register(written);
            saves.Save(Slot);

            var read = new ColonyRun(new ColonyLedger());
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            // Onto a plot that has never been built on, the way a colony arrives from a save
            // file: the scene is new, so going through the file has to leave records the site
            // can rebuild from. A record that survived the trip in name only would pass a
            // field-by-field comparison and still put nothing on the ground.
            var raised = new BuildSite(Vector2.zero, 12, 12);
            read.Restore(raised, new Colony(raised), catalogue);

            Assert.That(raised.Buildings.Count, Is.EqualTo(2), "something did not come back");
            Assert.That(raised.Buildings[0].Cell, Is.EqualTo(new Vector2Int(1, 1)), "it moved");
            Assert.That(raised.Buildings[0].Definition, Is.SameAs(barracks), "it came back as something else");
            Assert.That(
                raised.Buildings[0].Footprint,
                Is.EqualTo(new BuildingFootprint(3, 3)),
                "the improved barracks came back as a hut");
            Assert.That(raised.Buildings[0].Level, Is.EqualTo(2), "a building lost a rung");
            Assert.That(raised.Buildings[1].Cell, Is.EqualTo(new Vector2Int(6, 4)));
            Assert.That(raised.Buildings[1].Definition, Is.SameAs(farm));
        }

        [Test]
        public void SurvivorsComeBackInOrderAndInTheirOwnJobs()
        {
            BuildingDefinition farm = Building("Farm", BuildingCategory.Farm);
            var catalogue = new List<BuildingDefinition> { farm };

            var plot = new BuildSite(Vector2.zero, 12, 12);
            plot.TryPlace(new BuildingFootprint(2, 2), new Vector2Int(1, 1), farm, out int field);

            var colony = new Colony(plot);
            colony.AddFounder("Ada");
            colony.Assign(colony.AddFounder("Bram").Id, field);
            colony.AddFounder("Cato");

            ColonyRun written = RunWithSomethingInIt();
            written.Capture(plot, colony, written.DaysLived);

            SaveSystem saves = Over();
            saves.Register(written);
            saves.Save(Slot);

            var read = new ColonyRun(new ColonyLedger());
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            var raised = new BuildSite(Vector2.zero, 12, 12);
            var home = new Colony(raised);
            read.Restore(raised, home, catalogue);

            Assert.That(home.People.Count, Is.EqualTo(3), "somebody was left in the old colony");
            Assert.That(home.People[0].Name, Is.EqualTo("Ada"));
            Assert.That(home.People[1].Name, Is.EqualTo("Bram"));
            Assert.That(home.People[2].Name, Is.EqualTo("Cato"));

            // The one who had a job still has it. A survivor remembers the number of the
            // building they work in, and the site hands those numbers out in the order things
            // are placed, so a file that reorders either list puts the farmhand in the armoury.
            Assert.That(home.WorkersAt(field), Is.EqualTo(1), "the farm came back empty");
            Assert.That(home.People[1].Workplace, Is.EqualTo(field), "Bram came back to the wrong job");
            Assert.That(home.People[0].Workplace, Is.EqualTo(0), "Ada came back with a job she never had");
        }

        [Test]
        public void TheCharacterThePlayerMadeComesBackToo()
        {
            var made = new CharacterCreation();
            var sheet = new CharacterSheet(
                "Hedda",
                new CharacterBuild("legs_jeans", "body_flannel", "head_short"),
                AttributeSpread.Flat(4).With(CharacterAttribute.Strength, 9),
                "Trait_PackRat",
                "Background_Mechanic");
            made.Make(sheet, null);

            SaveSystem saves = Over();
            saves.Register(made);
            saves.Save(Slot);

            var read = new CharacterCreation();
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            Assert.That(read.HasBuild, Is.True, "the colony came back without its leader");
            Assert.That(read.Sheet.Name, Is.EqualTo("Hedda"));
            Assert.That(read.Sheet.Build, Is.EqualTo(sheet.Build), "they came back wearing something else");
            Assert.That(read.Sheet.Attributes, Is.EqualTo(sheet.Attributes));
            Assert.That(read.Sheet.Trait, Is.EqualTo("Trait_PackRat"));
            Assert.That(read.Sheet.Background, Is.EqualTo("Background_Mechanic"));
        }

        [Test]
        public void ASaveWithNobodyInItDoesNotInventSomebody()
        {
            var empty = new CharacterCreation();

            SaveSystem saves = Over();
            saves.Register(empty);
            saves.Save(Slot);

            var read = new CharacterCreation();
            SaveSystem reading = Over();
            reading.Register(read);
            reading.Load(Slot);

            // An empty slice is what a save written before anybody was made looks like. It has
            // to stay empty: a character with no parts on them cannot be drawn, and restoring
            // one would put an invisible figure into the zone.
            Assert.That(read.HasBuild, Is.False);
            Assert.That(read.Aptitude.IsOrdinary, Is.True);
        }

        [Test]
        public void ASlotThatWasNeverWrittenIsNotAnError()
        {
            SaveSystem saves = Over();
            saves.Register(new ColonyRun(new ColonyLedger()));

            LoadResult result = saves.Load("nothing-here");

            // The expected shape of trouble. A first launch asks this question, and it has to
            // come back as an answer the menu can grey a button with, not as an exception.
            Assert.That(result.Status, Is.EqualTo(LoadStatus.SlotNotFound));
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void TheTwoSystemsDoNotFightOverTheSameKey()
        {
            SaveSystem saves = Over();
            saves.Register(new ColonyRun(new ColonyLedger()));
            saves.Register(new CharacterCreation());

            // Both are in every save file. If they ever shared a key one would silently
            // overwrite the other, which is why the save system refuses it outright.
            Assert.That(saves.RegisteredCount, Is.EqualTo(2));
        }
    }
}
