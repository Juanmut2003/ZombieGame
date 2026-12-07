#nullable enable

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// What a made character is better and worse at than an ordinary one, as a multiplier per
    /// knack. PROJECT.md §3.1.
    /// </summary>
    /// <remarks>
    /// Worked out once, from the sheet, and then read by whoever cares. The systems that use it
    /// — stamina, movement, melee, searching a container — never see an attribute or a trait;
    /// they multiply their own balanced number by one float and are otherwise unchanged. That
    /// is what keeps "Strength does something" from meaning an edit in six places.
    /// Everything is a multiplier around one, so a character with ordinary attributes and no
    /// trait plays exactly as the game is tuned. <see cref="Ordinary"/> is that character, and
    /// is what every system falls back to when nobody has been made.
    /// </remarks>
    public sealed class Aptitude
    {
        private readonly float[] _knacks;

        /// <summary>Nobody in particular: everything multiplies by one.</summary>
        public static Aptitude Ordinary { get; } = new();

        private Aptitude()
        {
            _knacks = new float[Knacks.Count];
            for (int i = 0; i < _knacks.Length; i++)
            {
                _knacks[i] = 1f;
            }
        }

        /// <summary>
        /// Works out what a sheet is worth.
        /// </summary>
        /// <param name="sheet">Who the player made.</param>
        /// <param name="curve">
        /// What a point is worth. Without it everybody is ordinary, which is what a zone opened
        /// straight from the editor should get rather than a crash.
        /// </param>
        /// <param name="trait">
        /// The trait the sheet names, already looked up. The sheet stores an id, because that
        /// is what survives a save; resolving it needs the catalogue, and this class is kept
        /// clear of that so it can be worked out in a test from three plain values.
        /// </param>
        public Aptitude(CharacterSheet sheet, AptitudeCurve? curve, TraitDefinition? trait = null)
        {
            _knacks = new float[Knacks.Count];

            for (int i = 0; i < _knacks.Length; i++)
            {
                Knack knack = Knacks.All[i];
                if (curve == null)
                {
                    _knacks[i] = 1f;
                    continue;
                }

                float multiplier = curve.Raw(
                    knack, sheet.Attributes.Get(Knacks.Feeds(knack)));

                // The trait is applied after the attributes and inside the same clamp, so a
                // trait cannot push a character past what the game was balanced to survive —
                // and a trait that gives with one hand still takes with the other.
                multiplier += Shift(trait, knack);

                _knacks[i] = curve.Hold(multiplier);
            }
        }

        /// <summary>What this character multiplies a knack by.</summary>
        public float Of(Knack knack)
        {
            int index = (int)knack;
            return index >= 0 && index < _knacks.Length ? _knacks[index] : 1f;
        }

        /// <summary>How hard a swing lands.</summary>
        public float MeleeDamage => Of(Knack.MeleeDamage);

        /// <summary>How fast they walk and run.</summary>
        public float MoveSpeed => Of(Knack.MoveSpeed);

        /// <summary>How much wind they have.</summary>
        public float StaminaPool => Of(Knack.StaminaPool);

        /// <summary>How quickly they get it back.</summary>
        public float StaminaRecovery => Of(Knack.StaminaRecovery);

        /// <summary>How fast they go through a container.</summary>
        public float Searching => Of(Knack.Searching);

        /// <summary>True while this character is in no way out of the ordinary.</summary>
        public bool IsOrdinary
        {
            get
            {
                foreach (float knack in _knacks)
                {
                    if (knack < 0.999f || knack > 1.001f)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private static float Shift(TraitDefinition? trait, Knack knack)
        {
            if (trait == null)
            {
                return 0f;
            }

            float shift = 0f;
            if (trait.Boosts == knack)
            {
                shift += trait.Boost;
            }

            if (trait.Costs == knack)
            {
                shift -= trait.Cost;
            }

            return shift;
        }
    }
}
