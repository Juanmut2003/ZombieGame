#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Roster;

namespace ZombieGame.Characters
{
    /// <summary>
    /// What the character the player made is better and worse at, for the components that have
    /// to apply it.
    /// </summary>
    /// <remarks>
    /// Stamina, movement and melee all sit on every character in the zone, not only on the one
    /// the player steers, and the made character's attributes belong to that one person. So the
    /// question "is this me?" is asked here once rather than three times, and answered the same
    /// way the stamina bar already answers it: the character with an input reader on it is the
    /// one somebody is driving. Deriving it beats a "this is the hero" checkbox that can be
    /// ticked on two objects at once.
    /// Everything else — a survivor, a zone opened straight from the editor, a test with no
    /// services — comes back ordinary, which multiplies every balanced number by one.
    /// </remarks>
    public static class PlayerAptitude
    {
        /// <summary>What this character is worth, or ordinary if it is not the player's.</summary>
        public static Aptitude For(GameObject? owner)
        {
            // The companion carries a reader as well, because its AI drives the character stack
            // through the same override the keys use (PROJECT.md §9). They are somebody else,
            // so they do not get the figure the player built for themselves.
            if (owner == null
                || owner.GetComponent<PlayerInputReader>() is null
                || owner.GetComponent<CompanionPresence>() is not null)
            {
                return Aptitude.Ordinary;
            }

            return GameServices.TryGet(out CharacterCreation? creation)
                   && creation is { HasBuild: true }
                ? creation.Aptitude
                : Aptitude.Ordinary;
        }
    }
}
