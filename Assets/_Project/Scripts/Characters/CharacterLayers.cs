#nullable enable
using UnityEngine;
using ZombieGame.Core.Rendering;
using ZombieGame.Core.Roster;

namespace ZombieGame.Characters
{
    /// <summary>
    /// Draws a figure as three sprites stacked up — legs, body, head — instead of one.
    /// </summary>
    /// <remarks>
    /// The facing component stays the brain: it reads the velocity, decides which way the
    /// figure is turned and where in the stride it is, and this reads both back off it. That is
    /// why it has no drawings of its own on a layered figure — three renderers all asking one
    /// question is what keeps a head from looking left while the legs walk right.
    /// Three renderers per person is the cost, and it is paid knowingly: the colony's people
    /// are counted in tens, not in the hundreds the horde is. The horde keeps its single
    /// sprite and its skins.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterFacing))]
    public sealed class CharacterLayers : MonoBehaviour
    {
        [Tooltip("Every part the game has, to turn a build back into drawings.")]
        [SerializeField]
        private CharacterWardrobe? _wardrobe;

        [Tooltip("Drawn first, behind everything.")]
        [SerializeField]
        private SpriteRenderer? _legs;

        [Tooltip("Drawn over the legs.")]
        [SerializeField]
        private SpriteRenderer? _body;

        [Tooltip("Drawn last, over the body.")]
        [SerializeField]
        private SpriteRenderer? _head;

        [Tooltip("Who to be on waking. Leave the names empty to roll somebody from the seed.")]
        [SerializeField]
        private CharacterBuild _build;

        [Tooltip("Which person the seed stands for. The same number is the same face, always.")]
        [SerializeField]
        private int _seed;

        [Tooltip("Whether to dress on waking at all. Off leaves it to whoever calls Wear.")]
        [SerializeField]
        private bool _dressOnStart = true;

        private CharacterFacing _facing = null!;
        private CharacterPart? _legsWorn;
        private CharacterPart? _bodyWorn;
        private CharacterPart? _headWorn;

        /// <summary>Who is being worn right now.</summary>
        public CharacterBuild Build { get; private set; }

        /// <summary>True once there is something on every layer.</summary>
        public bool Dressed => _legsWorn != null && _bodyWorn != null && _headWorn != null;

        private void Awake() => _facing = GetComponent<CharacterFacing>();

        private void OnEnable()
        {
            // Wear can be called before anything has woken — the scene builders dress a figure
            // as they place it — so the facing is fetched on demand as well as on waking.
            if (_facing == null)
            {
                _facing = GetComponent<CharacterFacing>();
            }
        }

        // Start, not Awake, for the same reason the outfit waits: whoever is dressing this
        // figure from the menu's answer has to get there first.
        private void Start()
        {
            if (!_dressOnStart || Dressed)
            {
                return;
            }

            if (_build.IsEmpty)
            {
                WearSeed(_seed);
            }
            else
            {
                Wear(_build);
            }
        }

        /// <summary>Dresses the figure in a build out of the wardrobe it was given.</summary>
        public void Wear(CharacterBuild build)
        {
            if (_wardrobe == null)
            {
                return;
            }

            Build = build;
            _legsWorn = _wardrobe.Find(CharacterPartKind.Legs, build.Legs);
            _bodyWorn = _wardrobe.Find(CharacterPartKind.Body, build.Body);
            _headWorn = _wardrobe.Find(CharacterPartKind.Head, build.Head);

            // The whole-figure drawing underneath has to go, or the layers are worn over a
            // second person. Done here rather than by every caller, because forgetting it
            // looks like a rendering fault rather than a missing line.
            if (Dressed)
            {
                _facing.Strip();
            }

            Draw();
        }

        /// <summary>Dresses the figure in the person this seed stands for.</summary>
        public void WearSeed(int seed)
        {
            if (_wardrobe != null)
            {
                Wear(_wardrobe.Random(seed));
            }
        }

        // Late, so the facing has already answered for this frame and the three layers are
        // drawn from one reading of it rather than from a stale one and two fresh ones.
        private void LateUpdate() => Draw();

        private void Draw()
        {
            // Nothing worn means nothing to say. The figure keeps whatever the scene drew it
            // as, rather than being blanked by a component that has not been dressed yet.
            if (!Dressed)
            {
                return;
            }

            Show(_legs, _legsWorn);
            Show(_body, _bodyWorn);
            Show(_head, _headWorn);
        }

        private void Show(SpriteRenderer? on, CharacterPart? part)
        {
            if (on == null)
            {
                return;
            }

            if (part == null)
            {
                on.sprite = null;
                return;
            }

            Sprite[] view = part.ViewFor(_facing.View);
            if (view.Length == 0)
            {
                return;
            }

            Sprite pose = view[StepCycle.Frame(_facing.Phase, view.Length)];
            if (pose != null && on.sprite != pose)
            {
                on.sprite = pose;
            }
        }
    }
}
