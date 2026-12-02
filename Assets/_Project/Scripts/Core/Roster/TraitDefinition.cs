#nullable enable
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// One trait a character can be made with, PROJECT.md §3.1.
    /// </summary>
    /// <remarks>
    /// A trait is a pair, not a bonus: every one of them gives something and takes something,
    /// which is what makes picking one a decision rather than a free point. The two lines are
    /// kept apart so the creator can show them apart — a player reading one line of mixed
    /// praise and warning does not know what they are agreeing to.
    /// What a trait does is in the asset too, as a knack it lifts and a knack it drags, so a
    /// new trait is a menu click and not a branch in C# keyed on its id. The two lines of text
    /// are what the player reads; the two numbers are what the game applies, and a test checks
    /// that a trait never ships with one and not the other.
    /// </remarks>
    [CreateAssetMenu(fileName = "Trait", menuName = "ZombieGame/Trait", order = 44)]
    public sealed class TraitDefinition : ScriptableObject
    {
        [Tooltip("What the creator calls it.")]
        [SerializeField]
        private string _displayName = "Trait";

        [Tooltip("What it gives you. One line.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _upside = string.Empty;

        [Tooltip("What it costs you. One line.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _downside = string.Empty;

        [Tooltip("What it makes them better at.")]
        [SerializeField]
        private Knack _boosts = Knack.MeleeDamage;

        [Tooltip("By how much, as a share of an ordinary person.")]
        [SerializeField]
        [Range(0f, 0.5f)]
        private float _boost = 0.1f;

        [Tooltip("What it makes them worse at.")]
        [SerializeField]
        private Knack _costs = Knack.MoveSpeed;

        [Tooltip("By how much, as a share of an ordinary person.")]
        [SerializeField]
        [Range(0f, 0.5f)]
        private float _cost = 0.1f;

        /// <summary>The name of the asset, which is what a save stores.</summary>
        public string Id => name;

        /// <summary>What it makes them better at.</summary>
        public Knack Boosts => _boosts;

        /// <summary>By how much.</summary>
        public float Boost => _boost;

        /// <summary>What it makes them worse at.</summary>
        public Knack Costs => _costs;

        /// <summary>By how much.</summary>
        public float Cost => _cost;

        /// <summary>What the creator calls it.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;

        /// <summary>What it gives you.</summary>
        public string Upside => _upside;

        /// <summary>What it costs you.</summary>
        public string Downside => _downside;
    }
}
