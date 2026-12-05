#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Events;
using ZombieGame.Economy;

namespace ZombieGame.Base
{
    /// <summary>
    /// The squad coming home: reads what the zone banked and puts it in the stores.
    /// </summary>
    /// <remarks>
    /// Read once, on the way in, and the trip is closed by the reading — so a base re-entered
    /// twice cannot be paid twice for one run. That is the whole job, and it is a component of
    /// its own rather than a few lines in <see cref="ColonyRuntime"/> because the thing that
    /// has to be remembered is "what the player should be told when they arrive", and the
    /// colony has no business holding that.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class RaidReturn : MonoBehaviour
    {
        [Tooltip("The colony, for striking out a companion who did not come home.")]
        [SerializeField]
        private ColonyRuntime? _colony;

        private EventBus? _bus;

        /// <summary>What the squad brought back in all, or zero when they did not go out.</summary>
        public int Hauled { get; private set; }

        /// <summary>What they brought back, by store.</summary>
        public IReadOnlyList<ResourceAmount> Haul { get; private set; } =
            Array.Empty<ResourceAmount>();

        /// <summary>The zone they came back from, or empty when they did not go out.</summary>
        public string From { get; private set; } = string.Empty;

        /// <summary>True once a trip has been read in, whatever it came to.</summary>
        public bool CameHome { get; private set; }

        /// <summary>Medkits the squad brought back unused, which go into the stores as medicine.</summary>
        public int MedkitsBack { get; private set; }

        /// <summary>How much health the MC came home missing.</summary>
        public float Hurt { get; private set; }

        /// <summary>Rounds still in the pockets, which go back into the stores.</summary>
        public int RoundsBack { get; private set; }

        /// <summary>Who went along, and what the zone had to say about them.</summary>
        public CompanionTrip Companion { get; private set; }

        /// <summary>Who the colony lost in the zone, or an empty string when nobody went.</summary>
        public string Lost { get; private set; } = string.Empty;

        /// <summary>
        /// Started rather than woken, because the stores are built in another component's
        /// <c>Awake</c> and there is no promised order between two of those.
        /// </summary>
        private void Start()
        {
            GameServices.TryGet(out _bus);

            if (!GameServices.TryGet(out RaidTrip? trip) || trip is null || !trip.HasReport)
            {
                return;
            }

            From = trip.ZoneName;
            MedkitsBack = trip.Medkits;
            Hurt = trip.Hurt;
            RoundsBack = trip.Rounds;
            Companion = trip.Companion;
            Haul = trip.Collect();
            Hauled = ResourceNames.Total(Haul);
            CameHome = true;

            ColonyRun? run = ColonyRuns.Current;
            if (run is null)
            {
                Debug.LogWarning("[Raid] nobody is running this colony; the haul is lost.");
                return;
            }

            run.Bank(Haul);

            // The wound is taken as read rather than added to what was already there: the zone
            // started the MC off at the health they came home with last time, so what it reports
            // is the whole of what is missing, not the latest instalment of it.
            run.Wound.SetMissing(Hurt);

            // Packed and not used. Put straight back into the stores rather than counted into
            // the haul, because the colony paid for these before the squad left: bringing your
            // own bandages home again is not a day's work and must not tick off an objective.
            if (MedkitsBack > 0)
            {
                run.Stores.Add(ResourceKind.Medicine, MedkitsBack);
            }

            // The same rule, and the one that makes a shot cost something: rounds spent are
            // gone and rounds unspent come back, so a quiet run hands most of them in and a
            // loud one hands in none. Not haul either — some of these were found in the zone,
            // but ammunition has never counted towards an objective.
            if (RoundsBack > 0)
            {
                run.Stores.Add(ResourceKind.Rounds, RoundsBack);
            }

            ReadTheCompanion(run);
        }

        /// <summary>
        /// Puts the companion's rounds back, or takes the person off the roster.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. The colony is reached through <see cref="ColonyRuntime"/> rather than
        /// through the snapshot, because losing somebody has to change the live roster the plot
        /// is drawn from — a name struck out of the save but still walking about the base would
        /// be the worst of both.
        /// </remarks>
        private void ReadTheCompanion(ColonyRun run)
        {
            if (!Companion.Exists)
            {
                return;
            }

            if (Companion.CameHome)
            {
                // Their share, by the same rule as the MC's: spent is gone, unspent comes back.
                if (Companion.Rounds > 0)
                {
                    run.Stores.Add(ResourceKind.Rounds, Companion.Rounds);
                }

                return;
            }

            Lost = Companion.Name;

            Colony? colony = _colony == null ? null : _colony.Colony;
            if (colony is null)
            {
                Debug.LogWarning(
                    $"[Raid] {Companion.Name} did not come home, but there is no colony to tell.");
                return;
            }

            // By number, which is the colony's own. The name is carried as well and checked
            // against it, so a roster that shifted while the squad was out strikes out nobody
            // rather than the wrong person.
            Survivor? gone = colony.Find(Companion.Id);
            if (gone is null || gone.Name != Companion.Name)
            {
                Debug.LogWarning(
                    $"[Raid] nobody on the roster is #{Companion.Id} {Companion.Name}; "
                    + "nobody was removed.");
                return;
            }

            colony.Lose(Companion.Id);
            _bus?.Publish(new SurvivorDiedEvent(
                Companion.Id, gone.Name, gone.Workplace, atNight: false));
        }

        /// <summary>What to say about the trip, or an empty string when there is nothing to say.</summary>
        public string Line()
        {
            if (!CameHome)
            {
                return string.Empty;
            }

            string where = string.IsNullOrEmpty(From) ? "THE RUN" : From.ToUpperInvariant();
            string what = ResourceNames.Line(Haul);
            string haul = what.Length > 0
                ? $"BACK FROM {where} WITH {what}"
                : $"BACK FROM {where} WITH NOTHING";

            // Said out loud, unlike the medkits and the rounds. Those are a number going back
            // into a store the player can read for themselves; a person who did not come home
            // is the most important thing that happened on the run, and a colony that lost
            // somebody in silence would be a colony that quietly got smaller.
            return Lost.Length > 0
                ? $"{haul}  —  {Lost.ToUpperInvariant()} DID NOT COME BACK"
                : haul;
        }
    }
}
