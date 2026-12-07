#nullable enable
using System;
using System.Collections.Generic;

namespace ZombieGame.Base
{
    /// <summary>
    /// A colony written down flat, as it goes into a save file.
    /// </summary>
    /// <remarks>
    /// Plain fields of plain types, and nothing from the engine. Unity's JsonUtility only
    /// serialises fields, and a DTO that leans on a struct the engine happens to serialise today
    /// is a save file that breaks when that struct changes — so a cell is two ints and a
    /// footprint is two more, written out in full.
    /// Nothing here is the colony. It is the smallest description from which the colony can be
    /// rebuilt, which is also what makes it readable in a text editor when somebody has to work
    /// out why a save came back wrong.
    /// </remarks>
    [Serializable]
    public sealed class ColonyState
    {
        /// <summary>How many days have been lived through.</summary>
        public int daysLived;

        /// <summary>Everything ever carried home, for the opening objectives.</summary>
        public int hauled;

        /// <summary>The day the squad last drove out, or zero.</summary>
        public int lastRaidDay;

        /// <summary>
        /// How much of the MC's health is missing. Zero is unhurt.
        /// </summary>
        /// <remarks>
        /// Written as what is missing and not as what is left, so that a save from before wounds
        /// existed reads back as a whole MC rather than as a dead one. That is the migration:
        /// the field defaults to zero and zero already means the right thing.
        /// </remarks>
        public float hurt;

        /// <summary>What is standing on the plot, in the order it was built.</summary>
        public List<BuildingState> buildings = new();

        /// <summary>Who lives here, in the order they arrived.</summary>
        public List<SurvivorState> people = new();

        /// <summary>What is in the stores.</summary>
        public List<StoreState> stores = new();
    }

    /// <summary>One building on the plot.</summary>
    /// <remarks>
    /// The building is named rather than numbered. Asset ids shift when content is rebuilt, and
    /// a save that pointed at number four would quietly put up a different building; a name that
    /// no longer exists in the catalogue is dropped out loud instead.
    /// </remarks>
    [Serializable]
    public sealed class BuildingState
    {
        /// <summary>What it is called in the building catalogue.</summary>
        public string what = string.Empty;

        /// <summary>Which cell its corner sits on.</summary>
        public int column;

        /// <summary>Which cell its corner sits on.</summary>
        public int row;

        /// <summary>How many cells wide it stands, which changes when it is rotated.</summary>
        public int width;

        /// <summary>How many cells deep it stands.</summary>
        public int height;

        /// <summary>Which rung of its ladder it is on.</summary>
        public int level;
    }

    /// <summary>One survivor.</summary>
    [Serializable]
    public sealed class SurvivorState
    {
        /// <summary>What they are called.</summary>
        public string name = string.Empty;

        /// <summary>The number of the building they work in, or zero for idle.</summary>
        public int workplace;
    }

    /// <summary>How much of one kind is in the stores.</summary>
    [Serializable]
    public sealed class StoreState
    {
        /// <summary>The <c>ResourceKind</c>, as its number.</summary>
        public int kind;

        /// <summary>How much of it there is.</summary>
        public int amount;
    }
}
