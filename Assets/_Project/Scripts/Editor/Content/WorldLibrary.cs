#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Editor.Art;
using ZombieGame.World;

namespace ZombieGame.Editor.Content
{
    /// <summary>
    /// Writes the map: the regions of Europe, the places on them and what the road costs.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §7, written from here so the map is one list rather than a folder of assets
    /// somebody has to keep in step. Running it again rewrites the places from the table below
    /// and leaves the travel numbers alone, because those are balance.
    /// The regions and their descriptions come with the drawn map, which was made from real
    /// coastlines and carries its own division of Europe; the table here is that division in the
    /// game's own words. Place coordinates are the ones the picture was drawn with, so a pin for
    /// Paris lands on the tower that is actually painted there rather than near it.
    /// No distance is typed in. Every range is the drive from the colony, worked out from the
    /// coordinates when this runs — a hand-typed km that disagrees with the pin it belongs to is
    /// the one error on a map nobody spots.
    /// Every place has a zone, but there are three of them to twelve places, so places of a kind
    /// share one — see <see cref="ZoneFor"/>. A place names its own only where it has one.
    /// </remarks>
    public static class WorldLibrary
    {
        private const string Folder = "Assets/_Project/Data/World";
        private const string RulesPath = Folder + "/TravelRules.asset";
        private const string ProjectionPath = Folder + "/MapProjection.asset";
        private const string AtlasPath = Folder + "/WorldAtlas.asset";

        /// <summary>The id of the region the colony's own site sits in.</summary>
        private const string HomeRegion = "Region_Central";

        private readonly struct Region
        {
            public Region(
                string id,
                string name,
                string character,
                int danger,
                string blurb,
                int opensAt,
                Color tint,
                Vector2 marker,
                Rect box)
            {
                Id = id;
                Name = name;
                Character = character;
                Danger = danger;
                Blurb = blurb;
                OpensAt = opensAt;
                Tint = tint;
                Marker = marker;
                Box = box;
            }

            public string Id { get; }

            public string Name { get; }

            public string Character { get; }

            public int Danger { get; }

            public string Blurb { get; }

            public int OpensAt { get; }

            public Color Tint { get; }

            public Vector2 Marker { get; }

            /// <summary>
            /// Where the region is on the painted map, in the picture's own pixels, counted
            /// down from its top-left corner.
            /// </summary>
            /// <remarks>
            /// Copied from <c>Docs/europe_regions.json</c>, which is the pack the map came in
            /// and the provenance of everything about the picture. Kept in the pack's own
            /// numbers rather than converted by hand, so a reader can hold the two side by side.
            /// </remarks>
            public Rect Box { get; }
        }

        private readonly struct Place
        {
            public Place(
                string id,
                string name,
                NodeKind kind,
                string region,
                float longitude,
                float latitude,
                string blurb,
                string zone)
            {
                Id = id;
                Name = name;
                Kind = kind;
                Region = region;
                Longitude = longitude;
                Latitude = latitude;
                Blurb = blurb;
                Zone = zone;
            }

            public string Id { get; }

            public string Name { get; }

            public NodeKind Kind { get; }

            public string Region { get; }

            public float Longitude { get; }

            public float Latitude { get; }

            public string Blurb { get; }

            public string Zone { get; }
        }

        /// <summary>Rebuilds the map from the tables below.</summary>
        [MenuItem("ZombieGame/Content/Rebuild World Map")]
        public static void BuildAll()
        {
            WorldAtlas atlas = Build();
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
            Debug.Log(
                $"World map: {atlas.Regions.Count} regions, {atlas.Nodes.Count} places.");
        }

        /// <summary>The atlas, written if it is not there yet.</summary>
        public static WorldAtlas Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Data", "World");
            }

            TravelRules rules = Rules();
            MapProjection projection = Projection();
            Dictionary<string, RegionDefinition> regions = Regions(projection);
            List<NodeDefinition> places = Places(regions, projection);

            WorldAtlas atlas = Load() ?? ScriptableObject.CreateInstance<WorldAtlas>();
            if (AssetDatabase.GetAssetPath(atlas).Length == 0)
            {
                AssetDatabase.CreateAsset(atlas, AtlasPath);
            }

            var serialized = new SerializedObject(atlas);
            serialized.FindProperty("_rules").objectReferenceValue = rules;
            serialized.FindProperty("_projection").objectReferenceValue = projection;

