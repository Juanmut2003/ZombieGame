#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Physics;

namespace ZombieGame.Base
{
    /// <summary>
    /// What is solid on the plot, as the horde sees it, and how to get round it.
    /// </summary>
    /// <remarks>
    /// A zone bakes this out of its wall tilemap when it loads and never touches it again. A base
    /// cannot: the plot is the one thing the player spends all day changing, and a fence put up
    /// this afternoon has to stop the wave tonight. So it is laid out again whenever the plot has
    /// changed, and never otherwise — a horde of several hundred asks this grid thousands of
    /// times a step, so the answer has to be a flat array of bools rather than a walk over a
    /// list of buildings.
    /// Before this existed the base had no wall map at all and the wave walked straight through
    /// the barracks, which is why ringing a plot with anything was pointless.
    /// A room keeps its doorway open. The cells of a building are solid except the one the door
    /// is cut from, so something hunting a survivor at work can still come in after them the way
    /// the survivor went in — <see cref="BuildingWalls.DoorCell"/> is the same door the colony
    /// walks through. A fence has no door, which is the whole of what makes it a fence.
    /// Rubble is not solid. A fence the wave has chewed through is a gap in the ring, and it
    /// stays a gap until somebody pays to mend it.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class SiteWalls : MonoBehaviour
    {
        [Tooltip("The plot whose buildings are the walls.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        private WallGrid? _grid;
        private GridFlowField? _routes;
        private int _knownBuildings = -1;
        private int _knownRubble = -1;

        /// <summary>What is solid on the plot.</summary>
        public IWallMap Map => _grid ?? (IWallMap)OpenGround.Instance;

        /// <summary>How to get about the plot, once somebody points it at a goal.</summary>
        public IFlowField Routes => _routes ?? (IFlowField)NoFlow.Instance;

        /// <remarks>
        /// In Start rather than Awake, because the plot is built in the site view's own Awake
        /// and Unity promises nothing about which of two objects gets its Awake first. Everything
        /// that reads the wall map looks it up as it goes — the horde asks the locator every
        /// physics step — so a map registered one frame later is a map registered in time.
        /// </remarks>
        private void Start()
        {
            if (_siteView == null)
            {
                Debug.LogWarning("[Walls] no plot given; the wave walks through everything.");
                return;
            }

            BuildSite site = _siteView.Site;
            _grid = new WallGrid(site.Origin, site.Width, site.Height);
            _routes = new GridFlowField(site.Origin, site.Width, site.Height);
            Lay();

            // Replace rather than Register: coming home from a raid builds the plot again, and
            // would otherwise find the last visit's grid still registered.
            GameServices.Replace<IWallMap>(_grid);
            GameServices.Replace<IFlowField>(_routes);
        }

        private void OnDestroy()
        {
            if (GameServices.TryGet(out IWallMap? walls) && ReferenceEquals(walls, _grid))
            {
                GameServices.Unregister<IWallMap>();
            }

            if (GameServices.TryGet(out IFlowField? routes) && ReferenceEquals(routes, _routes))
            {
                GameServices.Unregister<IFlowField>();
            }
        }

        private void Update()
        {
            if (_siteView == null || _grid is null)
            {
                return;
            }

            // Counted rather than listened for. A building goes up, comes down, is improved or
            // is chewed to rubble through four different paths, and a message from each of them
            // is four chances to miss one and leave the wave walking through a wall that is
            // still standing. Two integers a frame is cheaper than being wrong.
            int standing = 0;
            int rubble = 0;
            foreach (PlacedBuilding building in _siteView.Site.Buildings)
            {
                standing++;
                if (building.IsRubble)
                {
                    rubble++;
                }
            }

            if (standing == _knownBuildings && rubble == _knownRubble)
            {
                return;
            }

            Lay();
        }

        /// <summary>Lays the grid out again from what is standing right now.</summary>
        public void Lay()
        {
            if (_siteView == null || _grid is null)
            {
                return;
            }

            BuildSite site = _siteView.Site;
            for (int row = 0; row < site.Height; row++)
            {
                for (int column = 0; column < site.Width; column++)
                {
                    _grid.SetSolid(column, row, false);
                }
            }

            int standing = 0;
            int rubble = 0;
            foreach (PlacedBuilding building in site.Buildings)
            {
                standing++;
                if (building.IsRubble)
                {
                    rubble++;
                    continue;
                }

                Fill(_grid, building);
            }

            _knownBuildings = standing;
            _knownRubble = rubble;
            _routes?.ReadWalls(_grid);
        }

        /// <summary>
        /// Marks the ground one standing building covers, leaving a room's doorway open.
        /// </summary>
        /// <remarks>
        /// Static and handed its grid, so the rule about which cells a building blocks can be
        /// read off in a test without a scene, a plot or a service locator.
        /// </remarks>
        public static void Fill(WallGrid grid, PlacedBuilding building)
        {
            for (int row = 0; row < building.Footprint.Height; row++)
            {
                for (int column = 0; column < building.Footprint.Width; column++)
                {
                    grid.SetSolid(building.Cell.x + column, building.Cell.y + row);
                }
            }

            if (!building.HasDoor)
            {
                return;
            }

            // The doorway, which is a cell of the front row rather than a quarter of one: this
            // grid is asked per cell, and a door a quarter of a cell wide would round to a wall.
            grid.SetSolid(
                building.Cell.x + BuildingWalls.DoorCell(building.Footprint),
                building.Cell.y,
                false);
        }
    }
}
