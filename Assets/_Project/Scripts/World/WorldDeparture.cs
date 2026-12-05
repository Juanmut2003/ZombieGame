#nullable enable
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Core;
using ZombieGame.Core.Config;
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

        [Tooltip("Where the medkit count comes from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        /// <summary>
        /// How many doses of medicine the squad would take with it, given what is in the stores.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.3. Capped by what the colony has, because a kit the stores cannot pay
        /// for is a kit nobody packed. Taken rather than offered as a choice: one more slider
        /// before a raid is not the decision this system is about — the decision is whether to
        /// use one while something is coming down the corridor.
        /// </remarks>
        public int Medkits
        {
            get
            {
                int wanted = _balance == null ? 0 : _balance.MedkitsPacked;
                return wanted <= 0 || !GameServices.TryGet(out Stockpile? stores) || stores is null
                    ? 0
                    : Mathf.Min(wanted, stores.AmountOf(ResourceKind.Medicine));
            }
        }

        /// <summary>
        /// Which of the colony's people is coming along, counting from one, or zero for nobody.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. The colony's own number for them, which is their place in the roster:
        /// the live <c>Colony</c> is rebuilt from that list in order every time the base loads,
        /// so the number the map hands to the zone is the number the base reads on the way in.
        /// Zero by default. Taking somebody is a decision the player makes, and a squad that
        /// quietly grew a second gun would also quietly double the ammunition bill.
        /// </remarks>
        public int CompanionId { get; private set; }

        /// <summary>Who is coming along, or an empty string when the MC is going alone.</summary>
        public string CompanionName =>
            TryFindCompanion(CompanionId, out string name) ? name : string.Empty;

        /// <summary>How many people the colony could send, the MC not counted.</summary>
        public int Roster => ColonyRuns.Current?.People.Count ?? 0;

        /// <summary>
        /// Rounds the yard packs for the companion, on top of the MC's own share.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. A share each rather than one share split, because each gun has its own
        /// pockets — and that is the cost of the second gun rather than a hidden discount on it.
        /// What the MC is already carrying is taken off the store first, so the two shares cannot
        /// add up to more than the colony has.
        /// </remarks>
        public int CompanionRounds
        {
            get
            {
                int wanted = _balance == null ? 0 : _balance.RoundsPacked;
                if (CompanionId <= 0 || wanted <= 0
                    || !GameServices.TryGet(out Stockpile? stores) || stores is null)
                {
                    return 0;
                }

                int spare = stores.AmountOf(ResourceKind.Rounds) - Rounds;
                return spare <= 0 ? 0 : Mathf.Min(wanted, spare);
            }
        }

        /// <summary>
        /// Takes somebody along, or nobody when <paramref name="survivorId"/> is not one of the
        /// colony's people.
        /// </summary>
        /// <returns>True when somebody is now coming along.</returns>
        public bool TakeAlong(int survivorId)
        {
            CompanionId = TryFindCompanion(survivorId, out _) ? survivorId : 0;
            return CompanionId > 0;
        }

        /// <summary>Goes alone.</summary>
        public void GoAlone() => CompanionId = 0;

        /// <summary>
        /// Steps through the roster and then back to nobody, for a single button on the map.
        /// </summary>
        /// <remarks>
        /// A cycle rather than a list: picking one of three or four people does not need a
        /// screen of its own, and the radial order menu of §9 is where this grows up.
        /// </remarks>
        public void NextCompanion()
        {
            int people = Roster;
            CompanionId = people <= 0 || CompanionId >= people ? 0 : CompanionId + 1;
        }

        private static bool TryFindCompanion(int survivorId, out string name)
        {
            name = string.Empty;
            ColonyRun? run = ColonyRuns.Current;
            if (run is null || survivorId <= 0 || survivorId > run.People.Count)
            {
                return false;
            }

            name = run.People[survivorId - 1].Name;
            return true;
        }

        /// <summary>
        /// How much ammunition the squad drives out with: what the yard can spare, up to what
        /// a person can carry.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.3. Driving out with an empty store means driving out with a bat, and
        /// that is the point of the store existing at all.
        /// </remarks>
        public int Rounds
        {
            get
            {
                int wanted = _balance == null ? 0 : _balance.RoundsPacked;
                return wanted <= 0 || !GameServices.TryGet(out Stockpile? stores) || stores is null
                    ? 0
                    : Mathf.Min(wanted, stores.AmountOf(ResourceKind.Rounds));
            }
        }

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

            // Packed after the fuel, and paid for the same way: taken out of the yard here, so
            // that what the squad is carrying and what the colony is holding cannot disagree.
            int medkits = Medkits;
            if (medkits > 0 && GameServices.TryGet(out Stockpile? kit) && kit is not null
                && !kit.TrySpend(ResourceKind.Medicine, medkits))
            {
                medkits = 0;
            }

            // Both shares are worked out against the full store before either is taken off it:
            // CompanionRounds already allows for the MC's share, so spending the MC's first
            // would charge the colony for the same rounds twice.
            int rounds = Rounds;
            int theirRounds = CompanionRounds;
            string theirName = CompanionName;

            if (rounds > 0 && GameServices.TryGet(out Stockpile? belt) && belt is not null
                && !belt.TrySpend(ResourceKind.Rounds, rounds))
            {
                rounds = 0;
            }

            if (theirRounds > 0 && GameServices.TryGet(out Stockpile? pack) && pack is not null
                && !pack.TrySpend(ResourceKind.Rounds, theirRounds))
            {
                theirRounds = 0;
            }

            var companion = CompanionId > 0
                ? new CompanionTrip(CompanionId, theirName, theirRounds, cameHome: true)
                : default;

            trip.Leave(_homeScene, medkits, run?.Wound.Missing ?? 0f, rounds, companion);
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
