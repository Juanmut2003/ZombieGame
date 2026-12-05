#nullable enable
using UnityEngine;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Economy;
using ZombieGame.Missions;

namespace ZombieGame.Characters
{
    /// <summary>
    /// Whether there is a companion in this zone at all, and what becomes of them.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §9. Every zone is built with a companion standing beside the MC and this
    /// switches them off again when nobody was brought along, which is the way round that works:
    /// the scenes are built in the editor and who comes along is decided at runtime, so the
    /// figure has to exist in the saved scene and be taken away rather than conjured into it.
    /// Switched off rather than destroyed, so that a zone opened on its own — from the menu or
    /// in the editor — still has a companion to look at by ticking the object back on.
    /// Here in the character layer rather than beside the AI, because what it reads is the trip
    /// and the kit: the companion's own driver knows nothing about colonies and must not learn.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CompanionPresence : MonoBehaviour
    {
        [Tooltip("Their health, so this knows which death on the bus is theirs.")]
        [SerializeField]
        private CharacterVitals? _vitals;

        [Tooltip(
            "Whether to switch the figure off when nobody was brought along. Off leaves them "
            + "standing there, which is what a zone opened straight from the editor wants.")]
        [SerializeField]
        private bool _hideWhenNobodyCameAlong = true;

        private EventBus? _bus;
        private SquadKit? _kit;
        private bool _told;
        private float _toldFraction;

        /// <summary>Their number in the colony, or zero when this zone has no companion.</summary>
        public int Id { get; private set; }

        /// <summary>What everybody calls them, or an empty string when nobody came along.</summary>
        public string Who { get; private set; } = string.Empty;

        /// <summary>True once they have gone down in this zone.</summary>
        public bool IsDown { get; private set; }

        private void Start()
        {
            GameServices.TryGet(out _bus);
            GameServices.TryGet(out _kit);

            // A zone nobody was sent to keeps whoever the scene was built with, so the castle
            // can be opened from the editor with a second body in it and still make sense.
            if (!GameServices.TryGet(out RaidTrip? trip) || trip is null || !trip.IsOut)
            {
                Who = name;
                _bus?.Subscribe<DiedEvent>(OnDied);
                return;
            }

            CompanionTrip came = trip.Companion;
            if (!came.Exists)
            {
                if (_hideWhenNobodyCameAlong)
                {
                    gameObject.SetActive(false);
                }

                return;
            }

            Id = came.Id;
            Who = came.Name;
            _bus?.Subscribe<DiedEvent>(OnDied);
        }

        private void OnDestroy()
        {
            _bus?.Unsubscribe<DiedEvent>(OnDied);

            // Otherwise the row outlives the zone by a scene change, and the base would open
            // with a dead survivor's health still across the corner of the screen.
            if (_told)
            {
                _bus?.Publish(new CompanionChangedEvent(Who, 0f, shown: false));
            }
        }

        /// <summary>
        /// Keeps the HUD row in step with the body, and says nothing when nothing has changed.
        /// </summary>
        /// <remarks>
        /// The same one-object Update <c>ZombieBoss</c> takes: CLAUDE.md's rule about
        /// manager-driven ticking is there because three hundred Updates are three hundred too
        /// many, and there is exactly one companion.
        /// </remarks>
        private void Update()
        {
            if (_vitals == null || Who.Length == 0)
            {
                return;
            }

            float fraction = _vitals.Maximum <= 0f
                ? 0f
                : Mathf.Clamp01(_vitals.Current / _vitals.Maximum);

            if (_told && Mathf.Approximately(fraction, _toldFraction))
            {
                return;
            }

            _told = true;
            _toldFraction = fraction;
            _bus?.Publish(new CompanionChangedEvent(Who, fraction, shown: true));
        }

        /// <summary>Marks them down. Public so a test need not stage a mauling.</summary>
        public void GoDown()
        {
            if (IsDown)
            {
                return;
            }

            IsDown = true;

            // The kit is what the run reports from, so this is the whole of how a death in a
            // zone reaches the colony: the mission says the companion did not come home and the
            // base takes the person off the roster on the way in.
            _kit?.NoteCompanionDown();
        }

        private void OnDied(DiedEvent died)
        {
            if (_vitals != null && died.TargetId == _vitals.OwnerId)
            {
                GoDown();
            }
        }
    }
}
