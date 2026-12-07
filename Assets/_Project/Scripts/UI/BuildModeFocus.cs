#nullable enable
using UnityEngine;
using ZombieGame.Base;

namespace ZombieGame.UI
{
    /// <summary>
    /// Takes the colony's own readouts off the screen while the player is building.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Building is a mode: the stores, the roster, the day's report, the two
    /// buttons, the task card and the map are all about <i>running</i> the colony, and while the
    /// player is deciding where a wall goes they are not running anything. A number that cannot
    /// be acted on is a number in the way.
    /// An explicit list rather than a parent to switch off, because the things that stay — the
    /// hammer, the bar, the lot panel, the line under it — are mixed in among the things that go,
    /// and re-parenting a working HUD to sort them is a scene edit where this is three lines.
    /// The scene builder fills the list, so what is hidden is decided in one readable place.
    /// Nothing here knows what the objects are: it switches what it is handed, which is what
    /// keeps a UI component out of the business of running a colony.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BuildModeFocus : MonoBehaviour
    {
        [Tooltip("Who knows whether the player is in build mode.")]
        [SerializeField]
        private BuildPlacer? _placer;

        [Tooltip("What goes away while the hammer is down.")]
        [SerializeField]
        private GameObject[] _colonyParts = System.Array.Empty<GameObject>();

        /// <summary>True while the colony's readouts are hidden.</summary>
        public bool IsFocused { get; private set; }

        /// <summary>How many things are being switched. For tests.</summary>
        public int Count => _colonyParts.Length;

        private void Update()
        {
            if (_placer == null)
            {
                return;
            }

            // Not hidden through a night. The night switches the whole daytime HUD off anyway,
            // so this would only be fighting it — and whatever it did would be undone the
            // moment morning puts the layer back.
            Switch(_placer.Planning && !_placer.Barred);
        }

        private void OnDisable() => Switch(false);

        /// <summary>Hides or shows the colony's readouts.</summary>
        private void Switch(bool building)
        {
            if (IsFocused == building)
            {
                return;
            }

            IsFocused = building;
            foreach (GameObject part in _colonyParts)
            {
                if (part != null)
                {
                    part.SetActive(!building);
                }
            }
        }
    }
}
