#nullable enable
using UnityEngine;

namespace ZombieGame.World
{
    /// <summary>
    /// One place on the map the colony can drive to, PROJECT.md §7.
    /// </summary>
    /// <remarks>
    /// A node is a pin and a promise: where it is, how far it is, and which zone opens when the
    /// squad arrives. The zone is a scene name rather than a reference, because a node must be
    /// listable on a map that has not loaded any zone, and because two nodes may share a
    /// handcrafted template and differ only in what they are called.
    /// A node with no scene is a place that can be looked at and not yet visited. It says so on
    /// the map instead of sending the squad into an empty load.
    /// </remarks>
    [CreateAssetMenu(fileName = "Node", menuName = "ZombieGame/Map Node", order = 51)]
    public sealed class NodeDefinition : ScriptableObject
    {
        [Tooltip("What the map calls it.")]
        [SerializeField]
        private string _displayName = "Node";

        [Tooltip("What kind of place it is.")]
        [SerializeField]
        private NodeKind _kind = NodeKind.Town;

        [Tooltip("Which part of Europe it is in.")]
        [SerializeField]
        private RegionDefinition? _region;

        [Tooltip("Where it is, in degrees east.")]
        [SerializeField]
        [Range(-30f, 60f)]
        private float _longitude;

        [Tooltip("Where it is, in degrees north.")]
        [SerializeField]
        [Range(30f, 75f)]
        private float _latitude = 50f;

        [Tooltip("Road distance from the colony in km. Worked out by the map rebuild.")]
        [SerializeField]
        [Min(0)]
        private int _range;

        [Tooltip("One line about what is there.")]
        [SerializeField]
        [TextArea(1, 3)]
        private string _blurb = string.Empty;

        [Tooltip("The scene that opens on arrival. Empty means there is nothing to play yet.")]
        [SerializeField]
        private string _zoneScene = string.Empty;

        /// <summary>The name of the asset, which is what a save stores.</summary>
        public string Id => name;

        /// <summary>What the map calls it.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;

        /// <summary>What kind of place it is.</summary>
        public NodeKind Kind => _kind;

        /// <summary>Which part of Europe it is in.</summary>
        public RegionDefinition? Region => _region;

        /// <summary>Where it is, in degrees east.</summary>
        public float Longitude => _longitude;

        /// <summary>Where it is, in degrees north.</summary>
        public float Latitude => _latitude;

        /// <summary>How far it is from the colony by road, in km.</summary>
        public int Range => _range;

        /// <summary>One line about what is there.</summary>
        public string Blurb => _blurb;

        /// <summary>The scene that opens on arrival.</summary>
        public string ZoneScene => _zoneScene;

        /// <summary>True when there is a zone to walk about in.</summary>
        public bool CanBeVisited => !string.IsNullOrWhiteSpace(_zoneScene);

        /// <summary>True when this is the colony's own site.</summary>
        public bool IsHome => _kind == NodeKind.Home;
    }
}
