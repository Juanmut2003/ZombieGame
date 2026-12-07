#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Events;
using ZombieGame.Economy;
using ZombieGame.Missions;
using ZombieGame.Waves;

namespace ZombieGame.Characters
{
    /// <summary>
    /// The medkit in the MC's pocket: what they are carrying, and what using one costs.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. Three rules make this a decision rather than a button.
    /// It <b>takes a moment</b>, held down the way a container is searched, and walking away or
    /// letting go loses the progress — so it is a question about where the zombies are right
    /// now, not an instant undo for having been careless.
    /// It <b>makes a noise</b>, well below a shot and well above nothing, so patching up in a
    /// corridor is a different proposition from patching up in a back room.
    /// And it <b>costs the haul</b> once the packed kits are gone: the squad's own medkits are
    /// used first, and after that every dose comes out of the medicine the run is carrying home,
    /// which the objective counter is counting. Healing in the field is paid for in loot.
    /// A wound outlives the run, so this is also where the MC starts the zone at the health they
    /// came home with, and where the wound is kept current for the run to report.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerMedkit : MonoBehaviour
    {
        [Tooltip("Who is steering.")]
        [SerializeField]
        private PlayerInputReader? _input;

        [Tooltip("The health this mends.")]
        [SerializeField]
        private CharacterVitals? _vitals;

        [Tooltip("The run, for the medicine the squad is carrying home.")]
        [SerializeField]
        private MissionRunner? _runner;

        [Tooltip("Where the numbers come from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        [Tooltip("Medkits to start with when the zone is opened on its own, with no colony behind it.")]
        [SerializeField]
        [Min(0)]
        private int _medkitsOnTheirOwn = 2;

        private readonly SquadKit _kit = new();
        private EventBus? _bus;
        private float _using;
        private int _shownDoses = -1;
        private bool _shownUsing;

        /// <summary>How many doses are within reach: the packed kits plus the looted medicine.</summary>
        public int Doses => _kit.Medkits + Looted;

        /// <summary>How far through using one this is, 0 to 1.</summary>
        public float UseFraction
        {
            get
            {
                float seconds = Seconds;
                return seconds <= 0f ? 1f : Mathf.Clamp01(_using / seconds);
            }
        }

        /// <summary>True while one is being used.</summary>
        public bool IsUsing => _using > 0f;

        private float Seconds => _balance == null ? 2f : _balance.MedkitSeconds;

        private int Looted =>
            _runner == null ? 0 : _runner.Progress.CarriedOf(ResourceKind.Medicine);

        private void Awake()
        {
            if (_balance == null)
            {
                _balance = BalanceConfig.CreateDefault();
            }

            // Registered before anything asks: the run reports what is left in the pouch when it
            // ends, and the zone must not have to find this object to do it.
            GameServices.Replace(_kit);
        }

        private void OnDestroy()
        {
            if (GameServices.TryGet(out SquadKit? held) && ReferenceEquals(held, _kit))
            {
                GameServices.Unregister<SquadKit>();
            }
        }

        private void Start()
        {
            GameServices.TryGet(out _bus);

            // What the squad drove out with. A zone opened on its own — from the menu, or in the
            // editor — has no colony behind it and starts whole, with a couple of kits, so that
            // it can still be played and tested as a zone.
            if (GameServices.TryGet(out RaidTrip? trip) && trip is not null && trip.IsOut)
            {
                _kit.Pack(trip.Medkits);
                if (_vitals is not null)
                {
                    _vitals.StartHurtBy(trip.Hurt);
                }
            }
            else
            {
                _kit.Pack(_medkitsOnTheirOwn);
            }

            Note();
        }

        private void Update()
        {
            Note();
            Announce();

            if (_input is null || _vitals is null || !_vitals.IsAlive)
            {
                _using = 0f;
                return;
            }

            // Nothing to mend and nothing to mend it with are two different messages, and the
            // player should not spend two seconds finding out which one they are in.
            if (!_input.UseMedkitHeld || Doses <= 0 || _vitals.Missing <= 0f)
            {
                _using = 0f;
                return;
            }

            _using += Time.deltaTime;

            if (_using < Seconds)
            {
                return;
            }

            _using = 0f;
            UseOne();
        }

        /// <summary>
        /// Uses one dose now, from the packed kits first and the looted medicine after.
        /// </summary>
        /// <remarks>
        /// Public so that a test can take the decision without holding a key for two seconds.
        /// In play nothing calls this until the hold is finished, which is the whole cost of
        /// using one: the moment, not the button.
        /// </remarks>
        /// <returns>False when there was nothing to use.</returns>
        public bool UseOne()
        {
            if (_vitals is null)
            {
                return false;
            }

            // The squad's own kits first. Only once those are gone does a dose start costing
            // the run its haul, which is the order a player would pack the bag in anyway.
            if (!_kit.TryUseMedkit()
                && (_runner == null
                    || !_runner.Progress.TrySpend(ResourceKind.Medicine, 1)))
            {
                return false;
            }

            _vitals.Heal(_balance == null ? 35f : _balance.MedkitHeals);
            Note();

            // Heard, the way rummaging is. Tearing a wrapper open is not a shot, but a zone
            // that let the player heal in silence would let them heal anywhere.
            _bus?.Publish(new NoiseEvent(
                transform.position, _balance == null ? 0.6f : _balance.MedkitNoise));
            return true;
        }

        /// <summary>Keeps the wound current, so the run can report it the instant it ends.</summary>
        private void Note() => _kit.Note(_vitals == null ? 0f : _vitals.Missing);

        /// <summary>Tells the HUD, but only when there is something new to say.</summary>
        private void Announce()
        {
            int doses = Doses;
            bool busy = IsUsing;
            if (doses == _shownDoses && !busy && !_shownUsing)
            {
                return;
            }

            _shownDoses = doses;
            _shownUsing = busy;

            if (_bus is null)
            {
                GameServices.TryGet(out _bus);
            }

            _bus?.Publish(new MedkitChangedEvent(doses, UseFraction, busy));
        }
    }
}
