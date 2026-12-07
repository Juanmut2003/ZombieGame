#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZombieGame.Editor.Art
{
    /// <summary>
    /// The furniture of the ruins set: what a zone is dressed and looted with.
    /// </summary>
    /// <remarks>
    /// Cut from <c>Docs/Tiles/ruins_set.webp</c> into
    /// <c>_Project/Art/Sprites/Props/Ruins/</c>, where the pixel-art importer gives every one of
    /// them the project's settings and a pivot at its foot.
    /// Two things are decided here and nowhere else. Which furniture a room's containers wear,
    /// because a kitchen whose supplies are in a weapon rack is worse than no furniture at all;
    /// and which pieces are only dressing, which is everything a squad cannot open. A piece is
    /// in one list or the other, never both: a shelf the player has learnt to search has to be
    /// searchable every time they see one.
    /// Every lookup returns an empty array when the art is not there, and a zone then falls back
    /// to the crate it always had rather than coming out with holes in it.
    /// </remarks>
    public static class RuinsArt
    {
        /// <summary>Where the cut sprites live.</summary>
        public const string Folder = "Assets/_Project/Art/Sprites/Props/Ruins";

        /// <summary>What the outline of a lootable piece is called beside it.</summary>
        public const string OutlineSuffix = "_outline";

        /// <summary>Containers for a room whose table this project has no furniture theme for.</summary>
        private static readonly string[] Ordinary =
        {
            "ruins_crate_wood", "ruins_crate_army", "ruins_footlocker", "ruins_chest_steel",
            "ruins_barrel_banded", "ruins_cupboard", "ruins_shelf_wood",
        };

        /// <summary>
        /// What each room's containers are made of, by the id of the table they draw from.
        /// </summary>
        /// <remarks>
        /// The same ids the room list names (<see cref="Scenes.ZoneRoom.LootTable"/>), so a room
        /// that is given a table is furnished to match without anybody saying so twice. Several
        /// pieces per theme: one kind of cupboard repeated down a corridor is the same fault as
        /// one zombie silhouette repeated through a crowd.
        /// </remarks>
        private static readonly Dictionary<string, string[]> ByTable = new()
        {
            ["Armoury"] = new[]
            {
                "ruins_weapon_rack", "ruins_locker_steel", "ruins_lockers", "ruins_crate_army",
            },
            ["Guardroom"] = new[] { "ruins_lockers", "ruins_locker_steel", "ruins_footlocker" },
            ["Kitchen"] = new[] { "ruins_shelf_tins", "ruins_fridge", "ruins_cupboard" },
            ["Pantry"] = new[]
            {
                "ruins_shelf_tins", "ruins_shelf_supplies", "ruins_barrel_banded", "ruins_cupboard",
            },
            ["Infirmary"] = new[]
            {
                "ruins_cabinet_medicine", "ruins_bench_medical", "ruins_shelf_phials",
            },
            ["Library"] = new[] { "ruins_bookshelf", "ruins_shelf_bottles", "ruins_desk" },
            ["Workshop"] = new[]
            {
                "ruins_workbench", "ruins_toolchest", "ruins_toolbox", "ruins_shelf_clutter",
            },
            ["Treasury"] = new[] { "ruins_strongbox", "ruins_safe", "ruins_chest_steel" },
            ["Bedchamber"] = new[] { "ruins_bedside", "ruins_cabinet_army", "ruins_footlocker" },
            ["Chapel"] = new[] { "ruins_chest_steel", "ruins_shelf_bottles" },
            ["Throne"] = new[] { "ruins_strongbox", "ruins_safe", "ruins_cabinet_army" },
            ["Dungeon"] = new[] { "ruins_crate_wood", "ruins_barrel_banded", "ruins_locker_steel" },

            // The forecourt of a filling station. Drums, and the pumps beside them.
            ["Pumps"] = new[] { "ruins_drum_fuel", "ruins_barrel_banded" },
        };

        /// <summary>Beds. One to a room, and only where somebody slept.</summary>
        public static string[] Beds { get; } =
            { "ruins_bed_double", "ruins_bed_bunk", "ruins_bed_hospital" };

        /// <summary>Something to sit on.</summary>
        public static string[] Seats { get; } =
        {
            "ruins_chair_steel", "ruins_chair_green", "ruins_chair_padded", "ruins_stool",
            "ruins_chairs_wood", "ruins_bench_pew", "ruins_chair_office",
        };

        /// <summary>Something to stand things on.</summary>
        public static string[] Tables { get; } =
        {
            "ruins_table_stone", "ruins_table_wood", "ruins_table_old", "ruins_table_dusty",
            "ruins_table_low", "ruins_counter_wood", "ruins_trestle",
        };

        /// <summary>Against a wall, and never worth opening.</summary>
        public static string[] Fittings { get; } =
        {
            "ruins_curtains_blue", "ruins_curtains_green", "ruins_computer_desk",
            "ruins_lab_bench", "ruins_planter", "ruins_barrel_wine", "ruins_gas_bottle",
            "ruins_wheelchair",
        };

        /// <summary>What a room nobody has been into for years is full of.</summary>
        public static string[] Wreckage { get; } =
        {
            "ruins_rubble_a", "ruins_rubble_b", "ruins_stones", "ruins_barricade_a",
            "ruins_barricade_b", "ruins_barricade_c",
        };

        /// <summary>Outdoors, on ground nobody cuts any more.</summary>
        public static string[] Overgrowth { get; } =
            { "ruins_plants", "ruins_weeds", "ruins_bush", "ruins_tree_dead", "ruins_tree_bare" };

        /// <summary>Street furniture: what stands about on a road and a forecourt.</summary>
        public static string[] Street { get; } =
        {
            "ruins_lamp_post", "ruins_traffic_light", "ruins_cone", "ruins_firepit",
            "ruins_brazier", "ruins_well_ring",
        };

        /// <summary>The pumps of a filling station. Dressing: the fuel is in the drums.</summary>
        public static string[] Pumps { get; } = { "ruins_fuel_pump", "ruins_fuel_tanks" };

        /// <summary>Whether the cut art is in the project at all.</summary>
        public static bool IsInstalled => Named("ruins_crate_wood") is not null;

        /// <summary>One sprite by name, or null when the art is not there.</summary>
        public static Sprite? Named(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

        /// <summary>The light-green ring that says a piece is worth searching.</summary>
        public static Sprite? OutlineOf(string name) => Named(name + OutlineSuffix);

        /// <summary>
        /// What the containers of a room drawing from <paramref name="table"/> look like.
        /// </summary>
        /// <remarks>
        /// A room with no table of its own, and every container of a zone without rooms, gets the
        /// ordinary set: crates, lockers and a cupboard, which say "somebody lived here" without
        /// claiming the place was a pharmacy.
        /// </remarks>
        public static string[] LootFor(string? table) =>
            table is not null && ByTable.TryGetValue(table, out string[]? pieces)
                ? pieces
                : Ordinary;

        /// <summary>Every piece a zone could ever put a container in.</summary>
        public static IEnumerable<string> EveryLootPiece()
        {
            var seen = new HashSet<string>(Ordinary);
            foreach (string[] pieces in ByTable.Values)
            {
                foreach (string piece in pieces)
                {
                    seen.Add(piece);
                }
            }

            return seen;
        }

        /// <summary>
        /// One of a set, chosen by where the thing stands rather than at random.
        /// </summary>
        /// <remarks>
        /// The same hash the tile sets use. A zone built twice is the same zone, which is what
        /// makes a drawn map worth reviewing and a bug in one worth reporting.
        /// </remarks>
        public static string? Variant(string[] set, int column, int row, int salt)
        {
            if (set.Length == 0)
            {
                return null;
            }

            unchecked
            {
                int hash = (column * 73856093) ^ (row * 19349663) ^ (salt * 83492791);
                return set[(int)((uint)hash % (uint)set.Length)];
            }
        }
    }
}
