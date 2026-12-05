#nullable enable
using System.Collections.Generic;
using UnityEngine;
using ZombieGame.Core.Tasks;

namespace ZombieGame.Missions
{
    /// <summary>
    /// What a scavenge run is asked to do, as a list that can be ticked off.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 8. The same two questions a run always raises — have I got enough, and am I
    /// out — written as the two lines of a task card instead of as one sentence at the top of
    /// the screen. The second line is the rule the whole mission layer hangs off: loot only
    /// counts once the squad is in the van, so the haul line going green changes nothing until
    /// the extraction line does too.
    /// Plain C# over a <see cref="MissionProgress"/>'s numbers, so what the card says about a
    /// half-finished extraction is settled in tests rather than by walking into the van.
    /// </remarks>
    public static class MissionTasks
    {
        /// <summary>How many lines a run's card has.</summary>
        public const int Count = 2;

        /// <summary>What the second line says before the squad has stood in the van.</summary>
        public const string ExtractionTitle = "GET TO THE VAN";

        /// <summary>What the first line says when the run was sent for nothing in particular.</summary>
        public const string AnythingTitle = "SEARCH THE ZONE";

        /// <summary>
        /// The list, in the order it is read.
        /// </summary>
        /// <remarks>
        /// The lines are written here from the run's numbers rather than taken from the
        /// mission's own objective text. A card line has to fit on one line of a card; the
        /// mission's sentence is a briefing — it says where to leave from and what the place is
        /// — and it stays where it was, across the top of the screen.
        /// </remarks>
        /// <param name="carried">What is in the squad's hands.</param>
        /// <param name="wanted">What the run was sent for. Zero means anything will do.</param>
        /// <param name="state">Where the run stands.</param>
        /// <param name="hold">How far through the extraction hold the squad is, 0 to 1.</param>
        public static IReadOnlyList<TaskLine> Describe(
            int carried, int wanted, MissionState state, float hold)
        {
            var tasks = new List<TaskLine>(Count)
            {
                wanted > 0
                    ? new TaskLine(
                        $"GATHER {wanted} SUPPLIES", carried >= wanted, $"{carried} / {wanted}")
                    : new TaskLine(AnythingTitle, carried > 0, $"{carried}"),
                Extraction(state, hold),
            };

            return tasks;
        }

        /// <summary>The same list, read off a run.</summary>
        public static IReadOnlyList<TaskLine> Describe(MissionProgress run) =>
            Describe(
                run.Carried,
                run.SuppliesWanted,
                run.State,
                run.ExtractionFraction);

        /// <summary>
        /// The way out, which is a line of its own because it can be in progress.
        /// </summary>
        /// <remarks>
        /// A failed run leaves the line unticked and says so rather than clearing the card. The
        /// debrief is what tells the player it is over; the card's job until then is to be the
        /// thing they glanced at while deciding whether to push on.
        /// </remarks>
        private static TaskLine Extraction(MissionState state, float hold)
        {
            switch (state)
            {
                case MissionState.Extracted:
                    return new TaskLine(ExtractionTitle, true, "OUT");
                case MissionState.Failed:
                    return new TaskLine(ExtractionTitle, false, "LOST");
                case MissionState.Extracting:
                    int percent = Mathf.Clamp(Mathf.RoundToInt(hold * 100f), 0, 99);
                    return new TaskLine(ExtractionTitle, false, $"{percent}%");
                default:
                    return new TaskLine(ExtractionTitle, false, string.Empty);
            }
        }
    }
}
