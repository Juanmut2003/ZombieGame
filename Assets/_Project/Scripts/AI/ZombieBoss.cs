#nullable enable
using UnityEngine;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;

namespace ZombieGame.AI
{
    /// <summary>
    /// One named zombie, standing where this object stands.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §8. A boss is not a nest and not a spawn rate: it is one body in one room, and
    /// the player should find it in the same place every time they come back. So the map draws it
    /// with a marker of its own, the builder puts this here, and at the start of the zone it asks
    /// the horde for exactly one of a kind the horde never draws at random (see
    /// <see cref="ZombieDefinition.InTheCrowd"/>).
    /// It hands the body to the same manager as everything else on purpose. A boss with its own
    /// movement, its own damage path and its own hit test would be a second zombie implementation
    /// to keep in step with the first, and it would be the one nobody remembers to update.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ZombieBoss : MonoBehaviour
    {
        [Tooltip("The horde this body joins. Its definitions must include the kind below.")]
        [SerializeField]
        private ZombieDirector? _horde;

        [Tooltip("Which kind is standing here.")]
        [SerializeField]
        private ZombieDefinition? _kind;

        /// <summary>Its id in the horde once it has been placed, or zero.</summary>
        public int Id { get; private set; }

        /// <summary>What is standing here.</summary>
        public ZombieDefinition? Kind => _kind;

        /// <summary>How much of him is left, from one down to zero once he is dead.</summary>
        public float Fraction { get; private set; }

        /// <summary>Whether the bar belongs on screen: he has noticed somebody and is alive.</summary>
        public bool IsShown { get; private set; }

        private EventBus? _bus;
        private bool _everSeen;

        private void Start()
        {
            GameServices.TryGet(out _bus);

            if (_horde == null || _kind == null)
            {
                Debug.LogWarning($"[Zombies] {name} has no horde or no kind; nobody is standing here.");
                return;
            }

            Id = _horde.Place(_kind, transform.position);
            Fraction = 1f;
        }

        private void OnDestroy()
        {
            // The bar outlives this object by one scene change otherwise, and a zone with no
            // boss in it would open with the last one's health across the top.
            if (IsShown)
            {
                _bus?.Publish(new BossChangedEvent(Name(), 0f, shown: false));
            }
        }

        /// <summary>
        /// Keeps the bar in step with the body, and says nothing when nothing has changed.
        /// </summary>
        /// <remarks>
        /// An Update for one object in the zone, which is the exception CLAUDE.md's rule about
        /// manager-driven zombies is there to allow: the rule exists because three hundred
        /// Updates are three hundred too many, and there is exactly one of these.
        /// Read rather than pushed because the manager has no idea it is holding a boss, and
        /// teaching it would put a special case in the loop that ticks the whole horde.
        /// </remarks>
        private void Update()
        {
            if (_horde == null || _kind == null || Id == 0)
            {
                return;
            }

            int index = _horde.Manager.IndexOf(Id);
            float was = Fraction;
            bool wasShown = IsShown;

            if (index < 0)
            {
                // Gone from the horde: dead. The bar empties and then leaves, rather than
                // vanishing full, so the blow that killed him reads as the one that did it.
                Fraction = 0f;
                IsShown = false;
            }
            else
            {
                ZombieState standing = _horde.Manager.Get(index);
                Fraction = _kind.MaxHealth <= 0f
                    ? 0f
                    : Mathf.Clamp01(standing.Health / _kind.MaxHealth);

                // Shown once he has noticed somebody or once somebody has hurt him, and from
                // then on for as long as he is hurt: a boss that forgets you mid-fight should
                // not take the bar with him, because the fight is plainly still happening.
                // Being hit counts as meeting him on purpose. A rifle across the hall is the
                // one way to start this fight without being noticed first, and a shot that
                // draws no bar reads as a shot that did nothing.
                _everSeen |= standing.Behaviour == ZombieBehaviour.Chasing || Fraction < 1f;
                IsShown = _everSeen && (standing.Behaviour == ZombieBehaviour.Chasing
                    || Fraction < 1f);
            }

            if (IsShown != wasShown || (IsShown && !Mathf.Approximately(Fraction, was)))
            {
                _bus?.Publish(new BossChangedEvent(Name(), Fraction, IsShown));
            }
        }

        private string Name() => _kind != null ? _kind.DisplayName : string.Empty;
    }
}
