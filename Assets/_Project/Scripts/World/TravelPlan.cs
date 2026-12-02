#nullable enable

namespace ZombieGame.World
{
    /// <summary>Why the squad can or cannot drive to a place.</summary>
    public enum TravelVerdict
    {
        /// <summary>They can go.</summary>
        Ready = 0,

        /// <summary>Nothing is picked.</summary>
        Nowhere = 1,

        /// <summary>Picked, but there is no zone to walk about in yet.</summary>
        NothingThere = 2,

        /// <summary>Further than the colony can drive at all.</summary>
        TooFar = 3,

        /// <summary>Not enough fuel in the yard for the trip and the way back.</summary>
        NoFuel = 4,

        /// <summary>The squad has already been out today.</summary>
        BeenOutToday = 5,
    }

    /// <summary>
    /// What a trip to one place would cost, and whether it can be made.
    /// </summary>
    /// <remarks>
    /// Worked out in one place and read by both the map and the launcher, so the button that
    /// says a trip is possible and the code that takes the fuel can never disagree. Plain C#
    /// with no scene behind it, which is what lets a test drive the colony to the edge of its
    /// range without loading Europe.
    /// </remarks>
    public readonly struct TravelPlan
    {
        private TravelPlan(NodeDefinition? node, int fuel, TravelVerdict verdict)
        {
            Node = node;
            Fuel = fuel;
            Verdict = verdict;
        }

        /// <summary>Where the trip goes, or null when nothing is picked.</summary>
        public NodeDefinition? Node { get; }

        /// <summary>What the trip burns, there and back.</summary>
        public int Fuel { get; }

        /// <summary>Whether it can be made, and why not.</summary>
        public TravelVerdict Verdict { get; }

        /// <summary>True when the squad can leave.</summary>
        public bool CanGo => Verdict == TravelVerdict.Ready;

        /// <summary>Why not, in the words the map shows. Empty when they can go.</summary>
        public string Why => Verdict switch
        {
            TravelVerdict.Ready => string.Empty,
            TravelVerdict.Nowhere => "PICK A PLACE",
            TravelVerdict.NothingThere => "NOTHING THERE YET",
            TravelVerdict.TooFar => "TOO FAR",
            TravelVerdict.NoFuel => "NOT ENOUGH FUEL",
            TravelVerdict.BeenOutToday => "BACK TOMORROW",
            _ => "NO",
        };

        /// <summary>
        /// Works out what a trip would cost and whether it can be made.
        /// </summary>
        /// <param name="rules">What the road costs.</param>
        /// <param name="node">Where the squad would go.</param>
        /// <param name="fuelHeld">What is in the yard.</param>
        /// <param name="freeToday">False once the squad has been out today.</param>
        /// <remarks>
        /// The reasons are checked in the order the player would hit them, so the map says the
        /// most useful of several truths: a place out of range is out of range whether or not
        /// there is fuel for it, and a day already spent is worth saying before either.
        /// </remarks>
        public static TravelPlan For(
            TravelRules? rules, NodeDefinition? node, int fuelHeld, bool freeToday)
        {
            if (node == null || node.IsHome)
            {
                return new TravelPlan(null, 0, TravelVerdict.Nowhere);
            }

            int fuel = rules == null ? 0 : rules.FuelFor(node.Range);

            if (!freeToday)
            {
                return new TravelPlan(node, fuel, TravelVerdict.BeenOutToday);
            }

            if (!node.CanBeVisited)
            {
                return new TravelPlan(node, fuel, TravelVerdict.NothingThere);
            }

            if (rules != null && !rules.InRange(node.Range))
            {
                return new TravelPlan(node, fuel, TravelVerdict.TooFar);
            }

            if (fuelHeld < fuel)
            {
                return new TravelPlan(node, fuel, TravelVerdict.NoFuel);
            }

            return new TravelPlan(node, fuel, TravelVerdict.Ready);
        }
    }
}
