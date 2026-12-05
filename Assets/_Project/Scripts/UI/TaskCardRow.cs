#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core.Tasks;

namespace ZombieGame.UI
{
    /// <summary>
    /// One line of a task card: a tick box, what to do, and where it stands.
    /// </summary>
    /// <remarks>
    /// The box is a sprite rather than a bracketed letter. The HUD is set in a pixel face whose
    /// symbol coverage is the pack's business and not ours, and a tick that renders as a hollow
    /// rectangle on somebody else's machine is worse than no tick at all.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class TaskCardRow : MonoBehaviour
    {
        [Tooltip("The tick box at the start of the line.")]
        [SerializeField]
        private Image? _box;

        [Tooltip("What to do.")]
        [SerializeField]
        private Text? _title;

        [Tooltip("Where it stands — a count, a percentage, or nothing.")]
        [SerializeField]
        private Text? _detail;

        [Tooltip("The dotted rule under the line, hidden on the last one.")]
        [SerializeField]
        private Image? _rule;

        [Tooltip("The empty box.")]
        [SerializeField]
        private Sprite? _open;

        [Tooltip("The box with a tick in it.")]
        [SerializeField]
        private Sprite? _ticked;

        // Pencil on paper, and the same pencil rubbed out. A done line recedes rather than
        // changing colour: a list where three of four lines are a different hue reads as three
        // warnings.
        [Tooltip("Colour of a line still outstanding.")]
        [SerializeField]
        private Color _ink = new(0.18f, 0.15f, 0.12f, 1f);

        [Tooltip("Colour of a line already ticked.")]
        [SerializeField]
        private Color _faded = new(0.45f, 0.40f, 0.33f, 1f);

        /// <summary>What this row last showed.</summary>
        public TaskLine Line { get; private set; }

        /// <summary>True while the row is part of the card.</summary>
        public bool Shown => gameObject.activeSelf;

        /// <summary>Writes one task into the row and shows it.</summary>
        public void Show(in TaskLine line)
        {
            Line = line;
            gameObject.SetActive(true);

            Color colour = line.Done ? _faded : _ink;

            if (_box != null)
            {
                Sprite? sprite = line.Done ? _ticked : _open;
                if (sprite != null)
                {
                    _box.sprite = sprite;
                }

                // Without the art the box is a filled square, which still tells the two states
                // apart: solid for done, outline-less but faded for not.
                _box.color = colour;
            }

            if (_title != null)
            {
                _title.text = line.Title;
                _title.color = colour;
            }

            if (_detail == null)
            {
                return;
            }

            _detail.text = line.Detail;
            _detail.color = colour;
        }

        /// <summary>Takes the row off the card.</summary>
        public void Hide() => gameObject.SetActive(false);

        /// <summary>Shows or hides the rule under the row. The last row of a card has none.</summary>
        public void ShowRule(bool show)
        {
            if (_rule != null)
            {
                _rule.enabled = show;
            }
        }
    }
}
