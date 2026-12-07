#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ZombieGame.Editor.Art
{
    /// <summary>
    /// The town set: roofs, house fronts, roads, pavement, scrub and wrecks, as tiles.
    /// </summary>
    /// <remarks>
    /// Drawn for this game rather than borrowed, so unlike <see cref="CainosArt"/> there is no
    /// third-party folder to keep out of and the sprites sit in <c>_Project/Art</c> with
    /// everything else. One file per tile at the project's 64 pixels, which means the import
    /// rules apply to them automatically and adding a tile is dropping in a PNG.
    /// Everything here returns an empty set when the art is missing, so a project without it
    /// falls back to what it had rather than painting nothing.
    /// </remarks>
    internal static class TownArt
    {
        private const string Tiles = "Assets/_Project/Art/Sprites/Tiles/Town";
        private const string Props = "Assets/_Project/Art/Sprites/Props/Town";

        /// <summary>Gardens, verges and the park.</summary>
        internal static Tile[] Grass() =>
            Set(Tiles, Tile.ColliderType.None, "grass_a", "grass_b", "grass_flowers");

        /// <summary>The strip between the road and the gardens.</summary>
        internal static Tile[] Pavement() =>
            Set(
                Tiles,
                Tile.ColliderType.None,
                "pavement_cracked_a",
                "pavement_cracked_b",
                "pavement_weeds_a",
                "pavement_weeds_b");

        /// <summary>
        /// The carriageway. Cracked asphalt is the common case and the rest are seasoning — a
        /// manhole on every third tile reads as a pattern rather than as a street.
        /// </summary>
        internal static Tile[] Road() =>
            Set(
                Tiles,
                Tile.ColliderType.None,
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_cracked",
                "road_rubble",
                "road_rubble",
                "road_manhole",
                "road_drain",
                "road_blood");

        /// <summary>The painted line down the middle of a street, which is a whole tile here.</summary>
        internal static Tile? CentreLine(bool across) =>
            One(
                Tiles,
                "road_centre_line",
                across ? "town_line_across" : "town_line_along",
                Tile.ColliderType.None,
                across ? 90f : 0f);

        /// <summary>
        /// The edge of the carriageway, turned to face the way the street runs.
        /// </summary>
        /// <remarks>
        /// One asset per rotation rather than a matrix on the tilemap, for the same reason as
        /// <see cref="Flipped"/>: every tile here is locked against being transformed where it
        /// is used. The name carries the turn, so the four of them are four assets and not four
        /// copies of one.
        /// </remarks>
        internal static Tile? Kerb(bool verge, int turns) =>
            Turned(verge ? "road_kerb_grass" : "road_kerb_line", turns, Tile.ColliderType.None);

        /// <summary>A kerb turning a corner, drawn with its corner to the north-west.</summary>
        internal static Tile? RoadCurve(int turns) =>
            Turned("road_curve", turns, Tile.ColliderType.None);

        /// <summary>A crossing of two lanes a single cell wide, corners and all.</summary>
        internal static Tile[] RoadJunction() =>
            Set(Tiles, Tile.ColliderType.None, "road_tee", "road_junction");

        /// <summary>The lower edge of a roof, drawn with its gutter to the south.</summary>
        internal static Tile? Eave(int turns) =>
            Turned("roof_eave", turns, Tile.ColliderType.Grid);

        /// <summary>The top of a roof, drawn running north to south.</summary>
        internal static Tile? Ridge(int turns) =>
            Turned("roof_ridge", turns, Tile.ColliderType.Grid);

        /// <summary>The line from a corner up to the ridge, drawn from the north-west.</summary>
        internal static Tile? Hip(int turns) =>
            Turned("roof_ridge_diagonal", turns, Tile.ColliderType.Grid);

        /// <summary>The end of a ridge, drawn pointing south.</summary>
        internal static Tile? Gable(int turns) =>
            Turned("roof_gable", turns, Tile.ColliderType.Grid);

        /// <summary>One tile, turned a quarter of the way round at a time.</summary>
        private static Tile? Turned(string spriteName, int turns, Tile.ColliderType colliderType)
        {
            int quarter = ((turns % 4) + 4) % 4;
            return One(
                Tiles,
                spriteName,
                quarter == 0 ? $"town_{spriteName}" : $"town_{spriteName}_turn{quarter}",
                colliderType,
                quarter * 90f);
        }

        /// <summary>Floors indoors.</summary>
        internal static Tile[] Floor() =>
            Set(Tiles, Tile.ColliderType.None, "gravel", "pavement_cracked_a");

        /// <summary>
        /// The body of a building, which from above is its roof.
        /// </summary>
        /// <remarks>
        /// One tile, no variants. The set has cracked, holed and ivied roofs, and scattered along
        /// a terrace they do not read as weathering — they read as faults in the drawing. They are
        /// there to be placed deliberately later, not sprinkled.
        /// </remarks>
        internal static Tile[] Roof() =>
            Set(Tiles, Tile.ColliderType.Grid, "roof_plain");

        /// <summary>
        /// The one side of a building you are looking at: its front.
        /// </summary>
        /// <remarks>
        /// The art is drawn as a facade seen from slightly above — an eave along the top, a window
        /// below it — which only makes sense on the wall whose outside is below it on the screen.
        /// Everywhere else the building is roof. That one rule is the difference between a town of
        /// houses and a town of grey rectangles.
        /// </remarks>
        /// <remarks>
        /// A set rather than one tile. A terrace is the one place in a town where the same
        /// drawing repeats twenty times in a row, and twenty identical windows read as a
        /// rendering fault rather than as a street — the same reason the grass has three
        /// variants. Boarded, cracked and ivied windows are rare enough to be weathering.
        /// </remarks>
        internal static Tile[] Facade() =>
            Set(
                Tiles,
                Tile.ColliderType.Grid,
                "facade_brick_window_a",
                "facade_brick_window_b",
                "facade_brick_window_a",
                "facade_brick_window_b",
                "facade_brick_cracked",
                "facade_brick_boarded",
                "facade_brick_ivy");

        /// <summary>The upright post where a brick front ends, drawn facing right.</summary>
        internal static Tile[] FacadeCorner() =>
            Set(Tiles, Tile.ColliderType.Grid, "facade_brick_corner");

        /// <summary>The same post for the other end of the run.</summary>
        internal static Tile[] FacadeCornerFlipped() =>
            Flipped("facade_brick_corner");

        /// <summary>The front of a timber house: the same job in the other material.</summary>
        internal static Tile[] TimberFacade() =>
            Set(
                Tiles,
                Tile.ColliderType.Grid,
                "facade_siding_window_a",
                "facade_siding_window_b",
                "facade_siding_window_c");

        /// <summary>The upright post where a timber front ends.</summary>
        internal static Tile[] TimberCorner() =>
            Set(Tiles, Tile.ColliderType.Grid, "facade_siding_corner");

        /// <summary>The same post for the other end of the run.</summary>
        internal static Tile[] TimberCornerFlipped() =>
            Flipped("facade_siding_corner");

        /// <summary>
        /// One tile, turned over left to right.
        /// </summary>
        /// <remarks>
        /// Its own asset rather than a transform set on the tilemap, because every tile this
        /// project makes is created with <c>LockTransform</c> and a tilemap silently ignores a
        /// matrix set on a locked tile. One mirrored asset is also one drawing fewer for anybody
        /// to keep in step with the other.
        /// </remarks>
        private static Tile[] Flipped(string spriteName)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Tiles}/town_{spriteName}.png");
            if (sprite is null)
            {
                return System.Array.Empty<Tile>();
            }

            Tile? tile = TileAssetFactory.GetOrCreate(
                sprite,
                $"town_{spriteName}_flipped",
                Tile.ColliderType.Grid,
                Color.white,
                Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(-1f, 1f, 1f)));

            return tile is null ? System.Array.Empty<Tile>() : new[] { tile };
        }

        /// <summary>A roller shutter wide enough to drive through, when it is open.</summary>
        internal static Tile[] Garage() =>
            Set(Tiles, Tile.ColliderType.Grid, "facade_garage");

        /// <summary>
        /// A roof the weather has been through: cracked, holed, or taken by ivy.
        /// </summary>
        /// <remarks>
        /// Placed by hand and never scattered. Sprinkled along a terrace these read as faults in
        /// the drawing; put on one house they read as the house nobody has lived in for a year,
        /// which is the whole point of having them.
        /// </remarks>
        internal static Tile[] RuinedRoof() =>
            Set(
                Tiles,
                Tile.ColliderType.Grid,
                "roof_cracked",
                "roof_hole",
                "roof_ivy_a",
                "roof_ivy_b");

        /// <summary>The way into a house.</summary>
        internal static Tile[] Doorway() =>
            Set(Tiles, Tile.ColliderType.None, "facade_door");

        /// <summary>Steps up to a door, which are walked over rather than round.</summary>
        internal static Tile[] Steps() =>
            Set(Tiles, Tile.ColliderType.None, "steps");

        /// <summary>A zebra crossing: road, painted.</summary>
        internal static Tile[] Crossing() =>
            Set(Tiles, Tile.ColliderType.None, "road_crossing");

        /// <summary>The gap in a fence the colony walks through.</summary>
        internal static Tile[] Gate() =>
            Set(Tiles, Tile.ColliderType.None, "fence_gate");

        /// <summary>Wheelie bins, which block an alley as well as anything else does.</summary>
        internal static Tile[] Bins() =>
            Set(Props, Tile.ColliderType.Grid, "bins");

        /// <summary>A street light, dead like everything else.</summary>
        internal static Tile[] LampPost() =>
            Set(Props, Tile.ColliderType.Grid, "lamp_post");

        /// <summary>
        /// Scrub: walked through, and the zone loses sight of whoever is in it.
        /// </summary>
        /// <remarks>
        /// Trees among the bushes on purpose. A wood that is all one shrub reads as wallpaper, and
        /// the trees are drawn taller than a cell, so a wood gets a canopy that breaks the grid.
        /// </remarks>
        internal static Tile[] Scrub() =>
            Set(
                Props,
                Tile.ColliderType.None,
                "bush",
                "bush_small",
                "bush_flowers",
                "bush_dead",
                "tree_a",
                "tree_b",
                "tree_bare");

        /// <summary>Burnt-out cars, which block a street without walling it off.</summary>
        internal static Tile[] Wrecks() =>
            Set(Props, Tile.ColliderType.Grid, "wreck_car", "wreck_police", "wreck_pickup");

        /// <summary>Garden fencing.</summary>
        internal static Tile[] Fence() =>
            Set(Tiles, Tile.ColliderType.Grid, "fence", "fence_low");

        // The castle. None of it has art of its own yet: every piece is a drawing the town already
        // has, tinted. That keeps the zone buildable today and makes each piece a one-line swap
        // when real art arrives — drop the PNG in and point the name at it.
        private static readonly Color StoneTint = new(0.78f, 0.8f, 0.86f, 1f);
        private static readonly Color CheckerLight = new(0.88f, 0.86f, 0.8f, 1f);
        private static readonly Color CheckerDark = new(0.5f, 0.5f, 0.56f, 1f);
        private static readonly Color CarpetTint = new(0.7f, 0.14f, 0.16f, 1f);
        private static readonly Color StairsUpTint = new(1f, 0.96f, 0.84f, 1f);
        private static readonly Color StairsDownTint = new(0.58f, 0.6f, 0.74f, 1f);
        private static readonly Color FountainTint = new(0.6f, 0.74f, 0.92f, 1f);
        private static readonly Color VoidTint = new(0.07f, 0.07f, 0.09f, 1f);

        /// <summary>The front of a castle wall: the brick front in grey stone. Tinted placeholder.</summary>
        internal static Tile[] StoneFacade() =>
            TintedSet(
                Tiles,
                Tile.ColliderType.Grid,
                StoneTint,
                "stone",
                "facade_brick_window_a",
                "facade_brick_window_b",
                "facade_brick_window_a",
                "facade_brick_window_b",
                "facade_brick_cracked",
                "facade_brick_ivy");

        /// <summary>The post where a stone front ends, drawn facing right. Tinted placeholder.</summary>
        internal static Tile[] StoneCorner() =>
            TintedSet(Tiles, Tile.ColliderType.Grid, StoneTint, "stone", "facade_brick_corner");

        /// <summary>The same post for the other end of the run.</summary>
        internal static Tile[] StoneCornerFlipped()
        {
            Tile? tile = Tinted(
                Tiles,
                "facade_brick_corner",
                "town_stone_facade_brick_corner_flipped",
                Tile.ColliderType.Grid,
                StoneTint,
                mirrored: true);
            return tile is null ? System.Array.Empty<Tile>() : new[] { tile };
        }

        /// <summary>
        /// The indoor floor of a castle: two tiles, light and dark, laid as a chequerboard by
        /// the cell's column and row. Tinted placeholder from the town's gravel.
        /// </summary>
        internal static Tile[] CheckerFloor()
        {
            Tile? light = Tinted(
                Tiles, "gravel", "town_checker_light", Tile.ColliderType.None, CheckerLight);
            Tile? dark = Tinted(
                Tiles, "gravel", "town_checker_dark", Tile.ColliderType.None, CheckerDark);
            return light is null || dark is null
                ? System.Array.Empty<Tile>()
                : new[] { light, dark };
        }

        /// <summary>A carpet. Tinted placeholder from the town's gravel.</summary>
        internal static Tile[] Carpet() =>
            TintedSet(Tiles, Tile.ColliderType.None, CarpetTint, "carpet", "gravel");

        /// <summary>Stairs going up. Tinted placeholder from the steps outside a door.</summary>
        internal static Tile[] StairsUp() =>
            TintedSet(Tiles, Tile.ColliderType.None, StairsUpTint, "stairs_up", "steps");

        /// <summary>Stairs going down, a shade darker than the way up.</summary>
        internal static Tile[] StairsDown() =>
            TintedSet(Tiles, Tile.ColliderType.None, StairsDownTint, "stairs_down", "steps");

        /// <summary>A fountain: stops people. Tinted placeholder from the wheelie bins.</summary>
        internal static Tile[] Fountain() =>
            TintedSet(Props, Tile.ColliderType.Grid, FountainTint, "fountain", "bins");

        /// <summary>What lies outside the footprint of an upper floor: nothing, drawn dark.</summary>
        internal static Tile? Void() =>
            Tinted(Tiles, "gravel", "town_void", Tile.ColliderType.None, VoidTint);

        private static Tile[] TintedSet(
            string folder,
            Tile.ColliderType colliderType,
            Color tint,
            string family,
            params string[] names)
        {
            var made = new Dictionary<string, Tile>();
            var built = new List<Tile>(names.Length);

            foreach (string name in names)
            {
                if (!made.TryGetValue(name, out Tile tile))
                {
                    Tile? created = Tinted(
                        folder, name, $"town_{family}_{name}", colliderType, tint);
                    if (created is null)
                    {
                        continue;
                    }

                    tile = created;
                    made[name] = tile;
                }

                built.Add(tile);
            }

            return built.ToArray();
        }

        private static Tile? Tinted(
            string folder,
            string spriteName,
            string assetName,
            Tile.ColliderType colliderType,
            Color tint,
            bool mirrored = false)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/town_{spriteName}.png");
            if (sprite is null)
            {
                return null;
            }

            return TileAssetFactory.GetOrCreate(
                sprite,
                assetName,
                colliderType,
                tint,
                Matrix4x4.TRS(
                    Centred(sprite),
                    Quaternion.identity,
                    mirrored ? new Vector3(-1f, 1f, 1f) : Vector3.one));
        }

        /// <summary>
        /// Builds a set of tiles from sprite names. A name repeated appears in the set more than
        /// once — which is how a tile is made commoner than its neighbours — but is only ever
        /// turned into one asset.
        /// </summary>
        private static Tile[] Set(
            string folder, Tile.ColliderType colliderType, params string[] names)
        {
            var made = new Dictionary<string, Tile>();
            var built = new List<Tile>(names.Length);

            foreach (string name in names)
            {
                if (!made.TryGetValue(name, out Tile tile))
                {
                    Tile? created = One(folder, name, $"town_{name}", colliderType, 0f);
                    if (created is null)
                    {
                        continue;
                    }

                    tile = created;
                    made[name] = tile;
                }

                built.Add(tile);
            }

            return built.ToArray();
        }

        private static Tile? One(
            string folder,
            string spriteName,
            string assetName,
            Tile.ColliderType colliderType,
            float degrees)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/town_{spriteName}.png");
            if (sprite is null)
            {
                return null;
            }

            return TileAssetFactory.GetOrCreate(
                sprite,
                assetName,
                colliderType,
                Color.white,
                Matrix4x4.TRS(
                    Centred(sprite), Quaternion.Euler(0f, 0f, degrees), Vector3.one));
        }

        /// <summary>
        /// How far to shift a sprite so it sits in the middle of its cell.
        /// </summary>
        /// <remarks>
        /// The ground tiles are pivoted in the middle and need nothing. The props are pivoted at
        /// the foot, the way anything standing on a floor is, and without this a tree grows out of
        /// the cell above its own.
        /// </remarks>
        private static Vector3 Centred(Sprite sprite)
        {
            float fromBottom = sprite.pivot.y / sprite.pixelsPerUnit;
            float middle = sprite.rect.height / sprite.pixelsPerUnit / 2f;
            return new Vector3(0f, fromBottom - middle, 0f);
        }
    }
}
