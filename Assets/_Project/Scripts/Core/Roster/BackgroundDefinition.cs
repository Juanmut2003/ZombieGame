#nullable enable
using System;
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// What a character did before, PROJECT.md §3.2. One of five, picked at creation.
    /// </summary>
    /// <remarks>
    /// Five of these are written out as assets rather than as a switch somewhere, so a sixth is
    /// a file and not a release. Each one promises five things — skills, gear, a passive, a
    /// contact and an opening mission variant — and they arrive in the game at different times:
    /// the skills and the attribute lean are read today, the gear when inventories carry more
    /// than a belt, the contact when factions exist at all. The asset carries all of it from
    /// the start so the design is in one place and the gaps are visible.
    /// </remarks>
    [CreateAssetMenu(fileName = "Background", menuName = "ZombieGame/Background", order = 45)]
    public sealed class BackgroundDefinition : ScriptableObject
    {
        [Tooltip("What the creator calls it.")]
        [SerializeField]
        private string _displayName = "Background";

        [Tooltip("One line about who that makes you.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _blurb = string.Empty;

        [Tooltip("What they are already good at, as written in PROJECT.md 3.2.")]
        [SerializeField]
        private string[] _skills = Array.Empty<string>();

        [Tooltip("What they bring with them. Not all of it is carryable yet.")]
        [SerializeField]
        private string[] _gear = Array.Empty<string>();

        [Tooltip("The one thing that is always true of them.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _passive = string.Empty;

        [Tooltip("Who out there already knows them.")]
        [SerializeField]
        private string _contact = string.Empty;

        [Tooltip("What the past leaves in the six numbers. Added on top of what is spent.")]
        [SerializeField]
        private AttributeSpread _lean;

        /// <summary>The name of the asset, which is what a save stores.</summary>
        public string Id => name;

        /// <summary>What the creator calls it.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;

        /// <summary>One line about who that makes you.</summary>
        public string Blurb => _blurb;

        /// <summary>What they are already good at.</summary>
        public string[] Skills => _skills;

        /// <summary>What they bring with them.</summary>
        public string[] Gear => _gear;

        /// <summary>The one thing that is always true of them.</summary>
        public string Passive => _passive;

        /// <summary>Who out there already knows them.</summary>
        public string Contact => _contact;

        /// <summary>What the past leaves in the six numbers.</summary>
        public AttributeSpread Lean => _lean;

        /// <summary>The skills written as one line, for a card that has one line to give.</summary>
        public string SkillLine => string.Join(", ", _skills);

        /// <summary>The gear written as one line.</summary>
        public string GearLine => string.Join(", ", _gear);
    }
}
