#nullable enable
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// What the creator allows: how far a number may go and how much there is to spend.
    /// </summary>
    /// <remarks>
    /// An asset rather than constants, because these are balance numbers and CLAUDE.md keeps
    /// balance out of C#. They are also the first thing a difficulty mode would want to move.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreationRules", menuName = "ZombieGame/Creation Rules", order = 43)]
    public sealed class CreationRules : ScriptableObject
    {
        [Tooltip("The lowest any of the six may be set to.")]
        [SerializeField]
        [Min(1)]
        private int _lowest = 1;

        [Tooltip("The highest any of the six may be set to.")]
        [SerializeField]
        [Min(1)]
        private int _highest = 10;

        [Tooltip("What every number starts at before anything is spent.")]
        [SerializeField]
        [Min(1)]
        private int _start = 1;

        [Tooltip("How many points there are to spend on top of the starting numbers.")]
        [SerializeField]
        [Min(0)]
        private int _pool = 20;

        [Tooltip("What somebody is called when the player leaves the name empty.")]
        [SerializeField]
        private string _unnamed = "Survivor";

        [Tooltip("How many letters a name may have.")]
        [SerializeField]
        [Min(1)]
        private int _nameLimit = 16;

        /// <summary>The lowest any of the six may be set to.</summary>
        public int Lowest => _lowest;

        /// <summary>The highest any of the six may be set to.</summary>
        public int Highest => Mathf.Max(_lowest, _highest);

        /// <summary>What every number starts at.</summary>
        public int Start => Mathf.Clamp(_start, _lowest, Highest);

        /// <summary>How many points there are to spend.</summary>
        public int Pool => _pool;

        /// <summary>What somebody with no name is called.</summary>
        public string Unnamed => string.IsNullOrWhiteSpace(_unnamed) ? "Survivor" : _unnamed;

        /// <summary>How many letters a name may have.</summary>
        public int NameLimit => _nameLimit;

        /// <summary>Where the creator opens: everybody at the starting number.</summary>
        public AttributeSpread Opening() => AttributeSpread.Flat(Start);

        /// <summary>How much of the pool a spread has used.</summary>
        public int Spent(AttributeSpread spread) =>
            spread.Total - (Start * CharacterAttributes.Count);

        /// <summary>How much of the pool is still unspent. Never below zero.</summary>
        public int Left(AttributeSpread spread) => Mathf.Max(0, Pool - Spent(spread));

        /// <summary>True once every point has been spent, which is what a run wants.</summary>
        public bool FullySpent(AttributeSpread spread) => Spent(spread) >= Pool;

        /// <summary>
        /// Whether one of the six may be moved by a step: inside its own range, and inside what
        /// is left to spend.
        /// </summary>
        public bool CanMove(AttributeSpread spread, CharacterAttribute attribute, int step)
        {
            int next = spread.Get(attribute) + step;
            if (next < Lowest || next > Highest)
            {
                return false;
            }

            return step <= 0 || Spent(spread) + step <= Pool;
        }

        /// <summary>A spread forced inside the rules, for anything read back from a save.</summary>
        public AttributeSpread Clamped(AttributeSpread spread)
        {
            AttributeSpread held = spread;
            foreach (CharacterAttribute attribute in CharacterAttributes.All)
            {
                held = held.With(
                    attribute, Mathf.Clamp(held.Get(attribute), Lowest, Highest));
            }

            // Overspending is cut back from the top down, so a save written under a bigger pool
            // loses the points it was given rather than the person it describes.
            while (Spent(held) > Pool)
            {
                CharacterAttribute biggest = CharacterAttributes.All[0];
                foreach (CharacterAttribute attribute in CharacterAttributes.All)
                {
                    if (held.Get(attribute) > held.Get(biggest))
                    {
                        biggest = attribute;
                    }
                }

                if (held.Get(biggest) <= Lowest)
                {
                    break;
                }

                held = held.Moved(biggest, -1);
            }

            return held;
        }
    }
}
