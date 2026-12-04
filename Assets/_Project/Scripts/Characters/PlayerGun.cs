#nullable enable
using UnityEngine;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Economy;
using ZombieGame.Missions;
using ZombieGame.Waves;

namespace ZombieGame.Characters
{
    /// <summary>
    /// Fires the character's gun, counts the rounds, and puts a fresh magazine in.
    /// </summary>
    /// <remarks>
    /// It announces the shot and stops there, exactly like <see cref="PlayerMelee"/>: what the
    /// round does on its way is the projectile runner's business, and who it hurts belongs to
    /// whoever owns the targets.
    /// A gun is the loudest thing in the game by a wide margin, and that is the point. Every shot
    /// is a trade — a zombie down now against a zone that knows where you are.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterFacing))]
    public sealed class PlayerGun : MonoBehaviour
    {
        /// <summary>Whose ammunition a gun is spending.</summary>
        public enum Pockets
        {
            /// <summary>The player's own. One per zone.</summary>
            TheMC = 0,

            /// <summary>The survivor who came along (PROJECT.md §9).</summary>
            TheCompanion = 1,
        }

        [Tooltip("What is on the belt. The slot in hand decides whether this fires at all.")]
        [SerializeField]
        private Loadout? _loadout;

        [Tooltip("What is being fired, when there is no belt to ask. Must be a firearm.")]
        [SerializeField]
        private WeaponDefinition? _weapon;

        [Tooltip("Where the player is pointing. Without one, rounds go where the body walks.")]
        [SerializeField]
        private PlayerAim? _aim;

        [Tooltip("Who is steering.")]
        [SerializeField]
        private PlayerInputReader? _input;

        [Tooltip(
            "Rounds in the pockets in a zone nobody was sent to: opened from the menu or in "
            + "the editor. A zone reached from the base uses what the yard packed instead.")]
        [SerializeField]
        [Min(0)]
        private int _startingReserve = 48;

        [Tooltip(
            "Whose pockets these are. The companion carries their own share, counted apart "
            + "from the MC's, because the yard packed one for each of them.")]
        [SerializeField]
        private Pockets _pockets = Pockets.TheMC;

        [Tooltip("How far in front of the character a round starts, so it clears their own body.")]
        [SerializeField]
        [Min(0f)]
        private float _muzzleOffset = 0.45f;

        private CharacterFacing _facing = null!;
        private EventBus? _bus;
        private Magazine _magazine = null!;
        private WeaponDefinition? _magazineFor;
        private bool _announcedOnce;
        private System.Random _spread = null!;
        private int _actorId;
        private float _untilNextShot;
        private float _reloadRemaining;
        private SquadKit? _kit;

        /// <summary>
        /// The firearm in hand, or null when the slot in hand is something else.
        /// </summary>
        public WeaponDefinition? Weapon
        {
            get
            {
                if (_loadout is null)
                {
                    return _weapon != null && _weapon.Kind == WeaponKind.Firearm ? _weapon : null;
                }

                WeaponDefinition? held = _loadout.Current;
                return held != null && held.Kind == WeaponKind.Firearm ? held : null;
            }
        }

        /// <summary>What is in the gun and in the pockets.</summary>
        public Magazine Ammo => _magazine;

        /// <summary>True while a magazine is going in. The gun does not fire during this.</summary>
        public bool IsReloading => _reloadRemaining > 0f;

        private void Awake()
        {
            _facing = GetComponent<CharacterFacing>();
            _actorId = ActorIds.Next();
            _spread = new System.Random(_actorId * 7919);

            RebuildMagazineIfNeeded();
        }

        /// <summary>
        /// Takes what the yard packed, and starts listening for what is lying about in the zone.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.3. Found rounds used to be published and then dropped: the container
        /// said how many were in it and nothing in the game was listening, so every box of
        /// ammunition in every armoury did nothing at all.
        /// The pockets are read in Start rather than Awake because the trip is a service and
        /// the bootstrap registers it in its own Awake.
        /// </remarks>
        private void Start()
        {
            GameServices.TryGet(out _bus);
            GameServices.TryGet(out _kit);

            if (GameServices.TryGet(out RaidTrip? trip) && trip is not null && trip.IsOut)
            {
                // Everything this person has, magazine included: a colony that could only spare
                // four rounds sends somebody out with four, not four plus a full magazine.
                // Each gun takes its own share — the MC's and the companion's were packed and
                // paid for separately, so one of them emptying its pockets leaves the other's
                // alone (PROJECT.md §9).
                int packed = _pockets == Pockets.TheCompanion
                    ? trip.Companion.Rounds
                    : trip.Rounds;

                _magazine = new Magazine(_magazine.Capacity, 0, packed);
                _magazine.Reload();
            }

            // Only the MC. The companion hears the same event on the same bus, and two guns
            // taking one box out of one cupboard would hand the zone twice the ammunition it
            // holds. The MC is the one doing the searching, so the MC gets what is found.
            if (_pockets == Pockets.TheMC)
            {
                _bus?.Subscribe<LootTakenEvent>(OnLootTaken);
            }

            NoteRounds();
            Announce();
        }

        private void OnDestroy() => _bus?.Unsubscribe<LootTakenEvent>(OnLootTaken);

        /// <summary>Rounds found in a container go straight into the pockets.</summary>
        private void OnLootTaken(LootTakenEvent loot)
        {
            if (loot.Ammo <= 0)
            {
                return;
            }

            _magazine.AddReserve(loot.Ammo);
            NoteRounds();
            Announce();
        }

