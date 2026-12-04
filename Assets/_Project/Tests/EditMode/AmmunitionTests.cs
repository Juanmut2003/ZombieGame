#nullable enable
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ZombieGame.Combat;
using ZombieGame.Core.Config;
using ZombieGame.Economy;
using ZombieGame.Missions;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Rounds as the sixth store: packed, spent, found, and handed back in.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. What is worth asserting is that the loop closes — a round leaves the
    /// stores, lives in the pockets, and either comes home or does not — rather than that today's
    /// numbers are today's numbers. The one exception is the shipped mission assets, which are
    /// checked for paying *something*, because a zone that pays no rounds at all turns the gun
    /// back into a one-way door.
    /// </remarks>
    [TestFixture]
    public sealed class AmmunitionTests
    {
        private static readonly string[] MissionPaths =
        {
            "Assets/_Project/Data/Missions/TownRun.asset",
            "Assets/_Project/Data/Missions/DepotRun.asset",
            "Assets/_Project/Data/Missions/FarmRun.asset",
        };

        [Test]
        public void RoundsAreAStoreLikeTheRest()
        {
            var stores = new Stockpile();

            stores.Add(ResourceKind.Rounds, 40);

            Assert.That(stores.AmountOf(ResourceKind.Rounds), Is.EqualTo(40));
            Assert.That(stores.TrySpend(ResourceKind.Rounds, 41), Is.False, "spent what was not there");
            Assert.That(stores.TrySpend(ResourceKind.Rounds, 40), Is.True);
            Assert.That(
                (int)ResourceKind.Rounds,
                Is.LessThan(Stockpile.Kinds),
                "the stockpile cannot hold the last kind in the enum");
        }

        /// <summary>
        /// Every store has a readout of its own, which is the bug the sixth store found: the
        /// base HUD used to route medicine onto the fuel line, so the two overwrote each other.
        /// </summary>
        [Test]
        public void EveryStoreIsNamedAndNoTwoShareAName()
        {
            string[] shortNames = Enumerable.Range(0, Stockpile.Kinds)
                .Select(kind => ResourceNames.Short((ResourceKind)kind))
                .ToArray();
            string[] longNames = Enumerable.Range(0, Stockpile.Kinds)
                .Select(kind => ResourceNames.Long((ResourceKind)kind))
                .ToArray();

            Assert.That(shortNames, Is.Unique, "two stores share a short name");
            Assert.That(longNames, Is.Unique, "two stores share a HUD line");
            Assert.That(shortNames, Has.None.Empty);
            Assert.That(ResourceNames.Long(ResourceKind.Rounds), Is.EqualTo("ROUNDS"));
        }

        [Test]
        public void TheYardPacksTheRoundsAndTheSquadHandsBackWhatIsLeft()
        {
            var trip = new RaidTrip();

            trip.Leave("Base", medkits: 2, hurt: 0f, rounds: 48);

            Assert.That(trip.Rounds, Is.EqualTo(48), "the squad drove out with nothing in its pockets");

            trip.Report("Town Run", new[] { new ResourceAmount(ResourceKind.Food, 5) },
                medkitsLeft: 2, hurt: 0f, roundsLeft: 11);

            Assert.That(trip.Rounds, Is.EqualTo(11), "a spent round came home anyway");
        }

        [Test]
        public void ARunThatEndsBadlyLosesWhatWasInThePockets()
        {
            var trip = new RaidTrip();
            trip.Leave("Base", medkits: 1, hurt: 0f, rounds: 48);

            // What MissionEndFlow reports for a squad that did not reach the extraction point.
            trip.Report("Town Run", System.Array.Empty<ResourceAmount>(),
                medkitsLeft: 0, hurt: 60f, roundsLeft: 0);

            Assert.That(trip.Rounds, Is.Zero);
        }

        [Test]
        public void RoundsTheSquadDidNotTakeStayInTheStores()
        {
            var trip = new RaidTrip();

            trip.Leave("Base");

            Assert.That(trip.Rounds, Is.Zero, "a trip nobody packed for arrived loaded");
        }

        [Test]
        public void FoundRoundsGoIntoThePocketsAndNotIntoTheGun()
        {
            var magazine = new Magazine(capacity: 12, loaded: 12, reserve: 0);

            magazine.AddReserve(8);

            Assert.That(magazine.Loaded, Is.EqualTo(12), "a box of ammunition reloaded the gun by itself");
            Assert.That(magazine.Reserve, Is.EqualTo(8));
            Assert.That(magazine.CanReload, Is.False, "a full magazine wanted reloading");

            for (int shot = 0; shot < 5; shot++)
            {
                Assert.That(magazine.TryFire(), Is.True);
            }

            Assert.That(magazine.Reload(), Is.EqualTo(5));
            Assert.That(magazine.Reserve, Is.EqualTo(3));
        }

        [Test]
        public void TheAmmunitionTableIsDealtRoundTheContainers()
        {
            var mission = ScriptableObject.CreateInstance<MissionDefinition>();
            try
            {
                int length = mission.AmmoTable.Count;
                Assert.That(length, Is.GreaterThan(0), "a mission with no ammunition column at all");

                for (int container = 0; container < length * 3; container++)
                {
                    Assert.That(
                        mission.AmmoFor(container),
                        Is.EqualTo(mission.AmmoTable[container % length]),
                        $"container {container} was dealt the wrong entry");
                }

                Assert.That(mission.AmmoFor(-1), Is.GreaterThanOrEqualTo(0), "a negative container crashed the deal");
            }
            finally
            {
                Object.DestroyImmediate(mission);
            }
        }

        /// <summary>
        /// Every shipped zone pays some rounds back, and none pays so many that the bat is
        /// pointless again.
        /// </summary>
        [Test]
        public void EveryShippedZoneIsWorthShootingIn()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(
                "Assets/_Project/Data/BalanceConfig.asset");
            Assert.That(balance, Is.Not.Null, "the balance asset is missing");

            foreach (string path in MissionPaths)
            {
                var mission = AssetDatabase.LoadAssetAtPath<MissionDefinition>(path);
                Assert.That(mission, Is.Not.Null, $"'{path}' is missing; the game has no mission there");

                int round = mission!.AmmoTable.Sum();
                Assert.That(
                    mission.AmmoTable, Has.None.Negative, $"{path} holds a negative box of rounds");
                Assert.That(
                    round, Is.GreaterThan(0),
                    $"{path} pays no rounds at all, so its gun is a one-way door");
                Assert.That(
                    round, Is.LessThan(balance!.RoundsPacked),
                    $"{path} refills the whole magazine, so a shot costs nothing");
                Assert.That(
                    mission.AmmoTable.Count(box => box > 0),
                    Is.LessThan(mission.AmmoTable.Count),
                    $"{path} puts rounds in every container; most crates should hold none");
            }
        }

        /// <summary>
        /// The stores start with less than the squad can carry, so the first run out is already
        /// a decision about how much to shoot.
        /// </summary>
        [Test]
        public void TheColonyStartsWithRoundsButNotWithPlenty()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(
                "Assets/_Project/Data/BalanceConfig.asset");
            Assert.That(balance, Is.Not.Null, "the balance asset is missing");

            Assert.That(balance!.StartingRounds, Is.GreaterThan(0), "day one has no ammunition");
            Assert.That(balance.RoundsPacked, Is.GreaterThan(0), "the yard packs nothing");
            Assert.That(
                balance.StartingRounds,
                Is.LessThan(balance.RoundsPacked * 3),
                "the colony starts with so many rounds that finding more is pointless");
        }
    }
}
