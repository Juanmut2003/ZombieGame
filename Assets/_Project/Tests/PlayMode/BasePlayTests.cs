#nullable enable
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.Base;
using ZombieGame.Characters;
using ZombieGame.Core;
using ZombieGame.Core.Rendering;
using ZombieGame.Economy;
using ZombieGame.UI;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The colony scene as it is actually built: a plot, a catalogue, and building on it.
    /// </summary>
    /// <remarks>
    /// The rules are settled in edit mode. What only the built scene shows is that the pieces
    /// are in it and wired to each other — a placer holding a catalogue of nothing, or a plot
    /// whose blocked ground was never marked, looks exactly like a working base until somebody
    /// tries to put a barn on the forecourt.
    /// </remarks>
    [TestFixture]
    public sealed class BasePlayTests
    {
        private BuildPlacer _placer = null!;

        [UnitySetUp]
        public IEnumerator LoadBase()
        {
            yield return SceneManager.LoadSceneAsync("Base", LoadSceneMode.Single);
            yield return null;

            GameObject? placerObject = GameObject.Find("Build Placer");
            Assert.That(placerObject, Is.Not.Null, "the base has no way to build anything");
            _placer = placerObject!.GetComponent<BuildPlacer>();

            yield return null;
        }

        private BuildingDefinition OfCategory(BuildingCategory category)
        {
            foreach (BuildingDefinition building in _placer.Catalogue)
            {
                if (building != null && building.Category == category)
                {
                    return building;
                }
            }

            Assert.Fail($"the catalogue has no {category} in it");
            return null!;
        }

        private BuildingDefinition Armory() => OfCategory(BuildingCategory.Armory);

        private BuildingDefinition Named(string displayName)
        {
            foreach (BuildingDefinition building in _placer.Catalogue)
            {
                if (building != null && building.DisplayName == displayName)
                {
                    return building;
                }
            }

            Assert.Fail($"the catalogue has no {displayName} in it");
            return null!;
        }

        /// <summary>
        /// Open ground a two-by-two tower fits on, as near the colony as there is room for.
        /// </summary>
        /// <remarks>
        /// Found rather than written down: a spot picked by hand breaks the next time the plot
        /// is laid out differently, and what is being tested is the walking. Cells, not world
        /// units — the site's ground reaches well past the plot, and a cell index read off a
        /// world coordinate puts the tower in the next county.
        /// </remarks>
        private Vector2 TowerSpot(Vector2 near)
        {
            BuildSite site = _placer.Site!;
            var footprint = new BuildingFootprint(2, 2);

            var best = Vector2.zero;
            float closest = float.MaxValue;

            for (int row = 0; row < site.Height - 1; row++)
            {
                for (int column = 0; column < site.Width - 1; column++)
                {
                    var cell = new Vector2Int(column, row);
                    if (site.CheckOffTheLots(footprint, cell) != PlacementVerdict.Ok)
                    {
                        continue;
                    }

                    Vector2 middle = site.CentreOf(cell, footprint);

                    // The foot of the tower is where the guard stands, so a spot whose foot
                    // falls off the end of the ground is no good to anybody.
                    if (!site.Ground.Contains(middle + BuildingPosts.AtTheFoot(footprint)))
                    {
                        continue;
                    }

                    float away = (middle - near).sqrMagnitude;
                    if (away < closest)
                    {
                        closest = away;
                        best = middle;
                    }
                }
            }

            Assert.That(closest, Is.LessThan(float.MaxValue), "the plot has nowhere for a tower");
            return best;
        }

        /// <summary>Something placed freely: a fence, which goes anywhere off the lots.</summary>
        private BuildingDefinition Fence()
        {
            foreach (BuildingDefinition building in _placer.Catalogue)
            {
                if (building != null && !building.NeedsALot)
                {
                    return building;
                }
            }

            Assert.Fail("the catalogue has nothing that can be placed freely");
            return null!;
        }

        [UnityTest]
        public IEnumerator ThePlotIsThereAndAnyoneCanAskForIt()
        {
            Assert.That(
                GameServices.TryGet(out BuildSite? site),
                Is.True,
                "nothing else will ever find the plot");

            Assert.That(site!.Width, Is.GreaterThan(0));
            Assert.That(site.Height, Is.GreaterThan(0));
            Assert.That(site.Buildings, Is.Empty, "the plot starts built on");

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheForecourtIsNotBuildable()
        {
            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);

            // Asked in world coordinates, because that is where the road is: the site now
            // reaches out to the fence and its cell numbering starts well outside the paving.
            Assert.That(Barred(site!, 0f, 0f), Is.True, "the forecourt was never marked");
            Assert.That(Barred(site!, 7f, 4f), Is.False, "the middle of the plot is barred");

            // The street along the front, which is where the night walks in from.
            Assert.That(Barred(site!, 1f, -4f), Is.True, "the road is buildable");

            // And the grass out by the trees, which used not to be ground at all.
            Assert.That(Barred(site!, -14f, 9f), Is.False, "the grass is barred");

            yield return null;
        }

        /// <summary>Whether the ground under a world point is barred.</summary>
        private static bool Barred(BuildSite site, float x, float y)
        {
            Vector2Int cell = site.CellAt(new Vector2(x, y));
            return site.IsBlocked(cell.x, cell.y);
        }

        /// <remarks>
        /// PROJECT.md 4.2.6. The point of a site is the country it is on. A fence that can only
        /// be put down on the paving cannot close the gap between two buildings, which is the
        /// one thing a player wants a fence for.
        /// </remarks>
        [UnityTest]
        public IEnumerator EverythingInsideTheFenceCanBeBuiltOnExceptTheRoad()
        {
            _placer.Hold(Fence());

            Assert.That(
                _placer.PlaceAt(new Vector2(-14f, 9f)),
                Is.True,
                "out on the grass, which is most of the site");

            Assert.That(
                _placer.PlaceAt(new Vector2(24f, 3f)),
                Is.True,
                "off the other end of the paving");

            Assert.That(_placer.PlaceAt(new Vector2(1f, -4f)), Is.False, "the road");
            Assert.That(_placer.LastVerdict, Is.EqualTo(PlacementVerdict.GroundIsBlocked));

            yield return null;
        }

        /// <remarks>
        /// PROJECT.md 4.2.4. A tower with nobody on it is quiet, which is also exactly what a
        /// tower whose guards were never wired into the scene looks like. This is the only
        /// place that difference shows before a night starts.
        /// </remarks>
        [UnityTest]
        public IEnumerator TheTowersHaveSomebodyToDoTheShooting()
        {
            GameObject? guardObject = GameObject.Find("Tower Guards");
            Assert.That(guardObject, Is.Not.Null, "nobody mans the towers");

            var guards = guardObject!.GetComponent<TowerGuards>();
            Assert.That(guards, Is.Not.Null);
            Assert.That(guards.Reach, Is.GreaterThan(0f), "the guards were given no gun");
            Assert.That(guards.OnDuty, Is.Zero, "a new plot has no tower to stand on");

            // Their rounds need somewhere to fly. The MC's pistol has been in the belt since the
            // night was built and had nothing to fire into either.
            Assert.That(
                GameObject.Find("Projectiles"),
                Is.Not.Null,
                "the plot has no projectile runner; every shot on it goes nowhere");

            yield return null;
        }

        [UnityTest]
        public IEnumerator ThePlotIsLaidOutInLots()
        {
            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);

            // Six, which is one more than the colony needs to run everything it can build.
            Assert.That(site!.Lots.Count, Is.EqualTo(6), "the plot has lost a lot");

            foreach (BuildLot lot in site.Lots)
            {
                Assert.That(
                    lot.Fits(new BuildingFootprint(5, 6)),
                    Is.True,
                    $"lot {lot.Number} cannot hold a level-four building");

                Assert.That(site.StandingOn(lot.Number), Is.Zero, "a new plot is an empty plot");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLotsAreDrawnOnlyWhileTheHammerIsPressed()
        {
            BuildLotOverlay? overlay = Object.FindAnyObjectByType<BuildLotOverlay>();
            Assert.That(overlay, Is.Not.Null, "nothing draws the lots");
            Assert.That(overlay!.Count, Is.EqualTo(6), "a lot has nothing drawn for it");
            Assert.That(overlay.IsShowing, Is.False, "a colony does not start in build mode");

            // The flag alone is what let this through once: the overlay reported itself hidden
            // while every outline and plus was still switched on, so a colony opened with six
            // white rectangles across the yard until the player had been into build mode and
            // back out. What the player sees is the renderers, so that is what is asked.
            Assert.That(
                DrawnLots(overlay), Is.Empty,
                "the lot marks are on screen before anybody picked up a hammer");

            _placer.Planning = true;
            yield return null;
            Assert.That(overlay.IsShowing, Is.True);
            Assert.That(DrawnLots(overlay), Is.Not.Empty, "build mode shows nothing");

            foreach (SpriteRenderer part in DrawnLots(overlay))
            {
                // Green, and never the sprite's own white: an unpainted mark is the same bug
                // wearing a different hat.
                Assert.That(
                    part.color.g, Is.GreaterThan(part.color.r),
                    $"'{part.name}' is not drawn green");
            }

            _placer.Planning = false;
            yield return null;
            Assert.That(overlay.IsShowing, Is.False);
            Assert.That(DrawnLots(overlay), Is.Empty, "the marks stayed up after build mode");
        }

        /// <summary>Every part of a lot mark that is actually on screen right now.</summary>
        private static SpriteRenderer[] DrawnLots(BuildLotOverlay overlay) =>
            overlay.GetComponentsInChildren<SpriteRenderer>(includeInactive: true)
                .Where(part => part.gameObject.activeInHierarchy && part.enabled)
                .ToArray();

        [UnityTest]
        public IEnumerator NothingWrittenOnTheHudSwallowsAClick()
        {
            // The plot acts on a click only when the pointer is not over the HUD, and Unity
            // counts a label as HUD: the colony roster is a 470 by 200 box with four short lines
            // in it, and every click in the quarter of the screen around them went to the text
            // instead of to the ground, while the ghost under the cursor still showed green.
            // Checked across the whole scene rather than on the one label that caused it,
            // because the next one somebody adds will do it again.
            foreach (UnityEngine.UI.Text label in
                     Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include))
            {
                Assert.That(
                    label.raycastTarget,
                    Is.False,
                    $"'{label.name}' takes clicks that were meant for the plot");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryBuildingIsOnTheShelf()
        {
            // The four buildings of PROJECT.md 4.2, the generator and the well the colony cannot
            // run without, and the four defence structures of 4.2.4. Counted rather than listed
            // because every one of them is a slot of the build shelf, and a catalogue that has
            // quietly lost one is a shelf with a hole in it.
            Assert.That(_placer.Catalogue.Length, Is.EqualTo(10), "the build catalogue is short");

            foreach (BuildingDefinition building in _placer.Catalogue)
            {
                Assert.That(building, Is.Not.Null, "an empty slot in the catalogue");
                Assert.That(building.Sprite, Is.Not.Null, $"{building.DisplayName} is invisible");
                Assert.That(building.Footprint.Area, Is.GreaterThan(0));
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator PuttingSomethingUpLeavesItStanding()
        {
            GameObject? built = GameObject.Find("Buildings");
            Assert.That(built, Is.Not.Null, "there is nowhere to put what gets built");
            Assert.That(built!.transform.childCount, Is.Zero);

            _placer.Hold(Armory());
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True, "open ground refused it");
            yield return null;

            Assert.That(
                built.transform.childCount,
                Is.EqualTo(1),
                "the plot thinks it is there and the scene does not");

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            Assert.That(site!.Buildings.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator NothingGoesUpOnTheForecourt()
        {
            _placer.Hold(Armory());

            // The forecourt is the way in and no lot is marked on it, so there is nowhere there
            // for a building to go. PROJECT.md 4.2.6: the ground being good is no longer the
            // question — a building goes on a lot or nowhere.
            Assert.That(_placer.PlaceAt(new Vector2(1f, 0f)), Is.False);
            Assert.That(_placer.LastVerdict, Is.EqualTo(PlacementVerdict.NoLotHere));

            yield return null;
        }

        [UnityTest]
        public IEnumerator TwoThingsWillNotShareASpot()
        {
            _placer.Hold(Armory());
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);

            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.False);
            Assert.That(_placer.LastVerdict, Is.EqualTo(PlacementVerdict.SomethingIsThere));

            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryBuildingStandsOnExactlyTheGroundItIsDrawnOn()
        {
            // The invariant the walls rest on, and the one that broke when a building could be
            // turned: the ground a building takes is the size of its own picture. A drawing and
            // a footprint that disagree put the fence across the middle of the fields and open
            // air where the gate is.
            foreach (BuildingDefinition what in _placer.Catalogue)
            {
                if (what == null)
                {
                    continue;
                }

                for (int level = 1; level <= what.TopLevel; level++)
                {
                    BuildingLevel? rung = what.Level(level);
                    if (rung?.Sprite == null)
                    {
                        continue;
                    }

                    Vector2 drawn = rung.Sprite.rect.size / rung.Sprite.pixelsPerUnit;

                    Assert.That(
                        drawn.x,
                        Is.EqualTo((float)rung.Footprint.Width).Within(0.001f),
                        $"{what.DisplayName} L{level} is drawn {drawn.x} cells wide "
                        + $"and stands on {rung.Footprint.Width}");
                    Assert.That(
                        drawn.y,
                        Is.EqualTo((float)rung.Footprint.Height).Within(0.001f),
                        $"{what.DisplayName} L{level} is drawn {drawn.y} cells deep "
                        + $"and stands on {rung.Footprint.Height}");
                }
            }

            // And what the placer offers is the way it is drawn, never turned.
            _placer.Hold(Armory());
            Assert.That(_placer.HeldFootprint, Is.EqualTo(Armory().Footprint));

            yield return null;
        }

        [UnityTest]
        public IEnumerator EmptyHandsBuildNothing()
        {
            _placer.Hold(null);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.False);

            // And picking something off the end of the catalogue empties them rather than
            // throwing, which is what a build menu with a stale index would do.
            _placer.Hold(99);
            Assert.That(_placer.Holding, Is.Null);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.False);

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheColonyStartsWithSomethingToBuildWith()
        {
            Assert.That(
                GameServices.TryGet(out Stockpile? stores),
                Is.True,
                "nothing can be paid for");

            Assert.That(
                stores!.AmountOf(ResourceKind.Materials),
                Is.GreaterThan(0),
                "a colony that cannot afford its first building");

            yield return null;
        }

        [UnityTest]
        public IEnumerator PuttingSomethingUpIsPaidFor()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            BuildingDefinition armory = Armory();
            Assert.That(armory.Cost.Count, Is.GreaterThan(0), "the armory is free");

            int before = stores!.AmountOf(ResourceKind.Materials);
            _placer.Hold(armory);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            Assert.That(
                stores.AmountOf(ResourceKind.Materials),
                Is.LessThan(before),
                "the building went up and nobody paid for it");
        }

        [UnityTest]
        public IEnumerator ARefusedSpotCostsNothing()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            _placer.Hold(Armory());
            int before = stores!.AmountOf(ResourceKind.Materials);

            // Straight onto the path by the forecourt, where no lot is marked.
            Assert.That(_placer.PlaceAt(new Vector2(1f, 0f)), Is.False);
            yield return null;

            Assert.That(
                stores.AmountOf(ResourceKind.Materials),
                Is.EqualTo(before),
                "the colony paid for a building it never got");
        }

        [UnityTest]
        public IEnumerator AnEmptyStoreStopsTheBuilding()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);
            stores!.Set(ResourceKind.Materials, 0);
            stores.Set(ResourceKind.Fuel, 0);

            _placer.Hold(Armory());
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.False);
            Assert.That(_placer.LastVerdict, Is.EqualTo(PlacementVerdict.CannotAfford));

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            Assert.That(site!.Buildings, Is.Empty);

            yield return null;
        }

        /// <summary>
        /// PROJECT.md 4.2.5. The row under the build bar used to fall back to a line of keybinds
        /// whenever the player's hands were empty — which is most of a day — so a tutorial sat
        /// across the bottom of the screen for the whole game. Same for the day line on day one.
        /// </summary>
        /// <summary>
        /// PROJECT.md 4.2.5. The bar holds what may go anywhere and nothing else; what needs a
        /// lot is the side panel's. A bar that offers a barracks has the player press a slot and
        /// only then find out the ground was chosen for them.
        /// </summary>
        /// <summary>
        /// PROJECT.md 4.2.4. The whole of what the player asked for: assign somebody to a tower
        /// and they walk over and stand on top of it. Every piece of this has been in the game
        /// separately — the walking, the posts, the guard's gun — and nothing checked that they
        /// add up to a figure on a platform.
        /// </summary>
        [UnityTest]
        public IEnumerator SomebodySentToATowerWalksThereAndStandsOnTop()
        {
            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
            {
                stores!.Set(kind, 999);
            }

            BuildingDefinition tower = Named("Watchtower");
            Assert.That(
                tower.Level(1)!.HasAPerch, Is.True, "the tower has no platform to stand on");

            SurvivorBody[] folk = Object.FindObjectsByType<SurvivorBody>(
                FindObjectsInactive.Include);
            Assert.That(folk, Is.Not.Empty, "nobody lives here");

            SurvivorBody guard = folk[0];

            // Open ground off the lots near where they already are, read once: searching
            // again after the tower is up would find the next spot along.
            Vector2 spot = TowerSpot(guard.transform.position);

            _placer.Hold(tower);
            Assert.That(
                _placer.PlaceAt(spot), Is.True, $"no tower went up: {_placer.LastVerdict}");
            _placer.Hold(null);

            int towerId = 0;
            foreach (PlacedBuilding standing in site!.Buildings)
            {
                if (ReferenceEquals(standing.Definition, tower))
                {
                    towerId = standing.Id;
                }
            }

            Assert.That(towerId, Is.Not.Zero, "the tower is not standing where it was put");

            ColonyRuntime? colony = Object.FindAnyObjectByType<ColonyRuntime>();
            Assert.That(colony?.Colony, Is.Not.Null);

            Assert.That(
                colony!.Colony!.Assign(guard.Answers, towerId),
                Is.True,
                "the colony would not put anybody on a tower");

            // Long enough to cross the plot on foot, and then to climb.
            float waited = 0f;
            while (waited < 30f
                   && (guard.Workplace != towerId
                       || ((Vector2)guard.transform.position - guard.Post).magnitude > 0.6f))
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.That(
                guard.Workplace, Is.EqualTo(towerId), "they never took the job");
            Assert.That(
                ((Vector2)guard.transform.position - guard.Post).magnitude,
                Is.LessThan(0.6f),
                "they never got to the tower");

            // On the ground they walked to, and drawn a good way above it.
            var perch = guard.GetComponent<CharacterPerch>();
            Assert.That(perch, Is.Not.Null, "nothing can lift them onto the platform");

            waited = 0f;
            while (waited < 5f && !perch!.IsUp)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.That(perch!.IsUp, Is.True, "they stayed on the grass at the foot of the tower");
            Assert.That(
                guard.Seen.y - guard.Post.y,
                Is.GreaterThan(0.25f),
                "the figure is drawn at the tower's foot rather than on its platform");

            // And they stay up. Arriving on the platform and sliding off it a second later
            // is what the player actually sees, and what a test that stops at the first frame
            // of IsUp would never notice.
            float held = 0f;
            while (held < 8f)
            {
                held += Time.deltaTime;
                yield return null;

                Assert.That(
                    perch.IsUp, Is.True, $"they came off the platform after {held:0.0}s");
                Assert.That(
                    ((Vector2)guard.transform.position - guard.Post).magnitude,
                    Is.LessThan(0.6f),
                    $"they wandered off the post after {held:0.0}s");
            }

            // Shoved off the post, as the MC walking through them does. They should walk
            // back and go up again rather than drifting across the yard still drawn on a
            // tower they are no longer standing at.
            Vector2 post = guard.Post;
            guard.transform.position = post + new Vector2(2.5f, -1.5f);
            yield return null;
            yield return null;

            Assert.That(perch.Wanted, Is.EqualTo(Vector2.zero), "still up, two cells away");

            float back = 0f;
            while (back < 20f && !perch.IsUp)
            {
                back += Time.deltaTime;
                yield return null;
            }

            Assert.That(perch.IsUp, Is.True, "pushed off the post and never went back");
            Assert.That(
                ((Vector2)guard.transform.position - guard.Post).magnitude,
                Is.LessThan(0.6f),
                "they are drawn on the tower from the wrong side of the yard");

            // And sent home again they come back down.
            colony.Colony!.Unassign(guard.Answers);

            waited = 0f;
            while (waited < 5f && perch.Shown != Vector2.zero)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.That(
                perch.Shown, Is.EqualTo(Vector2.zero), "they are still floating over the plot");
        }

        [UnityTest]
        public IEnumerator TheBarHoldsOnlyWhatGoesAnywhere()
        {
            Assert.That(_placer.Anywhere, Is.Not.Empty, "the bar has nothing on it");
            Assert.That(_placer.OnALot, Is.Not.Empty, "no building needs a lot");

            Assert.That(
                _placer.Anywhere.Length + _placer.OnALot.Length,
                Is.EqualTo(_placer.Catalogue.Length),
                "a building fell between the two shelves");

            foreach (BuildingDefinition what in _placer.Anywhere)
            {
                Assert.That(what.NeedsALot, Is.False, $"{what.DisplayName} is on the wrong shelf");
            }

            foreach (BuildingDefinition what in _placer.OnALot)
            {
                Assert.That(what.NeedsALot, Is.True, $"{what.DisplayName} is on the wrong shelf");
            }

            // And the bar that was built has exactly that many plates, so nothing is a slot the
            // player can see but not press, or a building with no slot at all.
            int plates = 0;
            foreach (BuildSlotView slot in
                     Object.FindObjectsByType<BuildSlotView>(FindObjectsInactive.Include))
            {
                if (slot.name.StartsWith("Build Slot"))
                {
                    plates++;
                }
            }

            Assert.That(plates, Is.EqualTo(_placer.Anywhere.Length), "the bar is the wrong length");

            yield return null;
        }

        /// <summary>
        /// The panel is the only way to reach a lot building, so it has to open from the plus and
        /// close again on its own.
        /// </summary>
        [UnityTest]
        public IEnumerator TheLotPanelOpensOnALotAndShutsAgain()
        {
            LotShelfPresenter? shelf = Object.FindAnyObjectByType<LotShelfPresenter>();
            Assert.That(shelf, Is.Not.Null, "nothing lists what goes on a lot");
            Assert.That(shelf!.Count, Is.EqualTo(_placer.OnALot.Length), "a row is missing");
            Assert.That(shelf.IsOpen, Is.False, "the panel is up before a lot was pressed");

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int free = site!.Lots[0].Number;

            _placer.Planning = true;
            _placer.PickLot(free);
            yield return null;

            Assert.That(shelf.IsOpen, Is.True, "pressing the plus opened nothing");
            Assert.That(shelf.Header, Does.Contain(free.ToString()), "the panel names no lot");

            // Leaving build mode takes it away with the bar.
            _placer.Planning = false;
            yield return null;
            yield return null;

            Assert.That(shelf.IsOpen, Is.False, "the panel outlived build mode");

            // And a night shuts it whatever else is going on.
            _placer.Planning = true;
            _placer.PickLot(free);
            yield return null;
            Assert.That(shelf.IsOpen, Is.True);

            _placer.Barred = true;
            yield return null;
            Assert.That(shelf.IsOpen, Is.False, "the panel stayed up into the night");

            _placer.Barred = false;
        }

        /// <summary>
        /// PROJECT.md 4.2.5. The square was chosen when the plus was pressed, so the row is the
        /// whole decision. A second click on the same square is only a chance to miss it.
        /// </summary>
        [UnityTest]
        public IEnumerator PressingARowBuildsOnThatLot()
        {
            LotShelfPresenter? shelf = Object.FindAnyObjectByType<LotShelfPresenter>();
            Assert.That(shelf, Is.Not.Null);

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            // Enough of everything, so what is being tested is the placing and not the price.
            foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
            {
                stores!.Set(kind, 999);
            }

            int lot = site!.Lots[1].Number;
            Assert.That(site.StandingOn(lot), Is.Zero, "the lot was not free to begin with");

            _placer.Planning = true;
            _placer.PickLot(lot);
            yield return null;

            shelf!.Pick(0);
            yield return null;

            Assert.That(
                site.StandingOn(lot), Is.Not.Zero,
                "pressing a row left the lot as empty as it found it");
            Assert.That(
                _placer.Holding, Is.Null, "the building stayed stuck to the cursor afterwards");
            Assert.That(shelf.IsOpen, Is.False, "the panel outlived the question it asked");
        }

        /// <summary>
        /// A refusal has to leave something to read. An empty hand and a shut panel would say
        /// only that the press did nothing.
        /// </summary>
        [UnityTest]
        public IEnumerator ARowItCannotPayForBuildsNothingAndSaysSo()
        {
            LotShelfPresenter? shelf = Object.FindAnyObjectByType<LotShelfPresenter>();
            Assert.That(shelf, Is.Not.Null);

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
            {
                stores!.Set(kind, 0);
            }

            int lot = site!.Lots[2].Number;
            _placer.Planning = true;
            _placer.PickLot(lot);
            yield return null;

            shelf!.Pick(0);
            yield return null;

            Assert.That(site.StandingOn(lot), Is.Zero, "a penniless colony built something");
            Assert.That(
                _placer.LastVerdict,
                Is.EqualTo(PlacementVerdict.CannotAfford),
                "the line under the bar has nothing to say about the refusal");
            Assert.That(
                _placer.Holding, Is.Not.Null,
                "a refusal emptied the hand, so the hint is about nothing");
            Assert.That(shelf.IsOpen, Is.True, "a refusal shut the panel the player was reading");

            _placer.Hold(null);
        }

        /// <summary>
        /// PROJECT.md 4.2.5. Building is a mode: the colony's own readouts are about running the
        /// colony, and a number that cannot be acted on is a number in the way.
        /// </summary>
        [UnityTest]
        public IEnumerator BuildModeClearsTheColonyOffTheScreen()
        {
            BuildModeFocus? focus = Object.FindAnyObjectByType<BuildModeFocus>();
            Assert.That(focus, Is.Not.Null, "nothing clears the HUD for build mode");
            Assert.That(focus!.Count, Is.GreaterThan(0), "the switch has nothing to switch");

            BuildBarPresenter? bar = Object.FindAnyObjectByType<BuildBarPresenter>();
            Assert.That(bar, Is.Not.Null, "there is no hammer to press");

            // Driven by the shelf rather than by setting Planning, because the hammer is what
            // the player presses and this is a test about what pressing it does.
            bar!.Show(false);
            yield return null;

            GameObject? roster = GameObject.Find("Colony Roster");
            GameObject? orders = GameObject.Find("Colony Orders");
            GameObject? store = GameObject.Find("Store 0");

            Assert.That(roster, Is.Not.Null, "the colony is hidden by daylight");
            Assert.That(orders, Is.Not.Null);
            Assert.That(store, Is.Not.Null);

            bar.Show(true);
            yield return null;

            Assert.That(focus.IsFocused, Is.True);
            Assert.That(roster!.activeInHierarchy, Is.False, "the roster stayed up");
            Assert.That(orders!.activeInHierarchy, Is.False, "the task card stayed up");
            Assert.That(store!.activeInHierarchy, Is.False, "the stores stayed up");

            // And what the player is actually using had better still be on screen.
            Assert.That(
                GameObject.Find("Build Bar"), Is.Not.Null, "build mode hid the build bar");
            Assert.That(
                GameObject.Find("Build Hint"),
                Is.Not.Null,
                "build mode hid the line that says why a spot is refused");

            bar.Show(false);
            yield return null;

            Assert.That(roster.activeInHierarchy, Is.True, "the colony never came back");
            Assert.That(orders.activeInHierarchy, Is.True, "the task card never came back");
        }

        [UnityTest]
        public IEnumerator NoKeybindLineSitsOnTheHud()
        {
            GameObject? hintObject = GameObject.Find("Build Hint Presenter");
            Assert.That(hintObject, Is.Not.Null);
            var hint = hintObject!.GetComponent<BuildHintPresenter>();

            ColonyPresenter? colony = Object.FindAnyObjectByType<ColonyPresenter>();
            Assert.That(colony, Is.Not.Null, "nothing reports the day");

            // Empty hands, nothing clicked, and a colony that has not lived a day yet: the
            // state a base opens in, and the state it spends most of its time in.
            _placer.Hold(null);
            yield return null;
            yield return null;

            Assert.That(hint.Text, Is.Empty, "the hint line is writing a tutorial again");
            Assert.That(colony!.DayText, Is.Empty, "the day line is writing a tutorial again");

            // Nothing on the whole daytime HUD should be naming a key either.
            foreach (UnityEngine.UI.Text label in
                     Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include))
            {
                Assert.That(
                    label.text,
                    Does.Not.Contain("WASD").And.Not.Contain("TAB  PICK"),
                    $"'{label.name}' still lists keys");
            }
        }

        [UnityTest]
        public IEnumerator TheHintSaysWhyNot()
        {
            GameObject? hintObject = GameObject.Find("Build Hint Presenter");
            Assert.That(hintObject, Is.Not.Null, "nothing tells the player why a spot is red");
            var hint = hintObject!.GetComponent<BuildHintPresenter>();

            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);
            stores!.Set(ResourceKind.Materials, 0);
            stores.Set(ResourceKind.Fuel, 0);

            _placer.Hold(Armory());
            _placer.PlaceAt(new Vector2(7f, 4f));

            // The hint is written in Update, so it lands on the next frame.
            yield return null;
            yield return null;

            Assert.That(hint.Text, Does.Contain("STORES"));
        }

        [UnityTest]
        public IEnumerator TheStoresAreOnScreen()
        {
            GameObject? line = GameObject.Find("Store 0");
            Assert.That(line, Is.Not.Null, "the colony cannot see what it has");

            yield return null;

            Assert.That(
                line!.GetComponent<UnityEngine.UI.Text>().text,
                Does.Contain("SALVAGE"),
                "the readout never filled in");
        }

        [UnityTest]
        public IEnumerator TheFoundersAreHereAndSleepingRough()
        {
            GameObject? colonyObject = GameObject.Find("Colony");
            Assert.That(colonyObject, Is.Not.Null, "nobody lives at the base");
            var runtime = colonyObject!.GetComponent<ColonyRuntime>();

            Assert.That(runtime.Colony, Is.Not.Null);
            Assert.That(runtime.Colony!.Count, Is.GreaterThan(0));

            // No barracks has been built, so the people who took the site have no beds. That is
            // the whole reason the first barracks matters.
            Assert.That(runtime.Colony.Capacity, Is.Zero);
            Assert.That(runtime.Colony.Homeless, Is.EqualTo(runtime.Colony.Count));

            yield return null;
        }

        [UnityTest]
        public IEnumerator ABarracksGivesThemBeds()
        {
            var runtime = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            BuildingDefinition barracks = OfCategory(BuildingCategory.Barracks);

            _placer.Hold(barracks);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            Assert.That(runtime.Colony!.Capacity, Is.EqualTo(barracks.Level(1)!.Beds));
            Assert.That(barracks.Level(1)!.Beds, Is.GreaterThan(0), "the barracks has no beds in it");
        }

        [UnityTest]
        public IEnumerator AFarmerFeedsTheColony()
        {
            var runtime = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            BuildingDefinition farm = OfCategory(BuildingCategory.Farm);
            Assert.That(farm.Level(1)!.WorkPosts, Is.GreaterThan(0), "nobody can work the farm");
            Assert.That(farm.Level(1)!.HasWork, Is.True, "the farm grows nothing");

            _placer.Hold(farm);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            Colony colony = runtime.Colony!;
            int farmId = 0;
            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            foreach (PlacedBuilding building in site!.Buildings)
            {
                farmId = building.Id;
            }

            Assert.That(colony.Assign(colony.People[0].Id, farmId), Is.True);

            int foodBefore = stores!.AmountOf(ResourceKind.Food);
            runtime.EndDay();
            yield return null;

            Assert.That(runtime.DaysLived, Is.EqualTo(1));
            Assert.That(runtime.LastReport.Worked, Is.EqualTo(1));
            Assert.That(
                runtime.LastReport.FoodGrown,
                Is.GreaterThan(0),
                "a day on the farm grew nothing");

            // The larder moved by exactly what the report says it did, which is the thing worth
            // pinning down: a day that grows six and eats six is allowed to come out level, but
            // a day whose books do not add up is a bug wherever the total lands.
            Assert.That(
                stores.AmountOf(ResourceKind.Food),
                Is.EqualTo(foodBefore + runtime.LastReport.FoodGrown - runtime.LastReport.FoodEaten),
                "the day's books do not add up");

            Assert.That(
                runtime.LastReport.FoodEaten,
                Is.GreaterThan(0),
                "a day passed and nobody ate");
        }

        [UnityTest]
        public IEnumerator AnIdleColonyJustEats()
        {
            var runtime = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);
            stores!.Set(ResourceKind.Food, 50);

            runtime.EndDay();
            yield return null;

            Assert.That(runtime.LastReport.Worked, Is.Zero);
            Assert.That(runtime.LastReport.Idle, Is.EqualTo(runtime.Colony!.Count));
            Assert.That(runtime.LastReport.FoodEaten, Is.GreaterThan(0), "nobody ate");
            Assert.That(stores.AmountOf(ResourceKind.Food), Is.LessThan(50));
        }

        [UnityTest]
        public IEnumerator TheRosterIsOnScreen()
        {
            GameObject? rosterObject = GameObject.Find("Colony Roster");
            Assert.That(rosterObject, Is.Not.Null, "there is no way to see who is here");

            yield return null;
            yield return null;

            string text = rosterObject!.GetComponent<UnityEngine.UI.Text>().text;
            Assert.That(text, Does.Contain("BEDS"));
            Assert.That(text, Does.Contain("IDLE"), "nobody is listed as having nothing to do");
        }

        private BuildingActions Actions()
        {
            GameObject? found = GameObject.Find("Building Actions");
            Assert.That(found, Is.Not.Null, "nothing can be done with a building once it is up");
            return found!.GetComponent<BuildingActions>();
        }

        [UnityTest]
        public IEnumerator TearingSomethingDownGivesPartOfItBack()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            BuildingDefinition armory = OfCategory(BuildingCategory.Armory);
            _placer.Hold(armory);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            int afterBuilding = stores!.AmountOf(ResourceKind.Materials);
            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int id = site!.Buildings[0].Id;

            BuildingActions actions = Actions();
            actions.Select(id);
            Assert.That(actions.Demolish(), Is.True);
            yield return null;

            Assert.That(site.Buildings, Is.Empty, "the plot still thinks it is there");
            Assert.That(
                stores.AmountOf(ResourceKind.Materials),
                Is.GreaterThan(afterBuilding),
                "nothing came back from the rubble");

            // Part of it, not all: misplacing a building has to cost something.
            Assert.That(
                stores.AmountOf(ResourceKind.Materials),
                Is.LessThan(afterBuilding + armory.Cost[0].Amount),
                "a demolition refunded the whole price");
        }

        [UnityTest]
        public IEnumerator TearingSomethingDownTakesItOffTheScreen()
        {
            GameObject? built = GameObject.Find("Buildings");
            Assert.That(built, Is.Not.Null);

            _placer.Hold(OfCategory(BuildingCategory.Armory));
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;
            Assert.That(built!.transform.childCount, Is.EqualTo(1));

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            BuildingActions actions = Actions();
            actions.Select(site!.Buildings[0].Id);
            actions.Demolish();

            // Destroy lands at the end of the frame.
            yield return null;
            yield return null;

            Assert.That(
                built.transform.childCount,
                Is.Zero,
                "the building is gone from the plot and still on the screen");
        }

        [UnityTest]
        public IEnumerator TearingSomethingDownSendsItsWorkersHome()
        {
            var runtime = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();

            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int farm = site!.Buildings[0].Id;
            Colony colony = runtime.Colony!;
            Assert.That(colony.Assign(colony.People[0].Id, farm), Is.True);

            BuildingActions actions = Actions();
            actions.Select(farm);
            actions.Demolish();
            yield return null;

            Assert.That(
                colony.People[0].IsIdle,
                Is.True,
                "somebody is still working a building that is rubble");
        }

        [UnityTest]
        public IEnumerator ImprovingABuildingGrowsItAndCostsSomething()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);
            stores!.Set(ResourceKind.Materials, 500);
            stores.Set(ResourceKind.Water, 500);

            BuildingDefinition farm = OfCategory(BuildingCategory.Farm);
            Assert.That(farm.TopLevel, Is.EqualTo(4), "the farm has no ladder");

            _placer.Hold(farm);
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int id = site!.Buildings[0].Id;
            BuildingFootprint before = site.Buildings[0].Footprint;
            int salvageBefore = stores.AmountOf(ResourceKind.Materials);

            BuildingActions actions = Actions();
            actions.Select(id);
            Assert.That(actions.Upgrade(), Is.True);
            yield return null;

            PlacedBuilding grown = site.Find(id)!.Value;
            Assert.That(grown.Level, Is.EqualTo(2));
            Assert.That(grown.Footprint.Area, Is.GreaterThan(before.Area), "it did not grow");
            Assert.That(
                stores.AmountOf(ResourceKind.Materials),
                Is.LessThan(salvageBefore),
                "the upgrade was free");

            // And the level-two farm takes more hands than the level-one one did.
            Assert.That(
                grown.Rung!.WorkPosts,
                Is.GreaterThan(farm.Level(1)!.WorkPosts),
                "a bigger farm with the same crew");
        }

        [UnityTest]
        public IEnumerator AnEmptyStoreStopsAnImprovement()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);

            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            yield return null;

            stores!.Set(ResourceKind.Materials, 0);
            stores.Set(ResourceKind.Water, 0);

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            BuildingActions actions = Actions();
            actions.Select(site!.Buildings[0].Id);

            Assert.That(actions.Upgrade(), Is.False);
            Assert.That(site.Buildings[0].Level, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ABuildingAtTheTopOfItsLadderStaysThere()
        {
            Assert.That(GameServices.TryGet(out Stockpile? stores), Is.True);
            stores!.Set(ResourceKind.Materials, 5000);
            stores.Set(ResourceKind.Water, 5000);
            stores.Set(ResourceKind.Fuel, 5000);

            BuildingDefinition barracks = OfCategory(BuildingCategory.Barracks);
            _placer.Hold(barracks);

            // Bottom-left of the plot, clear of the forecourt, with room to grow.
            Assert.That(_placer.PlaceAt(new Vector2(6f, 3f)), Is.True);
            yield return null;

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int id = site!.Buildings[0].Id;
            BuildingActions actions = Actions();
            actions.Select(id);

            for (int step = 0; step < barracks.TopLevel - 1; step++)
            {
                Assert.That(actions.Upgrade(), Is.True, $"step {step + 1} refused");
                yield return null;
            }

            Assert.That(site.Find(id)!.Value.Level, Is.EqualTo(barracks.TopLevel));
            Assert.That(actions.Upgrade(), Is.False, "it went past the top of its ladder");
        }

        [UnityTest]
        public IEnumerator TheGhostIsPutAwayWhenNothingIsHeld()
        {
            GameObject? ghostObject = GameObject.Find("Build Ghost");
            Assert.That(ghostObject, Is.Not.Null, "there is no preview to hold");

            var ghost = ghostObject!.GetComponent<BuildGhost>();
            _placer.Hold(null);
            yield return null;

            Assert.That(ghost.IsShowing, Is.False, "a ghost of nothing is being drawn");
        }

        [UnityTest]
        public IEnumerator TheWheelOpensOnWhateverIsPickedAndShutsWithIt()
        {
            GameObject? wheelObject = GameObject.Find("Building Wheel");
            Assert.That(wheelObject, Is.Not.Null, "a building has no menu");
            var wheel = wheelObject!.GetComponent<BuildingWheelView>();

            _placer.Hold(OfCategory(BuildingCategory.Barracks));
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);
            _placer.Hold(null);
            yield return null;

            Assert.That(GameServices.TryGet(out BuildSite? site), Is.True);
            int id = site!.Buildings[0].Id;

            Actions().Select(id);
            yield return null;

            Assert.That(wheel.OpenOn, Is.EqualTo(id), "the wheel did not open");
            Assert.That(wheel.Slices.Count, Is.EqualTo(BuildingMenu.Slices));
            foreach (UnityEngine.UI.Text slice in wheel.Slices)
            {
                Assert.That(slice.text, Is.Not.Empty, "a slice of the wheel says nothing");
            }

            // Clicking off the building has to put it away again, or the wheel stays over a
            // plot the player is trying to build on.
            Actions().Select(0);
            yield return null;

            Assert.That(wheel.OpenOn, Is.Zero, "the wheel stayed open on nothing");
        }

        [UnityTest]
        public IEnumerator TheWheelTellsThePlotWhenItHasThePointer()
        {
            yield return null;

            Assert.That(
                GameServices.TryGet(out ZombieGame.Core.Input.PointerFocus? pointer),
                Is.True,
                "nothing can tell whether a click landed on the HUD");
            Assert.That(pointer!.OverTheHud, Is.False, "the HUD claims a pointer that is nowhere");
        }

        [UnityTest]
        public IEnumerator SomebodyIsStandingOnThePlotAndCanBeWalkedAbout()
        {
            yield return null;
            yield return null;

            GameObject? mc = GameObject.Find("MC");
            Assert.That(mc, Is.Not.Null, "the plot is a diagram, not a place");

            Assert.That(
                mc!.GetComponent<ZombieGame.Characters.CharacterMovement>(),
                Is.Not.Null,
                "nobody can be steered");
            Assert.That(
                mc.GetComponent<Rigidbody2D>(), Is.Not.Null, "walls will not stop them");
            Assert.That(
                mc.GetComponent<ZombieGame.Characters.CharacterFacing>(),
                Is.Not.Null,
                "they will face one way for ever");

            // PROJECT.md 4.6: the belt is wired into the scene and carried only at night. By
            // day the mouse button is the building button, and a weapon that can only ever hit
            // your own farm is worse than none — so the weapons are off, not absent.
            var gun = mc.GetComponent<ZombieGame.Characters.PlayerGun>();
            var bat = mc.GetComponent<ZombieGame.Characters.PlayerMelee>();

            Assert.That(gun, Is.Not.Null, "there is nothing to hand them when a night starts");
            Assert.That(bat, Is.Not.Null);
            Assert.That(gun.enabled, Is.False, "the colonist is armed on their own farm");
            Assert.That(bat.enabled, Is.False, "the colonist is armed on their own farm");
        }

        [UnityTest]
        public IEnumerator TheOneOnThePlotIsTheDrifter()
        {
            yield return null;
            yield return null;

            GameObject? mc = GameObject.Find("MC");
            Assert.That(mc, Is.Not.Null);

            var outfit = mc!.GetComponent<ZombieGame.Characters.CharacterOutfit>();
            Assert.That(outfit, Is.Not.Null, "nobody decides who they are");
            Assert.That(outfit.Wearing, Is.Not.Null, "the base was built with nobody in it");
            Assert.That(outfit.Wearing!.DisplayName, Is.EqualTo("Drifter"));

            // Four views and a walk with real frames in it, which is what the sheet was cut for.
            Assert.That(outfit.Wearing.Front, Has.Length.GreaterThan(1), "one standing pose");
            Assert.That(outfit.Wearing.Back, Is.Not.Empty, "they turn round when walking up");
            Assert.That(outfit.Wearing.Left, Has.Length.GreaterThan(4));
            Assert.That(outfit.Wearing.Right, Has.Length.GreaterThan(4));
        }

        [UnityTest]
        public IEnumerator ABuildingIsARoomWithWallsAndOneDoorway()
        {
            _placer.Hold(OfCategory(BuildingCategory.Barracks));
            Assert.That(
                _placer.PlaceAt(new Vector2(5f, 5f)), Is.True, "the barracks would not go down");
            _placer.Hold(null);
            yield return null;

            BuildingView[] built =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude);
            Assert.That(built, Has.Length.EqualTo(1));

            BoxCollider2D[] walls = built[0].GetComponents<BoxCollider2D>();
            Assert.That(walls, Is.Not.Empty, "the barracks is a picture on the floor");

            BuildingFootprint footprint = _placer.Site!.Find(built[0].Id)!.Value.Footprint;
            Assert.That(
                built[0].Footprint, Is.EqualTo(footprint), "the view forgot what it stands on");

            foreach (BoxCollider2D wall in walls)
            {
                Assert.That(wall.isTrigger, Is.False, "walking through it is still free");
            }

            // The doorway is a hole in the wall and not a thinner bit of it: a figure standing on
            // the steps has to be inside nothing at all, or there is no way in.
            Rect door = BuildingWalls.Doorway(footprint);
            Vector2 steps = (Vector2)built[0].transform.position + door.center;

            foreach (BoxCollider2D wall in walls)
            {
                Assert.That(
                    wall.enabled && wall.OverlapPoint(steps),
                    Is.False,
                    $"the doorway is walled up by {wall.offset} {wall.size}");
            }

            // And the walls really are there: the middle of the back wall is solid.
            WallSegment back = BuildingWalls.Segment(footprint, 0);
            Vector2 roof = (Vector2)built[0].transform.position + back.Offset;
            bool solid = false;
            foreach (BoxCollider2D wall in walls)
            {
                solid |= wall.enabled && wall.OverlapPoint(roof);
            }

            Assert.That(solid, Is.True, "the back wall is open ground");
        }

        [UnityTest]
        public IEnumerator TheDrawingSitsOnTheGroundTheBuildingStandsOn()
        {
            // The one the eye catches and no other test did: the walls were on the cells and the
            // picture was half a building further up the plot, so the farm's fence stood in open
            // ground and you were stopped by nothing you could see. Building sprites pivot at
            // the bottom of the drawing; the room is measured from the middle of the footprint.
            foreach (BuildingCategory category in
                     new[] { BuildingCategory.Farm, BuildingCategory.Barracks })
            {
                _placer.Hold(OfCategory(category));
                Assert.That(_placer.PlaceAt(new Vector2(6f, 4f)), Is.True, $"no {category}");
                _placer.Hold(null);
                yield return null;

                BuildingView[] built =
                    Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude);
                BuildingView view = built[built.Length - 1];

                var renderer = view.GetComponentInChildren<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null, $"the {category} is invisible");
                Assert.That(renderer.sprite, Is.Not.Null);

                Bounds drawn = renderer.bounds;
                Vector2 ground = view.transform.position;

                Assert.That(
                    drawn.center.x,
                    Is.EqualTo(ground.x).Within(0.01f),
                    $"the {category} is drawn sideways off its own ground");
                Assert.That(
                    drawn.center.y,
                    Is.EqualTo(ground.y).Within(0.01f),
                    $"the {category} is drawn {drawn.center.y - ground.y} cells off its ground");

                Assert.That(drawn.size.x, Is.EqualTo((float)view.Footprint.Width).Within(0.01f));
                Assert.That(drawn.size.y, Is.EqualTo((float)view.Footprint.Height).Within(0.01f));

                // And the wall really is under the wall: the back of the drawing is solid.
                WallSegment back = BuildingWalls.Segment(view.Footprint, 0);
                Vector2 roof = ground + back.Offset;
                bool solid = false;
                foreach (BoxCollider2D box in view.GetComponents<BoxCollider2D>())
                {
                    solid |= box.enabled && box.OverlapPoint(roof);
                }

                Assert.That(solid, Is.True, $"the {category}'s back wall is not where it is drawn");

                _placer.Site!.Remove(view.Id);
                Object.DestroyImmediate(view.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator WalkingIntoAWallStopsYou()
        {
            // Put up a barracks and walk the MC at its side wall. Before the walls existed, the
            // MC crossed the whole room as if it were painted on the ground.
            _placer.Hold(OfCategory(BuildingCategory.Barracks));
            Assert.That(
                _placer.PlaceAt(new Vector2(6f, 4f)), Is.True, "the barracks would not go down");
            _placer.Hold(null);
            yield return null;

            GameObject? mc = GameObject.Find("MC");
            Assert.That(mc, Is.Not.Null);

            BuildingView[] built =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude);
            Vector2 wall = built[0].transform.position;

            // Measured off the footprint rather than off a collider: the walls are five boxes
            // now, and the left one is a quarter of a cell thick.
            float halfWide = built[0].Footprint.Width * 0.5f;

            // Lined up with the middle of the building and one clear cell to its left, measured
            // off the building rather than guessed: a barracks that grows a cell wider one day
            // would otherwise start this test inside the wall.
            mc!.transform.position = new Vector3(wall.x - halfWide - 1f, wall.y, 0f);
            var input = mc.GetComponent<ZombieGame.Characters.PlayerInputReader>();
            input.SetInputOverride(Vector2.right, sprint: false);

            // Counted in physics steps: a batch run with nothing to draw gets through hundreds
            // of frames in a fraction of a second of game time.
            float nearest = float.MaxValue;
            for (int step = 0; step < 300; step++)
            {
                yield return new WaitForFixedUpdate();
                nearest = Mathf.Min(nearest, wall.x - mc.transform.position.x);
            }

            input.ClearInputOverride();

            float stoppedAt = wall.x - mc.transform.position.x;
            Assert.That(
                nearest,
                Is.LessThan(halfWide + 0.9f),
                "the MC never set off towards the barracks");

            // Stopped outside its half-width, give or take the skin the solver leaves. Walking
            // through would have put them the far side of it, which is a negative gap.
            Assert.That(
                stoppedAt,
                Is.GreaterThan(halfWide - 0.1f),
                $"the MC walked into the barracks and came out at {mc.transform.position}");
        }

        [UnityTest]
        public IEnumerator AWorkerWalksInAndStandsAtTheirPost()
        {
            // The farm, because a barracks is beds and has no work in it at all.
            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(
                _placer.PlaceAt(new Vector2(6f, 4f)), Is.True, "the farm would not go down");
            _placer.Hold(null);
            yield return null;

            GameObject? colonist = GameObject.Find("First Survivor");
            Assert.That(colonist, Is.Not.Null);
            var body = colonist!.GetComponent<SurvivorBody>();
            var stroll = colonist.GetComponent<ZombieGame.Characters.CharacterStroll>();
            Assert.That(body, Is.Not.Null, "nothing ties the figure to the colony");

            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            Assert.That(colony.Colony, Is.Not.Null);

            BuildingView farm =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude)[0];
            Vector2 middle = farm.transform.position;

            // Started square in front of the gate: getting in through a one-cell gap is the
            // thing being tested here, and the way across the plot to it is the test below.
            Rect door = BuildingWalls.Doorway(farm.Footprint);
            colonist.transform.position =
                middle + new Vector2(door.center.x, door.yMin - 1.5f);

            Survivor first = colony.Colony!.People[0];
            Assert.That(
                colony.Colony.Assign(first.Id, farm.Id), Is.True, "nobody could be put to work");

            // Up to half a minute of game time: a walk across the yard, in through the gate and
            // over to the bench, with the pauses that come of bumping a gatepost on the way.
            for (int step = 0; step < 1500 && !stroll.AtWork; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                stroll.AtWork,
                Is.True,
                $"the worker never got to their post; they are at {colonist.transform.position}");

            Assert.That(body.Workplace, Is.EqualTo(farm.Id));
            Assert.That(
                ((Vector2)colonist.transform.position - body.Post).magnitude,
                Is.LessThan(0.6f),
                "they stopped somewhere that is not their post");

            // And it is a post inside the room, not a spot in the yard outside it.
            Rect room = BuildingWalls.Room(farm.Footprint);
            Vector2 local = (Vector2)colonist.transform.position - middle;
            Assert.That(
                room.xMin - 0.3f <= local.x && local.x <= room.xMax + 0.3f,
                Is.True,
                $"the worker is standing outside the farm at {local}");
            Assert.That(
                room.yMin - 0.3f <= local.y && local.y <= room.yMax + 0.3f,
                Is.True,
                $"the worker is standing outside the farm at {local}");
        }

        [UnityTest]
        public IEnumerator AWorkerGetsToTheirPostFromWhereverTheyWereStanding()
        {
            // The same journey as the test above, but starting where the scene actually puts
            // people instead of two steps in front of the gate. This is the one the player sees:
            // somebody is told to work and has to cross the plot, round the building, and find
            // the door — and a figure that steers straight at the bench leans on the back wall
            // for the rest of the day.
            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(
                _placer.PlaceAt(new Vector2(3f, 5f)), Is.True, "the farm would not go down");
            _placer.Hold(null);
            yield return null;

            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            BuildingView farm =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude)[0];

            Survivor first = colony.Colony!.People[0];
            Assert.That(colony.Colony.Assign(first.Id, farm.Id), Is.True);

            SurvivorBody body = TheBodyOf(first.Id);
            var stroll = body.GetComponent<ZombieGame.Characters.CharacterStroll>();
            Vector2 from = body.transform.position;

            for (int step = 0; step < 2400 && !stroll.AtWork; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                stroll.AtWork,
                Is.True,
                $"set off from {from} and got no further than {body.transform.position}");
        }

        private SurvivorBody TheBodyOf(int survivorId)
        {
            foreach (SurvivorBody body in
                     Object.FindObjectsByType<SurvivorBody>(FindObjectsInactive.Exclude))
            {
                if (body.Answers == survivorId)
                {
                    return body;
                }
            }

            Assert.Fail($"nobody on the plot stands in for survivor {survivorId}");
            return null!;
        }

        [UnityTest]
        public IEnumerator SendingAWorkerHomeGivesThemThePlotBack()
        {
            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(
                _placer.PlaceAt(new Vector2(6f, 4f)), Is.True, "the farm would not go down");
            _placer.Hold(null);
            yield return null;

            GameObject? colonist = GameObject.Find("First Survivor");
            var stroll = colonist!.GetComponent<ZombieGame.Characters.CharacterStroll>();
            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            BuildingView farm =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude)[0];

            Survivor first = colony.Colony!.People[0];
            Assert.That(colony.Colony.Assign(first.Id, farm.Id), Is.True);
            yield return null;
            yield return null;

            Assert.That(stroll.HasAJob, Is.True, "being put to work told the figure nothing");

            colony.Colony.Unassign(first.Id);
            yield return null;
            yield return null;

            Assert.That(stroll.HasAJob, Is.False, "they are still standing at the bench");
            Assert.That(stroll.AtWork, Is.False);
        }

        private static NightWatch TheNight()
        {
            GameObject? watch = GameObject.Find("Night Watch");
            Assert.That(watch, Is.Not.Null, "the base has no night");
            return watch!.GetComponent<NightWatch>();
        }

        private static ZombieGame.AI.ZombieDirector TheHorde()
        {
            GameObject? director = GameObject.Find("Zombie Director");
            Assert.That(director, Is.Not.Null, "nobody comes up the road");
            return director!.GetComponent<ZombieGame.AI.ZombieDirector>();
        }

        /// <summary>Puts the whole wave down, which is the only way a night ends today.</summary>
        private static void HoldThePlot()
        {
            ZombieGame.AI.ZombieManager horde = TheHorde().Manager;
            for (int guard = 0; horde.Count > 0 && guard < 500; guard++)
            {
                horde.Damage(0, new ZombieGame.Combat.DamageInfo(9999f));
            }
        }

        [UnityTest]
        public IEnumerator EndingTheDayStartsANightAndTheNightEndsTheDay()
        {
            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            NightWatch night = TheNight();
            GameObject mc = GameObject.Find("MC")!;
            var bat = mc.GetComponent<ZombieGame.Characters.PlayerMelee>();

            yield return null;

            Assert.That(colony.DaysLived, Is.EqualTo(0));
            Assert.That(night.IsNight, Is.False, "the plot is under attack before anything began");
            Assert.That(bat.enabled, Is.False, "the MC is armed in broad daylight");

            night.EndDay();
            yield return null;

            // The day has not turned over: it is tonight that decides what yesterday was worth.
            Assert.That(night.IsNight, Is.True, "nobody came");
            Assert.That(night.Night, Is.EqualTo(1));
            Assert.That(night.Arrived, Is.GreaterThan(0), "the wave was empty");
            Assert.That(night.Left, Is.EqualTo(night.Arrived));
            Assert.That(colony.DaysLived, Is.EqualTo(0), "the day turned over without a fight");

            Assert.That(bat.enabled, Is.True, "the MC faces the wave bare-handed");
            Assert.That(_placer.Barred, Is.True, "a barracks can be put up mid-fight");

            HoldThePlot();
            yield return null;
            yield return null;

            Assert.That(night.IsNight, Is.False, "the night never ended");
            Assert.That(colony.DaysLived, Is.EqualTo(1), "the day never turned over");
            Assert.That(bat.enabled, Is.False, "the belt stayed out in the morning");
            Assert.That(_placer.Barred, Is.False, "building never came back");
        }

        [UnityTest]
        public IEnumerator TheSecondNightIsWorseThanTheFirst()
        {
            NightWatch night = TheNight();
            yield return null;

            night.EndDay();
            yield return null;
            int first = night.Arrived;
            HoldThePlot();
            yield return null;
            yield return null;

            night.EndDay();
            yield return null;

            Assert.That(night.Night, Is.EqualTo(2), "the colony is living the same night twice");
            Assert.That(
                night.Arrived,
                Is.GreaterThan(first),
                "the second night is no worse than the first, so nothing has to be built");

            HoldThePlot();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheyWalkInFromTheRoadAndNotOntoThePlot()
        {
            NightWatch night = TheNight();
            yield return null;

            night.EndDay();
            yield return null;

            ZombieGame.AI.ZombieManager horde = TheHorde().Manager;
            Assert.That(horde.Count, Is.GreaterThan(0));

            // Every one of them on the road, which is the one piece of the site nothing can be
            // built on and the reason it is barred. A wave that appears among the buildings is
            // a cheat however loud the colony has been — and now that the rest of the site is
            // buildable, one that appears beside the drive could be a wave inside a fence.
            // Asked of the ground rather than of a line across the map: the site reaches out to
            // the fence, so "below the plot" would pass for a zombie standing in the trees.
            BuildSite site = _placer.Site!;
            for (int i = 0; i < horde.Count; i++)
            {
                Vector2 at = horde.Get(i).Position;
                Assert.That(
                    Barred(site, at.x, at.y),
                    Is.True,
                    $"a zombie started the night off the road, at {at}");
            }

            HoldThePlot();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverybodyInTheColonyHasABodyAndNoTwoShareOne()
        {
            yield return null;
            yield return null;

            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            Assert.That(colony.Colony, Is.Not.Null);

            SurvivorBody[] bodies =
                Object.FindObjectsByType<SurvivorBody>(FindObjectsInactive.Exclude);

            // One figure per person. The founders are built into the scene and the bodies are
            // placed by hand beside them, so the two lists drifting apart is the fault to catch:
            // a colony of four with three figures is a name nobody can see.
            Assert.That(
                bodies,
                Has.Length.EqualTo(colony.Colony!.Count),
                "the plot and the roster disagree about how many people live here");

            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (SurvivorBody body in bodies)
            {
                var who = body.GetComponent<ZombieGame.Characters.CharacterStroll>();
                Assert.That(who, Is.Not.Null, $"{body.name} has no legs");
                Assert.That(
                    seen.Add(body.Answers),
                    Is.True,
                    $"two figures are both standing in for survivor {body.Answers}");
                Assert.That(colony.Colony.Find(body.Answers), Is.Not.Null, "a body with no name");
            }
        }

        [UnityTest]
        public IEnumerator PuttingOnePersonToWorkMovesOnlyTheirFigure()
        {
            _placer.Hold(OfCategory(BuildingCategory.Farm));
            Assert.That(
                _placer.PlaceAt(new Vector2(6f, 4f)), Is.True, "the farm would not go down");
            _placer.Hold(null);
            yield return null;

            var colony = GameObject.Find("Colony")!.GetComponent<ColonyRuntime>();
            BuildingView farm =
                Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Exclude)[0];

            Survivor first = colony.Colony!.People[0];
            Assert.That(colony.Colony.Assign(first.Id, farm.Id), Is.True);
            yield return null;
            yield return null;

            foreach (SurvivorBody body in
                     Object.FindObjectsByType<SurvivorBody>(FindObjectsInactive.Exclude))
            {
                var stroll = body.GetComponent<ZombieGame.Characters.CharacterStroll>();
                bool theirs = body.Answers == first.Id;

                Assert.That(
                    stroll.HasAJob,
                    Is.EqualTo(theirs),
                    theirs
                        ? "the one put to work was never told"
                        : $"{body.name} went to work in somebody else's place");
            }
        }

        [UnityTest]
        public IEnumerator TheColonyHasAFirstSurvivorWithABodyOnThePlot()
        {
            yield return null;
            yield return null;

            GameObject? colonist = GameObject.Find("First Survivor");
            Assert.That(colonist, Is.Not.Null, "the colony is a list of names again");

            Assert.That(
                colonist!.GetComponent<ZombieGame.Characters.CharacterStroll>(),
                Is.Not.Null,
                "they will stand on one spot all game");
            Assert.That(
                colonist.GetComponent<Rigidbody2D>(), Is.Not.Null, "walls will not stop them");

            // No keys and no belt. A second input reader in the scene would read the same keys
            // as the MC, and the pair would cross the plot in step like a parade.
            Assert.That(
                colonist.GetComponent<ZombieGame.Characters.PlayerInputReader>(),
                Is.Null,
                "the survivor is steered by the player's keys");
            Assert.That(colonist.GetComponent<ZombieGame.Characters.PlayerGun>(), Is.Null);
            Assert.That(colonist.GetComponent<ZombieGame.Characters.PlayerMelee>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator TheFirstSurvivorIsNotWhoeverThePlayerIs()
        {
            yield return null;
            yield return null;

            GameObject? mc = GameObject.Find("MC");
            GameObject? colonist = GameObject.Find("First Survivor");
            Assert.That(mc, Is.Not.Null);
            Assert.That(colonist, Is.Not.Null);

            var worn = mc!.GetComponent<ZombieGame.Characters.CharacterOutfit>();
            var spare = colonist!.GetComponent<ZombieGame.Characters.SpareOutfit>();
            Assert.That(spare, Is.Not.Null, "nobody decides who the survivor is");
            Assert.That(spare.Wearing, Is.Not.Null, "the plot was built with a nameless figure");

            // Compared against whoever is actually being played rather than against one name:
            // the point is that the base never shows the player twice, whichever card was
            // pressed on the way in.
            Assert.That(
                spare.Wearing!.DisplayName,
                Is.Not.EqualTo(worn.Wearing!.DisplayName),
                "the player is standing next to a copy of themselves");

            Assert.That(spare.Wearing.CanBeDrawn, Is.True, "the survivor has no walk");
        }

        [UnityTest]
        public IEnumerator TheFirstSurvivorWalksOffOnTheirOwnAndStaysOnThePlot()
        {
            yield return null;

            GameObject? colonist = GameObject.Find("First Survivor");
            Assert.That(colonist, Is.Not.Null);

            var stroll = colonist!.GetComponent<ZombieGame.Characters.CharacterStroll>();
            Vector2 started = colonist.transform.position;
            float furthest = 0f;

            // Counted in physics steps, not rendered frames. Walking happens in FixedUpdate, and
            // a batch run with nothing to draw rattles through hundreds of frames in a fraction
            // of a second of game time — in frames, this test watched for half a second and
            // concluded the survivor was scenery.
            // Twelve seconds: long enough for the first pause, a walk, and a stop.
            for (int step = 0; step < 600; step++)
            {
                yield return new WaitForFixedUpdate();

                Vector2 here = colonist.transform.position;
                furthest = Mathf.Max(furthest, (here - started).magnitude);

                // A little slack on the edges, because stopping takes a step and the spot they
                // are heading for is the last cell rather than the fence.
                Assert.That(
                    stroll.Area.xMin - 1.5f <= here.x && here.x <= stroll.Area.xMax + 1.5f,
                    Is.True,
                    $"the survivor walked off the plot at {here}");
                Assert.That(
                    stroll.Area.yMin - 1.5f <= here.y && here.y <= stroll.Area.yMax + 1.5f,
                    Is.True,
                    $"the survivor walked off the plot at {here}");
            }

            Assert.That(furthest, Is.GreaterThan(0.25f), "the survivor never left their spot");
        }

        [UnityTest]
        public IEnumerator TheBaseHasAWayOutAndItIsWiredToThePlot()
        {
            yield return null;

            GameObject? launcherObject = GameObject.Find("Raid Launcher");
            Assert.That(launcherObject, Is.Not.Null, "there is no way off the plot");

            RaidLauncher launcher = launcherObject!.GetComponent<RaidLauncher>();
            Assert.That(launcher.CanGo, Is.True, "the squad cannot leave on the first day");
            Assert.That(launcher.Why, Is.Empty);

            // Opened on its own there is no run yet, and that is the point: nothing is
            // remembered about a base nobody started a game in.
            Assert.That(launcher.Run, Is.Null, "a run started itself");
        }

        [UnityTest]
        public IEnumerator TheOrdersPanelListsWhatTheColonyIsAskedFor()
        {
            yield return null;
            yield return null;

            GameObject? presenterObject = GameObject.Find("Colony Task Presenter");
            Assert.That(presenterObject, Is.Not.Null, "the colony is given no orders");

            ColonyTaskPresenter presenter = presenterObject!.GetComponent<ColonyTaskPresenter>();

            Assert.That(presenter.ListText, Does.Contain("BARRACKS"));
            Assert.That(presenter.ListText, Does.Contain("FARM"));
            Assert.That(presenter.ListText, Does.Contain("WORK"));
            Assert.That(presenter.ListText, Does.Contain("["), "nothing can be ticked off");
            Assert.That(presenter.RaidOffered, Is.True, "the raid button is dead on day one");
            Assert.That(presenter.RaidLabelText, Is.EqualTo("HIT THE ROAD"));
        }

        [UnityTest]
        public IEnumerator TheOrdersAreOnACardWithOneLineEach()
        {
            yield return null;
            yield return null;

            GameObject? cardObject = GameObject.Find("Colony Orders");
            Assert.That(cardObject, Is.Not.Null, "the orders have no card to sit on");

            TaskCardView card = cardObject!.GetComponent<TaskCardView>();
            Assert.That(card, Is.Not.Null, "the orders panel is not a card");
            Assert.That(card.HeadingText, Is.EqualTo(ColonyTaskPresenter.Heading));
            Assert.That(
                card.RowsShown,
                Is.EqualTo(ColonyTasks.Count),
                "one line per order, no more and no fewer");
            Assert.That(card.LineAt(0).Title, Does.Contain("BARRACKS"));
            Assert.That(card.LineAt(0).Done, Is.False, "an empty plot has a barracks on it");
        }

        [UnityTest]
        public IEnumerator BuildingSomethingTicksItsLineOffTheCard()
        {
            yield return null;

            GameObject? cardObject = GameObject.Find("Colony Orders");
            Assert.That(cardObject, Is.Not.Null);

            TaskCardView card = cardObject!.GetComponent<TaskCardView>();
            Assert.That(card.LineAt(0).Done, Is.False, "an empty plot has a barracks on it");

            _placer.Hold(OfCategory(BuildingCategory.Barracks));
            Assert.That(_placer.PlaceAt(new Vector2(7f, 4f)), Is.True);

            yield return null;
            yield return null;

            // The card is derived from the plot every frame, so a building that is up ticks its
            // own line without anything having to tell the card about it.
            Assert.That(card.LineAt(0).Done, Is.True, "the barracks is up and the line is open");
            Assert.That(card.LineAt(0).Detail, Is.EqualTo("UP"));
            Assert.That(card.LineAt(1).Done, Is.False, "the farm ticked itself off too");
        }

        [UnityTest]
        public IEnumerator TheCardFoldsAwayAndStaysFolded()
        {
            yield return null;
            yield return null;

            TaskCardView card = GameObject.Find("Colony Orders")!.GetComponent<TaskCardView>();
            Assert.That(card.RowsShown, Is.EqualTo(ColonyTasks.Count));

            card.Toggle();
            yield return null;
            yield return null;

            // The presenter writes to the card every frame; a fold it undid would be a fold that
            // lasted a frame.
            Assert.That(card.Folded, Is.True);
            Assert.That(card.RowsShown, Is.Zero, "the list is still across the plot");
            Assert.That(card.LineCount, Is.EqualTo(ColonyTasks.Count), "and it forgot the orders");
            Assert.That(card.Text, Does.Contain("BARRACKS"), "a folded card forgets what is on it");

            card.Toggle();
            yield return null;

            Assert.That(card.RowsShown, Is.EqualTo(ColonyTasks.Count), "it did not come back");
        }

        [UnityTest]
        public IEnumerator TheCameraFollowsTheWalkerAndStopsAtTheFence()
        {
            yield return null;

            GameObject mc = GameObject.Find("MC")!;
            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();

            Assert.That(follow, Is.Not.Null, "the base camera is parked");
            Assert.That(follow.Target, Is.EqualTo(mc.transform), "it is not watching the MC");

            Rect ground = follow.Ground;
            Assert.That(ground.width, Is.GreaterThan(30f), "the site is one screen wide");
            Assert.That(ground.height, Is.GreaterThan(16f));

            float before = camera.transform.position.x;

            // Walked, not teleported past the fence: the point is that the camera goes with them
            // and then stops of its own accord.
            mc.transform.position = new Vector3(ground.xMin + 3f, 0f, 0f);
            for (int frame = 0; frame < 240; frame++)
            {
                yield return null;
            }

            float after = camera.transform.position.x;
            Assert.That(after, Is.LessThan(before - 1f), "the camera stayed where it was");

            float half = camera.orthographicSize * camera.aspect;
            Assert.That(
                after - half,
                Is.GreaterThanOrEqualTo(ground.xMin - 0.01f),
                "the camera is looking off the edge of the ground");
        }

        [UnityTest]
        public IEnumerator ThereIsAFenceRoundTheSite()
        {
            yield return null;

            GameObject? walls = GameObject.Find("Tilemap_Walls");
            Assert.That(walls, Is.Not.Null, "nothing stops anyone walking off the site");

            var collider = walls!.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
            Assert.That(collider, Is.Not.Null, "the fence is a picture of a fence");

            var composite = walls.GetComponent<CompositeCollider2D>();
            Assert.That(composite, Is.Not.Null);
            Assert.That(composite.shapeCount, Is.GreaterThan(0), "the fence has no shape in it");
        }
    }
}
