#nullable enable
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.Base;
using ZombieGame.Core;
using ZombieGame.Core.Saving;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Economy;
using ZombieGame.UI;
using ZombieGame.World;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The handover from the colony to the map: the trip the player actually takes.
    /// </summary>
    /// <remarks>
    /// Written after DRIVE OUT turned out to be dead at every place in Europe. Everything about
    /// it was right on its own — the plan, the fuel cost, the button — and the stores were taken
    /// out of the service locator the moment the base scene unloaded, so the map found a colony
    /// with nothing in the yard and refused every trip for want of fuel.
    /// Nothing about either scene looks wrong when that happens, which is exactly why this
    /// crosses the two of them: the only way to catch it is to leave the base the way a player
    /// does and then ask the map what the colony is holding.
    /// </remarks>
    [TestFixture]
    public sealed class TripPlayTests
    {
        private WorldMapPresenter _map = null!;
        private WorldDeparture _departure = null!;
        private SceneLoader? _realLoader;

        [UnitySetUp]
        public IEnumerator LeaveTheBaseForTheMap()
        {
            // What pressing START in the menu does. The run is what owns the colony's ledger,
            // and the ledger is what the stores belong to once there is a game going; without
            // it the base scene makes its own and this would be testing the sandbox.
            ColonyRuns.Begin();

            // The base first, because that is where the yard is stocked, and it is the scene
            // whose unloading used to take the stores with it.
            yield return SceneManager.LoadSceneAsync("Base", LoadSceneMode.Single);
            yield return null;

            yield return SceneManager.LoadSceneAsync("WorldMap", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();

            _map = GameObject.Find("World Map Presenter")!.GetComponent<WorldMapPresenter>();
            _departure =
                GameObject.Find("World Departure")!.GetComponent<WorldDeparture>();

            yield return null;
        }

        [TearDown]
        public void TakeTheTestLoaderBackOut()
        {
            // One of these tests puts a loader of its own in the locator. Left there, the next
            // fixture along would quietly load nothing — and taking it out altogether is worse
            // still: the boot object recognises an already-booted game by the loader being
            // registered, so a locator without one has the next scene's bootstrap register the
            // event bus a second time and throw. So the real one goes back.
            if (_realLoader is not null)
            {
                GameServices.Replace(_realLoader);
                _realLoader = null;
            }

            // The run goes too. Every other fixture loads the base scene straight and relies on
            // there being no run behind it to get a bare plot; a run left here would hand the
            // next one this test's colony, buildings and all. The save system has to let go of
            // it as well, or the next run cannot claim the colony's save key.
            if (GameServices.TryGet(out ColonyRun? run) && run is not null
                && GameServices.TryGet(out SaveSystem? saves) && saves is not null)
            {
                saves.Unregister(run);
            }

            GameServices.Unregister<ColonyRun>();
            GameServices.Unregister<ColonyLedger>();
            GameServices.Unregister<RaidTrip>();
            GameServices.Unregister<Stockpile>();
        }

        [UnityTest]
        public IEnumerator TheYardComesWithTheColonyOntoTheMap()
        {
            Assert.That(
                GameServices.TryGet(out Stockpile? stores),
                Is.True,
                "the colony's stores did not survive leaving the base");

            Assert.That(
                stores!.AmountOf(ResourceKind.Fuel),
                Is.GreaterThan(0),
                "there is no fuel in the yard on the map");

            Assert.That(
                _departure.Fuel,
                Is.EqualTo(stores.AmountOf(ResourceKind.Fuel)),
                "the map and the yard disagree about the fuel");

            yield return null;
        }

        [UnityTest]
        public IEnumerator SomewhereNearbyCanActuallyBeDrivenTo()
        {
            _map.Enter();
            yield return null;

            NodeDefinition? ready = null;
            foreach (WorldNodeView pin in Object.FindObjectsByType<WorldNodeView>(
                FindObjectsInactive.Include))
            {
                if (pin.Node == null || pin.Node.IsHome || pin.Node.Region != _map.Inside)
                {
                    continue;
                }

                _map.Pick(pin.Node);
                if (_map.Plan.CanGo)
                {
                    ready = pin.Node;
                    break;
                }
            }

            Assert.That(
                ready,
                Is.Not.Null,
                $"nowhere in the home region can be driven to: {_map.CostText}");

            yield return null;
        }

        [UnityTest]
        public IEnumerator DriveOutSpendsTheFuelAndLoadsTheZone()
        {
            // A loader of our own, because the real one comes up with the boot scene and this
            // test starts at the base. The scene is not actually loaded — what is under test is
            // that DRIVE OUT gets as far as asking for it, and takes the fuel on the way.
            var backend = new Backend();
            _realLoader = GameServices.Replace(new SceneLoader(backend));

            _map.Enter();
            yield return null;

            NodeDefinition? ready = null;
            foreach (WorldNodeView pin in Object.FindObjectsByType<WorldNodeView>(
                FindObjectsInactive.Include))
            {
                if (pin.Node == null || pin.Node.IsHome || pin.Node.Region != _map.Inside)
                {
                    continue;
                }

                _map.Pick(pin.Node);
                if (_map.Plan.CanGo)
                {
                    ready = pin.Node;
                    break;
                }
            }

            Assert.That(ready, Is.Not.Null, "nowhere to drive to");

            int fuel = _departure.Fuel;
            int costs = _map.Plan.Fuel;

            _map.Go();
            yield return null;

            Assert.That(
                backend.Asked,
                Is.EqualTo(ready!.ZoneScene),
                "DRIVE OUT did not ask for the zone");

            Assert.That(
                _departure.Fuel,
                Is.EqualTo(fuel - costs),
                "the trip was free");
        }

        /// <summary>A scene loader that remembers what it was asked for and loads nothing.</summary>
        private sealed class Backend : ISceneLoadBackend
        {
            public string Asked { get; private set; } = string.Empty;

            public string ActiveSceneName => SceneManager.GetActiveScene().name;

            public ISceneLoadOperation LoadSingle(string sceneName)
            {
                Asked = sceneName;
                return new Done();
            }

            private sealed class Done : ISceneLoadOperation
            {
                public bool IsDone => true;

                public float Progress => 1f;
            }
        }
    }
}
