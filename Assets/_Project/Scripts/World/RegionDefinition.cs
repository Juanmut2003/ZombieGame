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

        [Tooltip("The middle of the region on the drawn map, in map units.")]
        [SerializeField]
        private Vector2 _frameCentre;

        [Tooltip("How much of the drawn map the region covers, in map units.")]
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
        /// Where the region sits on the drawn map: the middle of it and how much map it covers,
        /// both in map units.
        /// </summary>
        /// <remarks>
        /// The bounds of the region itself, taken from the map pack that drew it, not a frame
        /// chosen by hand around its places. Chosen by hand is how the view of "the Iberian
        /// Peninsula" came to be the coast around Barcelona with France along the top: nothing
        /// about a frame typed in beside a region looks wrong until somebody opens it.
        /// </remarks>
        public Vector2 FrameCentre => _frameCentre;

        /// <summary>How much of the drawn map the region covers, in map units.</summary>
        public Vector2 FrameSize => _frameSize;

        /// <summary>The region's own piece of the map, in map units.</summary>
        public Rect Bounds => new(_frameCentre - (_frameSize * 0.5f), _frameSize);

        /// <summary>
        /// How far the map has to be magnified for the whole region to fill
        /// <paramref name="viewport"/>.
        /// </summary>
        /// <remarks>
        /// Where the region's own view opens, and the closest it can be zoomed back out to. Not
        /// rounded to a whole number: a stepped zoom keeps every painted pixel square, and being
        /// able to lean in was wanted more than that. Never below one, because zooming out past
        /// the painting shows the empty space around it.
        /// </remarks>
        public float ZoomInto(Vector2 viewport)
        {
            if (_frameSize.x <= 0f || _frameSize.y <= 0f)
            {
                return 1f;
            }

            float fit = Mathf.Min(viewport.x / _frameSize.x, viewport.y / _frameSize.y);
            return Mathf.Max(1f, fit);
        }

        /// <summary>Whether a colony that can travel this far may go here at all.</summary>
        public bool OpenAt(int range) => range >= _opensAtRange;
    }
}
