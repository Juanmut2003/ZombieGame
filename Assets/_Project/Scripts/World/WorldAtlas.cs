#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame.World
{
    /// <summary>
    /// The map itself: the regions of Europe and every place on them.
    /// </summary>
    /// <remarks>
    /// One asset to hand the map scene, for the same reason the wardrobe is one asset: a map
    /// wired pin by pin in the inspector is a map that quietly misses the newest town.
    /// </remarks>
    [CreateAssetMenu(fileName = "WorldAtlas", menuName = "ZombieGame/World Atlas", order = 53)]
    public sealed class WorldAtlas : ScriptableObject
    {
        [Tooltip("What the road costs.")]
        [SerializeField]
        private TravelRules? _rules;

        [Tooltip("How a place in Europe becomes a point on the drawn map.")]
        [SerializeField]
        private MapProjection? _projection;

        [Tooltip("Every part of Europe, in the order they open.")]
        [SerializeField]
        private RegionDefinition[] _regions = Array.Empty<RegionDefinition>();

        [Tooltip("Every place on the map, home included.")]
        [SerializeField]
        private NodeDefinition[] _nodes = Array.Empty<NodeDefinition>();

        /// <summary>What the road costs.</summary>
        public TravelRules? Rules => _rules;

        /// <summary>How a place in Europe becomes a point on the drawn map.</summary>
        public MapProjection? Projection => _projection;

        /// <summary>
        /// Where a node's pin hangs on the drawn map, measured from the middle.
        /// </summary>
        /// <remarks>
        /// The middle of the map for a node with nowhere to be, which is as visible a fault as
        /// a missing projection can produce: one pin sitting on the Alps with no name beside it
        /// is noticed, a pin quietly not drawn is not.
        /// </remarks>
        public Vector2 PointFor(NodeDefinition? node) =>
            node == null || _projection == null
                ? Vector2.zero
                : _projection.PointFor(node.Longitude, node.Latitude);

        /// <summary>Every part of Europe.</summary>
        public IReadOnlyList<RegionDefinition> Regions => _regions;

        /// <summary>Every place on the map.</summary>
        public IReadOnlyList<NodeDefinition> Nodes => _nodes;

        /// <summary>True when there is no map to show.</summary>
        public bool IsEmpty => _rules == null || _nodes.Length == 0;

        /// <summary>The colony's own site, or null when the map has no home on it.</summary>
        public NodeDefinition? Home
        {
            get
            {
                foreach (NodeDefinition node in _nodes)
                {
                    if (node != null && node.IsHome)
                    {
                        return node;
                    }
                }

                return null;
            }
        }

        /// <summary>The node of that id, or null when nothing on the map is called that.</summary>
        public NodeDefinition? Find(string? id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (NodeDefinition node in _nodes)
            {
                if (node != null && string.Equals(node.Id, id, StringComparison.Ordinal))
                {
                    return node;
                }
            }

            return null;
        }

        /// <summary>
        /// The first place worth driving to: the nearest node that is not home and can be
        /// played, so the map opens on something rather than on nothing.
        /// </summary>
        public NodeDefinition? Nearest()
        {
            NodeDefinition? best = null;
            foreach (NodeDefinition node in _nodes)
            {
                if (node == null || node.IsHome || !node.CanBeVisited)
                {
                    continue;
                }

                if (best == null || node.Range < best.Range)
                {
                    best = node;
                }
            }

            return best;
        }

        /// <summary>
        /// The nearest place in one region that is worth opening a panel on.
        /// </summary>
        /// <remarks>
        /// Somewhere playable if the region has one, and otherwise simply the nearest place in
        /// it: most of the map has no zone behind it yet, and a region view that opened on
        /// nothing would look broken rather than unfinished.
        /// </remarks>
        public NodeDefinition? NearestIn(RegionDefinition? region)
        {
            NodeDefinition? best = null;
            NodeDefinition? playable = null;

            foreach (NodeDefinition node in _nodes)
            {
                if (node == null || node.IsHome || node.Region != region)
                {
                    continue;
                }

                if (best == null || node.Range < best.Range)
                {
                    best = node;
                }

                if (node.CanBeVisited && (playable == null || node.Range < playable.Range))
                {
                    playable = node;
                }
            }

            return playable ?? best;
        }

        /// <summary>Whether a region has opened for a colony that can travel this far.</summary>
        public bool Reached(NodeDefinition? node, int range)
        {
            if (node == null)
            {
                return false;
            }

            // A node with no region is always on the map: the colony's own site has none, and
            // a place that has not been filed anywhere should still be visible rather than
            // disappear because somebody forgot to set a field.
            return node.Region == null || node.Region.OpenAt(range);
        }
    }
}
