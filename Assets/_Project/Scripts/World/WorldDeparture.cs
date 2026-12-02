#nullable enable
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Core;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Core.Travel;
using ZombieGame.Economy;

namespace ZombieGame.World
{
    /// <summary>
    /// Leaving the map for a zone: what the road costs, taken in one place.
    /// </summary>
    /// <remarks>
    /// The map is where a trip is actually decided, so it is where the day and the fuel are
    /// spent. Three things happen in this order and nowhere else: the day's trip is spent, the
    /// fuel is taken out of the yard, and only then does the scene change — a trip that loaded
    /// first and charged afterwards would be free to anybody who clicked twice.
    /// The way home is recorded as the base rather than as the map, because the squad comes
    /// back to the colony and not to a picture of Europe.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class WorldDeparture : MonoBehaviour
    {
        [Tooltip("The map and what the road costs.")]
        [SerializeField]
        private WorldAtlas? _atlas;

        [Tooltip("The scene the squad comes home to.")]
        [SerializeField]
        private string _homeScene = GameScenes.Base;

        /// <summary>What the colony is holding, or zero when there is no ledger yet.</summary>
        public int Fuel =>
            GameServices.TryGet(out Stockpile? stores) && stores is not null
                ? stores.AmountOf(ResourceKind.Fuel)
                : 0;

        /// <summary>True while the squad has a trip left today.</summary>
        public bool FreeToday
        {
            get
            {
                ColonyRun? run = ColonyRuns.Current;
                return run is null || run.CanRaid;
            }
        }

        /// <summary>What a trip to <paramref name="node"/> would cost and whether it can be made.</summary>
        public TravelPlan Plan(NodeDefinition? node) =>
            TravelPlan.For(_atlas == null ? null : _atlas.Rules, node, Fuel, FreeToday);

        /// <summary>
        /// Sends the squad to a place on the map.
        /// </summary>
        /// <returns>False when the trip cannot be made, with nothing spent.</returns>
        public bool Leave(NodeDefinition? node)
        {
            TravelPlan plan = Plan(node);
            if (!plan.CanGo || plan.Node == null)
            {
                return false;
            }

            if (!GameServices.TryGet(out SceneLoader? loader) || loader is null)
            {
                Debug.LogWarning("[World] no scene loader — start from the Boot scene.");
                return false;
            }

            ColonyRun? run = ColonyRuns.Current;
            if (run is not null && !run.TrySpendTheDaysRaid())
            {
                return false;
            }

            if (GameServices.TryGet(out Stockpile? stores) && stores is not null
                && !stores.TrySpend(ResourceKind.Fuel, plan.Fuel))
            {
                // Checked twice on purpose: the plan was made when the map was drawn, and the
                // yard is the only thing that knows what is in it right now.
                return false;
            }

            if (GameServices.TryGet(out WorldTravel? travel) && travel is not null)
            {
                travel.GoTo(plan.Node.Id);
            }

            if (!GameServices.TryGet(out RaidTrip? trip) || trip is null)
            {
                trip = new RaidTrip();
                GameServices.Replace(trip);
            }

            trip.Leave(_homeScene);
            return loader.Load(plan.Node.ZoneScene);
        }

        /// <summary>Goes back to the colony without going anywhere.</summary>
        public bool GoHome()
        {
            if (!GameServices.TryGet(out SceneLoader? loader) || loader is null)
            {
                return false;
            }

            return loader.Load(_homeScene);
        }
    }
}
