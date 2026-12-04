#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Economy;
using ZombieGame.Missions;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The companion: who follows, who shoots, and what a death costs.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. The geometry is the part worth pinning down, because every one of these
    /// cases is a way a follower becomes a liability: standing in the doorway, walking into the
    /// line of fire, stopping to fight in the first room and being lost in the second.
    /// </remarks>
    [TestFixture]
    public sealed class CompanionTests
    {
        private static CompanionPlan.Settings How => CompanionPlan.Default;

        private static CompanionPlan.Situation Beside(
            Vector2 self, Vector2 leader, Vector2? threat = null, bool canShoot = true) =>
            new(self, leader, threat ?? Vector2.zero, threat.HasValue, canShoot);

        [Test]
        public void FarFromTheMCNothingMattersButCatchingUp()
        {
            // A zombie right beside them, and the MC most of a zone away.
            CompanionPlan.Situation now = Beside(
                self: new Vector2(0f, 0f),
                leader: new Vector2(12f, 0f),
                threat: new Vector2(1f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Shoot, Is.False, "stopped to fight and lost the MC");
            Assert.That(intent.Move.x, Is.GreaterThan(0.9f), "did not head for the MC");
            Assert.That(intent.Sprint, Is.True, "strolled after somebody twelve units away");
        }

        [Test]
        public void JustBehindTheMCTheyStandAndWatch()
        {
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero, leader: new Vector2(2f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Move, Is.EqualTo(Vector2.zero), "fidgeting at the right distance");
            Assert.That(intent.Shoot, Is.False, "shot at nothing");
        }

        [Test]
        public void StandingOnTopOfTheMCTheyStepAway()
        {
            // The case PROJECT.md calls blocking a doorway: both bodies in the same gap.
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero, leader: new Vector2(0.4f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Move.x, Is.LessThan(0f), "crowded the MC instead of giving way");
            Assert.That(intent.Sprint, Is.False, "ran away from standing too close");
        }

        [Test]
        public void TheyShootSomethingInReachWithTheMCOutOfTheWay()
        {
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(0f, 2f),
                threat: new Vector2(4f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Shoot, Is.True, "had a clear shot and did not take it");
            Assert.That(intent.Face.x, Is.GreaterThan(0.9f), "shot without looking at it");
        }

        [Test]
        public void TheyNeverShootThroughTheMC()
        {
            // The MC directly between them and the zombie, which §9 forbids outright.
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(2f, 0f),
                threat: new Vector2(5f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Shoot, Is.False, "put a round through the MC");
            Assert.That(
                Mathf.Abs(intent.Move.y), Is.GreaterThan(0.5f),
                "should step out of the line rather than hold it");
        }

        [Test]
        public void TheMCBeyondTheThreatIsNotInTheWay()
        {
            // Same direction, but the MC is further away than the thing being shot at.
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(3f, 0f),
                threat: new Vector2(2f, 0f));

            Assert.That(
                CompanionPlan.LeaderIsInTheWay(now, new Vector2(2f, 0f), 2f, How),
                Is.False,
                "treated somebody standing behind the target as cover for it");
        }

        [Test]
        public void SomethingOnTopOfThemMakesThemGiveGround()
        {
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(0f, 2f),
                threat: new Vector2(0.8f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Move.x, Is.LessThan(0f), "stood still and was bitten");
            Assert.That(intent.Shoot, Is.True, "stopped shooting while backing off");
        }

        [Test]
        public void AnEmptyGunMeansNoTriggerPulling()
        {
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(0f, 2f),
                threat: new Vector2(4f, 0f),
                canShoot: false);

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Shoot, Is.False, "fired an empty gun");
        }

        [Test]
        public void SomethingOutOfRangeIsNotWorthAShot()
        {
            CompanionPlan.Situation now = Beside(
                self: Vector2.zero,
                leader: new Vector2(0f, 1.5f),
                threat: new Vector2(How.EngageRange + 2f, 0f));

            CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);

            Assert.That(intent.Shoot, Is.False, "wasted rounds across the whole zone");
        }

        [Test]
        public void TheMoveIsAlwaysADirectionOrNothing()
        {
            // Whatever it decides goes onto the input reader, which expects the -1..1 range the
            // keys produce. A move longer than one would be a companion faster than the MC.
            var corners = new[]
            {
                Beside(Vector2.zero, new Vector2(20f, 20f), new Vector2(1f, 1f)),
                Beside(Vector2.zero, new Vector2(0.1f, 0f), new Vector2(0.2f, 0f)),
                Beside(Vector2.zero, Vector2.zero, Vector2.zero),
                Beside(Vector2.zero, new Vector2(2f, 0f), new Vector2(4f, 0f)),
            };

            foreach (CompanionPlan.Situation now in corners)
            {
                CompanionPlan.Intent intent = CompanionPlan.Decide(now, How);
                Assert.That(
                    intent.Move.magnitude, Is.LessThanOrEqualTo(1.001f),
                    "a move longer than full input");
            }
        }

        [Test]
        public void TheYardPacksAShareEachAndTheSquadHandsBothBack()
        {
            var trip = new RaidTrip();

            trip.Leave(
                "Base", medkits: 2, hurt: 0f, rounds: 48,
                companion: new CompanionTrip(3, "Anna", 48, cameHome: true));

            Assert.That(trip.Rounds, Is.EqualTo(48));
            Assert.That(trip.Companion.Exists, Is.True);
            Assert.That(trip.Companion.Id, Is.EqualTo(3));
            Assert.That(trip.Companion.Rounds, Is.EqualTo(48), "the companion drove out empty");

            trip.Report(
                "Town Run", System.Array.Empty<ResourceAmount>(),
                medkitsLeft: 2, hurt: 0f, roundsLeft: 11,
                companionRoundsLeft: 20, companionCameHome: true);

            Assert.That(trip.Rounds, Is.EqualTo(11));
            Assert.That(trip.Companion.Rounds, Is.EqualTo(20));
            Assert.That(trip.Companion.Name, Is.EqualTo("Anna"), "came home as somebody else");
            Assert.That(trip.Companion.CameHome, Is.True);
        }

        [Test]
        public void ACompanionLeftBehindIsReportedAsGone()
        {
            var trip = new RaidTrip();
            trip.Leave("Base", rounds: 48, companion: new CompanionTrip(3, "Anna", 48, true));

            trip.Report(
                "Town Run", System.Array.Empty<ResourceAmount>(),
                companionRoundsLeft: 0, companionCameHome: false);

            Assert.That(trip.Companion.CameHome, Is.False);
            Assert.That(trip.Companion.Rounds, Is.Zero, "a dead companion handed in ammunition");
            Assert.That(trip.Companion.Id, Is.EqualTo(3), "the colony cannot tell who it lost");
        }

        [Test]
        public void ARunNobodyCameOnReportsNoCompanionAtAll()
        {
            var trip = new RaidTrip();
            trip.Leave("Base", rounds: 48);

            trip.Report(
                "Town Run", System.Array.Empty<ResourceAmount>(),
                companionRoundsLeft: 30, companionCameHome: false);

            Assert.That(
                trip.Companion.Exists, Is.False,
                "a solo run invented a companion, and reported them dead");
        }

        [Test]
        public void TheKitCountsTheTwoSetsOfPocketsApart()
        {
            var kit = new SquadKit();

            kit.NoteRounds(30);
            kit.NoteCompanionRounds(12);

            Assert.That(kit.Rounds, Is.EqualTo(30));
            Assert.That(kit.CompanionRounds, Is.EqualTo(12));

            kit.NoteCompanionDown();

            Assert.That(kit.CompanionDown, Is.True);
            Assert.That(kit.CompanionRounds, Is.Zero, "carried a dead survivor's rounds home");
            Assert.That(kit.Rounds, Is.EqualTo(30), "the MC lost their rounds to somebody else");
        }

        [Test]
        public void ADeathDoesNotUnhappen()
        {
            var kit = new SquadKit();

            kit.NoteCompanionDown();
            kit.NoteCompanionRounds(20);

            Assert.That(kit.CompanionDown, Is.True, "a death was forgotten");
            Assert.That(
                kit.CompanionRounds, Is.Zero,
                "a count landing after the death put a dead survivor's rounds back");
        }
    }
}
