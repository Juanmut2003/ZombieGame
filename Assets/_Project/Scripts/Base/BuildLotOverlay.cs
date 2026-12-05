#nullable enable
using UnityEngine;
using ZombieGame.Core.Rendering;

namespace ZombieGame.Base
{
    /// <summary>
    /// Draws the free building lots on the ground while the player is in build mode.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.6. Fixed lots only work if the player can see them. A green plus in the
    /// middle of a green outline says both halves of what they need to know before spending
    /// anything: there is a place here, and this is exactly the ground the building will stand
    /// on. The outline is the lot's own cells, not an approximation of them.
    /// Lots with something standing on them are not drawn at all. A plus over a barracks would
    /// read as an invitation to put another one there.
    /// Built once in <c>Awake</c> from the site's lots and then only switched on and off:
    /// six lots are thirty renderers, and creating them per frame — or worse, per lot per frame —
    /// is exactly the kind of thing that turns a HUD into a frame-rate problem.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BuildLotOverlay : MonoBehaviour
    {
        /// <summary>How thick the outline is, in world units.</summary>
        private const float Thickness = 0.12f;

        [Tooltip("The plot whose lots are drawn.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("Who knows whether the player is in build mode and what they are holding.")]
        [SerializeField]
        private BuildPlacer? _placer;

        [Tooltip("The plus drawn in the middle of a free lot.")]
        [SerializeField]
        private Sprite? _plus;

        [Tooltip("A plain square, stretched into the four bars of the outline.")]
        [SerializeField]
        private Sprite? _edge;

        [Tooltip("The colour of a free lot.")]
        [SerializeField]
        private Color _free = new(0.35f, 0.85f, 0.4f, 0.5f);

        [Tooltip("The colour of the lot the pointer is over.")]
        [SerializeField]
        private Color _under = new(0.55f, 1f, 0.55f, 0.95f);

        private Mark[] _marks = System.Array.Empty<Mark>();

        /// <summary>How many lots are being drawn. For tests.</summary>
        public int Count => _marks.Length;

        /// <summary>Whether the overlay is showing anything at all.</summary>
        public bool IsShowing { get; private set; }

        /// <remarks>
        /// In Start rather than Awake: the plot itself is built in the site view's Awake, and
        /// which of two objects gets its Awake first is not something Unity promises. Asking a
        /// frame later costs nothing and is the difference between an overlay and a null
        /// reference on the first frame of every base.
        /// </remarks>
        private void Start()
        {
            if (_siteView == null || _placer == null)
            {
                Debug.LogWarning("[Lots] nothing to draw lots for; the overlay stays dark.");
                return;
            }

            BuildSite site = _siteView.Site;
            _marks = new Mark[site.Lots.Count];
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = Draw(site, site.Lots[i]);
            }

            // Not through Switch: it returns early when the state already matches, and
            // IsShowing starts false — so the first hide never reached the renderers and
            // every base opened with white outlines across the yard. The marks are created
            // switched off in Draw instead; this only states that nothing is showing.
            IsShowing = false;
        }

        private void Update()
        {
            if (_siteView == null || _placer == null || _marks.Length == 0)
            {
                return;
            }

            // Shown from the moment the hammer is pressed, and never during a night: the plot is
            // a battlefield then, and a field of green plus signs over it would be the strangest
            // thing on screen.
            bool showing = _placer.Planning && !_placer.Barred;
            Switch(showing);
            if (!showing)
            {
                return;
            }

            BuildSite site = _siteView.Site;
            int pointed = _placer.LotUnderPointer.Number;

            for (int i = 0; i < _marks.Length; i++)
            {
                BuildLot lot = site.Lots[i];
                bool free = site.StandingOn(lot.Number) == 0;

                _marks[i].Root.SetActive(free);
                if (!free)
                {
                    continue;
                }

                _marks[i].Paint(lot.Number == pointed ? _under : _free);
            }
        }

        private void Switch(bool on)
        {
            if (IsShowing == on)
            {
                return;
            }

            IsShowing = on;
            foreach (Mark mark in _marks)
            {
                mark.Root.SetActive(on);
            }
        }

        /// <summary>Builds the five renderers that make up one lot's mark.</summary>
        private Mark Draw(BuildSite site, BuildLot lot)
        {
            var root = new GameObject($"Lot {lot.Number}");
            root.transform.SetParent(transform, worldPositionStays: false);

            Vector2 centre = lot.CentreFrom(site.Origin);
            root.transform.position = new Vector3(centre.x, centre.y, 0f);

            float wide = lot.Footprint.Width;
            float tall = lot.Footprint.Height;

            var mark = new Mark
            {
                Root = root,
                Parts = new[]
                {
                    // Four bars and a plus. The side bars are shortened by the thickness of the
                    // two they meet, so the corners are not painted twice — at half alpha, a
                    // corner drawn twice is a brighter dot at each end of the outline.
                    Bar(root.transform, "Top", new Vector2(0f, (tall - Thickness) * 0.5f),
                        new Vector2(wide, Thickness)),
                    Bar(root.transform, "Bottom", new Vector2(0f, (Thickness - tall) * 0.5f),
                        new Vector2(wide, Thickness)),
                    Bar(root.transform, "Left", new Vector2((Thickness - wide) * 0.5f, 0f),
                        new Vector2(Thickness, tall - (Thickness * 2f))),
                    Bar(root.transform, "Right", new Vector2((wide - Thickness) * 0.5f, 0f),
                        new Vector2(Thickness, tall - (Thickness * 2f))),
                    Plus(root.transform),
                },
            };

            // Off and already green, so the first frame of build mode shows the colour the
            // player expects rather than a white flash.
            mark.Paint(_free);
            root.SetActive(false);

            return mark;
        }

        /// <summary>One stretched square: a side of the outline.</summary>
        private SpriteRenderer Bar(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var barObject = new GameObject(name);
            barObject.transform.SetParent(parent, worldPositionStays: false);
            barObject.transform.localPosition = new Vector3(at.x, at.y, 0f);

            SpriteRenderer bar = barObject.AddComponent<SpriteRenderer>();
            bar.sprite = _edge;
            bar.sortingOrder = SortingBands.Markings;

            // Stretched by the transform rather than by the renderer's own size: a sliced
            // sprite needs a nine-slice border in its import settings, and a plain square has
            // none, so one eight-pixel square is scaled into every bar of every lot instead.
            Stretch(barObject.transform, bar, size);
            return bar;
        }

        /// <summary>The plus in the middle, two cells across.</summary>
        private SpriteRenderer Plus(Transform parent)
        {
            var plusObject = new GameObject("Plus");
            plusObject.transform.SetParent(parent, worldPositionStays: false);

            SpriteRenderer plus = plusObject.AddComponent<SpriteRenderer>();
            plus.sprite = _plus;
            plus.sortingOrder = SortingBands.Markings;
            Stretch(plusObject.transform, plus, new Vector2(2f, 2f));
            return plus;
        }

        /// <summary>
        /// Scales a renderer so its sprite covers exactly this much ground.
        /// </summary>
        /// <remarks>
        /// Measured off the sprite rather than assumed, so the marks come out the same size
        /// whatever the art is: a sixty-four pixel plus at sixty-four pixels to the unit is one
        /// unit across, and an eight-pixel square is an eighth of one.
        /// </remarks>
        private static void Stretch(Transform what, SpriteRenderer renderer, Vector2 size)
        {
            Vector2 drawn = renderer.sprite == null ? Vector2.one : renderer.sprite.bounds.size;
            what.localScale = new Vector3(
                drawn.x > 0f ? size.x / drawn.x : 1f,
                drawn.y > 0f ? size.y / drawn.y : 1f,
                1f);
        }

        /// <summary>One lot's mark: the four bars of its outline and the plus in the middle.</summary>
        private sealed class Mark
        {
            public GameObject Root = null!;

            public SpriteRenderer[] Parts = System.Array.Empty<SpriteRenderer>();

            /// <summary>Paints every part of the mark the same colour.</summary>
            public void Paint(Color colour)
            {
                foreach (SpriteRenderer part in Parts)
                {
                    part.color = colour;
                }
            }
        }
    }
}
