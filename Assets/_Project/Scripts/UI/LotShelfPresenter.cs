#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Base;
using ZombieGame.Core;
using ZombieGame.Economy;

namespace ZombieGame.UI
{
    /// <summary>
    /// The panel down the side of the screen that says what can go on a lot.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. The build bar holds what may go anywhere; this holds what needs a lot,
    /// and it is opened by pressing the plus on one. The split is not tidiness: a bar that mixes
    /// the two has the player press a slot and only then discover that the ground was decided
    /// for them, which is the wrong way round for the half of the catalogue whose whole question
    /// is "what do I put on this square?".
    /// Reuses <see cref="BuildSlotView"/> rather than growing a second kind of slot. What a slot
    /// says, and whether it can be pressed, is <see cref="BuildBar"/>'s answer in both menus —
    /// so a price that reads one way on the bar cannot read another way here.
    /// It asks the placer which lot is open and never the other way about: the plot does not
    /// reach into the HUD, and the HUD does not place buildings.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LotShelfPresenter : MonoBehaviour
    {
        [Tooltip("Who holds the building that is in hand and knows which lot is open.")]
        [SerializeField]
        private BuildPlacer? _placer;

        [Tooltip("The panel, switched on and off as a whole.")]
        [SerializeField]
        private GameObject? _panel;

        [Tooltip("The line at the top of the panel, naming the lot.")]
        [SerializeField]
        private Text? _header;

        [Tooltip("The rows, in panel order.")]
        [SerializeField]
        private BuildSlotView[] _rows = System.Array.Empty<BuildSlotView>();

        private Stockpile? _stores;
        private int _titled;

        /// <summary>True while the panel is up.</summary>
        public bool IsOpen => _panel != null && _panel.activeSelf;

        /// <summary>How many rows the panel has. For tests.</summary>
        public int Count => _rows.Length;

        /// <summary>What the line at the top says. For tests.</summary>
        public string Header => _header == null ? string.Empty : _header.text;

        private void Awake()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                // Copied into a local before it is captured, or every row would pick whatever
                // the loop variable had grown to by the time anything was pressed.
                int row = i;
                _rows[i].GetComponent<Button>()?.onClick.AddListener(() => Pick(row));
            }

            _panel?.SetActive(false);
        }

        private void Start() => GameServices.TryGet(out _stores);

        private void OnDestroy()
        {
            foreach (BuildSlotView row in _rows)
            {
                row.GetComponent<Button>()?.onClick.RemoveAllListeners();
            }
        }

        /// <summary>
        /// Builds the building in row <paramref name="index"/> on the lot the panel is open for.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.5: picking is placing here, and only here. The square was chosen when
        /// the plus was pressed, so a second click on the same square would be a chance to miss
        /// it rather than a decision. The free-placement buildings keep the ghost and the click.
        /// A refusal — no money, or a lot too small for that footprint — leaves the building in
        /// hand and the panel up, so the line under the bar can say which of the two it was and
        /// the player can try a different row.
        /// </remarks>
        public void Pick(int index)
        {
            if (_placer == null || (uint)index >= (uint)_placer.OnALot.Length)
            {
                return;
            }

            _placer.BuildOnTheLot(_placer.OnALot[index], _placer.PickedLot);
        }

        private void Update()
        {
            if (_placer == null || _panel == null)
            {
                return;
            }

            bool open = _placer.PickedLot != 0 && !_placer.Barred;
            if (_panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }

            if (!open)
            {
                return;
            }

            if (_header != null && _titled != _placer.PickedLot)
            {
                _titled = _placer.PickedLot;
                _header.text = $"LOT {_placer.PickedLot}";
            }

            Draw();
        }

        /// <summary>Writes every row from the lot catalogue as it stands right now.</summary>
        /// <remarks>
        /// Every frame the panel is up, for the same reason the bar redraws: what a building
        /// costs does not change, but whether the colony can pay for it changes as the day is
        /// worked, and a price that only unbars itself when something else redraws the panel is
        /// a price the player stops believing.
        /// </remarks>
        private void Draw()
        {
            BuildingDefinition[] catalogue = _placer!.OnALot;
            for (int i = 0; i < _rows.Length; i++)
            {
                BuildingDefinition? what = i < catalogue.Length ? catalogue[i] : null;
                BuildOffer offer = BuildBar.Offer(what, _stores);

                _rows[i].Show(
                    offer.Title,
                    offer.Price,
                    offer.Art,
                    held: offer.Exists && ReferenceEquals(offer.What, _placer.Holding),
                    affordable: offer.Affordable);
            }
        }
    }
}
