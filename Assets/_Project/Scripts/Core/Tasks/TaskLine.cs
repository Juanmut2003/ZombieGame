#nullable enable
using System.Collections.Generic;
using System.Text;

namespace ZombieGame.Core.Tasks
{
    /// <summary>One thing the player has been asked to do, and whether it has been done.</summary>
    public readonly struct TaskLine
    {
        public TaskLine(string title, bool done, string detail = "")
        {
            Title = title;
            Done = done;
            Detail = detail;
        }

        /// <summary>What to do, in as few words as it takes.</summary>
        public string Title { get; }

        /// <summary>True once it is done.</summary>
        public bool Done { get; }

        /// <summary>Where it stands, when a count says more than a tick.</summary>
        public string Detail { get; }
    }

    /// <summary>
    /// What a list of tasks adds up to, and how to write one out as text.
    /// </summary>
    /// <remarks>
    /// One row type for the colony's orders and for a run's objectives, because the card on the
    /// HUD draws both and a card that had to know which of two shapes it was holding would be
    /// two cards. The text form is for tests and for the log: the card itself draws a tick box
    /// rather than spelling one, so nothing on screen reads these strings.
    /// </remarks>
    public static class TaskLines
    {
        /// <summary>True once every line is ticked. An empty list is not done.</summary>
        public static bool AllDone(IReadOnlyList<TaskLine>? lines)
        {
            if (lines is null || lines.Count == 0)
            {
                return false;
            }

            foreach (TaskLine line in lines)
            {
                if (!line.Done)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>How many lines are ticked.</summary>
        public static int Done(IReadOnlyList<TaskLine>? lines)
        {
            if (lines is null)
            {
                return 0;
            }

            int done = 0;
            foreach (TaskLine line in lines)
            {
                if (line.Done)
                {
                    done++;
                }
            }

            return done;
        }

        /// <summary>One line as text, the way a tick box would be read aloud.</summary>
        public static string Row(in TaskLine line)
        {
            string box = line.Done ? "[X] " : "[ ] ";
            return string.IsNullOrEmpty(line.Detail)
                ? box + line.Title
                : $"{box}{line.Title}   {line.Detail}";
        }

        /// <summary>A whole card as text: the heading, then one line each.</summary>
        public static string Card(string heading, IReadOnlyList<TaskLine>? lines)
        {
            var text = new StringBuilder(heading);
            if (lines is null)
            {
                return text.ToString();
            }

            foreach (TaskLine line in lines)
            {
                text.Append('\n').Append(Row(line));
            }

            return text.ToString();
        }
    }
}
