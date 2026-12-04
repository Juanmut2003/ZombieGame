#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Missions;

namespace ZombieGame.UI
{
    /// <summary>
    /// Shows how many doses of medicine the squad can still use, and the moment one takes.
    /// </summary>
    /// <remarks>
    /// Beside the ammunition count rather than beside the health bar, because it answers the
    /// same kind of question: not "how am I doing" but "what have I got left". A player who
    /// finds out they are out of medicine by holding the key for two seconds in a corridor has
    /// found out at the worst possible moment.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class MedkitPresenter : MonoBehaviour
    {
        [Tooltip("The label that carries the count.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("Colour while there is something to use.")]
        [SerializeField]
        private Color _normalColour = new(0.55f, 0.78f, 0.56f, 1f);

        [Tooltip("Colour when the pouch is empty.")]
        [SerializeField]
        private Color _emptyColour = new(0.48f, 0.47f, 0.44f, 1f);

        private EventBus? _bus;

        private void Start()
        {
            GameServices.TryGet(out _bus);
            if (_bus is null)
            {
                Debug.LogWarning("[HUD] no event bus; the medkit count will not update.");
                return;
            }

            _bus.Subscribe<MedkitChangedEvent>(OnMedkitChanged);
        }

        private void OnDestroy() => _bus?.Unsubscribe<MedkitChangedEvent>(OnMedkitChanged);

        /// <summary>Writes a count, for tests and for the first draw.</summary>
        public void Show(int doses, float fraction, bool isUsing)
        {
            if (_label is null)
            {
                return;
            }

            _label.text = isUsing
                ? $"PATCHING UP {Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f)}%"
                : $"MEDS {doses}";
            _label.color = doses > 0 ? _normalColour : _emptyColour;
        }

        private void OnMedkitChanged(MedkitChangedEvent medkit) =>
            Show(medkit.Doses, medkit.Fraction, medkit.IsUsing);
    }
}
