#nullable enable
using System;
using ZombieGame.Core.Saving;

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
    public sealed class CharacterCreation : ISaveable
    {
        private CreationCatalogue? _catalogue;

        /// <summary>Everything about who the player made, if they made anybody.</summary>
        public CharacterSheet Sheet { get; private set; }

        /// <summary>What they look like, which is all the figure in the zone needs.</summary>
        public CharacterBuild Build => Sheet.Build;

        /// <summary>True once the player has made somebody.</summary>
        public bool HasBuild { get; private set; }

        /// <summary>
        /// What they are better and worse at than an ordinary person.
        /// </summary>
        /// <remarks>
        /// Worked out once when the sheet is taken, not on every read: this is multiplied into
        /// stamina, speed and damage, and those are asked for by every character in the zone.
        /// Ordinary until somebody has been made, so a zone opened straight from the editor
        /// plays as the game is tuned rather than refusing to start.
        /// </remarks>
        public Aptitude Aptitude { get; private set; } = Aptitude.Ordinary;

        /// <summary>Takes the character the player put together.</summary>
        public void Make(CharacterBuild build) => Make(
            new CharacterSheet(string.Empty, build, default, null, null));

        /// <summary>Takes the whole sheet the player filled in.</summary>
        public void Make(CharacterSheet sheet) => Make(sheet, null);

        /// <summary>
        /// Tells the service where to look up what a sheet is worth.
        /// </summary>
        /// <remarks>
        /// Kept, rather than passed in each time, because a sheet coming back out of a save file
        /// has to be worked out too, and a save file arrives with no catalogue attached to it.
        /// The Boot scene hands it over as the services come up, which is before anything can
        /// ask for a load; the creator screen hands over the same asset again when it opens,
        /// because that screen can also be played on its own with no Boot behind it.
        /// </remarks>
        public void Knows(CreationCatalogue? catalogue)
        {
            if (catalogue != null)
            {
                _catalogue = catalogue;
            }
        }

        /// <summary>
        /// Takes the whole sheet, and what the attributes and trait on it are worth.
        /// </summary>
        /// <param name="catalogue">
        /// What a point is worth, and what the trait the sheet names actually does. Passed in
        /// rather than looked up: this is plain C# and the catalogue is an asset, so the
        /// creator that already has it hands it over with the sheet. Without it the character
        /// is played as ordinary rather than not played at all.
        /// </param>
        public void Make(CharacterSheet sheet, CreationCatalogue? catalogue)
        {
            Knows(catalogue);

            // A sheet with no look is not somebody: everything else about a character can be
            // left blank and still be played, but nobody can walk into a zone invisible.
            if (sheet.IsEmpty)
            {
                return;
            }

            Sheet = sheet;
            Aptitude = _catalogue == null ? Aptitude.Ordinary : _catalogue.AptitudeFor(sheet);
            HasBuild = true;
        }

        /// <summary>What this system is called inside a save file. Never rename it.</summary>
        public string SaveKey => "character";

        /// <summary>The shape this hands out and takes back.</summary>
        public Type StateType => typeof(CharacterState);

        /// <summary>Writes the sheet down flat.</summary>
        public object CaptureState() => new CharacterState
        {
            name = Sheet.Name ?? string.Empty,
            legs = Sheet.Build.Legs ?? string.Empty,
            body = Sheet.Build.Body ?? string.Empty,
            head = Sheet.Build.Head ?? string.Empty,
            strength = Sheet.Attributes.Strength,
            agility = Sheet.Attributes.Agility,
            endurance = Sheet.Attributes.Endurance,
            perception = Sheet.Attributes.Perception,
            intellect = Sheet.Attributes.Intellect,
            charisma = Sheet.Attributes.Charisma,
            trait = Sheet.Trait ?? string.Empty,
            background = Sheet.Background ?? string.Empty,
        };

        /// <summary>
        /// Puts a written-down character back, and works out again what they are worth.
        /// </summary>
        /// <remarks>
        /// Through <see cref="Make"/> rather than by setting the fields, so a restored character
        /// goes through the same door a freshly made one does — including the refusal of a sheet
        /// with nobody on it, which is what an empty slice of a save file looks like.
        /// </remarks>
        public void RestoreState(object state)
        {
            if (state is not CharacterState saved)
            {
                return;
            }

            Make(
                new CharacterSheet(
                    saved.name,
                    new CharacterBuild(saved.legs, saved.body, saved.head),
                    new AttributeSpread(
                        saved.strength,
                        saved.agility,
                        saved.endurance,
                        saved.perception,
                        saved.intellect,
                        saved.charisma),
                    saved.trait,
                    saved.background),
                _catalogue);
        }

        /// <summary>Forgets them, for going back to the roster and for tests.</summary>
        public void Clear()
        {
            Sheet = default;
            Aptitude = Aptitude.Ordinary;
            HasBuild = false;
        }
    }
}
