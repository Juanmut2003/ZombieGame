#nullable enable
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.AI;
using ZombieGame.Characters;
using ZombieGame.Economy;
using ZombieGame.Missions;
using ZombieGame.UI;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The companion once a zone is actually loaded.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. What EditMode cannot see is whether any of it is wired: the plan can be
    /// right, the balance numbers can be right, and the zone can still open with a second figure
    /// standing frozen beside the MC because the reader was never put on them, or with the
    /// player's own bars being driven by somebody else's lungs.
    /// </remarks>
    [TestFixture]
    public sealed class CompanionPlayTests
    {
        private CompanionPresence _companion = null!;
        private CompanionDriver _driver = null!;

        [UnitySetUp]
        public IEnumerator LoadTheTown()
        {
            yield return SceneManager.LoadSceneAsync("Mission_Town", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
            yield return null;

            CompanionPresence[] found =
                Object.FindObjectsByType<CompanionPresence>(FindObjectsInactive.Include);

            Assert.That(found, Has.Length.EqualTo(1), "the town should have one companion in it");
            _companion = found[0];

            CompanionDriver[] drivers =
                Object.FindObjectsByType<CompanionDriver>(FindObjectsInactive.Include);

            Assert.That(drivers, Has.Length.EqualTo(1));
            _driver = drivers[0];
        }

        /// <summary>
        /// A zone nobody was sent to keeps the figure, so the scene can be opened from the
        /// editor and looked at. That is also what makes the rest of these tests possible.
        /// </summary>
        [UnityTest]
        public IEnumerator TheyAreStandingThereWithEverythingWiredUp()
        {
            Assert.That(
                _companion.gameObject.activeInHierarchy, Is.True,
                "a zone opened on its own should keep its companion");
            Assert.That(_driver.IsDriving, Is.True, "nobody is driving the companion");

            Assert.That(
                _driver.GetComponent<PlayerInputReader>(), Is.Not.Null,
                "no reader, so the character stack has nothing to read");
            Assert.That(
                _driver.GetComponent<PlayerGun>(), Is.Not.Null, "the companion is unarmed");
            Assert.That(
                _driver.GetComponent<CharacterMovement>(), Is.Not.Null,
                "the companion has no legs");

            yield return null;
        }

        /// <summary>
        /// The bug this would otherwise be: the companion carries an input reader so its AI can
        /// drive the same character stack as the keys, and three separate components used "has a
        /// reader" to mean "is the player".
        /// </summary>
        [UnityTest]
        public IEnumerator TheyAreNotMistakenForThePlayer()
        {
            var theirVitals = _driver.GetComponent<CharacterVitals>();
            var theirStamina = _driver.GetComponent<CharacterStamina>();

            Assert.That(theirVitals, Is.Not.Null);
            Assert.That(theirStamina, Is.Not.Null);

            PlayerGun[] guns = Object.FindObjectsByType<PlayerGun>(FindObjectsInactive.Include);
            Assert.That(guns, Has.Length.EqualTo(2), "the MC and the companion, and no more");

            // The aptitude the player built is theirs alone; the companion is somebody else.
            Assert.That(
                PlayerAptitude.For(_driver.gameObject).IsOrdinary,
                Is.True,
                "the companion was handed the character the player built");

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheyFollowTheMCWhenTheMCWalksOff()
        {
            PlayerInputReader[] readers =
                Object.FindObjectsByType<PlayerInputReader>(FindObjectsInactive.Include);

            PlayerInputReader? mc = null;
            foreach (PlayerInputReader reader in readers)
            {
                if (reader.GetComponent<CompanionPresence>() is null)
                {
                    mc = reader;
                    break;
                }
            }

            Assert.That(mc, Is.Not.Null, "no MC in the zone");

            Vector2 startedApart = _companion.transform.position - mc!.transform.position;

            // Walk the MC away for a second, under their own movement rather than by teleporting,
            // so what is measured is the companion keeping up with a body that is really moving.
            mc.SetInputOverride(new Vector2(1f, 0f), sprint: false);
            for (int frame = 0; frame < 90; frame++)
            {
                yield return null;
            }

            mc.SetInputOverride(Vector2.zero, sprint: false);
            yield return null;

            Vector2 endedApart = _companion.transform.position - mc.transform.position;

            Assert.That(
                endedApart.magnitude,
                Is.LessThan(startedApart.magnitude + 4f),
                "the companion was left behind the moment the MC walked off");
        }

        [UnityTest]
        public IEnumerator TheirDeathCostsTheColonyThePersonAndIsSaidOutLoud()
        {
            Assert.That(
                Core.GameServices.TryGet(out SquadKit? kit), Is.True, "the zone keeps no kit");

            Assert.That(kit!.CompanionDown, Is.False, "down before anything happened");

            _companion.GoDown();
            yield return null;

            Assert.That(_companion.IsDown, Is.True);
            Assert.That(kit.CompanionDown, Is.True, "the run will report them as coming home");
            Assert.That(
                kit.CompanionRounds, Is.Zero, "a dead survivor's rounds went into the stores");

            yield return null;
        }

        /// <summary>
        /// The row is the only warning the player gets that the survivor they brought is dying,
        /// and it must not be on screen on the runs nobody came along on.
        /// </summary>
        [UnityTest]
        public IEnumerator TheHudRowShowsThemAndNobodyElse()
        {
            CompanionPresenter[] rows =
                Object.FindObjectsByType<CompanionPresenter>(FindObjectsInactive.Include);

            Assert.That(rows, Has.Length.EqualTo(1), "the zone HUD has no companion row");

            // A couple of frames for the presence to publish its first beat of health.
            yield return null;
            yield return null;

            Assert.That(rows[0].IsShown, Is.True, "the row stayed down with a companion present");
            Assert.That(rows[0].Fraction, Is.GreaterThan(0.9f), "they arrived half dead");
            Assert.That(rows[0].Who, Is.Not.Empty, "the row shows nobody's name");
        }

        /// <summary>
        /// The companion's gun spends its own share. Two guns taking one share would let the
        /// player double the ammunition by bringing somebody along.
        /// </summary>
        [UnityTest]
        public IEnumerator TheirGunSpendsTheirOwnShare()
        {
            var theirGun = _driver.GetComponent<PlayerGun>();
            Assert.That(theirGun, Is.Not.Null);

            Assert.That(
                Core.GameServices.TryGet(out SquadKit? kit), Is.True, "the zone keeps no kit");

            // Outside a run there is no trip, so both guns fall back to their own reserve. What
            // this checks is that the two counts are kept apart at all: the companion's gun must
            // report into the companion's slot and never into the MC's.
            int theirs = theirGun!.Ammo.Loaded + theirGun.Ammo.Reserve;

            yield return null;

            Assert.That(
                kit!.CompanionRounds, Is.EqualTo(theirs),
                "the companion's gun is reporting into the MC's pockets");

            yield return null;
        }
    }
}
