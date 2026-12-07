#nullable enable
using System;

namespace ZombieGame.Base
{
    /// <summary>
    /// How badly the MC is hurt, between two runs.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. Health inside a zone belongs to <c>CharacterVitals</c> and dies with the
    /// scene; this is the half that outlives it, and the two meet twice — once when the squad
    /// drives out and the zone starts the character where they left off, and once when the run
    /// ends and whatever is left of them comes home.
    /// Kept as **health missing** rather than as health left, and that is the whole trick. A
    /// save written before this existed reads back as zero, and zero missing is an unhurt
    /// colony, which is what a save from before wounds existed should mean. Zero health left
    /// would mean a corpse, and every old save would open onto a dead MC.
    /// Plain C#, so a week of mending can be run in a test instead of sat through.
    /// </remarks>
    public sealed class Wound
    {
        /// <summary>How much health is missing. Never below zero.</summary>
        public float Missing { get; private set; }

        /// <summary>True while there is anything to mend.</summary>
        public bool IsHurt => Missing > 0f;

        /// <summary>
        /// What is missing as a fraction of full health, 0 (whole) to 1 (on the floor).
        /// </summary>
        public float FractionOf(float fullHealth) =>
            fullHealth <= 0f ? 0f : Math.Min(1f, Missing / fullHealth);

        /// <summary>What the MC should start a run with, given what full health is.</summary>
        /// <remarks>
        /// Never zero. Somebody who came home on their last legs is sent out on their last legs,
        /// not sent out dead — whether to go at all is the player's decision and not the save
        /// file's.
        /// </remarks>
        public float HealthLeft(float fullHealth) =>
            Math.Max(0.01f * fullHealth, fullHealth - Missing);

        /// <summary>Takes the wound as it stands, from the health the run ended on.</summary>
        public void Record(float healthLeft, float fullHealth) =>
            Missing = Math.Max(0f, fullHealth - Math.Max(0f, healthLeft));

        /// <summary>Mends some of it.</summary>
        /// <returns>How much was actually mended.</returns>
        public float Mend(float amount)
        {
            if (amount <= 0f || !IsHurt)
            {
                return 0f;
            }

            float mended = Math.Min(amount, Missing);
            Missing -= mended;
            return mended;
        }

        /// <summary>Reads a wound back off a save.</summary>
        public void SetMissing(float missing) => Missing = Math.Max(0f, missing);
    }
}
