#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Editor.Art;
using ZombieGame.Editor.Content;
using ZombieGame.World;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The map and what the road costs.
    /// </summary>
    /// <remarks>
    /// Travel is where a colony can lose a day and a tank of fuel at once, so the arithmetic
    /// has to be the same everywhere it is read. The failures worth catching here are quiet
    /// ones: a price that leaves out the drive home, or a place that can be reached and not
    /// returned from, both of which look perfectly reasonable on the map.
    /// </remarks>
    [TestFixture]
    public sealed class WorldMapTests
    {
        private static WorldAtlas Atlas()
        {
            WorldAtlas atlas = WorldLibrary.Build();
            Assert.That(atlas, Is.Not.Null, "the map was not written");
            Assert.That(atlas.Rules, Is.Not.Null, "no travel rules");
            Assert.That(atlas.Projection, Is.Not.Null, "the map has no projection");
            return atlas;
        }

        [Test]
        public void TheMapHasAHomeAndSomewhereToGo()
        {
            WorldAtlas atlas = Atlas();

            Assert.That(atlas.Home, Is.Not.Null, "the colony is not on its own map");
            Assert.That(atlas.Nearest(), Is.Not.Null, "there is nowhere to drive to");
            Assert.That(atlas.Regions.Count, Is.GreaterThan(1), "Europe is one region");
        }

        [Test]
        public void EveryPlaceIsSomewhereAndSaysWhatItIs()
        {
            foreach (NodeDefinition node in Atlas().Nodes)
            {
                Assert.That(node, Is.Not.Null, "the map has a hole in it");
                Assert.That(node.DisplayName, Is.Not.Empty, $"{node.Id} has no name");
                Assert.That(node.Blurb, Is.Not.Empty, $"{node.Id} says nothing about itself");
                Assert.That(node.Range, Is.GreaterThanOrEqualTo(0));

                // Home is the one place with no road to it, and the one place with no zone.
                if (node.IsHome)
                {
                    Assert.That(node.Range, Is.Zero, "home is not where you are");
                }
            }
        }

        [Test]
        public void APriceIncludesTheDriveHome()
        {
            TravelRules rules = Atlas().Rules!;

            int there = Mathf.CeilToInt(50 * rules.FuelPerHundredKm / 100f);
            int both = rules.FuelFor(50);

            // The failure this catches is a map that prices every trip at half what it costs,
            // which only shows up when a squad runs dry on the way back.
            Assert.That(both, Is.GreaterThanOrEqualTo(there * 2));
            Assert.That(rules.FuelFor(0), Is.Zero, "standing still costs fuel");
            Assert.That(rules.FuelFor(1), Is.GreaterThanOrEqualTo(rules.LeastFuel));
        }

        [Test]
        public void TheNearestPlaceCanBeReachedOnTheColonysOwnFuel()
        {
            WorldAtlas atlas = Atlas();
            TravelRules rules = atlas.Rules!;
            NodeDefinition first = atlas.Nearest()!;

            // The first trip of a run has to be possible, or the map is a wall on day one.
            Assert.That(rules.InRange(first.Range), Is.True, "the nearest place is out of range");
            Assert.That(first.CanBeVisited, Is.True, "the nearest place has no zone");
        }

        [Test]
        public void ATripIsPricedAndRefusedForOneReasonAtATime()
        {
            WorldAtlas atlas = Atlas();
            TravelRules rules = atlas.Rules!;
            NodeDefinition first = atlas.Nearest()!;
            int fuel = rules.FuelFor(first.Range);

            TravelPlan ready = TravelPlan.For(rules, first, fuel, freeToday: true);
            Assert.That(ready.CanGo, Is.True, ready.Why);
            Assert.That(ready.Fuel, Is.EqualTo(fuel));
            Assert.That(ready.Why, Is.Empty);

            TravelPlan dry = TravelPlan.For(rules, first, fuel - 1, freeToday: true);
            Assert.That(dry.Verdict, Is.EqualTo(TravelVerdict.NoFuel));
            Assert.That(dry.Fuel, Is.EqualTo(fuel), "a refused trip forgot what it would cost");

            TravelPlan spent = TravelPlan.For(rules, first, fuel, freeToday: false);
            Assert.That(spent.Verdict, Is.EqualTo(TravelVerdict.BeenOutToday));

            TravelPlan nowhere = TravelPlan.For(rules, null, fuel, freeToday: true);
            Assert.That(nowhere.Verdict, Is.EqualTo(TravelVerdict.Nowhere));
            Assert.That(nowhere.Why, Is.Not.Empty, "a refusal with nothing to say");
        }

        [Test]
        public void HomeIsNotAPlaceYouDriveTo()
        {
            WorldAtlas atlas = Atlas();

            TravelPlan plan = TravelPlan.For(atlas.Rules, atlas.Home, 999, freeToday: true);

            Assert.That(plan.CanGo, Is.False, "the squad drove to the plot they are standing on");
        }

        [Test]
        public void SomewhereWithNoZoneSaysSoRatherThanLoadingNothing()
        {
            WorldAtlas atlas = Atlas();

            // Every place on the map leads somewhere today, so the one with nothing at the end
            // of the road is made here. The rule outlives the table: the next place added to
            // the map arrives without a zone, and it has to say so rather than load an empty
            // scene name.
            var empty = ScriptableObject.CreateInstance<NodeDefinition>();
            try
            {
                Assert.That(empty.CanBeVisited, Is.False, "a fresh node already has a zone");

                TravelPlan plan = TravelPlan.For(atlas.Rules, empty, 999, freeToday: true);
                Assert.That(plan.Verdict, Is.EqualTo(TravelVerdict.NothingThere));
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void TheFarRegionsAreOnTheMapAndOutOfReach()
        {
            WorldAtlas atlas = Atlas();
            TravelRules rules = atlas.Rules!;

            bool anyFar = false;
            foreach (NodeDefinition node in atlas.Nodes)
            {
                if (node == null || rules.InRange(node.Range))
                {
                    continue;
                }

                anyFar = true;
                TravelPlan plan = TravelPlan.For(rules, node, 9999, freeToday: true);
                Assert.That(
                    plan.Verdict == TravelVerdict.TooFar
                    || plan.Verdict == TravelVerdict.NothingThere,
                    Is.True,
                    $"{node.Id} is further than the colony can drive and says otherwise");
            }

            // The map is meant to show more than the colony can use yet: a map with nothing
            // out of reach on it is a list of today's errands.
            Assert.That(anyFar, Is.True, "everywhere on the map is already reachable");
        }

        [Test]
        public void ARegionOpensWhenTheColonyCanDriveThatFar()
        {
            WorldAtlas atlas = Atlas();

            foreach (RegionDefinition region in atlas.Regions)
            {
                Assert.That(region.OpenAt(region.OpensAtRange), Is.True);
                if (region.OpensAtRange > 0)
                {
                    Assert.That(region.OpenAt(region.OpensAtRange - 1), Is.False);
                }
            }
        }

        [Test]
        public void TheTravelServiceRemembersOnePlaceAndLetsItGo()
        {
            var travel = new ZombieGame.Core.Travel.WorldTravel();
            Assert.That(travel.HasDestination, Is.False);

            travel.GoTo("Node_Berlin");
            Assert.That(travel.Destination, Is.EqualTo("Node_Berlin"));

            travel.GoTo(null);
            Assert.That(travel.HasDestination, Is.False, "nowhere is still somewhere");
        }

        [Test]
        public void ThePinsSitWhereTheMapWasPainted()
        {
            MapProjection projection = Atlas().Projection!;

            // The Brandenburg Gate is painted at these coordinates, and the generator that drew
            // the map put its sprite at 537, 426 in the finished picture. If the projection here
            // and the one the art was made with ever drift apart, every pin slides off its town
            // together and nothing else in the game notices.
            Vector2 gate = projection.PixelFor(13.4f, 52.5f) * MapArt.DrawnScale;

            Assert.That(gate.x, Is.EqualTo(537f).Within(MapArt.DrawnScale));
            Assert.That(gate.y, Is.EqualTo(426f).Within(MapArt.DrawnScale));

            // And again at the far corner of the map, because one matching point only proves the
            // two projections agree somewhere. The Acropolis is painted at 699, 747.
            Vector2 acropolis = projection.PixelFor(23f, 38.2f) * MapArt.DrawnScale;

            Assert.That(acropolis.x, Is.EqualTo(699f).Within(MapArt.DrawnScale));
            Assert.That(acropolis.y, Is.EqualTo(747f).Within(MapArt.DrawnScale));

            // A pin is hung by a RectTransform, which measures from the middle of the map and
            // counts upwards, while the picture is measured down from its top-left corner.
            Vector2 point = projection.PointFor(13.4f, 52.5f);
            Vector2 unscaled = gate / MapArt.DrawnScale;

            Assert.That(point.x, Is.EqualTo(unscaled.x - (projection.Size.x / 2f)).Within(0.01f));
            Assert.That(point.y, Is.EqualTo((projection.Size.y / 2f) - unscaled.y).Within(0.01f));
        }

        [Test]
        public void EveryPinIsOnLandInThePartOfEuropeItClaims()
        {
            WorldAtlas atlas = Atlas();
            MapProjection projection = atlas.Projection!;
            Texture2D? mask = MapArt.Mask();

            Assert.That(mask, Is.Not.Null, "the region mask was not imported");
            Assert.That(mask!.isReadable, Is.True, "the region mask cannot be read");

            // The mask is the map's own answer to "what is under this point": one flat colour
            // per region and black for the sea. A pin in the water, or filed under the wrong
            // region, is invisible on a screenshot and obvious here.
            var seen = new System.Collections.Generic.Dictionary<string, Color32>();
            foreach (NodeDefinition node in atlas.Nodes)
            {
                if (node == null || node.Region == null)
                {
                    continue;
                }

                Vector2 pixel = projection.PixelFor(node.Longitude, node.Latitude)
                                * MapArt.DrawnScale;

                // The mask is stored bottom-up, as every texture is, and the projection counts
                // down from the top edge.
                Color32 under = mask.GetPixel(
                    Mathf.RoundToInt(pixel.x),
                    mask.height - 1 - Mathf.RoundToInt(pixel.y));

                Assert.That(
                    under.r + under.g + under.b,
                    Is.GreaterThan(0),
                    $"{node.Id} is pinned in the sea");

                string region = node.Region.Id;
                if (seen.TryGetValue(region, out Color32 first))
                {
                    Assert.That(
                        under.r == first.r && under.g == first.g && under.b == first.b,
                        Is.True,
                        $"{node.Id} is filed under {region} and painted somewhere else");
                }
                else
                {
                    seen[region] = under;
                }
            }

            Assert.That(seen.Count, Is.GreaterThan(1), "every pin is in one region");
        }

        [Test]
        public void NoDistanceOnTheMapIsTypedInByHand()
        {
            WorldAtlas atlas = Atlas();
            MapProjection projection = atlas.Projection!;
            NodeDefinition home = atlas.Home!;

            foreach (NodeDefinition node in atlas.Nodes)
            {
                if (node == null)
                {
                    continue;
                }

                int drive = projection.RoadKmBetween(
                    home.Longitude, home.Latitude, node.Longitude, node.Latitude);

                // A range that disagrees with the pin it belongs to is the one error on a map
                // that nobody catches by looking: the panel says four hundred km and the dot is
                // on the other side of Europe.
                Assert.That(
                    node.Range,
                    Is.EqualTo(drive),
                    $"{node.Id} says it is {node.Range} km away and its pin says {drive}");
            }
        }

        [Test]
        public void EveryRegionSaysWhatItIsAndHowBadItIs()
        {
            foreach (RegionDefinition region in Atlas().Regions)
            {
                Assert.That(region, Is.Not.Null);
                Assert.That(region.DisplayName, Is.Not.Empty);
                Assert.That(region.Character, Is.Not.Empty, $"{region.Id} has no character");
                Assert.That(region.Blurb, Is.Not.Empty, $"{region.Id} says nothing about itself");
                Assert.That(region.Danger, Is.InRange(1, 5));

                // The map art has an overlay for each region, matched by name. A region with no
                // overlay lights nothing up when it is picked, silently.
                Assert.That(
                    MapArt.Highlight(region.Id),
                    Is.Not.Null,
                    $"{region.Id} has no overlay in the map art");
            }
        }

        [Test]
        public void ARegionsOwnViewHoldsEveryPlaceInIt()
        {
            WorldAtlas atlas = Atlas();

            foreach (RegionDefinition region in atlas.Regions)
            {
                Assert.That(region.FrameSize.x, Is.GreaterThan(0f), $"{region.Id} has no frame");
                Assert.That(region.FrameSize.y, Is.GreaterThan(0f), $"{region.Id} has no frame");

                // The region view opens framed on exactly this piece of map. A place outside its
                // own region's bounds is a pin the player can never see or click, and nothing
                // about the map looks wrong when it happens.
                Rect frame = region.Bounds;

                foreach (NodeDefinition node in atlas.Nodes)
                {
                    if (node == null || node.Region != region)
                    {
                        continue;
                    }

                    Assert.That(
                        frame.Contains(atlas.PointFor(node)),
                        Is.True,
                        $"{node.Id} falls outside the view of {region.Id}");
                }
            }
        }

        [Test]
        public void ARegionsViewOpensOnTheWholeOfIt()
        {
            var window = new Vector2(440f, 300f);

            foreach (RegionDefinition region in Atlas().Regions)
            {
                float zoom = region.ZoomInto(window);
                Vector2 shown = region.FrameSize * zoom;

                Assert.That(zoom, Is.GreaterThanOrEqualTo(1f), $"{region.Id} shrinks the map");

                // The whole region, or the view is not a view of the region: this is the test
                // that would have caught "the Iberian Peninsula" opening on Barcelona.
                Assert.That(
                    shown.x, Is.LessThanOrEqualTo(window.x + 0.001f),
                    $"{region.Id} is cut off across");
                Assert.That(
                    shown.y, Is.LessThanOrEqualTo(window.y + 0.001f),
                    $"{region.Id} is cut off down");

                // And no further out than it has to be, or the region sits in the middle of the
                // window with Europe around it.
                Assert.That(
                    Mathf.Min(window.x - shown.x, window.y - shown.y),
                    Is.LessThan(1f),
                    $"{region.Id} does not fill the window in either direction");
            }
        }

        [Test]
        public void EveryPlaceTheColonyCanDriveToHasSomewhereToArrive()
        {
            foreach (NodeDefinition node in Atlas().Nodes)
            {
                if (node == null || node.IsHome)
                {
                    continue;
                }

                // A pin with no zone is a place the map offers and the game cannot open. Three
                // zones to twelve places, so places of a kind share one — but every one of them
                // leads somewhere.
                Assert.That(
                    node.CanBeVisited,
                    Is.True,
                    $"{node.Id} is on the map with nothing at the end of the road");
                Assert.That(
                    new[]
                    {
                        GameScenes.MissionTown, GameScenes.MissionDepot, GameScenes.MissionFarm,
                        GameScenes.MissionCastle,
                    },
                    Does.Contain(node.ZoneScene),
                    $"{node.Id} names a zone that is not one of the built ones");
            }
        }

        [Test]
        public void TheColonyStartsAbleToReachSomeOfTheMapAndNotAllOfIt()
        {
            WorldAtlas atlas = Atlas();
            TravelRules? rules = atlas.Rules;
            Assert.That(rules, Is.Not.Null, "the map has no travel rules");

            int reachable = 0;
            foreach (NodeDefinition node in atlas.Nodes)
            {
                if (node != null && !node.IsHome && rules!.InRange(node.Range)
                    && atlas.Reached(node, rules.Range))
                {
                    reachable++;
                }
            }

            // Enough to make a run out of, and not the whole continent. One place is an errand;
            // all twelve is a menu of zones with a picture of Europe behind it.
            Assert.That(
                reachable,
                Is.GreaterThanOrEqualTo(3),
                "there is nowhere to drive on the first day");
            Assert.That(
                reachable,
                Is.LessThan(atlas.Nodes.Count - 1),
                "the map opens with everywhere already in reach");
        }

        [Test]
        public void EveryKindOfPlaceHasAWordForIt()
        {
            foreach (NodeKind kind in System.Enum.GetValues(typeof(NodeKind)))
            {
                string label = NodeKinds.Label(kind);
                Assert.That(label, Is.Not.Empty);
                Assert.That(label, Is.EqualTo(label.ToUpperInvariant()));
            }
        }
    }
}
