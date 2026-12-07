#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;

namespace ZombieGame.UI
{
    /// <summary>
    /// Shows a boss's name and what is left of him, across the top of the screen.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §8. The one piece of interface a boss fight cannot do without: at twenty-four
    /// swings the hit flash stops carrying the fight, and a player who cannot tell whether they
    /// are winning is right to stop swinging and run.
    /// Hidden rather than empty when there is no boss. A permanent bar at the top of the screen
    /// would say "there is always a boss", which is the opposite of what makes one worth meeting.
    /// The fill is resized by its anchors for the same reason the stamina bar is: a filled image
    /// with no sprite ignores its fill amount and sits full for ever.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BossBarPresenter : MonoBehaviour
    {
        [Tooltip("Everything that is hidden together: the track, the fill and the name.")]
        [SerializeField]
        private GameObject? _panel;

        [Tooltip("The coloured part of the bar. Its width is driven from the right anchor.")]
        [SerializeField]
        private Image? _fill;

        [Tooltip("Whose health this is.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("Colour while there is plenty of him left.")]
        [SerializeField]
        private Color _fullColour = new(0.72f, 0.22f, 0.24f, 1f);

        [Tooltip("Colour once he is nearly down, so the last stretch of the fight reads.")]
        [SerializeField]
        private Color _lowColour = new(0.86f, 0.62f, 0.26f, 1f);

        [Tooltip("Below this fraction the bar turns.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _lowFraction = 0.25f;

        /// <summary>How far the fill sits inside its track, in reference pixels.</summary>
        private const float Inset = 2f;

        private EventBus? _bus;
        private RectTransform? _fillRect;

        private void Awake()
        {
            if (_fill is not null)
            {
                _fillRect = (RectTransform)_fill.transform;
            }

            // Off until somebody meets one. Done in Awake rather than Start so the bar is never
            // drawn for a frame on a zone that has no boss in it at all.
            Hide();
        }

        private void Start()
        {
            GameServices.TryGet(out _bus);
            if (_bus is null)
            {
                Debug.LogWarning("[HUD] no event bus; the boss bar will stay hidden.");
                return;
            }

            _bus.Subscribe<BossChangedEvent>(OnBossChanged);
        }

        private void OnDestroy() => _bus?.Unsubscribe<BossChangedEvent>(OnBossChanged);

        /// <summary>Takes the bar off screen.</summary>
        public void Hide()
        {
            if (_panel is not null)
            {
                _panel.SetActive(false);
            }
        }

        /// <summary>Puts the bar up at a fraction of full. For tests and for the first draw.</summary>
        public void Show(string who, float fraction)
        {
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

            float clamped = Mathf.Clamp01(fraction);

            _fillRect.anchorMin = new Vector2(0f, 0f);
            _fillRect.anchorMax = new Vector2(clamped, 1f);
            _fillRect.offsetMin = new Vector2(Inset, Inset);
            _fillRect.offsetMax = new Vector2(-Inset, -Inset);

            _fill.color = clamped <= _lowFraction ? _lowColour : _fullColour;
        }

        private void OnBossChanged(BossChangedEvent change)
        {
            if (!change.Shown)
            {
                Hide();
                return;
            }

            Show(change.Name, change.Fraction);
        }
    }
}