        /// <summary>Everything in hand and in the pockets, which is what comes home.</summary>
        private void NoteRounds()
        {
            if (_kit is null)
            {
                return;
            }

            int carried = _magazine.Loaded + _magazine.Reserve;
            if (_pockets == Pockets.TheCompanion)
            {
                _kit.NoteCompanionRounds(carried);
            }
            else
            {
                _kit.NoteRounds(carried);
            }
        }

        /// <summary>
        /// Gives a newly drawn gun its own magazine, keeping the rounds in the pockets.
        /// </summary>
        /// <remarks>
        /// Switching weapons must not reload the one being put away, and must not carry a
        /// twelve-round count over to something that holds six. The reserve stays, because
        /// pockets belong to the character rather than to the gun — ammunition types will split
        /// it up properly once there is more than one calibre in the game.
        /// Nothing is created here. Drawing a gun used to hand out a full magazine on top of
        /// whatever was in the pockets, which was harmless while rounds were free and is a
        /// money printer now that they are the sixth store: switch to the bat and back and the
        /// zone pays for it. So what is in hand goes back in the pockets first, and the new gun
        /// is loaded out of that one pool.
        /// </remarks>
        private void RebuildMagazineIfNeeded()
        {
            WeaponDefinition? weapon = Weapon;
            if (ReferenceEquals(weapon, _magazineFor) && _magazine is not null)
            {
                return;
            }

            int capacity = weapon is not null ? weapon.MagazineSize : 1;
            _magazineFor = weapon;
            _reloadRemaining = 0f;

            if (_magazine is null)
            {
                // The first gun of a zone nobody was sent to. A zone reached from the base
                // overwrites this in Start with what the yard could spare.
                _magazine = new Magazine(capacity, capacity, _startingReserve);
                Announce();
                return;
            }

            int pool = _magazine.Loaded + _magazine.Reserve;
            int loaded = Mathf.Min(capacity, pool);

            _magazine = new Magazine(capacity, loaded, pool - loaded);
            NoteRounds();
            Announce();
        }

        private void Update()
        {
            // The opening count goes out here rather than in Start, where a HUD that subscribes
            // in its own Start would miss it and sit blank until the first shot.
            if (!_announcedOnce)
            {
                _announcedOnce = true;
                Announce();
            }

            RebuildMagazineIfNeeded();

            if (_untilNextShot > 0f)
            {
                _untilNextShot -= Time.deltaTime;
            }

            if (_reloadRemaining > 0f)
            {
                _reloadRemaining -= Time.deltaTime;
                if (_reloadRemaining <= 0f)
                {
                    _magazine.Reload();
                    Announce();
                }

                return;
            }

            if (_input is null)
            {
                return;
            }

            if (_input.ReloadPressed)
            {
                TryReload();
                return;
            }

            // Held, not pressed: a pistol still fires once per cooldown, but holding the button is
            // what an automatic weapon will want and it costs nothing to support now.
            if (_input.AttackHeld)
            {
                TryFire();
            }
        }

        /// <summary>
        /// Fires one round if the gun is ready and loaded.
        /// </summary>
        /// <returns>False when it was on cooldown, unarmed, reloading or empty.</returns>
        public bool TryFire()
        {
            WeaponDefinition? weapon = Weapon;
            if (weapon is null || IsReloading || _untilNextShot > 0f)
            {
                return false;
            }

            if (!_magazine.TryFire())
            {
                // Empty. Reloading starts on its own, because the alternative is a player holding
                // a dead trigger and wondering what broke.
                TryReload();
                return false;
            }

            _untilNextShot = weapon.CooldownSeconds;

            Vector2 pointing = _aim is not null ? _aim.Direction : _facing.Direction;
            Vector2 aim = Spread(pointing, weapon.SpreadDegrees);
            Vector2 muzzle = (Vector2)transform.position + (aim * _muzzleOffset);

            _bus?.Publish(new ShotFiredEvent(
                _actorId,
                muzzle,
                aim,
                weapon.MuzzleSpeed,
                weapon.ProjectileLifeSeconds,
                weapon.ProjectileRadius,
                weapon.CreateDamage(_actorId)));

            // The loudest thing the player can do, and the whole reason stealth exists.
            _bus?.Publish(new NoiseEvent(transform.position, weapon.Noise, _actorId));

            Announce();
            return true;
        }

        /// <summary>Starts putting a fresh magazine in.</summary>
        /// <returns>False when the gun is full, the pockets are empty, or one is already going in.</returns>
        public bool TryReload()
        {
            WeaponDefinition? weapon = Weapon;
            if (weapon is null || IsReloading || !_magazine.CanReload)
            {
                return false;
            }

            _reloadRemaining = weapon.ReloadSeconds;
            Announce();
            return true;
        }

        /// <summary>Scatters a shot within the weapon's spread.</summary>
        private Vector2 Spread(Vector2 aim, float degrees)
        {
            Vector2 straight = aim.sqrMagnitude > 0.000001f ? aim.normalized : Vector2.right;
            if (degrees <= 0f)
            {
                return straight;
            }

            float offset = (float)((_spread.NextDouble() * 2d) - 1d) * degrees;
            return (Vector2)(Quaternion.Euler(0f, 0f, offset) * straight);
        }

        private void Announce()
        {
            NoteRounds();

            // The HUD's ammunition readout is the player's own gun. The companion's gun lives on
            // the same bus and announcing from both would leave the corner of the screen
            // flickering between two counts, neither of them the one the player is holding.
            _bus?.Publish(new AmmoChangedEvent(
                _magazine.Loaded,
                _magazine.Reserve,
                IsReloading,
                isPlayer: _pockets == Pockets.TheMC));
        }
    }
}
