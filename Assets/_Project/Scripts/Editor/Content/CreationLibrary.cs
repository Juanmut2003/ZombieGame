#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ZombieGame.Core.Roster;

namespace ZombieGame.Editor.Content
{
    /// <summary>
    /// Writes the assets the creator offers: the rules, the traits and the five pasts.
    /// </summary>
    /// <remarks>
    /// The five backgrounds are PROJECT.md §3.2 word for word, and the traits are the pairs
    /// §3.1 names. They are written from here rather than clicked together in the inspector so
    /// that the design document and the assets cannot drift apart without somebody noticing:
    /// running this again rewrites them from the table.
    /// Fields already filled in by hand are overwritten. That is the point — the table is the
    /// source, and tuning belongs in the numbers this does not touch.
    /// </remarks>
    public static class CreationLibrary
    {
        private const string Folder = "Assets/_Project/Data/Characters/Creation";
        private const string RulesPath = Folder + "/CreationRules.asset";
        private const string CataloguePath = Folder + "/CreationCatalogue.asset";
        private const string CurvePath = Folder + "/AptitudeCurve.asset";

        private readonly struct Trait
        {
            public Trait(
                string id,
                string name,
                string upside,
                string downside,
                Knack boosts,
                float boost,
                Knack costs,
                float cost)
            {
                Id = id;
                Name = name;
                Upside = upside;
                Downside = downside;
                Boosts = boosts;
                Boost = boost;
                Costs = costs;
                Cost = cost;
            }

            public string Id { get; }

            public string Name { get; }

            public string Upside { get; }

            public string Downside { get; }

            public Knack Boosts { get; }

            public float Boost { get; }

            public Knack Costs { get; }

            public float Cost { get; }
        }

        private readonly struct Past
        {
            public Past(
                string id,
                string name,
                string blurb,
                string[] skills,
                string[] gear,
                string passive,
                string contact,
                AttributeSpread lean)
            {
                Id = id;
                Name = name;
                Blurb = blurb;
                Skills = skills;
                Gear = gear;
                Passive = passive;
                Contact = contact;
                Lean = lean;
            }

            public string Id { get; }

            public string Name { get; }

            public string Blurb { get; }

            public string[] Skills { get; }

            public string[] Gear { get; }

            public string Passive { get; }

            public string Contact { get; }

            public AttributeSpread Lean { get; }
        }

        /// <summary>Rebuilds the creation assets from the table in PROJECT.md.</summary>
        [MenuItem("ZombieGame/Content/Rebuild Character Creation")]
        public static void BuildAll()
        {
            CreationCatalogue catalogue = Build();
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
            Debug.Log(
                $"Character creation: {catalogue.Traits.Count} traits, "
                + $"{catalogue.Backgrounds.Count} backgrounds.");
        }

        /// <summary>The catalogue, written if it is not there yet.</summary>
        public static CreationCatalogue Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                string parent = "Assets/_Project/Data/Characters";
                if (!AssetDatabase.IsValidFolder(parent))
                {
                    AssetDatabase.CreateFolder("Assets/_Project/Data", "Characters");
                }

                AssetDatabase.CreateFolder(parent, "Creation");
            }

            CreationRules rules = Rules();
            List<TraitDefinition> traits = Traits();
            List<BackgroundDefinition> pasts = Pasts();

            CreationCatalogue catalogue = Load() ?? ScriptableObject.CreateInstance<CreationCatalogue>();
            if (AssetDatabase.GetAssetPath(catalogue).Length == 0)
            {
                AssetDatabase.CreateAsset(catalogue, CataloguePath);
            }

