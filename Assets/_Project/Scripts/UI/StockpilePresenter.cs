#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core;
using ZombieGame.Economy;

namespace ZombieGame.UI
{
    /// <summary>
    /// What the colony has in its stores, in the corner of the screen.
    /// </summary>
    /// <remarks>
    /// Numbers that have to be on screen before a price means anything. A building that costs
    /// forty-five materials is only a decision if the player can see they have a hundred and
    /// twenty, and a refusal they cannot explain is just a button that does not work.
    /// One line per store, held in an array indexed by <see cref="ResourceKind"/> rather than in
    /// a named field each. The named version had four fields and a switch that sent everything
    /// it did not recognise to the fuel line, so the day medicine was added the fuel line started
    /// showing the medicine count — a store added to the game quietly corrupted a store that was
    /// already in it. An array cannot do that: a store with no line is simply not drawn.
    /// Redrawn when the stores change rather than every frame: nothing here moves on its own.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StockpilePresenter : MonoBehaviour
    {
        [Tooltip("One line per store, in the order of the stores. Short lists simply show fewer.")]
        [SerializeField]
        private Text?[] _lines = System.Array.Empty<Text?>();

        private Stockpile? _stores;

        private void Start()
        {
            if (!GameServices.TryGet(out _stores) || _stores is null)
            {
                Debug.LogWarning("[Stores] no stockpile to report on.");
                return;
            }

            _stores.Changed += OnChanged;
            ShowAll();
        }

        private void OnDestroy()
        {
            if (_stores is not null)
            {
                _stores.Changed -= OnChanged;
            }
        }

        /// <summary>Puts every line up again. Public for tests.</summary>
        public void ShowAll()
        {
            if (_stores is null)
            {
                return;
            }

            for (int kind = 0; kind < Stockpile.Kinds; kind++)
            {
                OnChanged((ResourceKind)kind, _stores.AmountOf((ResourceKind)kind));
            }
        }

        private void OnChanged(ResourceKind kind, int amount)
        {
            int index = (int)kind;
            if ((uint)index >= (uint)_lines.Length)
            {
                return;
            }

            Text? line = _lines[index];
            if (line != null)
            {
                line.text = $"{ResourceNames.Long(kind)}  {amount}";
            }
        }
    }
}
