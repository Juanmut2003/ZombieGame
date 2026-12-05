#nullable enable
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Economy;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// Patching up in a zone, and walking into one already hurt.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. The arithmetic is covered in EditMode; what can only be checked with a
    /// zone loaded is the wiring — that the pouch is actually on the MC the builder puts in the
    /// scene, that it reads what the squad drove out with, and that using a dose moves the health
    /// of the character the player is steering rather than some other one.
    /// </remarks>
    [TestFixture]
    public sealed class MedkitPlayTests
    {
        private Transform _player = null!;
        private bool _tripOfOurOwn;

        [UnitySetUp]
        public IEnumerator LoadTown()
        {
            yield return SceneManager.LoadSceneAsync("Mission_Town", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();

            GameObject? playerObject = GameObject.Find("MC");
            Assert.That(playerObject, Is.Not.Null, "the zone should have an MC in it");
            _player = playerObject!.transform;

            yield return null;
        }

        [TearDown]
        public void TakeOurTripBackOut()
        {
            if (_tripOfOurOwn)
            {
                GameServices.Unregister<RaidTrip>();
                _tripOfOurOwn = false;
            }
        }

        private PlayerMedkit Pouch()
        {
            var pouch = _player.GetComponent<PlayerMedkit>();
            Assert.That(pouch, Is.Not.Null, "the MC should be carrying a medkit");
            return pouch!;
        }

        [UnityTest]
        public IEnumerator AZoneOpenedOnItsOwnStartsWholeAndWithSomethingToUse()
        {
            var vitals = _player.GetComponent<CharacterVitals>();

            Assert.That(vitals!.Missing, Is.Zero, "nobody sent this squad out hurt");
            Assert.That(
                Pouch().Doses,
                Is.GreaterThan(0),
                "a zone played from the menu has no colony behind it and still has to be playable");

            yield return null;
        }

        [UnityTest]
        public IEnumerator UsingOneMendsTheMCAndCostsADose()
        {
            var vitals = _player.GetComponent<CharacterVitals>()!;
            PlayerMedkit pouch = Pouch();

            vitals.TakeDamage(new DamageInfo(60f));
            yield return null;

            float hurt = vitals.Current;
            int before = pouch.Doses;

            Assert.That(pouch.UseOne(), Is.True);
            yield return null;

            Assert.That(vitals.Current, Is.GreaterThan(hurt), "the dose mended nothing");
            Assert.That(pouch.Doses, Is.EqualTo(before - 1), "the dose was free");
        }

        [UnityTest]
        public IEnumerator AnEmptyPouchMendsNothing()
        {
            var vitals = _player.GetComponent<CharacterVitals>()!;
            PlayerMedkit pouch = Pouch();

            vitals.TakeDamage(new DamageInfo(60f));
            yield return null;

            while (pouch.Doses > 0)
            {
                Assert.That(pouch.UseOne(), Is.True);
            }

            float hurt = vitals.Current;
            Assert.That(pouch.UseOne(), Is.False, "used a dose that was not there");
            Assert.That(vitals.Current, Is.EqualTo(hurt));

            yield return null;
        }

        /// <summary>
        /// The half of the design that makes the rest of it matter: a squad that drove out hurt
        /// arrives hurt, and carries exactly the kits the yard paid for.
        /// </summary>
        [UnityTest]
        public IEnumerator ASquadThatDroveOutHurtArrivesHurt()
        {
            var trip = new RaidTrip();
            trip.Leave("Base", medkits: 3, hurt: 40f);
            GameServices.Replace(trip);
            _tripOfOurOwn = true;

            yield return SceneManager.LoadSceneAsync("Mission_Town", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
            yield return null;

            GameObject? playerObject = GameObject.Find("MC");
            Assert.That(playerObject, Is.Not.Null);

            var vitals = playerObject!.GetComponent<CharacterVitals>()!;
            var pouch = playerObject.GetComponent<PlayerMedkit>()!;

            Assert.That(
                vitals.Missing,
                Is.EqualTo(40f).Within(0.01f),
                "the wound from the last run did not come with them");
            Assert.That(vitals.IsAlive, Is.True);
            Assert.That(pouch.Doses, Is.EqualTo(3), "the kits the yard paid for did not arrive");
        }
    }
}
