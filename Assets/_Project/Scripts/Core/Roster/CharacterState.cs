#nullable enable
using System;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The character the player made, written down flat for a save file.
    /// </summary>
    /// <remarks>
    /// The sheet and not the aptitude. What a point of Strength is worth is balance and lives in
    /// an asset that a patch is allowed to change; a save that stored the worked-out multipliers
    /// would pin every old character to the numbers the game shipped with on the day they were
    /// made. Storing the sheet means a rebalance reaches characters who already exist.
    /// The trait and the past are ids for the same reason they are ids on the sheet: an asset
    /// can be renamed in the project, and a save has to survive that with a warning rather than
    /// a crash.
    /// </remarks>
    [Serializable]
    public sealed class CharacterState
    {
        /// <summary>What they are called.</summary>
        public string name = string.Empty;

        /// <summary>The part worn on the legs.</summary>
        public string legs = string.Empty;

        /// <summary>The part worn on the body.</summary>
        public string body = string.Empty;

        /// <summary>The part worn on the head.</summary>
        public string head = string.Empty;

        /// <summary>The six, in the order they are shown.</summary>
        public int strength;

        /// <summary>The six, in the order they are shown.</summary>
        public int agility;

        /// <summary>The six, in the order they are shown.</summary>
        public int endurance;

        /// <summary>The six, in the order they are shown.</summary>
        public int perception;

        /// <summary>The six, in the order they are shown.</summary>
        public int intellect;

        /// <summary>The six, in the order they are shown.</summary>
        public int charisma;

        /// <summary>The id of the trait they were made with.</summary>
        public string trait = string.Empty;

        /// <summary>The id of the past they were made with.</summary>
        public string background = string.Empty;
    }
}
