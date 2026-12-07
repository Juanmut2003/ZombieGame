#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Saving;

namespace ZombieGame.Base
{
    /// <summary>
    /// When the colony is written to disk and when it is read back.
    /// </summary>
    /// <remarks>
    /// The save system underneath knows nothing about colonies; it moves slices of state in and
    /// out of files. This is the game's policy on top of it: one slot, written at the two moments
    /// the colony is in a settled state, read when the player asks to carry on.
    /// There is deliberately no save button. A base-building game that can be saved at any
    /// instant is one that gets saved before every risk, and the day is the unit this game
    /// already turns on. The two moments are the end of a day and the moment the squad leaves the
    /// plot — both of which are points where the colony has just been written down anyway.
    /// </remarks>
    public static class ColonySaves
    {
        /// <summary>
        /// The one slot. A save menu with several is a later job, not a missing one.
        /// </summary>
        /// <remarks>
        /// The slot belongs to whichever colony last reached the end of a day. Pressing START
        /// does not clear it: a new game that is abandoned before its first evening leaves the
        /// old colony exactly where it was, which is the kinder of the two readings of one slot
        /// and the only one that survives a misclick. The first day that ends overwrites it.
        /// </remarks>
        public const string Slot = "run";

        /// <summary>True when there is a colony on disk to carry on with.</summary>
        public static bool Exists() =>
            GameServices.TryGet(out SaveSystem? saves) && saves is not null && saves.SlotExists(Slot);

        /// <summary>
        /// Writes the colony down.
        /// </summary>
        /// <remarks>
        /// Assumes the run's snapshot is current, because both callers have just taken one. It
        /// does not take its own: this is also reached from the base scene, and a helper that
        /// went looking for the plot would have nothing to look at from anywhere else.
        /// </remarks>
        /// <returns>False when there is no save system, which is a zone opened on its own.</returns>
        public static bool Keep()
        {
            if (!GameServices.TryGet(out SaveSystem? saves) || saves is null)
            {
                return false;
            }

            saves.Save(Slot);
            return true;
        }

        /// <summary>
        /// Reads the colony back.
        /// </summary>
        /// <remarks>
        /// Everything the file carries goes back into the systems that registered for it; the
        /// base scene then rebuilds the plot from the run's snapshot, by the same path a squad
        /// coming home from a raid takes.
        /// </remarks>
        /// <returns>True when a colony was restored.</returns>
        public static bool Resume()
        {
            if (!GameServices.TryGet(out SaveSystem? saves) || saves is null)
            {
                return false;
            }

            LoadResult result = saves.Load(Slot);
            if (!result.IsSuccess)
            {
                Debug.LogWarning($"[Saves] could not carry on: {result.Status}.");
                return false;
            }

            // Said out loud rather than swallowed: a system that was in the file and could not
            // be read is a colony that comes back subtly wrong, and the player is owed the
            // knowledge that it happened.
            foreach (string failed in result.FailedKeys)
            {
                Debug.LogWarning($"[Saves] '{failed}' could not be read and was left as it was.");
            }

            return true;
        }

        /// <summary>Throws the saved colony away, for starting a new game over an old one.</summary>
        public static bool Forget() =>
            GameServices.TryGet(out SaveSystem? saves) && saves is not null && saves.DeleteSlot(Slot);
    }
}
