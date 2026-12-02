#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Economy;

namespace ZombieGame.Base
{
    /// <summary>
    /// The way out of the base: one trip to a zone a day.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.6. Three things have to happen in this order and nowhere else: the day's
    /// trip is spent, the colony is written down, and only then does the scene change. Capturing
    /// after the load has started is capturing a plot that may already be half unloaded, and
    /// spending the trip after the capture is how a double click sends two squads out on one day.
    /// Coming home is the other half of this and lives in <see cref="RaidReturn"/>, because the
    /// object that reads the report must be one that exists on the way in rather than one that
    /// went out with the scene.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class RaidLauncher : MonoBehaviour
    {
        [Tooltip("The plot, so that what is standing on it comes back.")]
        [SerializeField]
        private BuildSiteView? _siteView;

        [Tooltip("The people and the day count.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        [Tooltip("The night, so the squad cannot drive off while the wave is at the fence.")]
        [SerializeField]
        private NightWatch? _night;

        [Tooltip("The map the squad picks a place on.")]
        [SerializeField]
        private string _mapScene = GameScenes.WorldMap;

        [Tooltip("Where they go when there is no map to pick from.")]
        [SerializeField]
        private string _zoneScene = GameScenes.MissionTown;

        /// <summary>The run in progress, or null before one has been started.</summary>
        public ColonyRun? Run => ColonyRuns.Current;

        /// <summary>True while the squad can still go out today.</summary>
        public bool CanGo
        {
            get
            {
                if (IsNight)
                {
                    return false;
                }

                ColonyRun? run = Run;
                return run is null || run.CanRaid;
            }
        }

        /// <summary>Why the squad cannot go, in the words the button shows. Empty when they can.</summary>
        public string Why => IsNight ? "NOT TONIGHT" : CanGo ? string.Empty : "BACK TOMORROW";

        private bool IsNight => _night != null && _night.IsNight;

        /// <summary>
        /// Sends the squad out.
        /// </summary>
        /// <returns>False when they have already been out today, or there is nowhere to go.</returns>
        public bool Go()
        {
            // Checked here and not only on the button. The button is switched off with the rest
            // of the day's HUD when a night starts, but this is public and the night is the one
            // moment when driving away would unload the plot out from under a wave.
            if (IsNight)
            {
                return false;
            }

            if (_siteView == null)
            {
                Debug.LogWarning("[Raid] no plot to come back to; the squad stays in.");
                return false;
            }

            if (!GameServices.TryGet(out SceneLoader? loader) || loader is null)
            {
                Debug.LogWarning("[Raid] no scene loader — start from the Boot scene.");
                return false;
            }

            // The stores the scene is already using, so that a base opened on its own starts a
            // run around the ledger the readout is showing rather than around a second one.
            GameServices.TryGet(out Stockpile? stores);
            ColonyRun run = ColonyRuns.GetOrBegin(stores ?? new Stockpile());

            if (!run.CanRaid)
            {
                return false;
            }

            // Written down before the plot unloads, and before anything is spent: looking at
            // the map costs nothing, and the player may well come straight back. What the day
            // costs is settled where the squad actually leaves, on the map.
            run.Capture(
                _siteView.Site,
                _colony == null ? null : _colony.Colony,
                _colony == null ? run.DaysLived : _colony.DaysLived);

            // And kept, because the plot is about to unload. A squad that drives out and a
            // player who closes the game on the world map should come back to the same colony.
            ColonySaves.Keep();

            if (loader.Load(_mapScene))
            {
                return true;
            }

            // No map in this build: the old straight road out, so a base opened on its own is
            // still playable rather than a button that does nothing.
            Debug.LogWarning($"[Raid] no '{_mapScene}' to pick from; driving straight out.");

            if (!run.TrySpendTheDaysRaid())
            {
                return false;
            }

            if (!GameServices.TryGet(out RaidTrip? trip) || trip is null)
            {
                trip = new RaidTrip();
                GameServices.Replace(trip);
            }

            trip.Leave(loader.ActiveScene);
            return loader.Load(_zoneScene);
        }
    }
}
