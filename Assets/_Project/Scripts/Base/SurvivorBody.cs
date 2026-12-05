#nullable enable
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.Characters;
using ZombieGame.Core.Config;

namespace ZombieGame.Base
{
    /// <summary>
    /// Ties one of the colony's people to the figure standing for them on the plot.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.2. Put somebody to work in the barracks and the figure walks over, in
    /// through the door and stands at a bed; send them home and they go back to wandering the
    /// plot. That is the whole of it: the colony still decides who works where (§4.3), and this
    /// only shows the answer.
    /// It reads the colony rather than being told, because a job can change in four different
    /// ways — the ring menu, a key, a building torn down under somebody, a day resolving — and a
    /// message from each of them is four chances to miss one.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class SurvivorBody : MonoBehaviour
    {
        [Tooltip("The colony whose people this figure is one of.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("The plot, for working out where a building stands.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("What the buildings are parented to.")]
        [SerializeField]
        private Transform? _built;

        [Tooltip("The legs. Usually on the same object.")]
        [SerializeField]
        private CharacterStroll? _stroll;

        [Tooltip(
            "What lifts their drawing onto a platform. Only buildings with a perch use it, "
            + "which today is the watchtower. PROJECT.md 4.2.4.")]
        [SerializeField]
        private CharacterPerch? _perch;

        [Tooltip("Where how far they may drift off a post before walking back comes from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        [Tooltip("Which of the colony's people this figure is. Counts from one.")]
        [SerializeField]
        [Min(1)]
        private int _survivorId = 1;

        private readonly List<Rect> _walls = new();
        private readonly List<Vector2> _route = new();
        private BuildingView? _workplace;
        private BuildingFootprint _asBuilt;
        private int _sentTo;
        private Vector2 _lift;

        /// <summary>Which of the colony's people this figure stands for.</summary>
        public int Answers => _survivorId;

        /// <summary>The building they are working in, or zero while they have nothing to do.</summary>
        public int Workplace => _sentTo;

        /// <summary>Where they are standing while at work, in world units.</summary>
        public Vector2 Post { get; private set; }

        /// <summary>
        /// Where they are DRAWN while at work: the platform of a tower, or their post.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.4. Everything that aims at a guard, or fires from one, wants this
        /// rather than <see cref="Post"/> — a round that left a tower from the ground at its
        /// foot would be the clearest sign that the picture and the game had stopped agreeing.
        /// </remarks>
        public Vector2 Seen =>
            _perch == null ? Post : Post + _perch.Shown;

        private void Awake()
        {
            if (_stroll == null)
            {
                _stroll = GetComponent<CharacterStroll>();
            }

            if (_perch == null)
            {
                _perch = GetComponent<CharacterPerch>();
            }
        }

        private void Update()
        {
            if (_stroll == null)
            {
                return;
            }

            int wanted = JobOf(_survivorId);

            // The building is looked up only when the job changes, never every frame. Its
            // footprint is checked every frame and costs nothing: improving a barracks moves the
            // beds, and a worker standing where the old wall was is the bug that would follow.
            if (wanted != _sentTo || (_workplace != null && !_workplace.Footprint.Equals(_asBuilt)))
            {
                _sentTo = wanted;
                _workplace = wanted == 0 ? null : Find(wanted);
                SendThem();
            }

            // Shoved off their own post and sent back to it. Nothing used to notice: the job
            // had not changed, so nothing was re-sent, and the MC walking through a guard left
            // them drifting across the yard still drawn up on a tower they were no longer at.
            bool atTheirPost = _sentTo != 0 && _stroll.AtWork && AtThePost();
            if (_sentTo != 0 && _stroll.AtWork && !atTheirPost)
            {
                // Handed back the plot first, then sent again: Follow does nothing when it is
                // given the route it is already on, and after a nudge of half a cell the route
                // home is often exactly that one. Without this they would stand where they
                // were pushed, believing themselves still at work.
                _stroll.Roam();
                SendThem();
            }

            // Lifted only while they are actually standing on their post, so the climb reads as
            // the last step of the walk rather than as a figure floating across the plot
            // already halfway up a ladder they have not reached.
            if (_perch != null)
            {
                if (_lift != Vector2.zero && atTheirPost)
                {
                    _perch.LiftTo(_lift);
                }
                else
                {
                    _perch.Drop();
                }
            }
        }

        /// <summary>Whether they are standing close enough to their post to count as on it.</summary>
        private bool AtThePost()
        {
            float drift = _balance == null ? 0.8f : _balance.PostDriftDistance;
            return ((Vector2)transform.position - Post).sqrMagnitude <= drift * drift;
        }

        private int JobOf(int survivorId)
        {
            Colony? colony = _colony == null ? null : _colony.Colony;
            Survivor? who = colony?.Find(survivorId);
            return who is null ? 0 : who.Workplace;
        }

        private void SendThem()
        {
            BuildSite? site = _siteView == null ? null : _siteView.Site;
            PlacedBuilding? standing =
                _workplace == null || site is null ? null : site.Find(_workplace.Id);

            if (_workplace == null || site is null || standing is null)
            {
                _asBuilt = default;
                _lift = Vector2.zero;
                _stroll!.Roam();
                return;
            }

            BuildingFootprint footprint = standing.Value.Footprint;
            _asBuilt = footprint;

            Vector2 middle = _workplace.transform.position;
            BuildingLevel? rung = standing.Value.Rung;
            int posts = Mathf.Max(1, rung is null ? 1 : rung.WorkPosts);
            // A building with a perch has no inside to walk into: they stand at its foot and
            // their drawing goes up the ladder. Everything else is a room, and they walk in.
            bool climbs = rung is { HasAPerch: true };
            Post = middle + (climbs
                ? BuildingPosts.AtTheFoot(footprint)
                : BuildingPosts.At(footprint, PlaceInTheQueue(), posts));

            // A tower built against the edge of the site has its foot off the end of the
            // ground, where no route can go — and the guard would give up and potter about the
            // plot instead of manning it. Half a cell in from the edge, which is still the
            // same side of the tower.
            if (climbs)
            {
                Rect ground = site.Ground;
                Post = new Vector2(
                    Mathf.Clamp(Post.x, ground.xMin + 0.5f, ground.xMax - 0.5f),
                    Mathf.Clamp(Post.y, ground.yMin + 0.5f, ground.yMax - 0.5f));
            }

            // How far their drawing rises once they are there. From the building's middle, so
            // two guards on two towers are both on their own platform and not on one of them.
            _lift = climbs ? middle + rung!.Perch - Post : Vector2.zero;

            // Round the walls rather than at them. Every building on the plot is in the way,
            // this one included — its own door is the gap the route goes through.
            _walls.Clear();
            foreach (PlacedBuilding other in site.Buildings)
            {
                BuildingWalls.AppendTo(
                    _walls, other.Footprint, site.CentreOf(other.Cell, other.Footprint));
            }

            if (!PlotRoutes.TryFind(transform.position, Post, site.Ground, _walls, _route))
            {
                // Nowhere to walk: a post walled in by somebody else's barn. Better to potter
                // about the plot than to stand pushing at a wall all day.
                Debug.LogWarning($"[Colony] {name} cannot reach their post in {_workplace.name}.");
                _lift = Vector2.zero;
                _stroll!.Roam();
                return;
            }

            _stroll!.Follow(_route);
        }

        /// <summary>
        /// Which post is theirs: their place among everybody working in the same building, so
        /// that two workers stand at two benches rather than inside each other.
        /// </summary>
        private int PlaceInTheQueue()
        {
            Colony? colony = _colony == null ? null : _colony.Colony;
            if (colony is null)
            {
                return 0;
            }

            int place = 0;
            foreach (Survivor person in colony.People)
            {
                if (person.Id == _survivorId)
                {
                    return place;
                }

                if (person.Workplace == _sentTo)
                {
                    place++;
                }
            }

            return place;
        }

        private BuildingView? Find(int id) => BuildingViews.Find(_built, id);
    }
}