            SerializedProperty regionArray = serialized.FindProperty("_regions");
            var ordered = new List<RegionDefinition>(regions.Values);
            ordered.Sort((a, b) => a.OpensAtRange.CompareTo(b.OpensAtRange));
            regionArray.arraySize = ordered.Count;
            for (int i = 0; i < ordered.Count; i++)
            {
                regionArray.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            }

            SerializedProperty nodeArray = serialized.FindProperty("_nodes");
            nodeArray.arraySize = places.Count;
            for (int i = 0; i < places.Count; i++)
            {
                nodeArray.GetArrayElementAtIndex(i).objectReferenceValue = places[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return atlas;
        }

        /// <summary>The atlas as it is on disk, or null before it has been built.</summary>
        public static WorldAtlas? Load() =>
            AssetDatabase.LoadAssetAtPath<WorldAtlas>(AtlasPath);

        private static TravelRules Rules()
        {
            TravelRules? rules = AssetDatabase.LoadAssetAtPath<TravelRules>(RulesPath);
            if (rules != null)
            {
                return rules;
            }

            rules = ScriptableObject.CreateInstance<TravelRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);

            // Only on the first write: a rebuild that reset these would undo every tuning pass.
            // One can of fuel per hundred km of road, and eight hundred km in the tank — the
            // near half of Central Europe and the crossing to Britain, and nothing beyond that.
            // Five places to drive to out of twelve is a run; one is an errand, and the whole
            // map at once is a menu of zones.
            var serialized = new SerializedObject(rules);
            serialized.FindProperty("_fuelPerHundredKm").intValue = 1;
            serialized.FindProperty("_leastFuel").intValue = 2;
            serialized.FindProperty("_range").intValue = 800;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return rules;
        }

        private static MapProjection Projection()
        {
            MapProjection? projection =
                AssetDatabase.LoadAssetAtPath<MapProjection>(ProjectionPath);
            if (projection == null)
            {
                projection = ScriptableObject.CreateInstance<MapProjection>();
                AssetDatabase.CreateAsset(projection, ProjectionPath);
            }

            // Rewritten every time, unlike the travel numbers: these are not balance, they are
            // the frame the map was drawn in. If they drift from the picture, every pin is wrong.
            var serialized = new SerializedObject(projection);
            serialized.FindProperty("_width").floatValue = 400f;
            serialized.FindProperty("_height").floatValue = 276f;
            serialized.FindProperty("_centreLongitude").floatValue = 15f;
            serialized.FindProperty("_leftEdge").floatValue = -25f;
            serialized.FindProperty("_rightEdge").floatValue = 28.6f;
            serialized.FindProperty("_topLatitude").floatValue = 71.6f;
            serialized.FindProperty("_bottomLatitude").floatValue = 34.6f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return projection;
        }

