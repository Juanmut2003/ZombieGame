#nullable enable
using System;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Events;
using ZombieGame.Waves;

namespace ZombieGame.Base
{
    /// <summary>
    /// Whoever is posted on a watchtower shoots at the wave.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4: the watchtower is the only defence structure with a worker, and that is
    /// what makes guards possible at all — a guard is somebody assigned to a tower, the same way
    /// a farmhand is somebody assigned to a farm. There is no second job system here, and
    /// nothing on the roster says "guard": the ring menu puts a person in a building, and if
    /// that building is a tower they come out shooting.
    /// It fires by announcing a shot on the bus, exactly as the player's gun does, so a guard's
    /// round is the same round the MC fires — same pool, same travel, same damage, same noise.
    /// The horde learns nothing about towers and the tower nothing about zombies.
    /// They have to be standing on it. A survivor still walking across the plot to their post is
    /// a survivor crossing open ground, and a tower whose guard shoots just as well from the
    /// ground beside it is a tower nobody would pay forty-five materials for.
    /// Ammunition is not counted yet. The colony has no ammunition at all to count — see §4.3
    /// crafting — so a guard shoots as long as there is something to shoot at.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class TowerGuards : MonoBehaviour
    {
        [Tooltip("The plot whose towers these are.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("The horde they are shooting at.")]
        [SerializeField]
        private ZombieDirector? _director;

        [Tooltip("Every figure standing for one of the colony's people.")]
        [SerializeField]
        private SurvivorBody[] _bodies = Array.Empty<SurvivorBody>();

        [Tooltip("What a guard is handed when they climb the ladder. Must be a firearm.")]
        [SerializeField]
        private WeaponDefinition? _weapon;

        [Tooltip("How far in front of them a round starts, so it clears their own body.")]
        [SerializeField]
        [Min(0f)]
        private float _muzzleOffset = 0.45f;

        [Tooltip("How close to their post they have to be before they count as on the tower.")]
        [SerializeField]
        [Min(0.1f)]
        private float _postReach = 1.25f;

        [Tooltip("Where a guard's rate of fire comes from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        private Watch[] _watch = Array.Empty<Watch>();
        private EventBus? _bus;

        /// <summary>How many guards were at their post the last time this was asked.</summary>
        public int OnDuty { get; private set; }

        /// <summary>How many rounds the towers have fired since the scene came up.</summary>
        public int Shots { get; private set; }

        /// <summary>How far a guard can reach, in world units. Zero without a gun.</summary>
        public float Reach => _weapon == null ? 0f : _weapon.ProjectileReach;

        /// <summary>
        /// The nearest of the horde within reach of a point, or -1 when nothing is close enough.
        /// </summary>
        /// <remarks>
        /// Static and handed a span, so which zombie a guard shoots at can be read off in a test
        /// without a scene, a plot or a colony. Nearest rather than weakest or most dangerous:
        /// a guard with one gun and a crowd coming up the road shoots the one about to reach the
        /// ladder, and anything cleverer would need them to know things a person on a platform
        /// in the dark does not.
        /// </remarks>
        public static int NearestTo(Vector2 from, float reach, ReadOnlySpan<ZombieState> horde)
        {
            if (reach <= 0f)
            {
                return -1;
            }

            int nearest = -1;
            float closest = reach * reach;

            for (int i = 0; i < horde.Length; i++)
            {
                float away = (horde[i].Position - from).sqrMagnitude;
                if (away > closest)
                {
                    continue;
                }

                closest = away;
                nearest = i;
            }

            return nearest;
        }

        /// <summary>Whether somebody posted in this building is a guard rather than a worker.</summary>
        /// <remarks>
        /// Rubble is nobody's firing position. A tower the wave has been through is a heap of
        /// boards, and a guard shooting from the top of one that is no longer there would be the
        /// clearest possible sign that the damage model and the view had stopped agreeing.
        /// </remarks>
        public static bool IsAPost(PlacedBuilding building) =>
            !building.IsRubble && building.Rung is { IsGuardPost: true };

        private void Awake()
        {
            if (_balance == null)
            {
                Debug.LogWarning("[Guards] no BalanceConfig; using the defaults.");
                _balance = BalanceConfig.CreateDefault();
            }

            // Cached once: the bodies go into the scene when it is built and are never replaced,
            // and a GetComponent per person per physics step is the sort of thing that is free
            // with three of them and not with thirty.
            _watch = new Watch[_bodies.Length];
            for (int i = 0; i < _bodies.Length; i++)
            {
                SurvivorBody body = _bodies[i];
                _watch[i] = new Watch
                {
                    Vitals = body == null ? null : body.GetComponent<CharacterVitals>(),
                    ActorId = ActorIds.Next(),

                    // A stream of its own per guard, seeded off who they are: two of them on
                    // two towers miss in different directions rather than in step.
                    Scatter = new System.Random((i + 1) * 7919),
                };
            }
        }

        private void FixedUpdate()
        {
            OnDuty = 0;

            if (_siteView == null || _director == null || _weapon == null)
            {
                return;
            }

            ReadOnlySpan<ZombieState> horde = _director.Manager.States;
            BuildSite site = _siteView.Site;
            float step = Time.fixedDeltaTime;

            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_watch[i].Until > 0f)
                {
                    _watch[i].Until -= step;
                }

                if (!Posted(i, site, out Vector2 from))
                {
                    continue;
                }

                OnDuty++;

                // Counted before the horde is looked at, so that a tower with somebody on it
                // reads as manned on a quiet night as well as a loud one.
                if (horde.Length == 0 || _watch[i].Until > 0f)
                {
                    continue;
                }

                int target = NearestTo(from, _weapon.ProjectileReach, horde);
                if (target < 0)
                {
                    continue;
                }

                Fire(i, from, horde[target].Position);
            }
        }

        /// <summary>Whether this person is on a tower right now, and where they are standing.</summary>
        private bool Posted(int which, BuildSite site, out Vector2 where)
        {
            where = Vector2.zero;

            SurvivorBody body = _bodies[which];
            if (body == null || !body.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (_watch[which].Vitals is { IsAlive: false })
            {
                return false;
            }

            PlacedBuilding? standing = body.Workplace == 0 ? null : site.Find(body.Workplace);
            if (standing is null || !IsAPost(standing.Value))
            {
                return false;
            }

            // Whether they are there is asked of the body, which is what walked; where the
            // round leaves from is asked of the drawing, which is what the player sees. On a
            // tower those are a platform apart, and a round leaving the grass at its foot
            // would be the clearest sign the two had stopped agreeing (PROJECT.md 4.2.4).
            Vector2 standingOn = body.transform.position;
            if ((standingOn - body.Post).sqrMagnitude > _postReach * _postReach)
            {
                return false;
            }

            where = body.Seen;
            return true;
        }

        /// <summary>One round, and the noise that comes with it.</summary>
        private void Fire(int which, Vector2 from, Vector2 at)
        {
            if (_bus is null)
            {
                // Looked up late: the plot can easily come up before whoever registers the bus
                // has had its Awake, and a guard who gave up on the first frame would never
                // fire a shot for the rest of the run.
                GameServices.TryGet(out _bus);
                if (_bus is null)
                {
                    return;
                }
            }

            Vector2 along = at - from;
            Vector2 straight = along.sqrMagnitude > 0.000001f ? along.normalized : Vector2.down;
            Vector2 aim = Scatter(which, straight, _weapon!.SpreadDegrees);

            _watch[which].Until = _balance!.GuardShotSeconds;
            Shots++;

            _bus.Publish(new ShotFiredEvent(
                _watch[which].ActorId,
                from + (aim * _muzzleOffset),
                aim,
                _weapon.MuzzleSpeed,
                _weapon.ProjectileLifeSeconds,
                _weapon.ProjectileRadius,
                _weapon.CreateDamage(_watch[which].ActorId)));

            // As loud as the same gun in anybody else's hands. A tower that fired silently would
            // be the one way of thinning a wave that costs the colony nothing.
            _bus.Publish(new NoiseEvent(from, _weapon.Noise, _watch[which].ActorId));
        }

        /// <summary>Scatters a guard's shot within their gun's spread, the way the MC's does.</summary>
        private Vector2 Scatter(int which, Vector2 straight, float degrees)
        {
            if (degrees <= 0f || _watch[which].Scatter is null)
            {
                return straight;
            }

            float offset = (float)((_watch[which].Scatter!.NextDouble() * 2d) - 1d) * degrees;
            return (Vector2)(Quaternion.Euler(0f, 0f, offset) * straight);
        }

        /// <summary>What one person on watch needs remembering between steps.</summary>
        private struct Watch
        {
            /// <summary>Whether they are still alive. Null when the figure has no vitals.</summary>
            public CharacterVitals? Vitals;

            /// <summary>Who their rounds belong to.</summary>
            public int ActorId;

            /// <summary>Seconds before they can fire again.</summary>
            public float Until;

            /// <summary>Their own miss, so two guards do not scatter in step.</summary>
            public System.Random? Scatter;
        }
    }
}
