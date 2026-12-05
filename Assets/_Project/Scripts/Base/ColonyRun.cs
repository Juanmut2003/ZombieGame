#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.Core.Saving;
using ZombieGame.Economy;

namespace ZombieGame.Base
{
    /// <summary>
    /// A colony between scenes: its stores, its people, its buildings and its days.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.6. A raid unloads the base scene, and everything the base scene owns goes
    /// with it — the plot is rebuilt in <c>Awake</c>, the colony in <c>Start</c>, the stores from
    /// a config. Without something that outlives both loads, coming home means arriving at a
    /// brand new colony with the same name.
    /// What is kept here is a snapshot and not the live objects. Holding the live
    /// <see cref="BuildSite"/> would mean holding a grid measured from an origin that belongs to
    /// a scene which no longer exists; a list of what stood where is portable, and it is also
    /// the shape a save file wants, which is where this goes next.
    /// The stores are the exception and are the live ledger: there is nothing scene-shaped about
    /// a count of four numbers, and a snapshot of them would only be a copy to keep in step.
    /// </remarks>
    public sealed class ColonyRun : ISaveable
    {
        private readonly List<BuildingRecord> _buildings = new();
        private readonly List<SurvivorRecord> _people = new();

        private readonly ColonyLedger _ledger;

        /// <param name="ledger">The stores the whole run spends out of.</param>
        public ColonyRun(ColonyLedger ledger) => _ledger = ledger;

        /// <summary>One building, as something a scene can be rebuilt from.</summary>
        public readonly struct BuildingRecord
        {
            public BuildingRecord(
                string what, Vector2Int cell, BuildingFootprint footprint, int level)
            {
                What = what;
                Cell = cell;
                Footprint = footprint;
                Level = level;
            }

            /// <summary>The display name of what it is, which is how it is found again.</summary>
            public string What { get; }

            /// <summary>The cell its bottom-left corner stands on.</summary>
            public Vector2Int Cell { get; }

            /// <summary>How much ground it covers as it stands, already turned if it was.</summary>
            public BuildingFootprint Footprint { get; }

            /// <summary>Which rung of its ladder it has reached.</summary>
            public int Level { get; }
        }

        /// <summary>One person, and where they were working.</summary>
        public readonly struct SurvivorRecord
        {
            public SurvivorRecord(string name, int workplace)
            {
                Name = name;
                Workplace = workplace;
            }

            /// <summary>What everybody calls them.</summary>
            public string Name { get; }

            /// <summary>The building they were working in, or zero.</summary>
            public int Workplace { get; }
        }

        /// <summary>The run's stores. The same object from the menu to the end.</summary>
        public Stockpile Stores => _ledger.Stores;

        /// <summary>
        /// How badly the MC is hurt. The same wound from one run to the next.
        /// </summary>
        /// <remarks>
        /// Here rather than on the character, because the character is a scene object that is
        /// built fresh in every zone and thrown away with it. This is the thing the player is
        /// actually spending when they open one more container.
        /// </remarks>
        public Wound Wound { get; } = new();

        /// <summary>How many days the colony has lived through.</summary>
        public int DaysLived { get; private set; }

        /// <summary>How many supplies have been brought home over the whole run.</summary>
        public int Hauled { get; private set; }

        /// <summary>True once there is a colony to come back to.</summary>
        public bool HasSnapshot { get; private set; }

        /// <summary>What was standing on the plot, in the order it went up.</summary>
        public IReadOnlyList<BuildingRecord> Buildings => _buildings;

        /// <summary>Who was living here, in the order they arrived.</summary>
        public IReadOnlyList<SurvivorRecord> People => _people;

        /// <summary>
        /// The day the squad last went out, or zero when they never have.
        /// </summary>
        /// <remarks>
        /// A day number rather than a flag that something has to remember to clear. A flag is
        /// one missed reset away from a colony that can never raid again, and that bug only
        /// shows itself on the second day.
        /// </remarks>
        public int LastRaidDay { get; private set; }

        /// <summary>The calendar day the colony is on. Counts from one.</summary>
        public int Today => DaysLived + 1;

        /// <summary>True while the squad can still go out today. One trip a day.</summary>
        public bool CanRaid => LastRaidDay != Today;

        /// <summary>Counts a day that has been resolved.</summary>
        public void DayPassed() => DaysLived++;

        /// <summary>Spends today's trip out.</summary>
        /// <returns>False when the squad has already been out today.</returns>
        public bool TrySpendTheDaysRaid()
        {
            if (!CanRaid)
            {
                return false;
            }

            LastRaidDay = Today;
            return true;
        }

        /// <summary>
        /// Puts a haul into the stores, store by store, and remembers it came home.
        /// </summary>
        /// <remarks>
        /// <see cref="Hauled"/> counts the whole haul and not the salvage in it, because what
        /// the opening objectives ask for is a quantity brought back (PROJECT.md §4.6) and a
        /// run that came home with nothing but water has done what it was asked.
        /// </remarks>
        public void Bank(IReadOnlyList<ResourceAmount>? haul)
        {
            if (haul is null)
            {
                return;
            }

            foreach (ResourceAmount amount in haul)
            {
                if (amount.Amount <= 0)
                {
                    continue;
                }

                Hauled += amount.Amount;
                Stores.Add(amount.Kind, amount.Amount);
            }
        }

        /// <summary>Puts salvage into the stores, for a zone with no loot table behind it.</summary>
        public void Bank(int supplies) =>
            Bank(new[] { new ResourceAmount(ResourceKind.Materials, supplies) });

