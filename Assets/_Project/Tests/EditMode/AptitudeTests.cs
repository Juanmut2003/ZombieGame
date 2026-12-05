#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Core.Roster;
using ZombieGame.Editor.Content;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// What the twenty points and the trait are actually worth.
    /// </summary>
    /// <remarks>
    /// This whole layer exists to close one hole: for a long time a player could spend twenty
    /// points, pick a trait and choose a past, and not one number in the game moved. The tests
    /// that matter here are the ones that would catch that happening again — a knack nobody
    /// weighted, a trait with a promise and no price, an attribute that drives nothing.
    /// </remarks>
    [TestFixture]
    public sealed class AptitudeTests
    {
        private static CreationCatalogue Catalogue()
        {
            CreationCatalogue catalogue = CreationLibrary.Build();
            Assert.That(catalogue, Is.Not.Null, "character creation was not written");
            Assert.That(catalogue.Curve, Is.Not.Null, "there is no curve to play a sheet by");
            return catalogue;
        }

        /// <summary>
        /// A sheet with somebody on it.
        /// </summary>
        /// <remarks>
        /// The look matters here even though none of this reads it: a sheet with no parts on it
        /// is not a person, and <see cref="CharacterCreation.Make"/> refuses it. Named parts
        /// that may not exist in the wardrobe are fine — nothing in this fixture draws anybody.
        /// </remarks>
        private static CharacterSheet SheetWith(
            AttributeSpread attributes, TraitDefinition? trait = null) =>
            new(
                string.Empty,
                new CharacterBuild("legs_jeans", "body_flannel", "head_short"),
                attributes,
                trait == null ? null : trait.Id,
                null);

        [Test]
        public void AnOrdinaryPersonChangesNothing()
        {
            AptitudeCurve curve = Catalogue().Curve!;
            var ordinary = new Aptitude(
                SheetWith(AttributeSpread.Flat(curve.Ordinary)), curve);

            // The point of measuring from an ordinary person: every system multiplies its own
            // balanced number by this, so a sheet in the middle has to come out at exactly one
            // or the whole game is quietly retuned by the character screen.
            Assert.That(ordinary.IsOrdinary, Is.True);
            foreach (Knack knack in Knacks.All)
            {
                Assert.That(ordinary.Of(knack), Is.EqualTo(1f).Within(0.0001f));
            }
        }

        [Test]
        public void NobodyIsOrdinaryWithoutACurve()
        {
            var nothing = new Aptitude(SheetWith(AttributeSpread.Flat(10)), null);

            // A zone opened straight from the editor has no catalogue in sight. It should play
            // as the game is tuned rather than refuse to start or silently multiply by zero.
            Assert.That(nothing.IsOrdinary, Is.True);
        }

        [Test]
        public void EveryKnackIsWorthSomething()
        {
            AptitudeCurve curve = Catalogue().Curve!;

            foreach (Knack knack in Knacks.All)
            {
                // A knack with no weight is an attribute the player can pour points into for
                // nothing, which is the exact fault this layer was written to remove.
                Assert.That(
                    curve.PerPoint(knack),
                    Is.GreaterThan(0f),
                    $"{Knacks.Label(knack)} is worth nothing per point");
            }
        }

        [Test]
        public void APointGoesWhereItWasSpentAndNowhereElse()
        {
            AptitudeCurve curve = Catalogue().Curve!;
            AttributeSpread middling = AttributeSpread.Flat(curve.Ordinary);

            foreach (Knack knack in Knacks.All)
            {
                CharacterAttribute feeds = Knacks.Feeds(knack);
                var stronger = new Aptitude(
                    SheetWith(middling.With(feeds, curve.Ordinary + 1)), curve);

                Assert.That(
                    stronger.Of(knack),
                    Is.GreaterThan(1f),
                    $"a point of {CharacterAttributes.Label(feeds)} did nothing");

                foreach (Knack other in Knacks.All)
                {
                    if (Knacks.Feeds(other) == feeds)
                    {
                        continue;
                    }

                    Assert.That(
                        stronger.Of(other),
                        Is.EqualTo(1f).Within(0.0001f),
                        $"a point of {CharacterAttributes.Label(feeds)} moved "
                        + $"{Knacks.Label(other)}");
                }
            }
        }

        [Test]
        public void EveryTraitGivesSomethingAndTakesSomething()
        {
            foreach (TraitDefinition trait in Catalogue().Traits)
            {
                Assert.That(trait, Is.Not.Null);
                Assert.That(trait.Upside, Is.Not.Empty, $"{trait.Id} promises nothing");
                Assert.That(trait.Downside, Is.Not.Empty, $"{trait.Id} costs nothing");

                // A trait is a pair or it is a free point. Both halves have to bite, and they
                // cannot bite the same knack, or they would quietly cancel out.
                Assert.That(trait.Boost, Is.GreaterThan(0f), $"{trait.Id} gives nothing");
                Assert.That(trait.Cost, Is.GreaterThan(0f), $"{trait.Id} takes nothing");
                Assert.That(
                    trait.Boosts,
                    Is.Not.EqualTo(trait.Costs),
                    $"{trait.Id} gives and takes the same thing");
            }
        }

        [Test]
        public void ATraitLandsOnTheTwoThingsItNames()
        {
            CreationCatalogue catalogue = Catalogue();
            AptitudeCurve curve = catalogue.Curve!;
            AttributeSpread middling = AttributeSpread.Flat(curve.Ordinary);

            foreach (TraitDefinition trait in catalogue.Traits)
            {
                var with = new Aptitude(SheetWith(middling, trait), curve, trait);

                Assert.That(
                    with.Of(trait.Boosts),
                    Is.GreaterThan(1f),
                    $"{trait.Id} does not actually help");
                Assert.That(
                    with.Of(trait.Costs),
                    Is.LessThan(1f),
                    $"{trait.Id} does not actually cost anything");
            }
        }

        [Test]
        public void NobodyCanBePushedPastWhatTheGameWasBalancedFor()
        {
            CreationCatalogue catalogue = Catalogue();
            AptitudeCurve curve = catalogue.Curve!;

            foreach (TraitDefinition trait in catalogue.Traits)
            {
                var best = new Aptitude(
                    SheetWith(AttributeSpread.Flat(99), trait), curve, trait);
                var worst = new Aptitude(
                    SheetWith(AttributeSpread.Flat(-99), trait), curve, trait);

                foreach (Knack knack in Knacks.All)
                {
                    Assert.That(best.Of(knack), Is.LessThanOrEqualTo(curve.Most + 0.0001f));
                    Assert.That(
                        worst.Of(knack), Is.GreaterThanOrEqualTo(curve.Least - 0.0001f));
                }
            }
        }

        [Test]
        public void APastReachesTheGameThroughTheNumbersItLeans()
        {
            CreationCatalogue catalogue = Catalogue();
            AptitudeCurve curve = catalogue.Curve!;

            bool anyLean = false;
            foreach (BackgroundDefinition past in catalogue.Backgrounds)
            {
                AttributeSpread leaned = AttributeSpread.Flat(curve.Ordinary).Plus(past.Lean);
                var with = new Aptitude(SheetWith(leaned), curve);

                if (past.Lean.Total == 0)
                {
                    continue;
                }

                anyLean = true;

                // Backgrounds carry their own named passives in PROJECT.md §3.2 and those are
                // not wired yet. What is wired is the lean: a past tilts the six numbers, and
                // now that the six numbers do something, so does the past.
                Assert.That(
                    with.IsOrdinary,
                    Is.False,
                    $"{past.Id} tilts the numbers and changes nothing");
            }

            Assert.That(anyLean, Is.True, "no past leans anything at all");
        }

        [Test]
        public void TheOnlyIdleAttributesAreTheOnesWithNoSystemYet()
        {
            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                bool expected = attribute == CharacterAttribute.Intellect
                                || attribute == CharacterAttribute.Charisma;

                // Not a rule, a reminder. When crafting or trade arrives and one of these is
                // wired up, this test fails and the creator's "(NOT YET)" label comes off in
                // the same change rather than two months later.
                Assert.That(
                    Knacks.Idle(attribute),
                    Is.EqualTo(expected),
                    $"{CharacterAttributes.Label(attribute)} changed what it drives");
            }
        }

        [Test]
        public void TheCreatorAndTheZonePlayTheSameCharacter()
        {
            CreationCatalogue catalogue = Catalogue();
            CharacterSheet sheet = SheetWith(
                AttributeSpread.Flat(catalogue.Curve!.Ordinary)
                    .With(CharacterAttribute.Strength, 9),
                catalogue.Traits.Count > 0 ? catalogue.Traits[0] : null);

            var creation = new CharacterCreation();
            creation.Make(sheet, catalogue);

            // The creator shows a percentage worked out from the catalogue; the zone reads the
            // one on the service. Two routes to the same number is two chances to disagree.
            Aptitude shown = catalogue.AptitudeFor(sheet);
            foreach (Knack knack in Knacks.All)
            {
                Assert.That(
                    creation.Aptitude.Of(knack),
                    Is.EqualTo(shown.Of(knack)).Within(0.0001f),
                    $"{Knacks.Label(knack)} reads differently in the creator and in the zone");
            }

            Assert.That(creation.Aptitude.MeleeDamage, Is.Not.EqualTo(1f));

            creation.Clear();
            Assert.That(creation.Aptitude.IsOrdinary, Is.True, "a cleared sheet still bites");
        }
    }
}
