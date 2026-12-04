#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Economy;
using ZombieGame.Missions;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Medicine: where it is spent, what it buys, and what it costs to use one in the field.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. The system is only worth having if both sides of it are real — a wound
    /// that costs days, and a dose that costs the haul — so those are what is asserted, rather
    /// than that the numbers happen to be the ones in the balance asset today.
    /// </remarks>
    public sealed class MedicineTests
    {
        private static BuildSite Site() => new(Vector2.zero, 20, 20);

        private const float Full = 120f;

        [Test]
        public void MedicineIsAStoreLikeTheRest()
        {
            var stores = new Stockpile();

            stores.Add(ResourceKind.Medicine, 7);

            Assert.That(stores.AmountOf(ResourceKind.Medicine), Is.EqualTo(7));
            Assert.That(stores.TrySpend(ResourceKind.Medicine, 8), Is.False, "spent what was not there");
            Assert.That(stores.TrySpend(ResourceKind.Medicine, 7), Is.True);
            Assert.That(
                (int)ResourceKind.Medicine,
                Is.LessThan(Stockpile.Kinds),
                "the stockpile cannot hold the last kind in the enum");
        }

        [Test]
        public void RestingAloneMendsALittleAndSpendsNothing()
        {
            BuildSite site = Site();
            var colony = new Colony(site);
            var stores = new Stockpile();
            var wound = new Wound();
            wound.Record(healthLeft: Full - 50f, fullHealth: Full);

            DayReport report = ColonyDay.Resolve(
                colony, site, stores, foodPerPerson: 0, waterPerPerson: 0,
                wound: wound, rest: 4f, treated: 30f, medicinePerTreatment: 2);

            Assert.That(report.Treated, Is.False, "treated somebody with no medicine in the base");
            Assert.That(report.Mended, Is.EqualTo(4f));
            Assert.That(wound.Missing, Is.EqualTo(46f));
        }

        [Test]
        public void ADayOfTreatmentMendsFarMoreAndSpendsTheMedicine()
        {
            BuildSite site = Site();
            var colony = new Colony(site);
            var stores = new Stockpile();
            stores.Add(ResourceKind.Medicine, 5);

            var wound = new Wound();
            wound.Record(healthLeft: Full - 50f, fullHealth: Full);

            DayReport report = ColonyDay.Resolve(
                colony, site, stores, foodPerPerson: 0, waterPerPerson: 0,
                wound: wound, rest: 4f, treated: 30f, medicinePerTreatment: 2);

            Assert.That(report.Treated, Is.True);
            Assert.That(report.Mended, Is.EqualTo(30f));
            Assert.That(wound.Missing, Is.EqualTo(20f));
            Assert.That(stores.AmountOf(ResourceKind.Medicine), Is.EqualTo(3));
            Assert.That(
                report.Mended,
                Is.GreaterThan(4f),
                "medicine is no better than lying down, so nobody would ever loot any");
        }

        [Test]
        public void AWholeColonyDoesNotUseUpItsBandages()
        {
            BuildSite site = Site();
            var colony = new Colony(site);
            var stores = new Stockpile();
            stores.Add(ResourceKind.Medicine, 5);

            DayReport report = ColonyDay.Resolve(
                colony, site, stores, foodPerPerson: 0, waterPerPerson: 0,
                wound: new Wound(), rest: 4f, treated: 30f, medicinePerTreatment: 2);

            Assert.That(report.Treated, Is.False);
            Assert.That(report.Mended, Is.Zero);
            Assert.That(stores.AmountOf(ResourceKind.Medicine), Is.EqualTo(5));
        }

        /// <summary>
        /// The trade the whole thing turns on: a dose used in the zone is a dose the colony
        /// never sees, and the objective counter has to say so while the player is deciding.
        /// </summary>
        [Test]
        public void UsingLootedMedicineCostsTheRunItsHaul()
        {
            var progress = new MissionProgress(suppliesWanted: 10, extractionSeconds: 0f);
            progress.Collect(new[] { new ResourceAmount(ResourceKind.Medicine, 4) });

            Assert.That(progress.Carried, Is.EqualTo(4));

            Assert.That(progress.TrySpend(ResourceKind.Medicine, 1), Is.True);

            Assert.That(progress.CarriedOf(ResourceKind.Medicine), Is.EqualTo(3));
            Assert.That(progress.Carried, Is.EqualTo(3), "healing in the field was free");
        }

        [Test]
        public void WhatIsNotCarriedCannotBeUsed()
        {
            var progress = new MissionProgress(suppliesWanted: 10, extractionSeconds: 0f);
            progress.Collect(new[] { new ResourceAmount(ResourceKind.Medicine, 1) });

            Assert.That(progress.TrySpend(ResourceKind.Medicine, 2), Is.False);
            Assert.That(progress.CarriedOf(ResourceKind.Medicine), Is.EqualTo(1), "spent anyway");
            Assert.That(progress.TrySpend(ResourceKind.Food, 1), Is.False, "ate food nobody had");
        }

        [Test]
        public void ThePackedKitsAreUsedBeforeTheLootedOnes()
        {
            var kit = new SquadKit();
            kit.Pack(2);

            Assert.That(kit.TryUseMedkit(), Is.True);
            Assert.That(kit.TryUseMedkit(), Is.True);
            Assert.That(kit.Medkits, Is.Zero);
            Assert.That(kit.TryUseMedkit(), Is.False, "used a kit nobody packed");
        }

        /// <summary>
        /// The handshake between the yard and the zone. A trip nobody is on must not take a
        /// report, the same rule the haul follows: a zone opened from the menu has no colony.
        /// </summary>
        [Test]
        public void TheTripCarriesTheKitsOutAndWhatIsLeftBack()
        {
            var trip = new RaidTrip();

            trip.Leave("Base", medkits: 3, hurt: 25f);

            Assert.That(trip.Medkits, Is.EqualTo(3));
            Assert.That(trip.Hurt, Is.EqualTo(25f));

            trip.Report("Town Run", new[] { new ResourceAmount(ResourceKind.Food, 5) },
                medkitsLeft: 1, hurt: 60f);

            Assert.That(trip.Medkits, Is.EqualTo(1));
            Assert.That(trip.Hurt, Is.EqualTo(60f));
            Assert.That(trip.Hauled, Is.EqualTo(5));
        }

        [Test]
        public void AZonePlayedOnItsOwnReportsToNobody()
        {
            var trip = new RaidTrip();

            trip.Report("Town Run", new[] { new ResourceAmount(ResourceKind.Food, 5) },
                medkitsLeft: 2, hurt: 40f);

            Assert.That(trip.HasReport, Is.False);
            Assert.That(trip.Hurt, Is.Zero);
            Assert.That(trip.Medkits, Is.Zero);
        }
    }
}
