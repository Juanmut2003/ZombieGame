#nullable enable
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Missions;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// Ammunition once a zone is actually loaded.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. The half EditMode cannot see: whether the crates in the built town hold
    /// any rounds at all, and whether a box that is opened reaches the gun in the player's hands.
    /// Both were broken before this — the ammunition a container announced had nobody listening
    /// for it, so every box in the game was published and dropped on the floor.
    /// </remarks>
    [TestFixture]
    public sealed class AmmunitionPlayTests
    {
        private PlayerGun _gun = null!;

        [UnitySetUp]
        public IEnumerator LoadTheTown()
        {
            yield return SceneManager.LoadSceneAsync("Mission_Town", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
            yield return null;

            // Two armed characters now walk in: the MC and the companion. The box a player
            // opens goes into the MC's pockets alone, so the MC's gun is the one to watch.
            PlayerGun[] guns = Object.FindObjectsByType<PlayerGun>();
            Assert.That(guns, Has.Length.EqualTo(2), "the town should hold the MC and a companion");

            _gun = guns.Single(gun => gun.GetComponent<CompanionPresence>() is null);
        }

        [UnityTest]
        public IEnumerator SomeOfTheTownsCratesHoldRounds()
        {
            LootContainer[] crates = Object.FindObjectsByType<LootContainer>();
            Assert.That(crates, Is.Not.Empty, "a zone with nothing to search");

            LootContainer[] withRounds = crates.Where(crate => crate.Ammo > 0).ToArray();

            Assert.That(
                withRounds, Is.Not.Empty,
                "no crate in the town holds a round, so the gun is a one-way door");
            Assert.That(
                withRounds.Length, Is.LessThan(crates.Length),
                "every crate holds rounds; most of them should hold none");

            yield return null;
        }

        [UnityTest]
        public IEnumerator AFoundBoxReachesTheGunAndNotTheRucksack()
        {
            int before = _gun.Ammo.Reserve;

            Assert.That(
                GameServices.TryGet(out EventBus? bus), Is.True, "the zone has no event bus");

            bus!.Publish(new LootTakenEvent(
                _gun.transform.position, System.Array.Empty<Economy.ResourceAmount>(), 9));

            yield return null;

            Assert.That(
                _gun.Ammo.Reserve, Is.EqualTo(before + 9),
                "a box of ammunition was announced and dropped on the floor");
            Assert.That(_gun.Ammo.Loaded, Is.GreaterThan(0), "the gun emptied itself");

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSquadsKitRemembersWhatIsLeftInThePockets()
        {
            Assert.That(
                GameServices.TryGet(out SquadKit? kit), Is.True, "the zone keeps no kit");

            int carried = _gun.Ammo.Loaded + _gun.Ammo.Reserve;
            Assert.That(
                kit!.Rounds, Is.EqualTo(carried),
                "the kit and the gun disagree about how many rounds are in the pockets");

            for (int shot = 0; shot < 3 && _gun.Ammo.Loaded > 0; shot++)
            {
                _gun.Ammo.TryFire();
            }

            yield return null;

            Assert.That(
                _gun.Ammo.Loaded + _gun.Ammo.Reserve,
                Is.LessThan(carried),
                "three shots cost nothing");

            yield return null;
        }
    }
}