        /// <summary>
        /// The five parts of Europe.
        /// </summary>
        /// <remarks>
        /// Markers are where the pack puts each region's name on the painted map, and boxes are
        /// where the pack says the region itself is. Both come from the picture rather than from
        /// anybody's judgement: a frame typed in beside a region is how the view of "the Iberian
        /// Peninsula" came to be the coast around Barcelona with France along the top.
        /// </remarks>
        private static Dictionary<string, RegionDefinition> Regions(MapProjection projection)
        {
            var table = new[]
            {
                new Region(
                    "Region_Central", "Central Europe", "Outbreak ground", 5,
                    "Where it started. Paris and Berlin have fallen and the motorways are "
                    + "graveyards. The best pickings anywhere, and the biggest hordes.",
                    0, new Color(0.84f, 0.76f, 0.54f, 1f),
                    new Vector2(-40f, -21f), new Rect(267f, 372f, 354f, 411f)),
                new Region(
                    "Region_Britain", "The British Isles", "Quarantine island", 3,
                    "The Channel is closed and the navy still patrols it. London burns; "
                    + "Scotland and Ireland are said to be half safe.",
                    750, new Color(0.64f, 0.74f, 0.82f, 1f),
                    new Vector2(-89f, 12f), new Rect(213f, 288f, 168f, 198f)),
                new Region(
                    "Region_Nordic", "Scandinavia", "Cold refuge", 2,
                    "The cold makes the dead slow. Endless forest and bunkers in the fjords — "
                    + "but the winter kills just as surely.",
                    1000, new Color(0.62f, 0.80f, 0.78f, 1f),
                    new Vector2(-12f, 77f), new Rect(186f, 9f, 543f, 369f)),
                new Region(
                    "Region_Iberia", "The Iberian Peninsula", "Quiet corner", 1,
                    "Hot, dry and thinly settled. Abandoned villages, farms, and a survivors' "
                    + "camp on the Portuguese coast.",
                    1650, new Color(0.88f, 0.72f, 0.46f, 1f),
                    new Vector2(-137f, -100f), new Rect(129f, 621f, 234f, 177f)),
                new Region(
                    "Region_East", "Eastern Europe", "Military zone", 4,
                    "Behind the wall on the eastern border the army is still holding. Closed "
                    + "zones, bunkers and armour. You need a plan to get in.",
                    2250, new Color(0.82f, 0.54f, 0.50f, 1f),
                    new Vector2(48f, 4f), new Rect(537f, 0f, 663f, 822f)),
            };

            var written = new Dictionary<string, RegionDefinition>(table.Length);
            foreach (Region region in table)
            {
                string path = $"{Folder}/{region.Id}.asset";
                RegionDefinition? asset =
                    AssetDatabase.LoadAssetAtPath<RegionDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<RegionDefinition>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_displayName").stringValue = region.Name;
                serialized.FindProperty("_character").stringValue = region.Character;
                serialized.FindProperty("_danger").intValue = region.Danger;
                serialized.FindProperty("_blurb").stringValue = region.Blurb;
                serialized.FindProperty("_opensAtRange").intValue = region.OpensAt;
                serialized.FindProperty("_tint").colorValue = region.Tint;
                serialized.FindProperty("_marker").vector2Value = region.Marker;
                serialized.FindProperty("_frameCentre").vector2Value =
                    MiddleOf(region.Box, projection);
                serialized.FindProperty("_frameSize").vector2Value = SizeOf(region.Box);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                written[region.Id] = asset;
            }

            return written;
        }

        /// <summary>How big a piece of map the pack's box is, in map units.</summary>
        /// <remarks>
        /// The pack measures in the picture's own pixels, three of which make one art pixel, and
        /// one art pixel is one map unit. <see cref="MapArt.DrawnScale"/> is that three, said in
        /// one place so the map and its data cannot disagree about it.
        /// </remarks>
        private static Vector2 SizeOf(Rect box) =>
            new(box.width / MapArt.DrawnScale, box.height / MapArt.DrawnScale);

        /// <summary>
        /// Where the middle of the pack's box lands on the placed map, in map units.
        /// </summary>
        /// <remarks>
        /// The pack counts down from the top-left corner of the picture, the way every image
        /// does. The map is hung from its middle with y upwards, the way uGUI measures. This is
        /// the same turn <see cref="MapProjection.PointFor"/> makes for a pin, made once more
        /// for a region.
        /// </remarks>
        private static Vector2 MiddleOf(Rect box, MapProjection projection)
        {
            Vector2 size = projection.Size;
            return new Vector2(
                (box.center.x / MapArt.DrawnScale) - (size.x * 0.5f),
                (size.y * 0.5f) - (box.center.y / MapArt.DrawnScale));
        }

        /// <summary>
        /// Which zone a kind of place opens, until each place has one of its own.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §7. Three zones and twelve places, so places of a kind share: a town is
        /// the town, a factory or a checkpoint the depot, a farm or a camp the farm. The map
        /// keeps the half of its promise that matters — it says what kind of place is at the end
        /// of the road, and that is what the squad finds. A place that names its own zone in the
        /// table keeps it; this is only the fallback.
        /// </remarks>
        private static string ZoneFor(NodeKind kind) => kind switch
        {
            NodeKind.Town => GameScenes.MissionTown,
            NodeKind.Hospital => GameScenes.MissionTown,
            NodeKind.Factory => GameScenes.MissionDepot,
            NodeKind.Checkpoint => GameScenes.MissionDepot,
            NodeKind.Farm => GameScenes.MissionFarm,
            NodeKind.FactionCamp => GameScenes.MissionFarm,

            // The colony's own site is not somewhere it drives to.
            _ => string.Empty,
        };

