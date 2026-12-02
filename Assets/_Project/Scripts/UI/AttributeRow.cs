#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core.Roster;

namespace ZombieGame.UI
{
    /// <summary>
    /// One of the six numbers in the creator: a name, a value and two buttons.
    /// </summary>
    /// <remarks>
    /// A view and nothing else. It does not know what a point costs or whether there are any
    /// left — the presenter asks the rules and tells the row what to show, which is the split
    /// CLAUDE.md asks for and also the only way a test can press these buttons without a scene.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class AttributeRow : MonoBehaviour
    {
        [Tooltip("Which of the six this row is.")]
        [SerializeField]
        private CharacterAttribute _attribute;

        [Tooltip("The name on the left.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("The number in the middle.")]
        [SerializeField]
        private Text? _value;

        [Tooltip("Takes a point back.")]
        [SerializeField]
        private Button? _less;

        [Tooltip("Spends a point.")]
        [SerializeField]
        private Button? _more;

        /// <summary>Which of the six this row is.</summary>
        public CharacterAttribute Attribute => _attribute;

        /// <summary>Takes a point back.</summary>
        public Button? Less => _less;

        /// <summary>Spends a point.</summary>
        public Button? More => _more;

        /// <summary>The number as written, for a test that wants to read the row.</summary>
        public string ValueText => _value == null ? string.Empty : _value.text;

        /// <summary>
        /// Writes the number, and greys the buttons that would do nothing.
        /// </summary>
        /// <remarks>
        /// A button that can still be pressed at a ceiling is a button that lies about the
        /// rules; greying it out is how the pool stays understandable without a line of text.
        /// </remarks>
        public void Show(int value, bool canSpend, bool canTakeBack)
        {
            if (_label != null)
            {
                // Said out loud on the two that drive nothing yet. A player spending points on
                // Charisma because the other four clearly do something has been misled by the
                // screen, and the screen is the only thing that can tell them.
                _label.text = Knacks.Idle(_attribute)
                    ? $"{CharacterAttributes.Label(_attribute)}  (NOT YET)"
                    : CharacterAttributes.Label(_attribute);
            }

            if (_value != null)
            {
                _value.text = value.ToString();
            }

            if (_more != null)
            {
                _more.interactable = canSpend;
            }

            if (_less != null)
            {
                _less.interactable = canTakeBack;
            }
        }
    }
}
