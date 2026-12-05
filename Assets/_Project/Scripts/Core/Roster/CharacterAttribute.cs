#nullable enable

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The six numbers a character is built out of, PROJECT.md §3.1.
    /// </summary>
    /// <remarks>
    /// The order is the order they are shown in and the order they are stored in, so a saved
    /// spread stays readable by eye. Nothing may be inserted in the middle: the numbers are the
    /// indices an <see cref="AttributeSpread"/> is written with.
    /// </remarks>
    public enum CharacterAttribute
    {
        Strength = 0,
        Agility = 1,
        Endurance = 2,
        Perception = 3,
        Intellect = 4,
        Charisma = 5,
    }

    /// <summary>Everything that wants to walk the six in order.</summary>
    public static class CharacterAttributes
    {
        /// <summary>The six, in the order they are shown and stored.</summary>
        public static readonly CharacterAttribute[] All =
        {
            CharacterAttribute.Strength,
            CharacterAttribute.Agility,
            CharacterAttribute.Endurance,
            CharacterAttribute.Perception,
            CharacterAttribute.Intellect,
            CharacterAttribute.Charisma,
        };

        /// <summary>How many there are.</summary>
        public const int Count = 6;

        /// <summary>What the creator writes on the row.</summary>
        public static string Label(CharacterAttribute attribute) => attribute switch
        {
            CharacterAttribute.Strength => "STRENGTH",
            CharacterAttribute.Agility => "AGILITY",
            CharacterAttribute.Endurance => "ENDURANCE",
            CharacterAttribute.Perception => "PERCEPTION",
            CharacterAttribute.Intellect => "INTELLECT",
            CharacterAttribute.Charisma => "CHARISMA",
            _ => attribute.ToString().ToUpperInvariant(),
        };
    }
}
