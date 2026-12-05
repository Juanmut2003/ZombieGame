#nullable enable
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ZombieGame.Economy;
using ZombieGame.Missions;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The loot tables rooms draw from: which exist, and what a new one starts with.
    /// </summary>
    /// <remarks>
    /// The table a room uses is named in the room list (<see cref="ZoneRoom.LootTable"/>); what is
    /// in it lives in an asset under <c>Data/Loot</c>. The numbers below are only the seed for an
    /// asset that does not exist yet, the way a mission's name and objective are: once the asset is
    /// there it is the source of truth, it is never overwritten, and tuning it in the inspector
    /// survives every rebuild of a scene.
    /// The project's loot is four stores and rounds of ammunition, so a theme is as close as
    /// those allow. Medicine, documents and valuables do not exist as things yet; the tables that
    /// stand in for them say so on their line, and become real the day the item does.
    /// </remarks>
    public static class LootTables
    {
        /// <summary>Where the table assets live.</summary>
        public const string Folder = "Assets/_Project/Data/Loot";

        private sealed class Seed
        {
            public Seed(string displayName, params (int Ammo, (ResourceKind Kind, int Amount)[] Contents)[] rolls)
            {
                DisplayName = displayName;
                Rolls = rolls;
            }

            public string DisplayName { get; }

            public (int Ammo, (ResourceKind Kind, int Amount)[] Contents)[] Rolls { get; }
        }

        private static (int Ammo, (ResourceKind Kind, int Amount)[] Contents) Roll(
            int ammo, params (ResourceKind Kind, int Amount)[] contents) => (ammo, contents);

        private const ResourceKind Mat = ResourceKind.Materials;
        private const ResourceKind Food = ResourceKind.Food;
        private const ResourceKind Water = ResourceKind.Water;
        private const ResourceKind Fuel = ResourceKind.Fuel;
        private const ResourceKind Med = ResourceKind.Medicine;

        private static readonly Dictionary<string, Seed> Seeds = new()
        {
            // Weapons and rounds. Rounds are the point; the rest is what lies about an armoury.
            ["Armoury"] = new Seed(
                "Armoury",
                Roll(12, (Mat, 2)), Roll(20), Roll(8, (Mat, 3)), Roll(15, (Fuel, 1))),

            // The gatehouse: rounds and little else.
            ["Guardroom"] = new Seed(
                "Guardroom",
                Roll(8), Roll(6, (Mat, 2)), Roll(5, (Food, 1))),

            // Food and drink.
            ["Kitchen"] = new Seed(
                "Kitchen",
                Roll(0, (Food, 3)), Roll(0, (Food, 2), (Water, 2)), Roll(0, (Water, 3)), Roll(0, (Food, 4))),
            ["Pantry"] = new Seed(
                "Pantry",
                Roll(0, (Food, 4)), Roll(0, (Water, 4)), Roll(0, (Food, 3), (Water, 1)), Roll(0, (Water, 3))),

            // The best medicine in the game, and the reason to walk into one.
            ["Infirmary"] = new Seed(
                "Infirmary",
                Roll(0, (Med, 4)), Roll(0, (Med, 3), (Water, 2)), Roll(0, (Med, 5)),
                Roll(0, (Mat, 2), (Med, 2))),

            // TODO: there are no documents or maps. Paper is salvage until they exist.
            ["Library"] = new Seed(
                "Library",
                Roll(0, (Mat, 2)), Roll(0, (Mat, 3)), Roll(0, (Mat, 1), (Water, 1))),

            // TODO: there are no valuables. The richest salvage in the zone stands in for them.
            ["Treasury"] = new Seed(
                "Treasury",
                Roll(0, (Mat, 6)), Roll(0, (Mat, 5), (Fuel, 2)), Roll(0, (Mat, 8)), Roll(10, (Fuel, 3))),

            // Clothing, bags and small things: salvage, a little food.
            ["Bedchamber"] = new Seed(
                "Bedchamber",
                Roll(0, (Mat, 2)), Roll(0, (Food, 1), (Mat, 1)), Roll(0, (Mat, 3)), Roll(0, (Water, 1), (Mat, 2))),

            // Somewhere people were nursed as well as prayed over: a little medicine, and water.
            ["Chapel"] = new Seed(
                "Chapel",
                Roll(0, (Water, 3)), Roll(0, (Med, 2), (Water, 1)), Roll(0, (Food, 2)),
                Roll(0, (Med, 1), (Mat, 1))),

            // Tools and building material.
            ["Workshop"] = new Seed(
                "Workshop",
                Roll(0, (Mat, 4)), Roll(0, (Mat, 3), (Fuel, 2)), Roll(0, (Fuel, 3)), Roll(0, (Mat, 5))),

            // The best in the castle.
            ["Throne"] = new Seed(
                "Throne room",
                Roll(10, (Mat, 6)), Roll(0, (Fuel, 3), (Food, 3)), Roll(0, (Mat, 5), (Water, 3)),
                Roll(25, (Mat, 3)), Roll(0, (Mat, 8))),

            // A forecourt. Fuel, and only fuel: it is the one store a colony cannot work for,
            // so the drums on a forecourt are the whole reason to walk over to one.
            ["Pumps"] = new Seed(
                "Filling station",
                Roll(0, (Fuel, 6)), Roll(0, (Fuel, 4), (Mat, 1)), Roll(0, (Fuel, 8)),
                Roll(0, (Fuel, 5)), Roll(0, (Fuel, 3), (Mat, 2))),

            // Whatever was left in the cells.
            ["Dungeon"] = new Seed(
                "Dungeon",
                Roll(0, (Mat, 2)), Roll(0, (Water, 1), (Mat, 1)), Roll(0, (Mat, 3))),
        };

        /// <summary>Every table id there is a seed for.</summary>
        public static IEnumerable<string> Ids => Seeds.Keys;

        /// <summary>Whether a table of this id can be made.</summary>
        public static bool Has(string id) => Seeds.ContainsKey(id);

        /// <summary>How many rolls a new table of this id starts with.</summary>
        public static int SeedRolls(string id) => Seeds.TryGetValue(id, out Seed? seed) ? seed.Rolls.Length : 0;

        /// <summary>Where the asset for a table lives.</summary>
        public static string PathFor(string id) => $"{Folder}/{id}.asset";

        /// <summary>The table asset of this id, or null when nothing has made it yet.</summary>
        public static LootTable? Find(string id) =>
            AssetDatabase.LoadAssetAtPath<LootTable>(PathFor(id));

        /// <summary>
        /// What roll <paramref name="container"/> of a table holds: from the asset where there is
        /// one, and from the seed where there is not.
        /// </summary>
        /// <remarks>
        /// A table becomes an asset the first time a zone that uses it is built, and is tuned
        /// there from then on. So what a container is worth has two answers over the life of the
        /// project, and anything that reasons about the loot without building a scene — a test of
        /// the colony's pace, above all — has to read whichever one the game would deal, without
        /// writing an asset of its own in order to find out.
        /// </remarks>
        public static LootRoll RollOf(string id, int container)
        {
            LootTable? asset = Find(id);
            if (asset != null)
            {
                return asset.RollFor(container);
            }

            if (!Seeds.TryGetValue(id, out Seed? seed) || seed.Rolls.Length == 0)
            {
                return new LootRoll(System.Array.Empty<ResourceAmount>(), 0);
            }

            int index = ((container % seed.Rolls.Length) + seed.Rolls.Length) % seed.Rolls.Length;
            (int Ammo, (ResourceKind Kind, int Amount)[] Contents) roll = seed.Rolls[index];

            var contents = new ResourceAmount[roll.Contents.Length];
            for (int line = 0; line < contents.Length; line++)
            {
                contents[line] = new ResourceAmount(
                    roll.Contents[line].Kind, roll.Contents[line].Amount);
            }

            return new LootRoll(contents, roll.Ammo);
        }

        /// <summary>
        /// Loads a table, creating it from its seed if it is missing. An asset that already
        /// exists is left alone entirely.
        /// </summary>
        internal static LootTable? Require(string id)
        {
            string path = PathFor(id);
            var existing = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (existing != null)
            {
                return existing;
            }

            if (!Seeds.TryGetValue(id, out Seed? seed))
            {
                Debug.LogWarning($"[Loot] no loot table '{id}' and nothing to make it from.");
                return null;
            }

            Directory.CreateDirectory(Folder);
            LootTable table = ScriptableObject.CreateInstance<LootTable>();

            var serialized = new SerializedObject(table);
            serialized.FindProperty("_displayName").stringValue = seed.DisplayName;

            SerializedProperty rolls = serialized.FindProperty("_rolls");
            rolls.arraySize = seed.Rolls.Length;
            for (int i = 0; i < seed.Rolls.Length; i++)
            {
                SerializedProperty roll = rolls.GetArrayElementAtIndex(i);
                roll.FindPropertyRelative("_ammo").intValue = seed.Rolls[i].Ammo;

                SerializedProperty contents = roll.FindPropertyRelative("_contents");
                contents.arraySize = seed.Rolls[i].Contents.Length;
                for (int line = 0; line < seed.Rolls[i].Contents.Length; line++)
                {
                    SerializedProperty entry = contents.GetArrayElementAtIndex(line);
                    entry.FindPropertyRelative("_kind").enumValueIndex = (int)seed.Rolls[i].Contents[line].Kind;
                    entry.FindPropertyRelative("_amount").intValue = seed.Rolls[i].Contents[line].Amount;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(table, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Loot] created {path}.");
            return table;
        }
    }
}
