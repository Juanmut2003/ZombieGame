#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Core.Roster;
using ZombieGame.Editor.Content;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Making a character: what the points allow, and what survives being written down.
    /// </summary>
    /// <remarks>
    /// The creator is the one screen where the player is asked to make decisions they cannot
    /// take back, so the rules it enforces have to be the rules — a pool that can be overspent
    /// by holding a button is not a cost, and a sheet that reads back different is a different
    /// person. Both are quiet failures that a screenshot of the menu would never show.
    /// </remarks>
    [TestFixture]
    public sealed class CharacterCreationTests
    {
        private static CreationCatalogue Catalogue()
        {
            CreationCatalogue catalogue = CreationLibrary.Build();
            Assert.That(catalogue, Is.Not.Null, "the creation assets were not written");
            Assert.That(catalogue.Rules, Is.Not.Null, "no rules asset");
            return catalogue;
        }

        private static CreationRules Rules() => Catalogue().Rules!;

        [Test]
        public void TheFiveBackgroundsAreAllThere()
        {
            CreationCatalogue catalogue = Catalogue();

            Assert.That(catalogue.Backgrounds.Count, Is.EqualTo(5), "PROJECT.md 3.2 lists five");
            foreach (BackgroundDefinition past in catalogue.Backgrounds)
            {
                // Each one promises five things. A past with no contact or no passive is a
                // card the player picks for nothing.
                Assert.That(past.Skills.Length, Is.GreaterThan(0), $"{past.Id} has no skills");
                Assert.That(past.Gear.Length, Is.GreaterThan(0), $"{past.Id} has no gear");
                Assert.That(past.Passive, Is.Not.Empty, $"{past.Id} has no passive");
                Assert.That(past.Contact, Is.Not.Empty, $"{past.Id} has nobody who knows them");
            }
        }

        [Test]
        public void EveryTraitGivesSomethingAndCostsSomething()
        {
            CreationCatalogue catalogue = Catalogue();

            Assert.That(catalogue.Traits.Count, Is.GreaterThan(1), "nothing to choose from");
            foreach (TraitDefinition trait in catalogue.Traits)
            {
                // A trait with only an upside is a free point with a name on it.
                Assert.That(trait.Upside, Is.Not.Empty, $"{trait.Id} gives nothing");
                Assert.That(trait.Downside, Is.Not.Empty, $"{trait.Id} costs nothing");
            }
        }

        [Test]
        public void ThePoolCannotBeOverspent()
        {
            CreationRules rules = Rules();
            var creator = new CharacterCreator(null, Catalogue());

            // Held down on one number: the ceiling stops it, not the pool running out.
            for (int press = 0; press < 100; press++)
            {
                creator.Move(CharacterAttribute.Strength, 1);
            }

            Assert.That(creator.Attributes.Strength, Is.EqualTo(rules.Highest));

            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                for (int press = 0; press < 100; press++)
                {
                    creator.Move(attribute, 1);
                }
            }

            Assert.That(rules.Spent(creator.Attributes), Is.EqualTo(rules.Pool));
            Assert.That(creator.PointsLeft, Is.Zero);
        }

        [Test]
        public void APointTakenBackCanBeSpentAgain()
        {
            var creator = new CharacterCreator(null, Catalogue());
            int before = creator.PointsLeft;

            Assert.That(creator.Move(CharacterAttribute.Agility, 1), Is.True);
            Assert.That(creator.PointsLeft, Is.EqualTo(before - 1));

            Assert.That(creator.Move(CharacterAttribute.Agility, -1), Is.True);
            Assert.That(creator.PointsLeft, Is.EqualTo(before));

            // And no further: the floor is the floor, so a refund cannot mint points.
            Assert.That(creator.Move(CharacterAttribute.Agility, -1), Is.False);
            Assert.That(creator.PointsLeft, Is.EqualTo(before));
        }

        [Test]
        public void SurpriseSpendsEverythingAndStaysInsideTheRules()
        {
            CreationRules rules = Rules();
            var creator = new CharacterCreator(null, Catalogue());

            for (int seed = 1; seed < 12; seed++)
            {
                creator.Surprise(seed);

                Assert.That(
                    rules.Spent(creator.Attributes),
                    Is.EqualTo(rules.Pool),
                    $"seed {seed} left points on the table");
                foreach (CharacterAttribute attribute in CharacterAttributes.All)
                {
                    int value = creator.Attributes.Get(attribute);
                    Assert.That(value, Is.InRange(rules.Lowest, rules.Highest));
                }
            }
        }

        [Test]
        public void TheSameSeedRollsTheSameCharacter()
        {
            var first = new CharacterCreator(null, Catalogue());
            var second = new CharacterCreator(null, Catalogue());

            first.Surprise(5);
            second.Surprise(5);

            Assert.That(first.Attributes, Is.EqualTo(second.Attributes));
            Assert.That(first.Trait, Is.EqualTo(second.Trait));
            Assert.That(first.Background, Is.EqualTo(second.Background));
        }

        [Test]
        public void RollingTwiceDoesNotGiveTheSamePersonBack()
        {
            var creator = new CharacterCreator(null, Catalogue());

            var seen = new HashSet<AttributeSpread>();
            for (int seed = 1; seed < 8; seed++)
            {
                creator.Surprise(seed);
                seen.Add(creator.Attributes);
            }

            Assert.That(seen.Count, Is.GreaterThan(3), "every roll is the same person");
        }

        [Test]
        public void ANameIsTrimmedToWhatANameMayBe()
        {
            CreationRules rules = Rules();
            var creator = new CharacterCreator(null, Catalogue());

            creator.Rename(new string('x', rules.NameLimit + 20));

            Assert.That(creator.Name.Length, Is.EqualTo(rules.NameLimit));
        }

        [Test]
        public void SomebodyWhoTypedNothingStillHasAName()
        {
            var sheet = new CharacterSheet(
                "   ", new CharacterBuild("legs_jeans", "body_tank", "head_short"),
                default, null, null);

            Assert.That(sheet.NameOr("Survivor"), Is.EqualTo("Survivor"));
        }

        [Test]
        public void APastLeansTheNumbersWithoutSpendingThePool()
        {
            CreationCatalogue catalogue = Catalogue();
            CreationRules rules = catalogue.Rules!;
            var creator = new CharacterCreator(null, catalogue);

            int spent = rules.Spent(creator.Attributes);
            AttributeSpread played = creator.Played;

            Assert.That(rules.Spent(creator.Attributes), Is.EqualTo(spent), "the past cost points");
            Assert.That(
                played.Total,
                Is.GreaterThan(creator.Attributes.Total),
                "the past left nothing behind");
        }

        [Test]
        public void TheArrowsWalkTheWholeListAndComeBack()
        {
            CreationCatalogue catalogue = Catalogue();
            var creator = new CharacterCreator(null, catalogue);

            string opened = creator.Background;
            for (int step = 0; step < catalogue.Backgrounds.Count; step++)
            {
                creator.CycleBackground(1);
            }

            Assert.That(creator.Background, Is.EqualTo(opened), "the list does not wrap");

            creator.CycleTrait(-1);
            Assert.That(
                creator.Trait,
                Is.EqualTo(catalogue.TraitIds[catalogue.TraitIds.Length - 1]),
                "back from the first does not reach the last");
        }

        [Test]
        public void ASheetComesBackTheSamePerson()
        {
            CreationCatalogue catalogue = Catalogue();
            var creator = new CharacterCreator(null, catalogue);
            creator.Surprise(9);
            creator.Rename("Mara");
            CharacterSheet written = creator.Sheet;

            var reopened = new CharacterCreator(null, catalogue);
            reopened.Open(written);

            Assert.That(reopened.Sheet, Is.EqualTo(written));
        }

        [Test]
        public void ASheetFromAnOlderBuildStillMakesSomebody()
        {
            CreationCatalogue catalogue = Catalogue();
            CreationRules rules = catalogue.Rules!;

            // Numbers past the ceiling and a trait that has been renamed away: a save written
            // before a balance pass has to open as somebody, not as an error.
            var stale = new CharacterSheet(
                "Old Hand",
                new CharacterBuild("legs_jeans", "body_tank", "head_short"),
                AttributeSpread.Flat(99),
                "Trait_ThatIsGone",
                "Background_ThatIsGone");

            var creator = new CharacterCreator(null, catalogue);
            creator.Open(stale);

            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                Assert.That(
                    creator.Attributes.Get(attribute),
                    Is.InRange(rules.Lowest, rules.Highest));
            }

            Assert.That(rules.Spent(creator.Attributes), Is.LessThanOrEqualTo(rules.Pool));
            Assert.That(creator.PickedTrait, Is.Not.Null, "no trait at all");
            Assert.That(creator.PickedBackground, Is.Not.Null, "no past at all");
        }

        [Test]
        public void TakingACharacterKeepsTheWholeSheetAndNotJustTheFace()
        {
            CreationCatalogue catalogue = Catalogue();
            var creator = new CharacterCreator(null, catalogue);
            creator.Surprise(3);
            creator.Rename("Ines");
            creator.Wear(new CharacterBuild("legs_jeans", "body_tank", "head_short"));

            var creation = new CharacterCreation();
            creation.Make(creator.Sheet);

            Assert.That(creation.HasBuild, Is.True);
            Assert.That(creation.Sheet.Name, Is.EqualTo("Ines"));
            Assert.That(creation.Sheet.Attributes, Is.EqualTo(creator.Attributes));
            Assert.That(creation.Sheet.Background, Is.EqualTo(creator.Background));
            Assert.That(creation.Build, Is.EqualTo(creator.Build));

            creation.Clear();
            Assert.That(creation.HasBuild, Is.False);
        }

        [Test]
        public void ACreatorWithNothingToOfferDoesNotThrow()
        {
            // The menu can be opened in the editor before the content has ever been built.
            var creator = new CharacterCreator(null, null);

            Assert.DoesNotThrow(() => creator.Surprise(1));
            Assert.DoesNotThrow(() => creator.Move(CharacterAttribute.Charisma, 1));
            Assert.DoesNotThrow(() => creator.CycleTrait(1));
            Assert.DoesNotThrow(() => creator.CycleBackground(-1));
            Assert.That(creator.Sheet.IsEmpty, Is.True);
        }

        [Test]
        public void TheRulesPullAnImpossibleSpreadBackIntoShape()
        {
            CreationRules rules = Rules();

            AttributeSpread clamped = rules.Clamped(AttributeSpread.Flat(rules.Highest));

            Assert.That(rules.Spent(clamped), Is.LessThanOrEqualTo(rules.Pool));
            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                Assert.That(
                    clamped.Get(attribute),
                    Is.GreaterThanOrEqualTo(rules.Lowest),
                    "cutting the spread back cut somebody below the floor");
            }
        }

        [Test]
        public void EveryAttributeHasAWordForTheRow()
        {
            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                string label = CharacterAttributes.Label(attribute);
                Assert.That(label, Is.Not.Empty);
                Assert.That(label, Is.EqualTo(label.ToUpperInvariant()));
            }

            Assert.That(CharacterAttributes.All.Length, Is.EqualTo(CharacterAttributes.Count));
        }
    }
}