        /// <summary>
        /// Every place on the map.
        /// </summary>
        /// <remarks>
        /// The coordinates are the ones the map was painted from, which for the cities with a
        /// landmark on them are nudged a little off the real spot so the drawing has room. A pin
        /// belongs on the thing the player can see, so the pin follows the painting.
        /// </remarks>
        private static List<NodeDefinition> Places(
            Dictionary<string, RegionDefinition> regions,
            MapProjection projection)
        {
            var table = new[]
            {
                new Place(
                    "Node_Home", "The Plot", NodeKind.Home, HomeRegion,
                    9.7f, 52.4f,
                    "Yours, for as long as you can hold it.", string.Empty),
                new Place(
                    "Node_Berlin", "Berlin", NodeKind.Town, HomeRegion,
                    13.4f, 52.5f,
                    "A high street under the gate, a chemist, and whatever is still walking it.",
                    GameScenes.MissionTown),
                new Place(
                    "Node_Amsterdam", "Amsterdam", NodeKind.Factory, HomeRegion,
                    4.9f, 52.37f,
                    "Container yard by the water. Fuel, if the pumps still turn.",
                    GameScenes.MissionDepot),
                new Place(
                    "Node_Brussels", "Brussels", NodeKind.Checkpoint, HomeRegion,
                    4.35f, 50.85f,
                    "The army held the ring road for eleven days. The barricades are still up.",
                    string.Empty),
                new Place(
                    "Node_Hohenschwangau", "Hohenschwangau", NodeKind.FactionCamp, HomeRegion,
                    10.75f, 47.75f,
                    "Somebody took the castle and means to keep it. They are counting guns, "
                    + "not survivors.",
                    GameScenes.MissionCastle),
                new Place(
                    "Node_Paris", "Paris", NodeKind.Hospital, HomeRegion,
                    1f, 48.6f,
                    "Four floors of medicine, and four floors of what killed the staff.",
                    string.Empty),
                new Place(
                    "Node_Rome", "Rome", NodeKind.Town, HomeRegion,
                    12.8f, 41.9f,
                    "Nothing burned here. That is what everyone who went south says about it.",
                    string.Empty),
                new Place(
                    "Node_London", "London", NodeKind.Town, "Region_Britain",
                    0.9f, 51.4f,
                    "Across the water, and the water is watched. The bridges are the only "
                    + "way in and the navy knows it.",
                    string.Empty),
                new Place(
                    "Node_Oslo", "Oslo", NodeKind.Factory, "Region_Nordic",
                    10.75f, 59.91f,
                    "Fjord yards and a fuel depot that froze solid before anyone could loot it.",
                    string.Empty),
                new Place(
                    "Node_Barcelona", "Barcelona", NodeKind.Farm, "Region_Iberia",
                    1.7f, 41.75f,
                    "Terraces above the city, still bearing. Seed and tools for whoever gets "
                    + "that far.",
                    string.Empty),
                new Place(
                    "Node_Athens", "Athens", NodeKind.Checkpoint, "Region_East",
                    23f, 38.2f,
                    "A cordon on the hill, held by men who have not been relieved in a year.",
                    string.Empty),
                new Place(
                    "Node_Moscow", "Moscow", NodeKind.FactionCamp, "Region_East",
                    37.6f, 55.75f,
                    "What is left of an army, dug in around the square. A very long way east.",
                    string.Empty),
            };

            // The colony's own site is the origin every other distance is measured from, so it
            // has to be found before any of them can be written.
            float homeLongitude = 0f;
            float homeLatitude = 0f;
            foreach (Place place in table)
            {
                if (place.Kind == NodeKind.Home)
                {
                    homeLongitude = place.Longitude;
                    homeLatitude = place.Latitude;
                }
            }

            var written = new List<NodeDefinition>(table.Length);
            foreach (Place place in table)
            {
                string path = $"{Folder}/{place.Id}.asset";
                NodeDefinition? asset = AssetDatabase.LoadAssetAtPath<NodeDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<NodeDefinition>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                int range = projection.RoadKmBetween(
                    homeLongitude, homeLatitude, place.Longitude, place.Latitude);

                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_displayName").stringValue = place.Name;
                serialized.FindProperty("_kind").enumValueIndex = (int)place.Kind;
                serialized.FindProperty("_region").objectReferenceValue =
                    regions.TryGetValue(place.Region, out RegionDefinition? region)
                        ? region
                        : null;
                serialized.FindProperty("_longitude").floatValue = place.Longitude;
                serialized.FindProperty("_latitude").floatValue = place.Latitude;
                serialized.FindProperty("_range").intValue = range;
                serialized.FindProperty("_blurb").stringValue = place.Blurb;
                serialized.FindProperty("_zoneScene").stringValue =
                    string.IsNullOrEmpty(place.Zone) ? ZoneFor(place.Kind) : place.Zone;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                written.Add(asset);
            }

            return written;
        }
    }
}
