#nullable enable
using System.Collections.Generic;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The player putting themselves together: a name, six numbers, a trait, a past and a look.
    /// </summary>
    /// <remarks>
    /// Plain C# over a wardrobe and a catalogue, so the arrows in the menu and a test agree
    /// about what the next head is and about what a point costs. The creator never holds
    /// drawings — it holds the names that go into the save, and the preview asks the wardrobe
    /// for the pictures.
    /// Everything it refuses, it refuses quietly and leaves the sheet as it was: a creator that
    /// threw at a full pool would make every button in the menu a thing that can fail.
    /// </remarks>
    public sealed class CharacterCreator
    {
        private readonly CharacterWardrobe? _wardrobe;
        private readonly CreationCatalogue? _catalogue;

        /// <summary>Opens the creator on the first of everything.</summary>
        public CharacterCreator(CharacterWardrobe? wardrobe, CreationCatalogue? catalogue = null)
        {
            _wardrobe = wardrobe;
            _catalogue = catalogue;
            Build = wardrobe == null ? default : wardrobe.Default();
            Name = string.Empty;
            Attributes = Rules == null
                ? AttributeSpread.Flat(1)
                : Rules.Opening();
            Trait = First(catalogue?.TraitIds);
            Background = First(catalogue?.BackgroundIds);
        }

        /// <summary>Who the player has made so far.</summary>
        public CharacterBuild Build { get; private set; }

        /// <summary>What they are called. Empty until the player types something.</summary>
        public string Name { get; private set; }

        /// <summary>Their six numbers as spent so far, before any background lean.</summary>
        public AttributeSpread Attributes { get; private set; }

        /// <summary>The id of the trait they have picked.</summary>
        public string Trait { get; private set; }

        /// <summary>The id of the past they have picked.</summary>
        public string Background { get; private set; }

        /// <summary>How far the six may go and how much there is to spend.</summary>
        public CreationRules? Rules => _catalogue?.Rules;

        /// <summary>How many points are still unspent.</summary>
        public int PointsLeft => Rules == null ? 0 : Rules.Left(Attributes);

        /// <summary>True once there is nothing left to spend.</summary>
        public bool Ready => Rules == null || Rules.FullySpent(Attributes);

        /// <summary>The trait asset they have picked, if there is one.</summary>
        public TraitDefinition? PickedTrait => _catalogue?.Trait(Trait);

        /// <summary>The past asset they have picked, if there is one.</summary>
        public BackgroundDefinition? PickedBackground => _catalogue?.Background(Background);

        /// <summary>
        /// The six as they will be played: what was spent plus what the past leaves behind.
        /// </summary>
        public AttributeSpread Played =>
            PickedBackground == null ? Attributes : Attributes.Plus(PickedBackground.Lean);

        /// <summary>The whole of who they are, ready to be taken into a run.</summary>
        public CharacterSheet Sheet =>
            new CharacterSheet(Name, Build, Attributes, Trait, Background);

        /// <summary>Puts the creator back on somebody in particular.</summary>
        public void Wear(CharacterBuild build) => Build = build;

        /// <summary>Puts the creator back on a whole character, from a save or a test.</summary>
        public void Open(CharacterSheet sheet)
        {
            Build = sheet.Build;
            Rename(sheet.Name);
            Attributes = Rules == null ? sheet.Attributes : Rules.Clamped(sheet.Attributes);
            Trait = _catalogue?.Trait(sheet.Trait)?.Id ?? sheet.Trait ?? string.Empty;
            Background = _catalogue?.Background(sheet.Background)?.Id
                ?? sheet.Background ?? string.Empty;
        }

        /// <summary>Takes what the player typed, trimmed to what a name may be.</summary>
        public void Rename(string? name)
        {
            string held = name ?? string.Empty;
            int limit = Rules == null ? 16 : Rules.NameLimit;
            if (held.Length > limit)
            {
                held = held.Substring(0, limit);
            }

            Name = held;
        }

        /// <summary>Rolls a whole person at once: a look, a trait, a past and a spread.</summary>
        public void Surprise(int seed)
        {
            if (_wardrobe != null)
            {
                Build = _wardrobe.Random(seed);
            }

            if (_catalogue == null)
            {
                return;
            }

            Trait = Roll(_catalogue.TraitIds, seed, 1) ?? Trait;
            Background = Roll(_catalogue.BackgroundIds, seed, 2) ?? Background;
            Attributes = Spend(seed);
        }

        /// <summary>Moves one layer on by <paramref name="step"/> places, wrapping round.</summary>
        public void Cycle(CharacterPartKind kind, int step)
        {
            if (_wardrobe == null)
            {
                return;
            }

            List<string> ids = _wardrobe.Ids(kind);
            Build = Build.With(kind, Next(ids, Build.Wearing(kind), step));
        }

        /// <summary>Moves to the next trait, wrapping round.</summary>
        public void CycleTrait(int step)
        {
            if (_catalogue != null)
            {
                Trait = Next(_catalogue.TraitIds, Trait, step);
            }
        }

        /// <summary>Moves to the next past, wrapping round.</summary>
        public void CycleBackground(int step)
        {
            if (_catalogue != null)
            {
                Background = Next(_catalogue.BackgroundIds, Background, step);
            }
        }

        /// <summary>
        /// Spends or takes back a point. Does nothing when the rules say no, so the button can
        /// be pressed at a wall without anything happening.
        /// </summary>
        /// <returns>True when the number moved.</returns>
        public bool Move(CharacterAttribute attribute, int step)
        {
            if (Rules == null || step == 0 || !Rules.CanMove(Attributes, attribute, step))
            {
                return false;
            }

            Attributes = Attributes.Moved(attribute, step);
            return true;
        }

        /// <summary>Puts every point back, for starting the numbers again.</summary>
        public void ClearPoints()
        {
            if (Rules != null)
            {
                Attributes = Rules.Opening();
            }
        }

        /// <summary>The part worn on one layer right now.</summary>
        public CharacterPart? Wearing(CharacterPartKind kind) =>
            _wardrobe == null ? null : _wardrobe.Find(kind, Build.Wearing(kind));

        /// <summary>
        /// The name <paramref name="step"/> places along from <paramref name="current"/>.
        /// </summary>
        /// <remarks>
        /// Wraps both ways, and a name that is not in the list starts from the beginning — so
        /// an arrow pressed on a character loaded from an older save still goes somewhere.
        /// </remarks>
        public static string Next(IReadOnlyList<string>? ids, string? current, int step)
        {
            if (ids is null || ids.Count == 0)
            {
                return string.Empty;
            }

            int at = 0;
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == current)
                {
                    at = i;
                    break;
                }
            }

            int moved = (at + step) % ids.Count;
            if (moved < 0)
            {
                moved += ids.Count;
            }

            return ids[moved];
        }

        private static string First(IReadOnlyList<string>? ids) =>
            ids is null || ids.Count == 0 ? string.Empty : ids[0];

        private static string? Roll(IReadOnlyList<string> ids, int seed, int layer)
        {
            if (ids.Count == 0)
            {
                return null;
            }

            return ids[(int)(Mixed(seed, layer) % (uint)ids.Count)];
        }

        /// <summary>
        /// Spends the whole pool at random, a point at a time.
        /// </summary>
        /// <remarks>
        /// Point by point rather than six numbers drawn at once, because the pool and the
        /// ceiling have to hold: six independent draws that happen to add up to the pool are a
        /// different thing, and usually not one the rules would have allowed.
        /// </remarks>
        private AttributeSpread Spend(int seed)
        {
            if (Rules == null)
            {
                return Attributes;
            }

            AttributeSpread spread = Rules.Opening();
            for (int point = 0; point < Rules.Pool; point++)
            {
                // Each point tries the six in a rolled order and takes the first that fits, so
                // a full ceiling moves the point on rather than throwing it away.
                uint roll = Mixed(seed, 3 + point);
                bool placed = false;
                for (int offset = 0; offset < CharacterAttributes.Count && !placed; offset++)
                {
                    CharacterAttribute attribute = CharacterAttributes.All[
                        (int)((roll + (uint)offset) % CharacterAttributes.Count)];
                    if (Rules.CanMove(spread, attribute, 1))
                    {
                        spread = spread.Moved(attribute, 1);
                        placed = true;
                    }
                }

                if (!placed)
                {
                    break;
                }
            }

            return spread;
        }

        /// <summary>
        /// One seed into many unrelated numbers.
        /// </summary>
        /// <remarks>
        /// The same mixing the wardrobe uses, and for the same reason: each thing rolled gets
        /// its own stream, so adding a fourth thing to roll does not change the first three.
        /// </remarks>
        private static uint Mixed(int seed, int layer)
        {
            uint mixed = (uint)seed * 2654435761u + (uint)(layer + 1) * 2246822519u;
            mixed ^= mixed >> 15;
            mixed *= 2654435761u;
            mixed ^= mixed >> 13;
            return mixed;
        }
    }
}
