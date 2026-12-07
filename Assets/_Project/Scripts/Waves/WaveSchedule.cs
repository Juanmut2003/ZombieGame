#nullable enable
using System;
using UnityEngine;

namespace ZombieGame.Waves
{
    /// <summary>How a night's wave grows from one night to the next.</summary>
    public readonly struct WaveSettings
    {
        /// <param name="firstNight">How many come on the first night.</param>
        /// <param name="perNight">How many more come each night after that.</param>
        /// <param name="most">The most that ever come at once.</param>
        public WaveSettings(int firstNight = 3, int perNight = 2, int most = 40)
        {
            if (firstNight < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(firstNight), firstNight, "A wave cannot be negative.");
            }

            if (perNight < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(perNight), perNight, "Nights get worse, never better.");
            }

            if (most < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(most), most, "A night nobody comes to is not a night.");
            }

            FirstNight = firstNight;
            PerNight = perNight;
            Most = most;
        }

        /// <summary>How many come on the first night.</summary>
        public int FirstNight { get; }

        /// <summary>How many more come each night after that.</summary>
        public int PerNight { get; }

        /// <summary>The most that ever come at once.</summary>
        public int Most { get; }
    }

    /// <summary>
    /// How many zombies walk in on a given night.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §6. The whole of the wave model today: a handful on the first night and a few
    /// more on each one after, up to a ceiling. Noise, colony level, base size and the season all
    /// belong in here too, and none of them is in yet — what matters first is that the nights get
    /// worse at all, so the player has a reason to build something before the next one.
    /// Pure maths with the numbers handed in, so the curve is read off a test instead of out of a
    /// play session.
    /// </remarks>
    public static class WaveSchedule
    {
        /// <summary>
        /// How many arrive on <paramref name="night"/>, counting the first night as one.
        /// </summary>
        public static int ArrivingOn(int night, WaveSettings settings)
        {
            if (night < 1)
            {
                return 0;
            }

            long many = (long)settings.FirstNight + ((long)(night - 1) * settings.PerNight);
            return (int)Math.Min(many, settings.Most);
        }

        /// <summary>
        /// What a night looks like from the colony's side, for the panel to say out loud.
        /// </summary>
        /// <remarks>
        /// Deliberately vague, because §6 says the estimate is a scouting job: an exact number
        /// would make watchtowers pointless before they are built. A range around the truth is
        /// what the player gets until something better is standing.
        /// </remarks>
        public static string Estimate(int night, WaveSettings settings)
        {
            int many = ArrivingOn(night, settings);
            if (many <= 0)
            {
                return "QUIET";
            }

            int low = Mathf.Max(1, many - 1);
            return $"{low}-{many + 2}";
        }
    }
}
