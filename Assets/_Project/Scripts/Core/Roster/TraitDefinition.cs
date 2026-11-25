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
    /// What a trait actually does lives in the system it belongs to, read by its
    /// <see cref="Id"/>; this asset is the name, the promise and the price.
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

        /// <summary>The name of the asset, which is what a save stores.</summary>
        public string Id => name;

        /// <summary>What the creator calls it.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;

        /// <summary>What it gives you.</summary>
        public string Upside => _upside;

        /// <summary>What it costs you.</summary>
        public string Downside => _downside;
    }
}
