#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// Everything the creator can offer besides the wardrobe: the rules, the traits, the pasts.
    /// </summary>
    /// <remarks>
    /// One asset to hand the creator, for the same reason the wardrobe is one asset: a menu
    /// that has to be wired to every trait by hand is a menu that silently misses the newest
    /// one. The builder fills this from the folders under Data, so adding a trait is an asset
    /// and a rebuild rather than an edit here.
    /// </remarks>
    [CreateAssetMenu(
        fileName = "CreationCatalogue",
        menuName = "ZombieGame/Creation Catalogue",
        order = 46)]
    public sealed class CreationCatalogue : ScriptableObject
    {
        [Tooltip("How far the six may go and how much there is to spend.")]
        [SerializeField]
        private CreationRules? _rules;

        [Tooltip("Every trait that can be picked.")]
        [SerializeField]
        private TraitDefinition[] _traits = Array.Empty<TraitDefinition>();

        [Tooltip("Every past that can be picked.")]
        [SerializeField]
        private BackgroundDefinition[] _backgrounds = Array.Empty<BackgroundDefinition>();

        [Tooltip("What a point of an attribute is worth once the character is being played.")]
        [SerializeField]
        private AptitudeCurve? _curve;

        /// <summary>How far the six may go and how much there is to spend.</summary>
        public CreationRules? Rules => _rules;

        /// <summary>Every trait that can be picked.</summary>
        public IReadOnlyList<TraitDefinition> Traits => _traits;

        /// <summary>Every past that can be picked.</summary>
        public IReadOnlyList<BackgroundDefinition> Backgrounds => _backgrounds;

        /// <summary>What a point of an attribute is worth once the character is being played.</summary>
        public AptitudeCurve? Curve => _curve;

        /// <summary>
        /// What a sheet is worth, read through this catalogue's curve.
        /// </summary>
        /// <remarks>
        /// A sheet names its trait by id, and <see cref="Trait"/> falls back to the first one
        /// for an id it does not know — which is right for a renamed asset and wrong for no
        /// trait at all. Nobody is handed a trait they did not pick.
        /// </remarks>
        public Aptitude AptitudeFor(CharacterSheet sheet) =>
            new(sheet, _curve, string.IsNullOrEmpty(sheet.Trait) ? null : Trait(sheet.Trait));

        /// <summary>True when there is nothing here to make anybody out of.</summary>
        public bool IsEmpty => _rules == null || _backgrounds.Length == 0;

        /// <summary>The ids of the traits, in the order they are offered.</summary>
        public string[] TraitIds => Ids(_traits, t => t.Id);

        /// <summary>The ids of the pasts, in the order they are offered.</summary>
        public string[] BackgroundIds => Ids(_backgrounds, b => b.Id);

        /// <summary>
        /// The trait of that id, or the first one when the id is unknown — a save written
        /// before a rename still has to give somebody a trait rather than nothing.
        /// </summary>
        public TraitDefinition? Trait(string? id) => Find(_traits, t => t.Id, id);

        /// <summary>The past of that id, or the first one when the id is unknown.</summary>
        public BackgroundDefinition? Background(string? id) =>
            Find(_backgrounds, b => b.Id, id);

        private static string[] Ids<T>(T[] from, Func<T, string> id)
            where T : ScriptableObject
        {
            var ids = new List<string>(from.Length);
            foreach (T one in from)
            {
                if (one != null)
                {
                    ids.Add(id(one));
                }
            }

            return ids.ToArray();
        }

        private static T? Find<T>(T[] from, Func<T, string> id, string? wanted)
            where T : ScriptableObject
        {
            T? first = null;
            foreach (T one in from)
            {
                if (one == null)
                {
                    continue;
                }

                first ??= one;
                if (string.Equals(id(one), wanted, StringComparison.Ordinal))
                {
                    return one;
                }
            }

            return first;
        }
    }
}
