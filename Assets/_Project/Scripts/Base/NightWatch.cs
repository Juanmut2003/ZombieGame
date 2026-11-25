#nullable enable
using System;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Core.Config;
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

        private WaveSettings _settings;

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

        private void Update()
        {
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
        /// Puts the MC's weapons in their hands, or away again.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.6: nothing on the plot is worth shooting by day, and the one mouse
        /// button is already building. By night there is, and it is not. The components are
        /// switched rather than added, so the belt is wired once when the scene is built.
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
        }
    }
}
