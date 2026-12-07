#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core.Roster;

namespace ZombieGame.UI
{
    /// <summary>
    /// One line of the creator: an arrow, the name of what is worn, an arrow the other way.
    /// </summary>
    /// <remarks>
    /// A view and nothing else — it says what it was handed and reports its two buttons. Which
    /// part comes next is <see cref="CharacterCreator"/>'s to answer.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterPartRow : MonoBehaviour
    {
        [Tooltip("Which layer this row changes.")]
        [SerializeField]
        private CharacterPartKind _kind = CharacterPartKind.Head;

        [Tooltip("What the layer is called, on the left.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("What is worn on it right now.")]
        [SerializeField]
        private Text? _worn;

        [Tooltip("The arrow going back.")]
        [SerializeField]
        private Button? _back;

        [Tooltip("The arrow going on.")]
        [SerializeField]
        private Button? _forward;

        /// <summary>Which layer this row changes.</summary>
        public CharacterPartKind Kind => _kind;

        /// <summary>The arrow going back.</summary>
        public Button? Back => _back;

        /// <summary>The arrow going on.</summary>
        public Button? Forward => _forward;

        /// <summary>What the row is showing as worn.</summary>
        public string WornText => _worn == null ? string.Empty : _worn.text;

        /// <summary>Says what is worn on this layer.</summary>
        public void Show(CharacterPart? part)
        {
            if (_label != null)
            {
                _label.text = _kind.ToString().ToUpperInvariant();
            }

            if (_worn != null)
            {
                _worn.text = part == null
                    ? "NOTHING"
                    : part.DisplayName.ToUpperInvariant();
            }
        }
    }
}
