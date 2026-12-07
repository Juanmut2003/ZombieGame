#nullable enable
using UnityEngine;
using ZombieGame.Characters;
using ZombieGame.Core.Config;

namespace ZombieGame.AI
{
    /// <summary>
    /// Drives the companion's body: reads the zone, asks <see cref="CompanionPlan"/>, writes the
    /// answer onto the same input the keys write to.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. The whole point is the last clause: a companion is the MC's own character
    /// stack with an override on the reader, so walking, the gait, the footstep noise, stamina,
    /// the gun and being hurt are the code that already exists rather than a second copy of it.
    /// A second movement implementation would be the one nobody remembers to fix.
    /// One Update for one object, which is the same exception <see cref="ZombieBoss"/> takes to
    /// CLAUDE.md's manager-driven rule: the rule is there because three hundred Updates are three
    /// hundred too many, and there is exactly one of these.
    /// This sits in the AI assembly, which now sees <c>ZombieGame.Characters</c> for the reader
    /// and the gun. The edge is one-way — nothing in the character stack knows this exists — and
    /// it is here rather than in Characters because CLAUDE.md §2 puts companion AI in <c>AI/</c>.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CompanionDriver : MonoBehaviour
    {
        [Tooltip("The reader this writes to. On the same object.")]
        [SerializeField]
        private PlayerInputReader? _input;

        [Tooltip("Their gun, for whether there is anything to shoot with.")]
        [SerializeField]
        private PlayerGun? _gun;

        [Tooltip("Which way they are pointing. Driven in world space, not from a pointer.")]
        [SerializeField]
        private PlayerAim? _aim;

        [Tooltip("Who they are following. The MC.")]
        [SerializeField]
        private Transform? _leader;

        [Tooltip("The horde, for what is worth shooting at.")]
        [SerializeField]
        private ZombieDirector? _horde;

        [Tooltip("Where the follow distances come from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        private CompanionPlan.Settings _how = CompanionPlan.Default;

        /// <summary>What they decided to do last frame. For tests and for the HUD.</summary>
        public CompanionPlan.Intent Last { get; private set; }

        /// <summary>True while they have somebody to follow and a reader to drive.</summary>
        public bool IsDriving => _input != null && _leader != null;

        private void Awake()
        {
            if (_balance != null)
            {
                _how = new CompanionPlan.Settings(
                    _balance.CompanionFollowDistance,
                    _balance.CompanionCrowdDistance,
                    _balance.CompanionSprintDistance,
                    _balance.CompanionEngageRange,
                    _balance.CompanionBackOffRange,
                    _balance.CompanionLineOfFireDegrees);
            }
            else
            {
                Debug.LogWarning($"[Companion] {name} has no balance asset; using the defaults.");
            }
        }

        private void Update()
        {
            if (_input == null || _leader == null)
            {
                return;
            }

            CompanionPlan.Intent intent = CompanionPlan.Decide(Look(), _how);
            Last = intent;

            // Written every frame, override and all: the reader's own Update returns early while
            // an override is set, so letting it lapse for one frame would hand the companion the
            // player's keys and walk both figures at once.
            _input.SetInputOverride(intent.Move, intent.Sprint, intent.Shoot);

            if (_aim != null)
            {
                _aim.SetDirectionOverride(intent.Face);
            }
        }

        /// <summary>Reads the zone into something the plan can answer. Public for tests.</summary>
        public CompanionPlan.Situation Look()
        {
            Vector2 self = transform.position;
            Vector2 leader = _leader == null ? self : (Vector2)_leader.position;

            bool hasThreat = false;
            Vector2 threat = self;

            if (_horde != null)
            {
                int nearest = NearestZombie(self, _how.EngageRange, out Vector2 at);
                hasThreat = nearest >= 0;
                threat = at;
            }

            bool canShoot = _gun != null && !_gun.Ammo.IsEmpty;
            return new CompanionPlan.Situation(self, leader, threat, hasThreat, canShoot);
        }

        /// <summary>
        /// The closest zombie within reach, or -1.
        /// </summary>
        /// <remarks>
        /// Walked rather than queried because the horde is a flat array of states and that is
        /// the cheapest thing in the game to read: a few hundred squared distances once a frame
        /// for one companion costs nothing, and a physics overlap would allocate.
        /// </remarks>
        private int NearestZombie(Vector2 from, float reach, out Vector2 at)
        {
            at = from;
            float best = reach * reach;
            int found = -1;

            System.ReadOnlySpan<ZombieState> horde = _horde!.Manager.States;
            for (int i = 0; i < horde.Length; i++)
            {
                float distance = (horde[i].Position - from).sqrMagnitude;
                if (distance > best)
                {
                    continue;
                }

                best = distance;
                found = i;
                at = horde[i].Position;
            }

            return found;
        }
    }
}
