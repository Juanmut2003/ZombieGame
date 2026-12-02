#nullable enable
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ZombieGame.Core;
using ZombieGame.Economy;
using ZombieGame.UI;
using ZombieGame.World;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The map of Europe once it is actually running, in both of its steps.
    /// </summary>
    /// <remarks>
    /// The EditMode tests check the map's data: that the pins are on land, that no distance was
    /// typed in, that every region's view holds its own places. None of that says the scene
    /// works. What is checked here is the wiring nobody sees in a screenshot — that Europe
    /// carries regions and no pins, that going into a region brings its places out, and that a
    /// place the colony cannot reach refuses in words rather than by doing nothing.
    /// </remarks>
    [TestFixture]
    public sealed class WorldMapPlayTests
    {
        /// <summary>Enough fuel for a short trip and nowhere near enough for a long one.</summary>
        private const int FuelInTheYard = 20;

        private WorldMapPresenter _map = null!;

        [UnitySetUp]
        public IEnumerator LoadTheMap()
        {
            // The map scene is loaded on its own here, without the boot scene that normally
            // stocks the yard, so the colony's fuel is put there by hand. Without it every trip
            // is refused for want of fuel, and the map would be tested saying no to everything,
            // which is not what it does in the game.
            var stores = new Stockpile();
            stores.Set(ResourceKind.Fuel, FuelInTheYard);
            GameServices.Replace(stores);

            yield return SceneManager.LoadSceneAsync("WorldMap", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();

            GameObject? presenter = GameObject.Find("World Map Presenter");
            Assert.That(presenter, Is.Not.Null, "the map scene has no presenter");
            _map = presenter!.GetComponent<WorldMapPresenter>();

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheMapCanTakeAClickAtAll()
        {
            Assert.That(
                Object.FindAnyObjectByType<EventSystem>(),
                Is.Not.Null,
                "without an event system every pin on the map is a picture of a pin");

            yield return null;
        }

        [UnityTest]
        public IEnumerator EuropeShowsRegionsAndNotOneSingleTown()
        {
            Assert.That(_map.Inside, Is.Null, "the map opens inside a region");
            Assert.That(_map.PickedRegion, Is.Not.Null, "the map opens on no region at all");
            Assert.That(_map.Zoom, Is.EqualTo(1), "Europe is magnified");

            foreach (WorldRegionView overlay in Regions())
            {
                Assert.That(overlay.Named, Is.True, $"{overlay.Region?.Id} has no name on it");
            }

            // The whole reason for the two steps: at fifteen km to the pixel every town the
            // colony can reach lands on the same few pixels of the continent.
            foreach (WorldNodeView pin in Pins())
            {
                Assert.That(
                    pin.gameObject.activeInHierarchy,
                    Is.False,
                    $"{pin.Node?.Id} is pinned on the map of Europe");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ItOpensOnTheRegionTheColonyIsStandingIn()
        {
            Assert.That(_map.PickedRegion, Is.Not.Null);

            bool holdsHome = false;
            foreach (WorldNodeView pin in Pins())
            {
                if (pin.Node != null && pin.Node.IsHome)
                {
                    holdsHome = pin.Node.Region == _map.PickedRegion;
                }
            }

            Assert.That(holdsHome, Is.True, "the map opens on a region the colony is not in");

            yield return null;
        }

        [UnityTest]
        public IEnumerator GoingIntoARegionBringsOutItsPlacesAndNobodyElses()
        {
            RegionDefinition? home = _map.PickedRegion;
            _map.Enter();
            yield return null;

            Assert.That(_map.Inside, Is.EqualTo(home));
            Assert.That(_map.Zoom, Is.GreaterThan(1), "the region view does not magnify");
            Assert.That(_map.Picked, Is.Not.Null, "the region view opens on nowhere");

            int shown = 0;
            foreach (WorldNodeView pin in Pins())
            {
                bool mine = pin.Node != null && pin.Node.Region == home;
                Assert.That(
                    pin.gameObject.activeInHierarchy,
                    Is.EqualTo(mine),
                    $"{pin.Node?.Id} is on the wrong region's map");

                if (!mine)
                {
                    continue;
                }

                shown++;

                // Inside a region there is room for the names, which is the point of coming in.
                Assert.That(pin.Named, Is.True, $"{pin.Node?.Id} is an anonymous dot");
                Assert.That(pin.LabelText, Is.Not.Empty);
            }

            Assert.That(shown, Is.GreaterThan(1), "the region has nothing in it");

            // Region names step aside for the place names once the player is inside.
            foreach (WorldRegionView overlay in Regions())
            {
                Assert.That(overlay.Named, Is.False, "region names are still over the places");
            }
        }

        [UnityTest]
        public IEnumerator OnlyTheRegionBeingLookedAtIsLit()
        {
            _map.Enter();
            yield return null;

            int lit = 0;
            foreach (WorldRegionView overlay in Regions())
            {
                if (overlay.Lit)
                {
                    lit++;
                    Assert.That(overlay.Region, Is.EqualTo(_map.Inside));
                }
            }

            Assert.That(lit, Is.EqualTo(1), "exactly one region should be lit");
        }

        [UnityTest]
        public IEnumerator APlaceInsideTheRegionIsPricedWithTheDriveHomeInIt()
        {
            _map.Enter();
            yield return null;

            Assert.That(_map.Picked!.CanBeVisited, Is.True, "the region opens on an empty node");
            Assert.That(_map.Plan.CanGo, Is.True, _map.Plan.Why);
            Assert.That(
                _map.Plan.Fuel,
                Is.InRange(1, FuelInTheYard),
                "the first trip of a run is unaffordable or free");
            Assert.That(_map.CostText, Does.Contain("FUEL"), "the opening trip has no price");

            GameObject? go = GameObject.Find("Go");
            Assert.That(go, Is.Not.Null, "there is no DRIVE OUT button");
            Assert.That(go!.GetComponent<Button>().interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator SomewhereOutOfReachSaysSoAndTheButtonGoesDead()
        {
            _map.Enter();
            yield return null;

            NodeDefinition? far = FarthestIn(_map.Inside);
            Assert.That(far, Is.Not.Null, "the region has nothing far away in it");

            _map.Pick(far);
            yield return null;

            Assert.That(_map.Picked, Is.EqualTo(far));
            Assert.That(_map.Plan.CanGo, Is.False, "the colony drove across Europe on day one");

            // The panel shows the refusal where the price would be, so there is one line to
            // read either way rather than a button that quietly does nothing.
            Assert.That(_map.CostText, Is.EqualTo(_map.Plan.Why));
            Assert.That(_map.CostText, Is.Not.Empty, "a refusal with nothing to say");
            Assert.That(
                GameObject.Find("Go")!.GetComponent<Button>().interactable,
                Is.False,
                "the squad can be sent somewhere they cannot reach");
        }

        [UnityTest]
        public IEnumerator BackingOutOfARegionReturnsToEurope()
        {
            _map.Enter();
            yield return null;

            _map.Back();
            yield return null;

            Assert.That(_map.Inside, Is.Null, "the map is stuck inside a region");
            Assert.That(_map.Zoom, Is.EqualTo(1));

            foreach (WorldNodeView pin in Pins())
            {
                Assert.That(pin.gameObject.activeInHierarchy, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator ARegionTooFarAwaySaysWhatItWouldTake()
        {
            RegionDefinition? shut = null;
            foreach (WorldRegionView overlay in Regions())
            {
                if (overlay.Region != null && overlay.Region.OpensAtRange > 0)
                {
                    shut = overlay.Region;
                }
            }

            Assert.That(shut, Is.Not.Null, "every part of Europe is open on day one");

            _map.PickRegion(shut);
            yield return null;

            Assert.That(_map.PickedRegion, Is.EqualTo(shut));
            Assert.That(
                _map.CostText,
                Does.Contain(shut!.OpensAtRange.ToString()),
                "a shut region does not say what would open it");
        }

        private static WorldNodeView[] Pins() =>
            Object.FindObjectsByType<WorldNodeView>(
                FindObjectsInactive.Include);

        private static WorldRegionView[] Regions() =>
            Object.FindObjectsByType<WorldRegionView>(
                FindObjectsInactive.Include);

        /// <summary>The place in one region that is furthest from the colony.</summary>
        private static NodeDefinition? FarthestIn(RegionDefinition? region)
        {
            NodeDefinition? best = null;
            foreach (WorldNodeView pin in Pins())
            {
                if (pin.Node == null || pin.Node.IsHome || pin.Node.Region != region)
                {
                    continue;
                }

                if (best == null || pin.Node.Range > best.Range)
                {
                    best = pin.Node;
                }
            }

            return best;
        }
    }
}
