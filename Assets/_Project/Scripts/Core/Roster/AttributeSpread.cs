#nullable enable
using System;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// What a character's six numbers are, PROJECT.md §3.1.
    /// </summary>
    /// <remarks>
    /// A struct of six fields rather than an array, because this is saved and compared: an array
    /// in a save is a length that can disagree with the enum, and a spread read back one short
    /// would quietly give somebody a zero where their Endurance was. Six fields cannot be short.
    /// It carries no rules of its own — what may be spent and how far a number may go lives in
    /// <see cref="CreationRules"/>, because those are balance and this is storage.
    /// </remarks>
    [Serializable]
    public struct AttributeSpread : IEquatable<AttributeSpread>
    {
        public int Strength;
        public int Agility;
        public int Endurance;
        public int Perception;
        public int Intellect;
        public int Charisma;

        public AttributeSpread(
            int strength, int agility, int endurance, int perception, int intellect, int charisma)
        {
            Strength = strength;
            Agility = agility;
            Endurance = endurance;
            Perception = perception;
            Intellect = intellect;
            Charisma = charisma;
        }

        /// <summary>Everybody at the same number, which is where the creator opens.</summary>
        public static AttributeSpread Flat(int value) =>
            new AttributeSpread(value, value, value, value, value, value);

        /// <summary>What the six add up to.</summary>
        public int Total =>
            Strength + Agility + Endurance + Perception + Intellect + Charisma;

        /// <summary>One of the six.</summary>
        public int Get(CharacterAttribute attribute) => attribute switch
        {
            CharacterAttribute.Strength => Strength,
            CharacterAttribute.Agility => Agility,
            CharacterAttribute.Endurance => Endurance,
            CharacterAttribute.Perception => Perception,
            CharacterAttribute.Intellect => Intellect,
            CharacterAttribute.Charisma => Charisma,
            _ => 0,
        };

        /// <summary>The same spread with one of the six set to something else.</summary>
        public AttributeSpread With(CharacterAttribute attribute, int value)
        {
            AttributeSpread next = this;
            switch (attribute)
            {
                case CharacterAttribute.Strength: next.Strength = value; break;
                case CharacterAttribute.Agility: next.Agility = value; break;
                case CharacterAttribute.Endurance: next.Endurance = value; break;
                case CharacterAttribute.Perception: next.Perception = value; break;
                case CharacterAttribute.Intellect: next.Intellect = value; break;
                case CharacterAttribute.Charisma: next.Charisma = value; break;
            }

            return next;
        }

        /// <summary>The same spread with one of the six moved by a step.</summary>
        public AttributeSpread Moved(CharacterAttribute attribute, int step) =>
            With(attribute, Get(attribute) + step);

        /// <summary>The two added together, which is how a background's bonus is applied.</summary>
        public AttributeSpread Plus(AttributeSpread other) => new AttributeSpread(
            Strength + other.Strength,
            Agility + other.Agility,
            Endurance + other.Endurance,
            Perception + other.Perception,
            Intellect + other.Intellect,
            Charisma + other.Charisma);

        public bool Equals(AttributeSpread other) =>
            Strength == other.Strength && Agility == other.Agility
            && Endurance == other.Endurance && Perception == other.Perception
            && Intellect == other.Intellect && Charisma == other.Charisma;

        public override bool Equals(object? obj) => obj is AttributeSpread other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(
            Strength, Agility, Endurance, Perception, Intellect, Charisma);

        public override string ToString() =>
            $"STR {Strength} AGI {Agility} END {Endurance} "
            + $"PER {Perception} INT {Intellect} CHA {Charisma}";
    }
}
