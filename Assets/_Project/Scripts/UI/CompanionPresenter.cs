#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;

namespace ZombieGame.UI
{
    /// <summary>
    /// The companion's name and health, in the corner under the player's own.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. The minimum a second body needs: who it is and whether it is still
    /// standing. Without it the player finds out their survivor died by arriving home and
    /// reading the roster, which is the worst possible place to learn it.
    /// Driven by <see cref="HealthChangedEvent"/> with <c>IsPlayer</c> false — the one health on
    /// the bus that is not the MC's, which is exactly the companion while there is only one of
    /// them. The third slot of §9 is where this needs an owner id rather than a flag, and the
    /// event already carries one for when that day comes.
    /// Hidden until the first beat of health arrives, so a solo run shows nothing at all rather
    /// than an empty row with a name-shaped gap in it.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CompanionPresenter : MonoBehaviour
    {
        [Tooltip("Everything that is hidden together: the name and the bar.")]
        [SerializeField]
        private GameObject? _panel;

        [Tooltip("Their name.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("The coloured part of the bar, resized by its right anchor.")]
        [SerializeField]
        private Image? _fill;

        [Tooltip("Colour while they are on their feet.")]
        [SerializeField]
        private Color _wellColour = new(0.42f, 0.62f, 0.36f, 1f);

        [Tooltip("Colour once they are nearly down.")]
        [SerializeField]
        private Color _hurtColour = new(0.78f, 0.34f, 0.28f, 1f);

        [Tooltip("Below this fraction the bar turns.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _hurtFraction = 0.35f;

        /// <summary>How far the fill sits inside its track, in reference pixels.</summary>
        private const float Inset = 2f;

        private EventBus? _bus;
        private RectTransform? _fillRect;

        /// <summary>What the row is showing, for tests.</summary>
        public string Who { get; private set; } = string.Empty;

        /// <summary>How much of them is left, from one down to zero.</summary>
        public float Fraction { get; private set; }

        /// <summary>Whether the row is on screen.</summary>
        public bool IsShown => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            if (_fill is not null)
            {
                _fillRect = (RectTransform)_fill.transform;
            }

            Hide();
        }

        private void Start()
        {
            GameServices.TryGet(out _bus);
            if (_bus is null)
            {
                Debug.LogWarning("[HUD] no event bus; the companion row will stay hidden.");
                return;
            }

            _bus.Subscribe<CompanionChangedEvent>(OnCompanionChanged);
        }

        private void OnDestroy() =>
            _bus?.Unsubscribe<CompanionChangedEvent>(OnCompanionChanged);

        /// <summary>Takes the row off screen.</summary>
        public void Hide()
        {
            if (_panel is not null)
            {
                _panel.SetActive(false);
            }
        }

        /// <summary>Puts the row up. Public for tests and for the first draw.</summary>
        public void Show(string who, float fraction)
        {
            Who = who;
            Fraction = Mathf.Clamp01(fraction);

            if (_panel is not null)
            {
                _panel.SetActive(true);
            }

            if (_label is not null)
            {
                _label.text = who.ToUpperInvariant();
            }

            if (_fillRect is null || _fill is null)
            {
                return;
            }

            _fillRect.anchorMin = new Vector2(0f, 0f);
            _fillRect.anchorMax = new Vector2(Fraction, 1f);
            _fillRect.offsetMin = new Vector2(Inset, Inset);
            _fillRect.offsetMax = new Vector2(-Inset, -Inset);

            _fill.color = Fraction <= _hurtFraction ? _hurtColour : _wellColour;
        }

        private void OnCompanionChanged(CompanionChangedEvent change)
        {
            if (!change.Shown)
            {
                Hide();
                return;
            }

            // A dead companion is drawn empty rather than taken away: the row going to nothing is
            // how the player finds out, and one that vanished would read as a glitch.
            Show(change.Name.Length > 0 ? change.Name : "COMPANION", change.Fraction);
        }
    }
}
