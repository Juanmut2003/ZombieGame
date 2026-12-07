#nullable enable
using UnityEngine;
using UnityEngine.UI;

namespace ZombieGame.UI
{
    /// <summary>
    /// A thing picked by arrows: a heading, what is picked, and two lines about it.
    /// </summary>
    /// <remarks>
    /// The trait and the past are the same shape of question — one of a list, with consequences
    /// worth reading before you agree to them — so they are one view used twice rather than two
    /// that drift apart. The two detail lines are what a trait's upside and downside go in, and
    /// what a background's skills and passive go in.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PickerRow : MonoBehaviour
    {
        [Tooltip("What kind of thing is being picked.")]
        [SerializeField]
        private Text? _heading;

        [Tooltip("Which one is picked.")]
        [SerializeField]
        private Text? _picked;

        [Tooltip("The first line about it.")]
        [SerializeField]
        private Text? _first;

        [Tooltip("The second line about it.")]
        [SerializeField]
        private Text? _second;

        [Tooltip("The one before.")]
        [SerializeField]
        private Button? _back;

        [Tooltip("The one after.")]
        [SerializeField]
        private Button? _forward;

        /// <summary>The one before.</summary>
        public Button? Back => _back;

        /// <summary>The one after.</summary>
        public Button? Forward => _forward;

        /// <summary>Which one is picked, as written.</summary>
        public string PickedText => _picked == null ? string.Empty : _picked.text;

        /// <summary>Writes what is picked and what it means.</summary>
        public void Show(string? picked, string? first, string? second)
        {
            if (_picked != null)
            {
                _picked.text = string.IsNullOrWhiteSpace(picked)
                    ? "NOTHING"
                    : picked.ToUpperInvariant();
            }

            if (_first != null)
            {
                _first.text = first ?? string.Empty;
            }

            if (_second != null)
            {
                _second.text = second ?? string.Empty;
            }
        }

        /// <summary>Writes the heading, which the builder sets once.</summary>
        public void Headed(string heading)
        {
            if (_heading != null)
            {
                _heading.text = heading;
            }
        }
    }
}