        /// <summary>Writes down the colony as it stands, so that it can be put back.</summary>
        public void Capture(BuildSite site, Colony? colony, int daysLived)
        {
            _buildings.Clear();
            _people.Clear();

            foreach (PlacedBuilding building in site.Buildings)
            {
                _buildings.Add(new BuildingRecord(
                    building.Definition == null ? string.Empty : building.Definition.DisplayName,
                    building.Cell,
                    building.Footprint,
                    building.Level));
            }

            if (colony is not null)
            {
                foreach (Survivor survivor in colony.People)
                {
                    _people.Add(new SurvivorRecord(survivor.Name, survivor.Workplace));
                }
            }

            DaysLived = daysLived;
            HasSnapshot = true;
        }

        /// <summary>
        /// Puts the colony back onto a freshly built plot.
        /// </summary>
        /// <remarks>
        /// In the order it was captured, which is what makes the numbers line up again: the site
        /// hands out building numbers in the order things are placed, and a survivor remembers
        /// the number of the building they worked in. Restore them out of order and the farmhand
        /// turns up in the armoury.
        /// A building whose definition is no longer in the catalogue is dropped rather than
        /// guessed at, and anybody who worked in it simply comes back idle.
        /// </remarks>
        /// <returns>The numbers of the buildings that went back up.</returns>
        public List<int> Restore(
            BuildSite site, Colony colony, IReadOnlyList<BuildingDefinition> catalogue)
        {
            var raised = new List<int>();
            foreach (BuildingRecord record in _buildings)
            {
                BuildingDefinition? what = Match(catalogue, record.What);
                if (what == null)
                {
                    Debug.LogWarning(
                        $"[Run] nothing in the catalogue is called {record.What}; it is gone.");
                    continue;
                }

                if (site.TryRestore(record.Footprint, record.Cell, what, record.Level, out int id))
                {
                    raised.Add(id);
                }
            }

            foreach (SurvivorRecord record in _people)
            {
                Survivor survivor = colony.AddFounder(record.Name);
                if (record.Workplace != 0)
                {
                    colony.Assign(survivor.Id, record.Workplace);
                }
            }

            return raised;
        }

        /// <summary>What this system is called inside a save file. Never rename it.</summary>
        public string SaveKey => "colony";

        /// <summary>The shape this hands out and takes back.</summary>
        public Type StateType => typeof(ColonyState);

        /// <summary>
        /// Writes the colony down flat.
        /// </summary>
        /// <remarks>
        /// Captures what is already in the snapshot rather than reaching into the live scene.
        /// The snapshot is taken whenever the base is left, so by the time anybody saves, this
        /// is the colony; asking the scene instead would mean saving nothing at all from the
        /// world map, where there is no plot loaded to ask.
        /// </remarks>
        public object CaptureState()
        {
            var state = new ColonyState
            {
                daysLived = DaysLived,
                hauled = Hauled,
                lastRaidDay = LastRaidDay,
                hurt = Wound.Missing,
            };

            foreach (BuildingRecord building in _buildings)
            {
                state.buildings.Add(new BuildingState
                {
                    what = building.What,
                    column = building.Cell.x,
                    row = building.Cell.y,
                    width = building.Footprint.Width,
                    height = building.Footprint.Height,
                    level = building.Level,
                });
            }

            foreach (SurvivorRecord person in _people)
            {
                state.people.Add(new SurvivorState
                {
                    name = person.Name,
                    workplace = person.Workplace,
                });
            }

            // Counted off the stockpile's own number of kinds, which a test already holds
            // against the enum. A save that wrote three of four stores would come back looking
            // like a colony that had spent the fourth.
            for (int kind = 0; kind < Stockpile.Kinds; kind++)
            {
                state.stores.Add(new StoreState
                {
                    kind = kind,
                    amount = Stores.AmountOf((ResourceKind)kind),
                });
            }

            return state;
        }

        /// <summary>
        /// Puts a written-down colony back.
        /// </summary>
        /// <remarks>
        /// This only refills the snapshot; the plot itself is rebuilt by the base scene from it,
        /// through exactly the same path a squad coming home from a raid takes. One way back in
        /// rather than two is what stops a loaded game and a returned raid from drifting apart.
        /// </remarks>
        public void RestoreState(object state)
        {
            if (state is not ColonyState saved)
            {
                return;
            }

            _buildings.Clear();
            _people.Clear();

            foreach (BuildingState building in saved.buildings)
            {
                _buildings.Add(new BuildingRecord(
                    building.what,
                    new Vector2Int(building.column, building.row),
                    new BuildingFootprint(building.width, building.height),
                    building.level));
            }

            foreach (SurvivorState person in saved.people)
            {
                _people.Add(new SurvivorRecord(person.name, person.workplace));
            }

            foreach (StoreState store in saved.stores)
            {
                Stores.Set((ResourceKind)store.kind, store.amount);
            }

            // The stores are now the ones from the file, so the ledger must count as a colony
            // that has already been opened. The base scene fills an unopened ledger from the
            // balance config as it comes up, and would otherwise hand a colony restored on day
            // forty its starting materials back and throw away everything it had saved up.
            _ledger.Open();

            DaysLived = saved.daysLived;
            Hauled = saved.hauled;
            LastRaidDay = saved.lastRaidDay;
            Wound.SetMissing(saved.hurt);

            // Said out loud: everything downstream of a load asks this one question to decide
            // whether to build a starting colony or put an old one back.
            HasSnapshot = true;
        }

        private static BuildingDefinition? Match(
            IReadOnlyList<BuildingDefinition> catalogue, string displayName)
        {
            foreach (BuildingDefinition building in catalogue)
            {
                if (building != null
                    && string.Equals(building.DisplayName, displayName, StringComparison.Ordinal))
                {
                    return building;
                }
            }

            return null;
        }
    }
}
