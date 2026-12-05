#nullable enable

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// Something a character can be better or worse at than the next person.
    /// </summary>
    /// <remarks>
    /// Deliberately short. A knack exists here only once a system in the game actually reads it:
    /// a list of fine-sounding aptitudes that nothing asks about is the same empty promise as an
    /// attribute nothing reads, which is the hole this whole thing was written to close.
    /// </remarks>
    public enum Knack
    {
        /// <summary>How hard a swing lands.</summary>
        MeleeDamage = 0,

        /// <summary>How fast the character walks and runs.</summary>
        MoveSpeed = 1,

        /// <summary>How much wind they have.</summary>
        StaminaPool = 2,

        /// <summary>How quickly they get it back.</summary>
        StaminaRecovery = 3,

        /// <summary>How fast they go through a container.</summary>
        Searching = 4,
    }

    /// <summary>The knacks, in the words the creator shows, and what feeds each one.</summary>
    public static class Knacks
    {
        /// <summary>Every knack, in order.</summary>
        public static readonly Knack[] All =
        {
            Knack.MeleeDamage,
            Knack.MoveSpeed,
            Knack.StaminaPool,
            Knack.StaminaRecovery,
            Knack.Searching,
        };

        /// <summary>How many there are.</summary>
        public static int Count => All.Length;

        /// <summary>What the creator calls it.</summary>
        public static string Label(Knack knack) => knack switch
        {
            Knack.MeleeDamage => "MELEE DAMAGE",
            Knack.MoveSpeed => "SPEED",
            Knack.StaminaPool => "STAMINA",
            Knack.StaminaRecovery => "RECOVERY",
            Knack.Searching => "SEARCHING",
            _ => "SOMETHING",
        };

        /// <summary>
        /// Which attribute a knack is driven by.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §3.1. This is design and not balance, so it is written here rather than
        /// left adjustable: how much a point is worth belongs in an asset, but which of the six
        /// numbers a player is raising when they put a point into Strength is the game.
        /// Intellect and Charisma drive nothing yet. The systems they would speak to — crafting,
        /// trade, reputation — are later milestones, and a knack wired to a system that does not
        /// exist is a number that does nothing while looking as though it does.
        /// </remarks>
        public static CharacterAttribute Feeds(Knack knack) => knack switch
        {
            Knack.MeleeDamage => CharacterAttribute.Strength,
            Knack.MoveSpeed => CharacterAttribute.Agility,
            Knack.StaminaPool => CharacterAttribute.Endurance,
            Knack.StaminaRecovery => CharacterAttribute.Endurance,
            Knack.Searching => CharacterAttribute.Perception,
            _ => CharacterAttribute.Strength,
        };

        /// <summary>
        /// The whole set of knacks as one line of percentages, the way the creator shows it.
        /// </summary>
        /// <remarks>
        /// Written once and used by both the creator at runtime and the scene builder laying
        /// the screen out, because two formatters for the same line is two chances for the
        /// screen a designer looks at to disagree with the screen a player sees.
        /// </remarks>
        public static string Line(Aptitude aptitude)
        {
            var text = new System.Text.StringBuilder();
            foreach (Knack knack in All)
            {
                if (text.Length > 0)
                {
                    text.Append("   ");
                }

                text.Append(Label(knack))
                    .Append(' ')
                    .Append((int)System.Math.Round(aptitude.Of(knack) * 100f))
                    .Append('%');
            }

            return text.ToString();
        }

        /// <summary>True while an attribute drives nothing the game reads yet.</summary>
        public static bool Idle(CharacterAttribute attribute)
        {
            foreach (Knack knack in All)
            {
                if (Feeds(knack) == attribute)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
