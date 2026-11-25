#nullable enable

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The character the player made for themselves, for the zone that loads next to read.
    /// </summary>
    /// <remarks>
    /// The twin of <see cref="CharacterSelection"/>, and deliberately separate from it: a
    /// player either picks somebody off the roster or builds their own, and a run that had both
    /// set would have to decide which one won every time it dressed anybody. Making one clears
    /// the other, so the question never comes up.
    /// What is kept is the whole sheet, not only the look. The figure on screen reads
    /// <see cref="Build"/> and nothing else; whoever cares what the player is good at reads
    /// <see cref="Sheet"/>. Keeping both behind one service is what stops a zone from having a
    /// face from one character and a name from another.
    /// Registered with <see cref="GameServices"/> at boot. A zone opened straight from the
    /// editor finds nothing here and keeps the character the scene was built with.
    /// </remarks>
    public sealed class CharacterCreation
    {
        /// <summary>Everything about who the player made, if they made anybody.</summary>
        public CharacterSheet Sheet { get; private set; }

        /// <summary>What they look like, which is all the figure in the zone needs.</summary>
        public CharacterBuild Build => Sheet.Build;

        /// <summary>True once the player has made somebody.</summary>
        public bool HasBuild { get; private set; }

        /// <summary>Takes the character the player put together.</summary>
        public void Make(CharacterBuild build) => Make(
            new CharacterSheet(string.Empty, build, default, null, null));

        /// <summary>Takes the whole sheet the player filled in.</summary>
        public void Make(CharacterSheet sheet)
        {
            // A sheet with no look is not somebody: everything else about a character can be
            // left blank and still be played, but nobody can walk into a zone invisible.
            if (sheet.IsEmpty)
            {
                return;
            }

            Sheet = sheet;
            HasBuild = true;
        }

        /// <summary>Forgets them, for going back to the roster and for tests.</summary>
        public void Clear()
        {
            Sheet = default;
            HasBuild = false;
        }
    }
}
