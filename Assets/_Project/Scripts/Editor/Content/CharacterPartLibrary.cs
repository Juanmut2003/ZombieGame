#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ZombieGame.Core.Roster;

namespace ZombieGame.Editor.Content
{
    /// <summary>
    /// Turns the folders of cut part art into part assets and one wardrobe.
    /// </summary>
    /// <remarks>
    /// Art plus a menu click, the same bargain the zombie skins and the roster strike. A folder
    /// under Sprites/Characters/Parts is a part: its name says which layer it is and what to
    /// call it, and the files in it say which views it has. Adding a hat to the game is then
    /// dropping a folder of frames in and running this — never a code change.
    /// </remarks>
    public static class CharacterPartLibrary
    {
        private const string Folder = "Assets/_Project/Data/Characters/Parts";
        private const string Sprites = "Assets/_Project/Art/Sprites/Characters/Parts";

        /// <summary>Where the one wardrobe ends up, for the scene builders to load.</summary>
        public const string WardrobePath = "Assets/_Project/Data/Characters/Wardrobe.asset";

        /// <summary>Builds the wardrobe if it is not there yet, for a fresh clone.</summary>
        public static void EnsureAll()
        {
            if (AssetDatabase.LoadAssetAtPath<CharacterWardrobe>(WardrobePath) == null)
            {
                BuildAll();
            }
        }

        /// <summary>Loads the wardrobe, building it first if it has never been built.</summary>
        public static CharacterWardrobe Load()
        {
            EnsureAll();
            return AssetDatabase.LoadAssetAtPath<CharacterWardrobe>(WardrobePath);
        }

        /// <summary>Rebuilds every part asset and the wardrobe that lists them.</summary>
        [MenuItem("ZombieGame/Content/Rebuild Character Parts")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);

            var parts = new List<CharacterPart>();
            foreach (CharacterPartKind kind in new[]
                     { CharacterPartKind.Legs, CharacterPartKind.Body, CharacterPartKind.Head })
            {
                foreach (string folder in Folders(kind))
                {
                    parts.Add(Write(folder, kind));
                }
            }

            WriteWardrobe(parts);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Parts] built {parts.Count} part(s).");
        }

        /// <summary>
        /// The part folders of one kind, drawn-as-layers first.
        /// </summary>
        /// <remarks>
        /// The parts drawn as layers are named for what they are — legs_jeans, head_short — and
        /// the ones split out of a whole figure carry that figure's name. Offering the drawn
        /// ones first is not tidiness: they are the ones that fit together properly, so they
        /// are what the creator opens on and what the colony rolls from.
        /// </remarks>
        private static List<string> Folders(CharacterPartKind kind)
        {
            string layer = kind.ToString().ToLowerInvariant();
            var drawn = new List<string>();
            var split = new List<string>();

            if (!Directory.Exists(Sprites))
            {
                return drawn;
            }

            foreach (string path in Directory.GetDirectories(Sprites))
            {
                string folder = Path.GetFileName(path);
                if (folder.StartsWith(layer + "_", StringComparison.Ordinal))
                {
                    drawn.Add(folder);
                }
                else if (folder.EndsWith("_" + layer, StringComparison.Ordinal))
                {
                    split.Add(folder);
                }
            }

            drawn.Sort();
            split.Sort();
            drawn.AddRange(split);
            return drawn;
        }

        private static CharacterPart Write(string folder, CharacterPartKind kind)
        {
            string path = $"{Folder}/{folder}.asset";
            var part = AssetDatabase.LoadAssetAtPath<CharacterPart>(path);
            if (part == null)
            {
                part = ScriptableObject.CreateInstance<CharacterPart>();
                AssetDatabase.CreateAsset(part, path);
            }

            var serialized = new SerializedObject(part);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_displayName").stringValue = Pretty(folder, kind);

            Fill(serialized.FindProperty("_front"), folder, "front_walk");
            Fill(serialized.FindProperty("_back"), folder, "back_walk");
            Fill(serialized.FindProperty("_left"), folder, "side_left_walk");
            Fill(serialized.FindProperty("_right"), folder, "side_right_walk");

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(part);

            if (!part.CanBeDrawn)
            {
                // Said out loud: a part with no front view is dropped by the wardrobe, and
                // would otherwise show up as a person walking round with no head.
                Debug.LogWarning($"[Parts] {folder} has no front view; it stays out of sight.");
            }

            return part;
        }

        /// <summary>What the creator calls a part: the folder name without the layer in it.</summary>
        private static string Pretty(string folder, CharacterPartKind kind)
        {
            string layer = kind.ToString().ToLowerInvariant();
            string name = folder.StartsWith(layer + "_", StringComparison.Ordinal)
                ? folder.Substring(layer.Length + 1)
                : folder.Substring(0, Math.Max(0, folder.Length - layer.Length - 1));

            name = name.Replace('_', ' ');
            return name.Length == 0 ? folder : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        /// <summary>
        /// Fills one view from however many frames the folder happens to have.
        /// </summary>
        /// <remarks>
        /// Numbered frames first, then an unnumbered one on its own — the cast split out of
        /// whole figures has a single drawing for some views, and a part with one frame in it
        /// is a standing pose, which is how the roster has always handled thin art.
        /// </remarks>
        private static void Fill(SerializedProperty array, string folder, string stem)
        {
            var found = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                Sprite? frame = Load(folder, $"{stem}_{i}");
                if (frame == null)
                {
                    break;
                }

                found.Add(frame);
            }

            if (found.Count == 0)
            {
                Sprite? only = Load(folder, stem);
                if (only != null)
                {
                    found.Add(only);
                }
            }

            array.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            }
        }

        private static void WriteWardrobe(IReadOnlyList<CharacterPart> parts)
        {
            var wardrobe = AssetDatabase.LoadAssetAtPath<CharacterWardrobe>(WardrobePath);
            if (wardrobe == null)
            {
                wardrobe = ScriptableObject.CreateInstance<CharacterWardrobe>();
                AssetDatabase.CreateAsset(wardrobe, WardrobePath);
            }

            var serialized = new SerializedObject(wardrobe);
            SerializedProperty array = serialized.FindProperty("_parts");
            array.arraySize = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wardrobe);
        }

        private static Sprite? Load(string folder, string frame) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Sprites}/{folder}/{frame}.png");
    }
}
