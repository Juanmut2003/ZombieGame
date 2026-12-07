#nullable enable
using UnityEngine;
using UnityEngine.UI;

namespace ZombieGame.UI
{
    /// <summary>
    /// One slot of the build bar: a plate, the picture of the building, its name and its price.
    /// </summary>
    /// <remarks>
    /// A view with no opinion about the catalogue. It is handed four strings and three flags and
    /// draws them, which is what keeps the question of what a slot <i>says</i> in plain C# where
    /// it can be tested.
    /// The picture is the point of the bar. A column of names is a list of words a new player
    /// has to learn before they can build anything; a row of pictures is a shelf.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BuildSlotView : MonoBehaviour
    {
        [Tooltip("The backing plate, which is also what takes the click.")]
        [SerializeField]
        private Image? _plate;

        [Tooltip("The picture of the building.")]
        [SerializeField]
        private Image? _art;

        [Tooltip("Its name.")]
        [SerializeField]
        private Text? _title;

        [Tooltip("What it costs.")]
        [SerializeField]
        private Text? _price;

        [Tooltip("The plate of the slot in hand.")]
        [SerializeField]
        private Color _heldPlate = new(0.78f, 0.69f, 0.38f, 0.9f);

        [Tooltip("The plate of a slot the colony can pay for.")]
        [SerializeField]
        private Color _readyPlate = new(0.09f, 0.1f, 0.1f, 0.82f);

        [Tooltip("The plate of a slot it cannot.")]
        [SerializeField]
        private Color _barredPlate = new(0.12f, 0.08f, 0.08f, 0.82f);

        [Tooltip("Text of the slot in hand.")]
        [SerializeField]
        private Color _heldInk = new(0.1f, 0.1f, 0.09f, 1f);

        [Tooltip("Text of a slot the colony can pay for.")]
        [SerializeField]
        private Color _readyInk = new(0.74f, 0.75f, 0.71f, 1f);

        [Tooltip("Text of a slot it cannot.")]
        [SerializeField]
        private Color _barredInk = new(0.52f, 0.42f, 0.4f, 1f);

        /// <summary>What answers a press on this slot.</summary>
        public Button? Button { get; private set; }

        private void Awake() => Button = GetComponent<Button>();

        /// <summary>
        /// Draws one slot.
        /// </summary>
        /// <param name="title">Its name, or empty for a slot with nothing in it.</param>
        /// <param name="price">What it costs.</param>
        /// <param name="art">The picture of it.</param>
        /// <param name="held">True when this is the one in the player's hand.</param>
        /// <param name="affordable">True when the colony can pay for it now.</param>
        public void Show(string title, string price, Sprite? art, bool held, bool affordable)
        {
            bool filled = !string.IsNullOrEmpty(title);
            gameObject.SetActive(filled);
            if (!filled)
            {
                return;
            }

            if (_title != null)
            {
                _title.text = title;
                _title.color = held ? _heldInk : affordable ? _readyInk : _barredInk;
            }

            if (_price != null)
            {
                // Kept on a dimmed slot on purpose: the price is the answer to why it is dimmed.
                _price.text = price;
                _price.color = held ? _heldInk : affordable ? _readyInk : _barredInk;
            }

            if (_plate != null)
            {
                _plate.color = held ? _heldPlate : affordable ? _readyPlate : _barredPlate;
            }

            if (_art == null)
            {
                return;
            }

            _art.sprite = art;
            _art.enabled = art != null;

            // The drawing of a building is taller than it is wide and the slots are not, so the
            // picture is fitted to the slot rather than squashed into it. Dimmed with the rest
            // of the slot, so an unaffordable building reads as one thing and not as a bright
            // picture over grey writing.
            _art.preserveAspect = true;
            _art.color = affordable ? Color.white : new Color(0.62f, 0.56f, 0.54f, 0.85f);
        }
    }
}
