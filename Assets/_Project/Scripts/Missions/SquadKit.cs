#nullable enable

namespace ZombieGame.Missions
{
    /// <summary>
    /// What the squad took out of the yard, and what state they are in right now.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. The zone's half of the handshake that <c>RaidTrip</c> is the base's
    /// half of: the trip carries medkits and a wound in, this holds them while the run is on,
    /// and the trip carries whatever is left back out again.
    /// It exists as a service rather than as a field on the character because the two things
    /// that care about it cannot see each other — the pouch hangs on the MC, who belongs to the
    /// character layer, and the run reports in from the mission layer, which must not know what
    /// a character is. A handful of numbers in the middle is the smallest thing both can hold.
    /// Packed medkits only. Medicine found in the zone is loot like any other and lives in
    /// <see cref="MissionProgress"/>, which is what makes using it cost the haul.
    /// Rounds are different and sit here whole: they are never haul, so found ammunition
    /// and packed ammunition are the same thing the moment it is in the pockets.
    /// </remarks>
    public sealed class SquadKit
    {
        /// <summary>Medkits packed at the yard and not yet used.</summary>
        public int Medkits { get; private set; }

        /// <summary>How much of the MC's health is missing, as of this moment.</summary>
        public float Hurt { get; private set; }

        /// <summary>Takes the medkits the squad drove out with.</summary>
        public void Pack(int medkits) => Medkits = medkits < 0 ? 0 : medkits;

        /// <summary>Uses one of the packed medkits.</summary>
        /// <returns>False when there are none left.</returns>
        public bool TryUseMedkit()
        {
            if (Medkits <= 0)
            {
                return false;
            }

            Medkits--;
            return true;
        }

        /// <summary>Rounds in the pockets right now, packed and found together.</summary>
        public int Rounds { get; private set; }

        /// <summary>Keeps the wound current, so that the run can report it the moment it ends.</summary>
        public void Note(float hurt) => Hurt = hurt < 0f ? 0f : hurt;

        /// <summary>
        /// Keeps the round count current, for the same reason: the run ends on a frame nobody
        /// chooses and has to be able to say what was in the pockets on that frame.
        /// </summary>
        public void NoteRounds(int rounds) => Rounds = rounds < 0 ? 0 : rounds;

        /// <summary>
        /// Rounds in the companion's own pockets, counted apart from the MC's.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. Two counts rather than one, because each gun has its own pockets and
        /// the yard packed a share for each: adding them up here would make a companion who
        /// came home empty look like one who had never been given anything.
        /// </remarks>
        public int CompanionRounds { get; private set; }

        /// <summary>True once the companion has gone down in the zone.</summary>
        /// <remarks>
        /// Latched, and never cleared. There is no revive in the game yet, and a flag that
        /// could flicker back would mean a dead survivor quietly walking home.
        /// </remarks>
        public bool CompanionDown { get; private set; }

        /// <summary>
        /// Keeps the companion's round count current. Ignored once they are down.
        /// </summary>
        /// <remarks>
        /// Their gun goes on announcing for the frame or two before the body is switched off,
        /// and a count that landed after the death would put a dead survivor's ammunition back
        /// in the stores.
        /// </remarks>
        public void NoteCompanionRounds(int rounds)
        {
            if (CompanionDown)
            {
                return;
            }

            CompanionRounds = rounds < 0 ? 0 : rounds;
        }

        /// <summary>
        /// Says the companion has been killed. Costs the colony the person (PROJECT.md §9).
        /// </summary>
        public void NoteCompanionDown()
        {
            CompanionDown = true;
            CompanionRounds = 0;
        }
    }
}
