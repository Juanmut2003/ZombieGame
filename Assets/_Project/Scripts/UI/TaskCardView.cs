#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core.Tasks;

namespace ZombieGame.UI
{
    /// <summary>
    /// The sheet of paper the player's tasks are written on.
    /// </summary>
    /// <remarks>
    /// One card for the colony's orders and for a run's objectives. It knows nothing about
    /// either: it is handed a heading and a list of <see cref="TaskLine"/>s and draws them, so
    /// the base and a zone cannot drift into looking like two different games.
    /// The rows are built by the scene builder and pooled — a card never creates or destroys
    /// anything, it shows as many of its rows as it was given lines and hides the rest. The card
    /// grows and shrinks with them, which is why it is pinned by its top-left corner: a card
    /// that grew from the middle would walk up the screen as lines appeared.
    /// It also folds. A list of four is worth a corner of the screen while it is being worked
    /// through and worth nothing at all while a wave is coming up the road, so the heading is a
    /// button: clicking it leaves the heading and the count, and clicking it again brings the
    /// list back.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class TaskCardView : MonoBehaviour
    {
        [Tooltip("The paper, which is resized to fit the lines shown.")]
        [SerializeField]
        private RectTransform? _card;

        [Tooltip("The heading across the top.")]
        [SerializeField]
        private Text? _heading;

        [Tooltip("How many lines are done, at the right of the heading.")]
        [SerializeField]
        private Text? _count;

        [Tooltip("The heading, as something to click to fold the card away.")]
        [SerializeField]
        private Button? _fold;

        [Tooltip("The rows, top to bottom. As many as the card can ever show.")]
        [SerializeField]
        private TaskCardRow[] _rows = Array.Empty<TaskCardRow>();

        [Tooltip("Height of the heading block, measured from the top of the paper.")]
        [SerializeField]
        private float _headingHeight = 34f;

        [Tooltip("Height of one row.")]
        [SerializeField]
        private float _rowHeight = 24f;

        [Tooltip("Paper left below the last row.")]
        [SerializeField]
        private float _bottomPadding = 8f;

        private readonly List<TaskLine> _shown = new();
        private readonly StringBuilder _text = new();

        /// <summary>How many rows the card can ever show.</summary>
        public int Capacity => _rows.Length;

        /// <summary>True while the list is folded away and only the heading is left.</summary>
        public bool Folded { get; private set; }

        /// <summary>How many rows it is showing now. Zero while folded.</summary>
        public int RowsShown
        {
            get
            {
                int shown = 0;
                foreach (TaskCardRow row in _rows)
                {
                    if (row != null && row.Shown)
                    {
                        shown++;
                    }
                }

                return shown;
            }
        }

        /// <summary>How many lines the card is holding, folded or not.</summary>
        public int LineCount => _shown.Count;

        /// <summary>What the heading says.</summary>
        public string HeadingText => _heading == null ? string.Empty : _heading.text;

        /// <summary>
        /// The card as text: the heading, then one line each.
        /// </summary>
        /// <remarks>
        /// Built on demand and read by tests and the log, from the lines the card is holding
        /// rather than from the rows — a folded card still knows what is on it. Nothing on
        /// screen uses this: the rows draw a tick box rather than spelling one.
        /// </remarks>
        public string Text
        {
            get
            {
                _text.Clear();
                _text.Append(HeadingText);

                foreach (TaskLine line in _shown)
                {
                    _text.Append('\n').Append(TaskLines.Row(line));
                }

                return _text.ToString();
            }
        }

        /// <summary>The line at one place on the card, for tests.</summary>
        public TaskLine LineAt(int index) =>
            index < 0 || index >= _shown.Count ? default : _shown[index];

        private void Awake()
        {
            if (_fold != null)
            {
                _fold.onClick.AddListener(Toggle);
            }
        }

        private void OnDestroy()
        {
            if (_fold != null)
            {
                _fold.onClick.RemoveListener(Toggle);
            }
        }

        /// <summary>
        /// Writes a heading and a list of tasks onto the card.
        /// </summary>
        /// <remarks>
        /// Lines past the card's capacity are dropped rather than drawn over the bottom edge.
        /// A card too small for its list is a scene to fix, so it says so — which is loud on
        /// purpose.
        /// </remarks>
        public void Show(string heading, IReadOnlyList<TaskLine>? lines)
        {
            if (_heading != null)
            {
                _heading.text = heading;
            }

            int many = lines is null ? 0 : lines.Count;
            if (many > _rows.Length)
            {
                Debug.LogWarning(
                    $"[HUD] the task card has {_rows.Length} rows for {many} tasks; "
                    + "the rest are not shown.");
                many = _rows.Length;
            }

            _shown.Clear();
            for (int i = 0; i < many; i++)
            {
                _shown.Add(lines![i]);
            }

            Draw();
        }

        /// <summary>Folds the list away, or brings it back.</summary>
        public void Toggle() => Fold(!Folded);

        /// <summary>Folds the list away, or brings it back.</summary>
        public void Fold(bool folded)
        {
            Folded = folded;
            Draw();
        }

        /// <summary>Takes the whole card off the screen.</summary>
        public void Hide()
        {
            if (_card != null)
            {
                _card.gameObject.SetActive(false);
            }
        }

        /// <summary>Puts it back.</summary>
        public void Reveal()
        {
            if (_card != null)
            {
                _card.gameObject.SetActive(true);
            }
        }

        private void Draw()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                TaskCardRow row = _rows[i];
                if (row == null)
                {
                    continue;
                }

                if (Folded || i >= _shown.Count)
                {
                    row.Hide();
                    continue;
                }

                row.Show(_shown[i]);
                row.ShowRule(i < _shown.Count - 1);

                var rect = (RectTransform)row.transform;
                rect.anchoredPosition = new Vector2(
                    rect.anchoredPosition.x, -(_headingHeight + (i * _rowHeight)));
            }

            if (_count != null)
            {
                // Kept short enough to read at a glance, and kept on a folded card: the whole
                // point of folding it is that the count is the part worth knowing mid-wave.
                // The mark is there even with nothing on the list, because it is the only thing
                // on the card that says the heading can be clicked at all.
                string mark = Folded ? "+" : "-";
                _count.text = _shown.Count == 0
                    ? mark
                    : $"{TaskLines.Done(_shown)}/{_shown.Count}  {mark}";
            }

            Fit(Folded ? 0 : _shown.Count);
        }

        private void Fit(int rows)
        {
            if (_card == null)
            {
                return;
            }

            float height = rows == 0
                ? _headingHeight
                : _headingHeight + (rows * _rowHeight) + _bottomPadding;

            _card.sizeDelta = new Vector2(_card.sizeDelta.x, height);
        }
    }
}
