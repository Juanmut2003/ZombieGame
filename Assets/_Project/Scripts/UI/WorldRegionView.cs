#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.World;

namespace ZombieGame.UI
{
    /// <summary>
    /// One region on the map of Europe: its name over the land, and the wash of light that
    /// picks that land out from the rest of the continent.
    /// </summary>
    /// <remarks>
    /// The overlay is part of the map art: a faint fill over exactly the land that belongs to
    /// the region and a hard line around its coast. Drawing the same shape with a mesh would
    /// mean tracing every fjord in code and getting it slightly wrong forever.
    /// Like the pins, this is a view and nothing more. It is handed the region that is lit and
    /// whether names are being shown at all, and decides only what that means for itself.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class WorldRegionView : MonoBehaviour
    {
        [Tooltip("The overlay drawn over this region's land.")]
        [SerializeField]
        private Image? _glow;

        [Tooltip("The region's name, over the middle of it.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("The name is the button.")]
        [SerializeField]
        private Button? _button;

        [Tooltip("The part of Europe this stands for.")]
        [SerializeField]
        private RegionDefinition? _region;

        /// <summary>The part of Europe this stands for.</summary>
        public RegionDefinition? Region => _region;

        /// <summary>The name is the button.</summary>
        public Button? Button => _button;

        /// <summary>True while the wash is being drawn.</summary>
        public bool Lit => _glow != null && _glow.enabled;

        /// <summary>True while the region's name is on screen.</summary>
        public bool Named => _label != null && _label.enabled;

        /// <summary>Writes the name of the region this view is already hung on.</summary>
        public void Show()
        {
            if (_label != null && _region != null)
            {
                _label.text = _region.DisplayName.ToUpperInvariant();
            }
        }

        /// <summary>
        /// Draws the region.
        /// </summary>
        /// <param name="lit">The region whose land is washed with light, or null for none.</param>
        /// <param name="naming">
        /// Whether region names are being shown at all. They are on the map of Europe, where
        /// picking a region is the whole job, and off inside a region, where the names that
        /// matter belong to the places.
        /// </param>
        /// <param name="open">
        /// Whether the colony can get this far yet. A closed region is drawn faint rather than
        /// hidden: the point of a map is to see what is still out of reach.
        /// </param>
        /// <param name="dim">The colour of somewhere out of reach.</param>
        public void Draw(RegionDefinition? lit, bool naming, bool open, Color dim)
        {
            if (_glow != null)
            {
                _glow.enabled = _region != null && _region == lit;
            }

            if (_label != null)
            {
                _label.enabled = naming;
                _label.color = _region == null ? dim : open ? _region.Tint : dim;
            }

            if (_button != null)
            {
                _button.interactable = naming;
            }
        }
    }
}
