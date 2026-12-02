#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Events;
using ZombieGame.Economy;
using ZombieGame.Waves;

namespace ZombieGame.Base
{
    /// <summary>
    /// What happens between one day and the next: they come up the road, and the colony holds
    /// the plot until morning.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.6 and §6. The base is turn-shaped by day and real time by night, and this
    /// is the hinge: pressing END DAY no longer turns the day over, it starts the night. The day
    /// only resolves once the last of them is down, so what the colony eats and grows is settled
    /// by a night that actually happened.
    /// The wave itself is <see cref="WaveSchedule"/>; who is still standing is the horde's own
    /// count. Nothing here knows how a zombie walks or how a day resolves — it starts one and
    /// waits for the other.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class NightWatch : MonoBehaviour
    {
        [Tooltip("The colony whose day this ends.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("The horde. Without one the night is over before it starts.")]
        [SerializeField]
        private ZombieDirector? _director;

        [Tooltip("Where the road meets the plot: the lane they walk in along.")]
        [SerializeField]
        private Vector2 _lane;

        [Tooltip("Where the wave numbers come from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        [Tooltip("What is put away while the fighting is on. Building is a daytime job.")]
        [SerializeField]
        private BuildPlacer? _placer;

        [Tooltip("What the MC carries, switched on for the night and off again at dawn.")]
        [SerializeField]
        private MonoBehaviour[] _weapons = Array.Empty<MonoBehaviour>();

        [Tooltip("Everything the colony reads by day. Switched off for the night.")]
        [SerializeField]
        private GameObject? _dayHud;

        [Tooltip("What answers a click by day — the job ring, the building menu. Off at night.")]
        [SerializeField]
        private MonoBehaviour[] _dayHands = Array.Empty<MonoBehaviour>();

        [Tooltip("What the MC needs to see while fighting, and only then.")]
        [SerializeField]
        private GameObject? _nightHud;

        [Tooltip("Who is standing on the plot, so the night knows when the MC goes down.")]
        [SerializeField]
        private ColonyQuarries? _crowd;

        [Tooltip("The stores the wave helps itself to when the plot is overrun.")]
        [SerializeField]
        private ColonyStockpile? _stores;

        private readonly List<string> _taken = new();
        private readonly List<string> _wrecked = new();
        private WaveSettings _settings;
        private EventBus? _bus;

        /// <summary>Whether the fighting is on.</summary>
        public bool IsNight { get; private set; }

        /// <summary>Which night this is, counting the first as one.</summary>
        public int Night { get; private set; }

        /// <summary>How many walked in when it started.</summary>
        public int Arrived { get; private set; }

        /// <summary>How many are still standing.</summary>
        public int Left => _director == null ? 0 : _director.Manager.Count;

        /// <summary>Raised the moment the last of them goes down, before the day resolves.</summary>
        public event Action? NightEnded;

        /// <summary>True when the last night was lost rather than held.</summary>
        public bool Overrun { get; private set; }

        /// <summary>How many were still standing when the plot was overrun.</summary>
        public int BrokeThrough { get; private set; }

        /// <summary>Food the last breach cost. Zero when the plot held.</summary>
        public int FoodLost { get; private set; }

        /// <summary>Materials the last breach cost. Zero when the plot held.</summary>
        public int MaterialsLost { get; private set; }

        /// <summary>
        /// Who the last night took, in the order they fell. Empty when everybody held.
        /// </summary>
        /// <remarks>
        /// Kept past dawn on purpose: the morning line is the only place the player is told, and
        /// clearing it when the fighting stops would mean the night's one piece of news lasts a
        /// single frame. It is cleared when the next night starts instead.
        /// </remarks>
        public IReadOnlyList<string> Taken => _taken;

        /// <summary>
        /// What the wave chewed through last night, in the order it went. PROJECT.md 4.2.4.
        /// </summary>
        /// <remarks>
        /// Kept past dawn for the same reason the dead are: the morning line is where the player
        /// finds out, and a plot with a hole in its ring that nobody mentioned is a plot the
        /// player walks into the next night still thinking it is walled.
        /// </remarks>
        public IReadOnlyList<string> Wrecked => _wrecked;

        /// <summary>What the next night is likely to bring, for the panel to say.</summary>
        public string Estimate => WaveSchedule.Estimate(NextNight(), _settings);

        private void Awake()
        {
            if (_balance == null)
            {
                Debug.LogWarning($"[Night] {name} has no BalanceConfig; using the defaults.");
                _balance = BalanceConfig.CreateDefault();
            }

            _settings = new WaveSettings(
                _balance.FirstNightZombies,
                _balance.ZombiesPerNight,
                _balance.MostZombiesPerNight);

            Carry(false);
        }

        /// <summary>
        /// Ends the day: starts the night, or turns the day straight over when there is nobody
        /// to fight.
        /// </summary>
        /// <remarks>
        /// A scene with no horde in it — the sandbox, a test that only cares about the economy —
        /// has to go on working exactly as it did, which is why a missing director is a quiet
        /// morning rather than a warning.
        /// </remarks>
        public void EndDay()
        {
            if (IsNight)
            {
                return;
            }

            // Yesterday's dead are yesterday's news the moment a new wave is on the road.
            _taken.Clear();
            _wrecked.Clear();
            Overrun = false;
            BrokeThrough = 0;
            FoodLost = 0;
            MaterialsLost = 0;

            Night = NextNight();
            int wanted = WaveSchedule.ArrivingOn(Night, _settings);
            Arrived = _director == null
                ? 0
                : _director.SpawnAt(_lane, wanted, _balance!.LaneSpread);

            if (Arrived <= 0)
            {
                Morning();
                return;
            }

            IsNight = true;
            Carry(true);

            // Nothing goes up while they are coming up the road. The mouse button is the swing
            // now, and a plan laid down in the dark would be laid down by the same click that
            // was meant to be a swing.
            if (_placer != null)
            {
                _placer.Hold(null);
                _placer.Barred = true;
            }
        }

        private void OnEnable()
        {
            if (GameServices.TryGet(out _bus) && _bus is not null)
            {
                _bus.Subscribe<SurvivorDiedEvent>(OnSurvivorDied);
                _bus.Subscribe<StructureBrokenEvent>(OnStructureBroken);
            }

            if (_crowd != null)
            {
                _crowd.McWentDown += OnMcWentDown;
            }
        }

        private void OnDisable()
        {
            _bus?.Unsubscribe<SurvivorDiedEvent>(OnSurvivorDied);
            _bus?.Unsubscribe<StructureBrokenEvent>(OnStructureBroken);
            _bus = null;

            if (_crowd != null)
            {
                _crowd.McWentDown -= OnMcWentDown;
            }
        }

        /// <summary>
        /// The plot is overrun: the night stops here, and the rest of the wave helps itself.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §3.4 on Survival and §6. The player is down, so the half of the night
        /// that was never fought has to be settled rather than simply skipped — otherwise
        /// going down is the cheapest way to end a night, and a wave of forty is survived by
        /// walking into it. What is still standing takes food and wrecks materials, by the
        /// number of them, and the colony wakes up poorer.
        /// The wave is cleared afterwards: dawn is what drives them off, and leaving them on
        /// the plot would hand the next night a crowd it never spawned.
        /// </remarks>
        private void OnMcWentDown()
        {
            if (!IsNight)
            {
                return;
            }

            Overrun = true;
            BrokeThrough = Left;

            if (_balance != null && _stores != null && BrokeThrough > 0)
            {
                FoodLost = Take(ResourceKind.Food, BrokeThrough * _balance.FoodLostPerBreach);
                MaterialsLost = Take(
                    ResourceKind.Materials, BrokeThrough * _balance.MaterialsLostPerBreach);
            }

            _director?.Manager.Clear();

            // On their feet again, nowhere near whole. Before the day resolves, so that a
            // colony waking up to a ruined larder still has somebody to run it.
            _crowd?.ReviveTheMc(_balance == null ? 0.25f : _balance.ReviveFraction);

            IsNight = false;
            NightEnded?.Invoke();
            Morning();
        }

        /// <summary>Takes what is there, and says how much that was.</summary>
        private int Take(ResourceKind kind, int wanted)
        {
            if (_stores is null || wanted <= 0)
            {
                return 0;
            }

            Stockpile held = _stores.Stockpile;
            int taken = Mathf.Min(wanted, held.AmountOf(kind));
            held.Set(kind, held.AmountOf(kind) - taken);
            return taken;
        }

        /// <summary>Writes down who the wave took, for the morning to report.</summary>
        private void OnSurvivorDied(SurvivorDiedEvent died)
        {
            if (died.AtNight)
            {
                _taken.Add(died.Name);
            }
        }

        /// <summary>Writes down what the wave chewed through, for the morning to report.</summary>
        private void OnStructureBroken(StructureBrokenEvent broken)
        {
            if (broken.AtNight)
            {
                _wrecked.Add(broken.Name);
            }
        }

        private void Update()
        {
            // Fetched here rather than only in OnEnable: the bootstrap that registers the bus
            // lives in the same scene, and the order of two objects' Awake is not something to
            // rely on. The first frame with a bus is the one this catches up on.
            if (_bus is null && GameServices.TryGet(out _bus) && _bus is not null)
            {
                _bus.Subscribe<SurvivorDiedEvent>(OnSurvivorDied);
                _bus.Subscribe<StructureBrokenEvent>(OnStructureBroken);
            }

            if (!IsNight || Left > 0)
            {
                return;
            }

            IsNight = false;
            NightEnded?.Invoke();
            Morning();
        }

        /// <summary>Hands the plot back: weapons away, building on, and the day turns over.</summary>
        private void Morning()
        {
            Carry(false);
            if (_placer != null)
            {
                _placer.Barred = false;
            }

            if (_colony != null)
            {
                _colony.EndDay();
            }
        }

        private int NextNight() =>
            _colony == null ? Mathf.Max(1, Night + 1) : _colony.DaysLived + 1;

        /// <summary>
        /// Puts the MC's weapons in their hands, or away again, and the colony with them.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.6: nothing on the plot is worth shooting by day, and the one mouse
        /// button is already building. By night there is, and it is not. The components are
        /// switched rather than added, so the belt is wired once when the scene is built.
        /// The colony goes away for the same reason the weapons come out. A night played with
        /// the stores, the task card, the roster and two buttons still on screen is a night
        /// played in a management screen, and a button that sends the squad out while the wave
        /// is at the fence is a way to lose the base by misclick. What is left is what somebody
        /// holding a bat needs: their health, and how many are still standing.
        /// </remarks>
        private void Carry(bool armed)
        {
            foreach (MonoBehaviour weapon in _weapons)
            {
                if (weapon != null)
                {
                    weapon.enabled = armed;
                }
            }

            foreach (MonoBehaviour hand in _dayHands)
            {
                if (hand != null)
                {
                    hand.enabled = !armed;
                }
            }

            if (_dayHud != null)
            {
                _dayHud.SetActive(!armed);
            }

            if (_nightHud != null)
            {
                _nightHud.SetActive(armed);
            }
        }
    }
}
