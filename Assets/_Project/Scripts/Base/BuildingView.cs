#nullable enable
using UnityEngine;
using ZombieGame.Core.Rendering;

namespace ZombieGame.Base
{
    /// <summary>
    /// The visible body of one building, and the number that ties it to the plot.
    /// </summary>
    /// <remarks>
    /// The plot is a grid of numbers and knows nothing about scenes; this is how the scene finds
    /// its way back. Searching the hierarchy for a name would work until somebody renamed one,
    /// and a building that cannot be found is a building that cannot be torn down.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BuildingView : MonoBehaviour
    {
        /// <summary>What the child carrying the drawing is called.</summary>
        public const string BodyName = "Body";

        /// <summary>What a structure the wave has been through looks like: flat, grey, gone.</summary>
        private static readonly Color Rubble = new(0.36f, 0.34f, 0.31f, 0.7f);

        /// <summary>What a structure down to its last hit point looks like.</summary>
        private static readonly Color Chewed = new(0.62f, 0.4f, 0.34f, 1f);

        [Tooltip("The sprite to draw. Defaults to the one on the Body child.")]
        [SerializeField]
        private SpriteRenderer? _renderer;

        [Tooltip(
            "How much of a structure has to be chewed away before the damaged drawing is used, "
            + "where one is whole and zero is rubble.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _hurtBelow = 0.6f;

        private readonly BoxCollider2D?[] _walls = new BoxCollider2D?[BuildingWalls.Count];

        /// <summary>Its number on the plot.</summary>
        public int Id { get; private set; }

        /// <summary>How much ground it stands on, in cells.</summary>
        public BuildingFootprint Footprint { get; private set; }

        private void Awake() => FindTheRenderer();

        private void FindTheRenderer()
        {
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        /// <summary>Draws a building as it now stands.</summary>
        public void Show(PlacedBuilding building, BuildSite site)
        {
            Id = building.Id;

            Vector2 centre = site.CentreOf(building.Cell, building.Footprint);
            transform.position = new Vector3(centre.x, centre.y, 0f);

            // The cells it stands on are the cells nobody walks through — not the drawing, which
            // may be a storey taller than its ground. Set here rather than once at placement, so
            // that turning a shed round and improving it into a bigger one both move the wall
            // with the building instead of leaving it where the first version stood.
            // Before the drawing, and never behind the same guard: a building with no sprite yet
            // is still a building, and one that can be walked through is worse than an invisible
            // one.
            Occupy(building);
            Name(building);

            FindTheRenderer();
            if (_renderer == null)
            {
                return;
            }

            BuildingLevel? rung = building.Rung;
            if (rung is not null)
            {
                _renderer.sprite = rung.Sprite;
            }

            LineItUp();

            // In the building band, under every figure: these are rooms with the roof cut away,
            // and somebody who has walked in through the door has to be visible inside. Still
            // sorted by the bottom edge within that band, so a shed in front of a barn overlaps
            // it the right way round.
            _renderer.sortingOrder =
                SortingBands.ForStructure(centre.y - (building.Footprint.Height * 0.5f));

            Wear(building);
        }

        /// <summary>
        /// Puts the drawing over the ground the building stands on.
        /// </summary>
        /// <remarks>
        /// Building sprites pivot at the bottom of the drawing, the way a character pivots at
        /// its feet, while everything else about a building — its walls, its door, the posts
        /// inside it — is measured out from the middle of its footprint. Drawn straight onto
        /// the middle, a farm appeared half its own height up the plot with its walls standing
        /// in open ground below it, which is exactly how it looked.
        /// Taken from the sprite rather than from the footprint, so it stays right whatever the
        /// pivot of the next sprite anybody draws turns out to be.
        /// </remarks>
        private void LineItUp()
        {
            if (_renderer == null || _renderer.sprite == null)
            {
                return;
            }

            if (_renderer.transform == transform)
            {
                // Nothing to move: an older scene with the renderer on the building itself.
                return;
            }

            _renderer.transform.localPosition = -_renderer.sprite.bounds.center;
        }

        /// <summary>
        /// Makes the ground the building stands on solid, exactly as wide as its footprint.
        /// </summary>
        /// <remarks>
        /// A box and not the sprite, because the sprite is a picture of a building seen from
        /// above and in front at once: a barracks two cells deep is drawn three cells tall so
        /// that its roof reads, and a wall cut from the drawing would stop somebody a cell
        /// before the wall is. The cells are the truth — they are what the plot refuses to build
        /// on, and now also what nobody walks through.
        /// </remarks>
        private void Occupy(PlacedBuilding building)
        {
            BuildingFootprint footprint = building.Footprint;
            Footprint = footprint;

            // Rubble stops nobody. The wave is through it, and the colony walks over what is
            // left on its way to the gap — a fence that still blocked the plot after it had
            // fallen would hand the player a wall they could neither use nor get rid of.
            bool stands = !building.IsRubble && building.Shape != BuildingShape.Gate;

            for (int i = 0; i < _walls.Length; i++)
            {
                WallSegment wall = building.HasDoor
                    ? BuildingWalls.Segment(footprint, i)
                    : Slab(footprint, i);

                if (_walls[i] == null)
                {
                    // Several boxes on the one object rather than a child each: nothing has to be
                    // created or destroyed when a building is turned round, and a room cannot end
                    // up with last version's walls still standing inside it.
                    _walls[i] = gameObject.AddComponent<BoxCollider2D>();
                }

                BoxCollider2D box = _walls[i]!;

                // A stretch with nothing in it — the front wall of a one-wide shed, which is all
                // doorway — is switched off rather than left as a box of size zero.
                box.enabled = wall.Exists && stands;
                if (!wall.Exists)
                {
                    continue;
                }

                box.offset = wall.Offset;
                box.size = wall.Size;
            }
        }

        /// <summary>
        /// A structure with no way through it: one box over the whole footprint.
        /// </summary>
        /// <remarks>
        /// A fence is not a room. Drawn as one it would have a doorway cut out of the middle of
        /// every single cell, and a plot ringed with fences would be a plot ringed with holes.
        /// The first stretch is the slab and the other four are nothing, so that the boxes a
        /// building already carries are reused and a fence improved into a metal one does not
        /// leave the wooden one's wall standing inside it.
        /// </remarks>
        private static WallSegment Slab(BuildingFootprint footprint, int index) =>
            index == 0
                ? new WallSegment(Vector2.zero, new Vector2(footprint.Width, footprint.Height))
                : new WallSegment(Vector2.zero, Vector2.zero);

        /// <summary>
        /// Shows what the wave has taken out of it: darker as it is chewed, grey once it is
        /// through.
        /// </summary>
        /// <remarks>
        /// A drawing where there is one, and a tint where there is not. Every structure in the
        /// game would otherwise need a damaged version of itself drawn before any of this could
        /// be seen at all, so the tint stays as the answer for anything nobody has painted
        /// twice — it is a stand-in for cracks and a hole, and it is deliberately obvious: a
        /// player deciding whether to spend the morning mending has to be able to read the ring
        /// from across the plot.
        /// A drawing is left its own colour. Tinting a splintered tower on top of the
        /// splintering would say the same thing twice and make the better art look worse.
        /// </remarks>
        private void Wear(PlacedBuilding building)
        {
            if (_renderer == null)
            {
                return;
            }

            Sprite? worn = Worn(building, _hurtBelow);
            if (worn != null)
            {
                _renderer.sprite = worn;
                _renderer.color = Color.white;

                // Again, because a damaged drawing need not be the size of the whole one: a
                // fallen tower is wider and shorter than a standing one.
                LineItUp();
                return;
            }

            if (building.IsRubble)
            {
                _renderer.color = Rubble;
                return;
            }

            _renderer.color = Color.Lerp(Chewed, Color.white, building.Standing);
        }

        /// <summary>
        /// The drawing for how much of this is left, or null when nobody has painted one.
        /// </summary>
        /// <remarks>
        /// Static and handed its threshold, so which drawing belongs to which amount of damage
        /// can be read off in a test without a scene, a renderer or a plot.
        /// </remarks>
        public static Sprite? Worn(PlacedBuilding building, float hurtBelow)
        {
            BuildingLevel? rung = building.Rung;
            if (rung is null || !building.TakesDamage)
            {
                return null;
            }

            if (building.IsRubble)
            {
                return rung.WreckedSprite;
            }

            return building.Standing <= hurtBelow ? rung.HurtSprite : null;
        }

        private void Name(PlacedBuilding building)
        {
            name = building.Definition == null
                ? $"Building {building.Id}"
                : $"{building.Definition.DisplayName} {building.Id} (L{building.Level})";
        }
    }
}
