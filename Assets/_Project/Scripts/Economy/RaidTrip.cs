#nullable enable
using System;
using System.Collections.Generic;

namespace ZombieGame.Economy
{
    /// <summary>
    /// One trip out of the base: where home is, and what the squad came back with.
    /// </summary>
    /// <remarks>
    /// The handshake between a base and a zone, and deliberately the smallest one that works.
    /// A zone must not know what a colony is — the whole point of PROJECT.md §8 is that a mission
    /// is the same mission wherever it was started from — and a colony must not have to reach
    /// into a zone to find out how it went. So the two share a few fields and nothing else: the
    /// base says where to come back to, the zone says what it banked, and the base reads that on
    /// the way in.
    /// Here beside the stores rather than in <c>Core</c>, where it began, because what it carries
    /// is stores. The base layer and the mission layer cannot see each other, and this is the
    /// lowest assembly both of them can see that knows what a resource is.
    /// Lives in the service locator rather than in a scene, because it has to survive the two
    /// scene loads that are the entire reason it exists.
    /// </remarks>
    public sealed class RaidTrip
    {
        private readonly List<ResourceAmount> _haul = new();

        /// <summary>True while the squad is out and a zone owes the base an answer.</summary>
        public bool IsOut { get; private set; }

        /// <summary>The scene to come back to. Empty when nobody is out.</summary>
        public string HomeScene { get; private set; } = string.Empty;

        /// <summary>True once a zone has reported in and the base has not read it yet.</summary>
        public bool HasReport { get; private set; }

        /// <summary>What the squad got out with in all. Zero for a run that went badly.</summary>
        public int Hauled { get; private set; }

        /// <summary>What they got out with, by store.</summary>
        public IReadOnlyList<ResourceAmount> Haul => _haul;

        /// <summary>The zone's name, for the line the base shows on the way in.</summary>
        public string ZoneName { get; private set; } = string.Empty;

        /// <summary>
        /// Medkits in the squad's hands: what was packed on the way out, what is left on the
        /// way in.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.3. Carried rather than looked up, because a zone must not know what a
        /// colony is — the same reason the haul is carried. What goes out is paid for at the
        /// yard; what comes back is whatever the run did not need.
        /// </remarks>
        public int Medkits { get; private set; }

        /// <summary>
        /// How much of the MC's health is missing: on the way out, and again on the way in.
        /// </summary>
        /// <remarks>
        /// Missing rather than left, the same way <c>Wound</c> keeps it, so that a zone opened
        /// on its own starts a whole character instead of a dead one.
        /// </remarks>
        public float Hurt { get; private set; }

        /// <summary>
        /// Rounds in the squad's pockets: packed on the way out, left over on the way in.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §4.3. Kit, not haul, which is why it rides here beside the medkits
        /// rather than in <see cref="Haul"/>: a box of ammunition does not help a run that was
        /// sent for forty supplies, it only lets the player keep shooting.
        /// </remarks>
        public int Rounds { get; private set; }

        /// <summary>
        /// The survivor who came along, and what the zone has to say about them.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. Default — <see cref="CompanionTrip.Exists"/> false — for a run the MC
        /// made alone, which is still every run the player does not deliberately bring somebody
        /// on. Medicine is not split here because the bag is the squad's, not a person's.
        /// </remarks>
        public CompanionTrip Companion { get; private set; }

        /// <summary>Sends the squad out, and says where they are coming back to.</summary>
        /// <param name="homeScene">The scene to come back to.</param>
        /// <param name="medkits">How many medkits were packed at the yard.</param>
        /// <param name="hurt">How much health the MC is already missing.</param>
        /// <param name="rounds">How much ammunition was packed at the yard.</param>
        /// <param name="companion">Who came along, or default when the MC went alone.</param>
        public void Leave(
            string homeScene,
            int medkits = 0,
            float hurt = 0f,
            int rounds = 0,
            CompanionTrip companion = default)
        {
            IsOut = true;
            HomeScene = homeScene;
            HasReport = false;
            Hauled = 0;
            ZoneName = string.Empty;
            Medkits = medkits < 0 ? 0 : medkits;
            Hurt = hurt < 0f ? 0f : hurt;
            Rounds = rounds < 0 ? 0 : rounds;
            Companion = companion;
            _haul.Clear();
        }

        /// <summary>
        /// The zone reporting what it banked.
        /// </summary>
        /// <remarks>
        /// Ignored when nobody is out: a mission zone played on its own, from the menu or in the
        /// editor, ends the same way and must not post a haul to a colony that never sent it.
        /// </remarks>
        /// <param name="zoneName">What the zone was called, for the line on the way in.</param>
        /// <param name="haul">What was banked.</param>
        /// <param name="medkitsLeft">
        /// Medkits still in the squad's hands. A run that ended badly reports none, the same
        /// rule the haul follows: what was taken out and not used is lost with everything else.
        /// </param>
        /// <param name="hurt">How much health the MC is missing as they get in the vehicle.</param>
        /// <param name="roundsLeft">
        /// Ammunition still in the pockets, which follows the same rule as the medkits: a run
        /// that ended badly reports none.
        /// </param>
        /// <param name="companionRoundsLeft">
        /// What is left in the companion's own pockets. Ignored when nobody came along.
        /// </param>
        /// <param name="companionCameHome">
        /// Whether the companion walked out with the squad. False costs the colony the person,
        /// so a zone says it only when it has watched one go down — never as a default for a
        /// run it could not account for.
        /// </param>
        public void Report(
            string zoneName,
            IReadOnlyList<ResourceAmount>? haul,
            int medkitsLeft = 0,
            float hurt = 0f,
            int roundsLeft = 0,
            int companionRoundsLeft = 0,
            bool companionCameHome = true)
        {
            if (!IsOut)
            {
                return;
            }

            HasReport = true;
            ZoneName = zoneName;
            Medkits = medkitsLeft < 0 ? 0 : medkitsLeft;
            Hurt = hurt < 0f ? 0f : hurt;
            Rounds = roundsLeft < 0 ? 0 : roundsLeft;

            if (Companion.Exists)
            {
                Companion = Companion.AsReported(companionRoundsLeft, companionCameHome);
            }

            _haul.Clear();
            if (haul is not null)
            {
                foreach (ResourceAmount amount in haul)
                {
                    if (amount.Amount > 0)
                    {
                        _haul.Add(amount);
                    }
                }
            }

            Hauled = ResourceNames.Total(_haul);
        }

        /// <summary>
        /// The base reading the report on the way in, and closing the trip.
        /// </summary>
        /// <returns>What to add to the stores. Empty when there was nothing to read.</returns>
        public IReadOnlyList<ResourceAmount> Collect()
        {
            if (!HasReport)
            {
                return Array.Empty<ResourceAmount>();
            }

            var haul = _haul.ToArray();
            IsOut = false;
            HasReport = false;
            HomeScene = string.Empty;
            _haul.Clear();
            Hauled = 0;
            return haul;
        }
    }
}
