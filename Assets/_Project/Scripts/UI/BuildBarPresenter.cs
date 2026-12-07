#nullable enable
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ZombieGame.Base;
using ZombieGame.Core;
using ZombieGame.Economy;

namespace ZombieGame.UI
{
    /// <summary>
    /// The hammer and the shelf of buildings it opens.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Building used to be six number keys and a line of help text, which is
    /// the same as not having a build menu: nothing on screen said that building was possible,
    /// so the only way to find it was to be told. A hammer at the edge of the screen is a thing
    /// to press, and what it opens is a row of pictures with prices on them.
    /// The bar asks the placer what the catalogue is and tells it what the player pressed. It
    /// never touches the plot: putting a building down is still the placer's click on the
    /// ground, which is why pressing a slot and placing a building stay two separate actions.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BuildBarPresenter : MonoBehaviour
    {
        [Tooltip("Who holds the building that is in hand.")]
        [SerializeField]
        private BuildPlacer? _placer;

        [Tooltip("The button with the hammer on it.")]
        [SerializeField]
        private Button? _hammer;

        [Tooltip("The plate behind the hammer, lit while the bar is open.")]
        [SerializeField]
        private Image? _hammerPlate;

        [Tooltip("The row of slots, switched on and off as a whole.")]
        [SerializeField]
        private GameObject? _bar;

        [Tooltip("The slots, in bar order.")]
        [SerializeField]
        private BuildSlotView[] _slots = System.Array.Empty<BuildSlotView>();

        [Tooltip("The plate of the hammer while the bar is open.")]
        [SerializeField]
        private Color _openPlate = new(0.78f, 0.69f, 0.38f, 0.9f);

        [Tooltip("The plate of the hammer while it is shut.")]
        [SerializeField]
        private Color _shutPlate = new(0.09f, 0.1f, 0.1f, 0.82f);

        private Stockpile? _stores;

        /// <summary>True while the shelf is up.</summary>
        public bool IsOpen => _bar != null && _bar.activeSelf;

        private void Awake()
        {
            _hammer?.onClick.AddListener(Toggle);

            for (int i = 0; i < _slots.Length; i++)
            {
                // The index is copied into a local before it is captured, or every slot would
                // pick whatever the loop variable had grown to by the time anything was pressed.
                int slot = i;
                _slots[i].GetComponent<Button>()?.onClick.AddListener(() => Pick(slot));
            }

            Show(false);
        }

        private void Start() => GameServices.TryGet(out _stores);

        private void OnDestroy()
        {
            _hammer?.onClick.RemoveAllListeners();
            foreach (BuildSlotView slot in _slots)
            {
                slot.GetComponent<Button>()?.onClick.RemoveAllListeners();
            }
        }

        /// <summary>Opens the shelf if it is shut, and shuts it if it is open.</summary>
        public void Toggle() => Show(!IsOpen);

        /// <summary>
        /// Puts the building in slot <paramref name="index"/> into the player's hand.
        /// </summary>
        /// <remarks>
        /// Pressing the slot that is already in hand empties the hand instead. Without that the
        /// only way to put a held building down again is the escape key, which is the same
        /// problem the number keys had.
        /// </remarks>
        public void Pick(int index)
        {
            // The bar holds only what may go anywhere. PROJECT.md 4.2.5: a building that
            // needs a lot is reached from the lot, never from here.
            if (_placer == null || (uint)index >= (uint)_placer.Anywhere.Length)
            {
                return;
            }

            BuildingDefinition? what = _placer.Anywhere[index];
            _placer.Hold(ReferenceEquals(what, _placer.Holding) ? null : what);
        }

        /// <summary>Shows or hides the shelf. Hiding it empties the player's hand.</summary>
        public void Show(bool open)
        {
            if (_bar != null)
            {
                _bar.SetActive(open);
            }

            if (_hammerPlate != null)
            {
                _hammerPlate.color = open ? _openPlate : _shutPlate;
            }

            if (_placer == null)
            {
                return;
            }

            // What draws the building lots on the ground reads this. The shelf is the only thing
            // that knows whether the player is in build mode, and the plot may not ask the HUD.
            _placer.Planning = open;

            if (!open)
            {
                // Leaving build mode cannot leave a ghost stuck to the cursor.
                _placer.Hold(null);
            }
        }

        private void Update()
        {
            Keyboard? keyboard = Keyboard.current;
            if (keyboard is not null && keyboard.bKey.wasPressedThisFrame)
            {
                Toggle();
            }

            if (_placer == null)
            {
                return;
            }

            // The number keys still reach the first six, so something picked that way has to
            // bring the shelf up with it rather than leaving the player holding a building the
            // HUD says nothing about.
            if (!IsOpen && _placer.Holding != null)
            {
                Show(true);
            }

            if (!IsOpen)
            {
                return;
            }

            Draw();
        }

        /// <summary>Writes every slot from the catalogue as it stands right now.</summary>
        /// <remarks>
        /// Every frame the bar is up, which is a dozen slots of string comparison and no
        /// allocation: what a slot costs does not change, but whether the colony can pay for it
        /// changes as a day is worked, and a price that goes from barred to ready only when
        /// something else happens to redraw it is a price the player does not trust.
        /// </remarks>
        private void Draw()
        {
            BuildingDefinition[] catalogue = _placer!.Anywhere;
            for (int i = 0; i < _slots.Length; i++)
            {
                BuildingDefinition? what = i < catalogue.Length ? catalogue[i] : null;
                BuildOffer offer = BuildBar.Offer(what, _stores);

                _slots[i].Show(
                    offer.Title,
                    offer.Price,
                    offer.Art,
                    held: offer.Exists && ReferenceEquals(offer.What, _placer.Holding),
                    affordable: offer.Affordable);
            }
        }
    }
}