            var serialized = new SerializedObject(catalogue);
            serialized.FindProperty("_rules").objectReferenceValue = rules;
            serialized.FindProperty("_curve").objectReferenceValue = Curve();
            Fill(serialized.FindProperty("_traits"), traits);
            Fill(serialized.FindProperty("_backgrounds"), pasts);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalogue;
        }

        /// <summary>The catalogue as it is on disk, or null before it has been built.</summary>
        public static CreationCatalogue? Load() =>
            AssetDatabase.LoadAssetAtPath<CreationCatalogue>(CataloguePath);

        private static void Fill<T>(SerializedProperty array, List<T> from)
            where T : ScriptableObject
        {
            array.arraySize = from.Count;
            for (int i = 0; i < from.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = from[i];
            }
        }

        private static CreationRules Rules()
        {
            CreationRules? rules = AssetDatabase.LoadAssetAtPath<CreationRules>(RulesPath);
            if (rules == null)
            {
                rules = ScriptableObject.CreateInstance<CreationRules>();
                AssetDatabase.CreateAsset(rules, RulesPath);

                // Only on the first write: these are balance numbers, and a rebuild that reset
                // them would undo every tuning pass that ever happened.
                var serialized = new SerializedObject(rules);
                serialized.FindProperty("_lowest").intValue = 1;
                serialized.FindProperty("_highest").intValue = 10;
                serialized.FindProperty("_start").intValue = 1;
                serialized.FindProperty("_pool").intValue = 20;
                serialized.FindProperty("_unnamed").stringValue = "Survivor";
                serialized.FindProperty("_nameLimit").intValue = 16;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return rules;
        }

        /// <summary>
        /// What a point of an attribute is worth once the character is being played.
        /// </summary>
        /// <remarks>
        /// Written only on the first run, like the creation rules: these decide whether twenty
        /// spent points are a decision or a formality, and a rebuild that reset them would undo
        /// a tuning pass. The weights are deliberately uneven. Speed moves least, because a
        /// character who is a sixth faster than the game was built around walks past hazards the
        /// zone was spaced for; stamina and damage move most, because they are felt in a fight
        /// and recovered from.
        /// </remarks>
        private static AptitudeCurve Curve()
        {
            AptitudeCurve? curve = AssetDatabase.LoadAssetAtPath<AptitudeCurve>(CurvePath);
            if (curve != null)
            {
                return curve;
            }

            curve = ScriptableObject.CreateInstance<AptitudeCurve>();
            AssetDatabase.CreateAsset(curve, CurvePath);

            var serialized = new SerializedObject(curve);
            serialized.FindProperty("_ordinary").intValue = 5;
            serialized.FindProperty("_least").floatValue = 0.6f;
            serialized.FindProperty("_most").floatValue = 1.6f;

            var weights = new (Knack Knack, float PerPoint)[]
            {
                (Knack.MeleeDamage, 0.07f),
                (Knack.MoveSpeed, 0.035f),
                (Knack.StaminaPool, 0.08f),
                (Knack.StaminaRecovery, 0.06f),
                (Knack.Searching, 0.08f),
            };

            SerializedProperty array = serialized.FindProperty("_weights");
            array.arraySize = weights.Length;
            for (int i = 0; i < weights.Length; i++)
            {
                SerializedProperty line = array.GetArrayElementAtIndex(i);
                line.FindPropertyRelative("Knack").enumValueIndex = (int)weights[i].Knack;
                line.FindPropertyRelative("PerPoint").floatValue = weights[i].PerPoint;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return curve;
        }

        private static List<TraitDefinition> Traits()
        {
            var table = new[]
            {
                new Trait(
                    "Trait_LightSleeper", "Light Sleeper",
                    "Never properly out. You get your wind back faster than anyone.",
                    "And never properly rested. There is less of it to begin with.",
                    Knack.StaminaRecovery, 0.18f, Knack.StaminaPool, 0.12f),
                new Trait(
                    "Trait_IronStomach", "Iron Stomach",
                    "Eats what there is and keeps going. You last longer than you should.",
                    "Slow to settle afterwards. Your wind comes back grudgingly.",
                    Knack.StaminaPool, 0.18f, Knack.StaminaRecovery, 0.12f),
                new Trait(
                    "Trait_Hemophobia", "Hemophobia",
                    "You do not linger over the mess, so you are through a room quicker.",
                    "And you do not commit to a swing either. Your blows land soft.",
                    Knack.Searching, 0.15f, Knack.MeleeDamage, 0.15f),
                new Trait(
                    "Trait_PackRat", "Pack Rat",
                    "You never walk past anything. Searching comes quickly to you.",
                    "And you never put any of it down. You are slower for the weight.",
                    Knack.Searching, 0.15f, Knack.MoveSpeed, 0.10f),
                new Trait(
                    "Trait_Bruiser", "Bruiser",
                    "You hit like a falling door.",
                    "Built for it, not for running. You are heavy on your feet.",
                    Knack.MeleeDamage, 0.18f, Knack.MoveSpeed, 0.10f),
                new Trait(
                    "Trait_LightFooted", "Light-Footed",
                    "Quick across open ground, which is where the open ground gets you killed.",
                    "There is nothing behind your swing.",
                    Knack.MoveSpeed, 0.12f, Knack.MeleeDamage, 0.15f),
            };

            var written = new List<TraitDefinition>(table.Length);
            foreach (Trait trait in table)
            {
                string path = $"{Folder}/{trait.Id}.asset";
                TraitDefinition? asset = AssetDatabase.LoadAssetAtPath<TraitDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<TraitDefinition>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_displayName").stringValue = trait.Name;
                serialized.FindProperty("_upside").stringValue = trait.Upside;
                serialized.FindProperty("_downside").stringValue = trait.Downside;
                serialized.FindProperty("_boosts").enumValueIndex = (int)trait.Boosts;
                serialized.FindProperty("_boost").floatValue = trait.Boost;
                serialized.FindProperty("_costs").enumValueIndex = (int)trait.Costs;
                serialized.FindProperty("_cost").floatValue = trait.Cost;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                written.Add(asset);
            }

            return written;
        }

        private static List<BackgroundDefinition> Pasts()
        {
            var table = new[]
            {
                new Past(
                    "Background_Soldier", "Ex-Bundeswehr Soldier",
                    "Served, came home, and found the home gone.",
                    new[] { "Firearms 3", "Tactics 2" },
                    new[] { "Service pistol", "2 mags", "Vest" },
                    "Squad under your command reloads 20% faster.",
                    "Military remnant: Restbataillon",
                    new AttributeSpread(2, 0, 1, 1, 0, 0)),
                new Past(
                    "Background_Medic", "Field Medic",
                    "Patched people up under fire long before any of this.",
                    new[] { "Medicine 3", "Science 1" },
                    new[] { "Trauma kit", "Antibiotics x2" },
                    "Downed squadmates bleed out 50% slower.",
                    "Red Cross camp: Genesis",
                    new AttributeSpread(0, 1, 1, 1, 2, 0)),
                new Past(
                    "Background_Farmer", "Farmer from the Alps",
                    "Knows what grows, what keeps, and what is worth shooting.",
                    new[] { "Farming 3", "Survival 2" },
                    new[] { "Hunting rifle", "Seed crate", "Dog" },
                    "Farm plots yield 15% more, animals available earlier.",
                    "Mountain village network",
                    new AttributeSpread(1, 0, 2, 1, 0, 1)),
                new Past(
                    "Background_Mechanic", "Industrial Mechanic",
                    "Spent twenty years keeping machines alive. Habits die hard.",
                    new[] { "Engineering 3", "Crafting 2" },
                    new[] { "Toolbox", "Scrap", "Welder" },
                    "Buildings cost 15% fewer materials and repair 25% faster.",
                    "Scavenger guild: The Yard",
                    new AttributeSpread(1, 0, 1, 0, 2, 1)),
                new Past(
                    "Background_Smuggler", "Smuggler",
                    "Moved things that were not supposed to move. Still does.",
                    new[] { "Negotiation 3", "Stealth 2" },
                    new[] { "Silenced pistol", "Van", "Contraband" },
                    "Better trade prices, and you start with a working vehicle.",
                    "Black market: Die Boerse",
                    new AttributeSpread(0, 2, 0, 1, 0, 2)),
            };

            var written = new List<BackgroundDefinition>(table.Length);
            foreach (Past past in table)
            {
                string path = $"{Folder}/{past.Id}.asset";
                BackgroundDefinition? asset =
                    AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<BackgroundDefinition>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_displayName").stringValue = past.Name;
                serialized.FindProperty("_blurb").stringValue = past.Blurb;
                Write(serialized.FindProperty("_skills"), past.Skills);
                Write(serialized.FindProperty("_gear"), past.Gear);
                serialized.FindProperty("_passive").stringValue = past.Passive;
                serialized.FindProperty("_contact").stringValue = past.Contact;

                SerializedProperty lean = serialized.FindProperty("_lean");
                lean.FindPropertyRelative("Strength").intValue = past.Lean.Strength;
                lean.FindPropertyRelative("Agility").intValue = past.Lean.Agility;
                lean.FindPropertyRelative("Endurance").intValue = past.Lean.Endurance;
                lean.FindPropertyRelative("Perception").intValue = past.Lean.Perception;
                lean.FindPropertyRelative("Intellect").intValue = past.Lean.Intellect;
                lean.FindPropertyRelative("Charisma").intValue = past.Lean.Charisma;

                serialized.ApplyModifiedPropertiesWithoutUndo();
                written.Add(asset);
            }

            return written;
        }

        private static void Write(SerializedProperty array, string[] lines)
        {
            array.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = lines[i];
            }
        }
    }
}
