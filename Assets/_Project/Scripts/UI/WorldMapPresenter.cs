#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.World;

namespace ZombieGame.UI
{
    /// <summary>
    /// The map, in two steps: which part of Europe, and then which place in it.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §7. Europe is drawn at a few hundred pixels across, which is about fifteen km
    /// to the pixel — every town the colony can actually reach lands on the same handful of
    /// pixels, and their names pile into one smear. So the continent is for choosing a region
    /// and nothing else, and the places live one step in: the same painted map, framed on that
    /// region's own bounds so the whole of it fills the window, with only its own pins on it.
    /// From there the map can be leaned into and dragged about, which is what
    /// <see cref="ZoomBy"/> and <see cref="DragBy"/> are for; <see cref="MapPanZoom"/> on the
    /// window turns a wheel and a held button into those two calls.
    /// The presenter owns no rules: what a trip costs and whether it can be made comes from
    /// <see cref="WorldDeparture"/>, so the price on the panel and the fuel actually taken out
    /// of the yard are the same number worked out once.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class WorldMapPresenter : MonoBehaviour
    {
        [Tooltip("The map and what the road costs.")]
        [SerializeField]
        private WorldAtlas? _atlas;

        [Tooltip("What spends the day and the fuel.")]
        [SerializeField]
        private WorldDeparture? _departure;

        [Tooltip("The painted map. Moved and magnified to frame a region.")]
        [SerializeField]
        private RectTransform? _picture;

        [Tooltip("The window the map is seen through.")]
        [SerializeField]
        private RectTransform? _viewport;

        [Tooltip("Every pin, built with the scene.")]
        [SerializeField]
        private WorldNodeView[] _pins = Array.Empty<WorldNodeView>();

        [Tooltip("One name and overlay per region, built with the scene.")]
        [SerializeField]
        private WorldRegionView[] _regions = Array.Empty<WorldRegionView>();

        [Tooltip("The name of whatever is picked.")]
        [SerializeField]
        private Text? _name;

        [Tooltip("What kind of place it is and how far, or what the region is like.")]
        [SerializeField]
        private Text? _detail;

        [Tooltip("Which part of Europe it is, and how bad that part is.")]
        [SerializeField]
        private Text? _region;

        [Tooltip("One line about what is there.")]
        [SerializeField]
        private Text? _blurb;

        [Tooltip("What the trip costs, or why it cannot be made.")]
        [SerializeField]
        private Text? _cost;

        [Tooltip("What is in the yard.")]
        [SerializeField]
        private Text? _fuel;

        [Tooltip("Who is coming along, and what the yard packs for them.")]
        [SerializeField]
        private Text? _companion;

        [Tooltip("Steps through the colony's people and back to nobody.")]
        [SerializeField]
        private Button? _takeAlong;

        [Tooltip("Sends the squad.")]
        [SerializeField]
        private Button? _go;

        [Tooltip("Opens the chosen region out.")]
        [SerializeField]
        private Button? _enter;

        [Tooltip("Back out: to Europe from a region, to the colony from Europe.")]
        [SerializeField]
        private Button? _back;

        [Tooltip("What the back button says, which depends on where it leads.")]
        [SerializeField]
        private Text? _backLabel;

        [SerializeField]
        private Color _ink = new(0.84f, 0.85f, 0.83f, 1f);

        [SerializeField]
        private Color _dim = new(0.38f, 0.40f, 0.38f, 1f);

        [SerializeField]
        private Color _chosen = new(0.70f, 0.86f, 0.55f, 1f);

        [Tooltip("The closest the map can be leaned into, as a multiple of the painting.")]
        [SerializeField]
        [Min(1f)]
        private float _mostZoom = 8f;

        [Tooltip("How much one notch of the wheel changes the magnification.")]
        [SerializeField]
        [Min(1.01f)]
        private float _perNotch = 1.25f;

        [Tooltip("How far Europe can be leaned into before the region under the cursor opens.")]
        [SerializeField]
        [Min(1f)]
        private float _opensAt = 1.2f;

        /// <summary>
        /// The region being looked into, or null while the whole of Europe is on screen.
        /// </summary>
        public RegionDefinition? Inside { get; private set; }

        /// <summary>The region the panel is describing while Europe is on screen.</summary>
        public RegionDefinition? PickedRegion { get; private set; }

        /// <summary>Where the squad would go, or null while nothing is picked.</summary>
        public NodeDefinition? Picked { get; private set; }

        /// <summary>What that trip would cost and whether it can be made.</summary>
        public TravelPlan Plan =>
            _departure == null
                ? TravelPlan.For(_atlas == null ? null : _atlas.Rules, Picked, 0, true)
                : _departure.Plan(Picked);

        /// <summary>What the cost line says, for a test reading the map.</summary>
        public string CostText => _cost == null ? string.Empty : _cost.text;

        /// <summary>How far the map is magnified right now.</summary>
        public float Zoom { get; private set; } = 1f;

        /// <summary>
        /// How far the view has been dragged off the middle of what it is showing, in map units.
        /// </summary>
        public Vector2 Pan { get; private set; }

        /// <summary>
        /// The closest the map can be zoomed back out to from where it is: the whole region in
        /// a region's own view, and the painting at its drawn size on Europe.
        /// </summary>
        public float FitZoom =>
            Inside == null || _viewport == null ? 1f : Inside.ZoomInto(_viewport.rect.size);

        /// <summary>The middle of what the view is showing, in map units.</summary>
        private Vector2 Middle => (Inside == null ? Vector2.zero : Inside.FrameCentre) + Pan;

        /// <summary>
        /// Which point of the map is under a point in the window, both measured from the middle.
        /// </summary>
        /// <remarks>
        /// The inverse of where a pin goes, and the whole of what zooming about the cursor
        /// means: the point this returns before the wheel is turned is the point it returns
        /// after.
        /// </remarks>
        public Vector2 MapPointAt(Vector2 window) =>
            Middle + (window / Mathf.Max(0.01f, Zoom));

        private void Awake()
        {
            foreach (WorldNodeView pin in _pins)
            {
                if (pin == null)
                {
                    continue;
                }

                pin.Show();

                // Captured per pin: the click event does not say which button it came from.
                WorldNodeView clicked = pin;
                pin.Button?.onClick.AddListener(() => Pick(clicked.Node));
            }

            foreach (WorldRegionView overlay in _regions)
            {
                if (overlay == null)
                {
                    continue;
                }

                overlay.Show();

                WorldRegionView chosen = overlay;
                overlay.Button?.onClick.AddListener(() => PickRegion(chosen.Region));
            }

            _takeAlong?.onClick.AddListener(NextCompanion);
            _go?.onClick.AddListener(Go);
            _enter?.onClick.AddListener(Enter);
            _back?.onClick.AddListener(Back);

            // Opened on the region the colony is standing in, so the panel says something the
            // moment the map appears rather than asking to be clicked first.
            NodeDefinition? home = _atlas == null ? null : _atlas.Home;
            PickedRegion = home == null ? null : home.Region;
            Rest();
            Draw();
        }

        private void OnDestroy()
        {
            foreach (WorldNodeView pin in _pins)
            {
                pin?.Button?.onClick.RemoveAllListeners();
            }

            foreach (WorldRegionView overlay in _regions)
            {
                overlay?.Button?.onClick.RemoveAllListeners();
            }

            _takeAlong?.onClick.RemoveAllListeners();
            _go?.onClick.RemoveAllListeners();
            _enter?.onClick.RemoveAllListeners();
            _back?.onClick.RemoveAllListeners();
        }

        /// <summary>Picks a part of Europe to read about.</summary>
        public void PickRegion(RegionDefinition? region)
        {
            if (region == null || Inside != null)
            {
                return;
            }

            PickedRegion = region;
            Draw();
        }

        /// <summary>Opens the picked region out, so its places can be seen.</summary>
        public void Enter() => Enter(PickedRegion);

        /// <summary>Opens a region out, so its places can be seen.</summary>
        public void Enter(RegionDefinition? region)
        {
            if (region == null)
            {
                return;
            }

            Inside = region;
            PickedRegion = region;

            // Opened on the nearest place in the region worth driving to, for the same reason
            // Europe opens on the colony's own region: a panel with nothing in it reads as a
            // screen that has not finished loading.
            Picked = _atlas == null ? null : _atlas.NearestIn(region);
            Rest();
            Draw();
        }

        /// <summary>
        /// Leans the map in or out, keeping whatever is under the cursor under the cursor.
        /// </summary>
        /// <param name="notches">
        /// Wheel notches, forward positive. A fraction of a notch zooms by a fraction, so a
        /// trackpad does not jump a whole step per flick.
        /// </param>
        /// <param name="at">
        /// Where the cursor is in the window, measured from its middle. A map that zooms about
        /// its own centre walks whatever the player was looking at off the screen.
        /// </param>
        public void ZoomBy(float notches, Vector2 at)
        {
            if (Mathf.Approximately(notches, 0f))
            {
                return;
            }

            // Leaning into the continent is how a player asks to see a region: one notch over
            // Spain opens the map of Iberia rather than magnifying a continent with no pins on
            // it. Over open sea, where there is no region to open, it magnifies as usual.
            // Leaning back out of a region that is already shown whole leaves it the same way,
            // so the wheel goes in and out of the two steps on its own.
            if (Inside == null && notches > 0f && Zoom * _perNotch > _opensAt)
            {
                RegionDefinition? under = RegionAt(MapPointAt(at));
                if (under != null)
                {
                    Enter(under);
                    return;
                }
            }

            if (Inside != null && notches < 0f && Zoom <= FitZoom + 0.001f)
            {
                Back();
                return;
            }

            float wanted = Mathf.Clamp(
                Zoom * Mathf.Pow(_perNotch, notches), FitZoom, Mathf.Max(FitZoom, _mostZoom));
            if (Mathf.Approximately(wanted, Zoom))
            {
                return;
            }

            // The map point the cursor is over, before and after: the difference is the pan.
            Vector2 held = Middle + (at / Zoom);
            Zoom = wanted;
            Pan += held - (at / Zoom) - Middle;
            Hold();
            Draw();
        }

        /// <summary>Drags the map under the cursor.</summary>
        /// <param name="delta">How far the cursor moved, in window pixels.</param>
        public void DragBy(Vector2 delta)
        {
            if (delta == Vector2.zero)
            {
                return;
            }

            // The map follows the hand, so the view moves the other way.
            Pan -= delta / Mathf.Max(0.01f, Zoom);
            Hold();
            Draw();
        }

        /// <summary>
        /// Which region a point on the map falls in, or null for open sea.
        /// </summary>
        /// <remarks>
        /// The smallest region that holds it, because the boxes overlap: Eastern Europe's box
        /// reaches halfway across the continent and would otherwise answer for Berlin.
        /// </remarks>
        public RegionDefinition? RegionAt(Vector2 point)
        {
            RegionDefinition? best = null;
            float smallest = float.MaxValue;

            foreach (WorldRegionView overlay in _regions)
            {
                RegionDefinition? region = overlay == null ? null : overlay.Region;
                if (region == null || !region.Bounds.Contains(point))
                {
                    continue;
                }

                float area = region.FrameSize.x * region.FrameSize.y;
                if (area < smallest)
                {
                    smallest = area;
                    best = region;
                }
            }

            return best;
        }

        /// <summary>Puts the view back where opening it put it.</summary>
        public void Rest()
        {
            Zoom = FitZoom;
            Pan = Vector2.zero;
            Hold();
        }

        /// <summary>
        /// Keeps the view on the painting.
        /// </summary>
        /// <remarks>
        /// Dragged far enough, a map with nothing holding it leaves the window showing the
        /// backing colour, and nothing on screen says which way the map went. Where the view is
        /// wider than the painting there is nothing to hold it to, so that axis is centred.
        /// </remarks>
        private void Hold()
        {
            if (_viewport == null || _atlas == null || _atlas.Projection == null)
            {
                return;
            }

            Vector2 half = _viewport.rect.size / (2f * Mathf.Max(0.01f, Zoom));
            Vector2 edge = (_atlas.Projection.Size * 0.5f) - half;
            Vector2 middle = Middle;
            Vector2 held = new(
                edge.x <= 0f ? 0f : Mathf.Clamp(middle.x, -edge.x, edge.x),
                edge.y <= 0f ? 0f : Mathf.Clamp(middle.y, -edge.y, edge.y));

            Pan += held - middle;
        }

        /// <summary>Back out: to Europe from a region, to the colony from Europe.</summary>
        public void Back()
        {
            if (Inside == null)
            {
                GoHome();
                return;
            }

            Inside = null;
            Picked = null;
            Rest();
            Draw();
        }

        /// <summary>Picks a place to look at.</summary>
        public void Pick(NodeDefinition? node)
        {
            if (node == null || node.IsHome || Inside == null)
            {
                return;
            }

            Picked = node;
            Draw();
        }

        /// <summary>Sends the squad, if they can go.</summary>
        public void Go()
        {
            if (_departure != null && _departure.Leave(Picked))
            {
                return;
            }

            // Refused: the panel says why rather than nothing happening.
            Draw();
        }

        /// <summary>Back to the colony.</summary>
        public void GoHome() => _departure?.GoHome();

        /// <summary>
        /// How far the colony can drive, in kilometres, which is what opens a region.
        /// </summary>
        /// <remarks>
        /// The same number the panel and the overlays are drawn from, said once so that a caller
        /// asking what is in reach cannot disagree with what the map shows.
        /// </remarks>
        public int Reach => _atlas == null || _atlas.Rules == null ? 0 : _atlas.Rules.Range;

        private void Draw()
        {
            TravelRules? rules = _atlas == null ? null : _atlas.Rules;
            int reach = Reach;

            Frame();
            DrawRegions(reach);
            DrawPins(rules, reach);

            if (Inside == null)
            {
                DrawRegionPanel(reach);
            }
            else
            {
                DrawPlacePanel();
            }

            if (_fuel != null)
            {
                _fuel.text = _departure == null
                    ? string.Empty
                    : $"IN THE YARD  {_departure.Fuel}";
            }

            if (_companion != null)
            {
                _companion.text = CompanionLine();
            }

            if (_takeAlong != null)
            {
                // Nothing to step through in a colony of one. Left visible rather than hidden so
                // the player can see that taking somebody is a thing the map does at all.
                _takeAlong.interactable = _departure != null && _departure.Roster > 0;
            }

            if (_backLabel != null)
            {
                _backLabel.text = Inside == null ? "BACK TO THE PLOT" : "BACK TO EUROPE";
            }
        }

        /// <summary>
        /// Who is coming along, with what the yard packs for them.
        /// </summary>
        /// <remarks>
        /// The rounds are on the same line on purpose: the cost of the second gun is the whole
        /// decision (PROJECT.md §9), and a name on its own reads as a free upgrade.
        /// </remarks>
        private string CompanionLine()
        {
            if (_departure == null)
            {
                return string.Empty;
            }

            if (_departure.Roster <= 0)
            {
                return "NOBODY TO TAKE";
            }

            string who = _departure.CompanionName;
            if (who.Length == 0)
            {
                return "GOING ALONE";
            }

            int packed = _departure.CompanionRounds;
            return packed > 0
                ? $"TAKING  {who.ToUpperInvariant()}  ({packed} ROUNDS)"
                : $"TAKING  {who.ToUpperInvariant()}  (NO ROUNDS TO SPARE)";
        }

        /// <summary>Steps the companion pick on by one. Wired to the button.</summary>
        public void NextCompanion()
        {
            _departure?.NextCompanion();
            Draw();
        }

        /// <summary>
        /// Moves and magnifies the painted map so the right piece of it fills the window.
        /// </summary>
        /// <remarks>
        /// The pins are not children of the picture. If they were, magnifying the map three
        /// times would magnify every dot and every name with it; a pin has to stay the size of
        /// a pin. So both are placed from the same two numbers instead.
        /// </remarks>
        private void Frame()
        {
            if (_picture != null)
            {
                _picture.localScale = new Vector3(Zoom, Zoom, 1f);
                _picture.anchoredPosition = -Middle * Zoom;
            }
        }

        /// <summary>Where a point on the map lands in the window as it is framed now.</summary>
        private Vector2 Place(Vector2 point)
        {
            return (point - Middle) * Zoom;
        }

        private void DrawRegions(int reach)
        {
            // Lit: the region being read about on Europe, or the one being looked into.
            RegionDefinition? lit = Inside ?? PickedRegion;

            foreach (WorldRegionView overlay in _regions)
            {
                if (overlay == null)
                {
                    continue;
                }

                RegionDefinition? region = overlay.Region;
                bool open = region == null || region.OpenAt(reach);
                overlay.Draw(lit, Inside == null, open, _dim);

                if (region != null)
                {
                    ((RectTransform)overlay.transform).anchoredPosition = Place(region.Marker);
                }
            }
        }

        private void DrawPins(TravelRules? rules, int reach)
        {
            foreach (WorldNodeView pin in _pins)
            {
                if (pin == null)
                {
                    continue;
                }

                NodeDefinition? node = pin.Node;

                // Only the places in the region being looked into. On Europe there are none:
                // that is the whole point of the two steps.
                bool mine = node != null && Inside != null && node.Region == Inside;
                pin.gameObject.SetActive(mine);
                if (!mine || node == null)
                {
                    continue;
                }

                ((RectTransform)pin.transform).anchoredPosition =
                    Place(_atlas == null ? Vector2.zero : _atlas.PointFor(node));

                bool reachable = node.IsHome
                                 || (rules != null && rules.InRange(node.Range)
                                     && _atlas != null && _atlas.Reached(node, reach));
                Color tint = node.Region == null ? _ink : node.Region.Tint;
                pin.Draw(node == Picked, reachable, tint, _dim, _chosen);
            }
        }

        private void DrawRegionPanel(int reach)
        {
            RegionDefinition? region = PickedRegion;
            bool open = region != null && region.OpenAt(reach);

            if (_name != null)
            {
                _name.text = region == null
                    ? "EUROPE"
                    : region.DisplayName.ToUpperInvariant();
            }

            if (_detail != null)
            {
                _detail.text = region == null
                    ? "PICK A PART OF IT"
                    : $"{region.Character.ToUpperInvariant()}   DANGER {region.Danger}";
                _detail.color = region == null ? _dim : region.Tint;
            }

            if (_region != null)
            {
                _region.text = region == null ? string.Empty : $"{Places(region)} PLACES";
                _region.color = _dim;
            }

            if (_blurb != null)
            {
                _blurb.text = region == null ? string.Empty : region.Blurb;
            }

            if (_cost != null)
            {
                // What stands between the colony and this region, said in the same place the
                // price of a trip is said, so there is one line to read either way.
                _cost.text = region == null
                    ? string.Empty
                    : open ? "WITHIN REACH" : $"NEEDS {region.OpensAtRange} KM OF RANGE";
                _cost.color = open ? _ink : _dim;
            }

            if (_go != null)
            {
                _go.gameObject.SetActive(false);
            }

            if (_enter != null)
            {
                _enter.gameObject.SetActive(true);
                _enter.interactable = region != null;
            }
        }

        private void DrawPlacePanel()
        {
            TravelPlan plan = Plan;

            if (_name != null)
            {
                _name.text = Picked == null
                    ? "NOWHERE"
                    : Picked.DisplayName.ToUpperInvariant();
            }

            if (_detail != null)
            {
                _detail.text = Picked == null
                    ? string.Empty
                    : $"{NodeKinds.Label(Picked.Kind)}   {Picked.Range} KM";
                _detail.color = _dim;
            }

            if (_region != null)
            {
                RegionDefinition? region = Picked == null ? Inside : Picked.Region;
                _region.text = region == null
                    ? string.Empty
                    : $"{region.DisplayName.ToUpperInvariant()}   "
                      + $"{region.Character.ToUpperInvariant()}";
                _region.color = region == null ? _dim : region.Tint;
            }

            if (_blurb != null)
            {
                _blurb.text = Picked == null ? string.Empty : Picked.Blurb;
            }

            if (_cost != null)
            {
                _cost.text = plan.CanGo ? $"{plan.Fuel} FUEL" : plan.Why;
                _cost.color = plan.CanGo ? _ink : _dim;
            }

            if (_go != null)
            {
                _go.gameObject.SetActive(true);
                _go.interactable = plan.CanGo;
            }

            if (_enter != null)
            {
                _enter.gameObject.SetActive(false);
            }
        }

        private int Places(RegionDefinition region)
        {
            int count = 0;
            foreach (WorldNodeView pin in _pins)
            {
                if (pin != null && pin.Node != null && pin.Node.Region == region
                    && !pin.Node.IsHome)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
