#nullable enable
using UnityEngine;

namespace ZombieGame.World
{
    /// <summary>
    /// A part of Europe the colony can reach, PROJECT.md §7.
    /// </summary>
    /// <remarks>
    /// Regions are what makes the map open up over a run rather than all at once: each one is
    /// shut until the colony can get there at all. What gates it is kept as a plain distance
    /// for now — the faction access and story beats §7 also names need systems that do not
    /// exist yet, and a gate that silently always passes is worse than one that is not there.
    /// </remarks>
    [CreateAssetMenu(fileName = "Region", menuName = "ZombieGame/Region", order = 50)]
    public sealed class RegionDefinition : ScriptableObject
    {
        [Tooltip("What the map calls it.")]
        [SerializeField]
        private string _displayName = "Region";

        [Tooltip("What this part of Europe has become, in two or three words.")]
        [SerializeField]
        private string _character = string.Empty;

        [Tooltip("How bad it is out there, one to five.")]
        [SerializeField]
        [Range(1, 5)]
        private int _danger = 1;

        [Tooltip("One line about what is out there.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _blurb = string.Empty;

        [Tooltip("How far from home the colony must be able to travel before this opens, in km.")]
        [SerializeField]
        [Min(0)]
        private int _opensAtRange;

        [Tooltip("The colour the map tints this region's nodes.")]
        [SerializeField]
        private Color _tint = Color.white;

        [Tooltip("Where the region's name sits on the map of Europe, in map units.")]
        [SerializeField]
        private Vector2 _marker;

        [Tooltip("The middle of the piece of map the region's own view shows, in map units.")]
        [SerializeField]
        private Vector2 _frameCentre;

        [Tooltip("How much map the region's own view shows, in map units.")]
        [SerializeField]
        private Vector2 _frameSize = new(80f, 60f);

        /// <summary>The name of the asset, which is what a save stores.</summary>
        public string Id => name;

        /// <summary>What the map calls it.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;

        /// <summary>What this part of Europe has become, in two or three words.</summary>
        public string Character => _character;

        /// <summary>
        /// How bad it is out there, one to five.
        /// </summary>
        /// <remarks>
        /// A label, not a multiplier. Nothing reads it to scale a wave yet; it is on the map so
        /// the player can tell a quiet corner from a military zone before driving into one.
        /// </remarks>
        public int Danger => _danger;

        /// <summary>One line about what is out there.</summary>
        public string Blurb => _blurb;

        /// <summary>How far the colony must be able to travel before this opens, in km.</summary>
        public int OpensAtRange => _opensAtRange;

        /// <summary>The colour the map tints this region's nodes.</summary>
        public Color Tint => _tint;

        /// <summary>Where the region's name sits on the map of Europe, in map units.</summary>
        public Vector2 Marker => _marker;

        /// <summary>
        /// The piece of map the region's own view shows: where its middle is and how much of
        /// the continent fits in it, both in map units.
        /// </summary>
        /// <remarks>
        /// Framed around the places in the region rather than around the region's coastline. A
        /// view of the whole of Eastern Europe is mostly empty steppe with two pins in a corner
        /// of it; what the player came to look at is the pins.
        /// </remarks>
        public Vector2 FrameCentre => _frameCentre;

        /// <summary>How much map the region's own view shows, in map units.</summary>
        public Vector2 FrameSize => _frameSize;

        /// <summary>
        /// How far the region's view magnifies the map to fill <paramref name="viewport"/>.
        /// </summary>
        /// <remarks>
        /// Whole numbers only, and never below one. The map is painted pixel art: magnified two
        /// and a half times, every pixel in it becomes two pixels in one place and three in the
        /// next, and the coastline grows a stagger that was never drawn.
        /// </remarks>
        public int ZoomInto(Vector2 viewport)
        {
            if (_frameSize.x <= 0f || _frameSize.y <= 0f)
            {
                return 1;
            }

            float fit = Mathf.Min(viewport.x / _frameSize.x, viewport.y / _frameSize.y);
            return Mathf.Max(1, Mathf.FloorToInt(fit));
        }

        /// <summary>Whether a colony that can travel this far may go here at all.</summary>
        public bool OpenAt(int range) => range >= _opensAtRange;
    }
}
