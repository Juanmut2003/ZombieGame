#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using ZombieGame.Core.Tasks;
using ZombieGame.Missions;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The two lines a scavenge run's card shows.
    /// </summary>
    /// <remarks>
    /// The rule being guarded is the one PROJECT.md 8 makes the mission layer out of: a full bag
    /// is not a finished run. The haul line going green while the extraction line stays open is
    /// the whole shape of the decision, so it is worth a test rather than a playthrough.
    /// </remarks>
    [TestFixture]
    public sealed class MissionTaskTests
    {
        private static IReadOnlyList<TaskLine> Lines(MissionProgress run) =>
            MissionTasks.Describe(run);

        [Test]
        public void AFreshRunHasNeitherLineTicked()
        {
            IReadOnlyList<TaskLine> lines = Lines(new MissionProgress(10, 3f));

            Assert.That(lines.Count, Is.EqualTo(MissionTasks.Count));
            Assert.That(lines[0].Done, Is.False);
            Assert.That(lines[0].Detail, Is.EqualTo("0 / 10"));
            Assert.That(lines[1].Done, Is.False);
            Assert.That(lines[1].Title, Is.EqualTo(MissionTasks.ExtractionTitle));
        }

        [Test]
        public void TheFirstLineAsksForWhatTheRunWasSentFor()
        {
            IReadOnlyList<TaskLine> lines = Lines(new MissionProgress(10, 3f));

            // Written from the number rather than from the mission's own sentence, which is a
            // briefing and too long for a line of a card.
            Assert.That(lines[0].Title, Is.EqualTo("GATHER 10 SUPPLIES"));
        }

        [Test]
        public void ARunSentForNothingInParticularStillSaysSomething()
        {
            IReadOnlyList<TaskLine> lines =
                MissionTasks.Describe(0, 0, MissionState.Running, 0f);

            Assert.That(lines[0].Title, Is.EqualTo(MissionTasks.AnythingTitle));
            Assert.That(lines[0].Done, Is.False, "an empty bag satisfies nothing");

            IReadOnlyList<TaskLine> some =
                MissionTasks.Describe(4, 0, MissionState.Running, 0f);

            Assert.That(some[0].Done, Is.True, "four crates is something");
            Assert.That(some[0].Detail, Is.EqualTo("4"));
        }

        [Test]
        public void AFullBagIsNotAFinishedRun()
        {
            var run = new MissionProgress(10, 3f);
            run.Collect(12);

            IReadOnlyList<TaskLine> lines = Lines(run);

            Assert.That(lines[0].Done, Is.True, "the squad has what it came for");
            Assert.That(lines[0].Detail, Is.EqualTo("12 / 10"));
            Assert.That(lines[1].Done, Is.False, "nothing counts until they are out");
            Assert.That(TaskLines.AllDone(lines), Is.False);
        }

        [Test]
        public void HoldingTheExtractionShowsHowFarThrough()
        {
            var run = new MissionProgress(10, 4f);
            run.Collect(10);
            run.TickExtraction(1f, inZone: true);

            IReadOnlyList<TaskLine> lines = Lines(run);

            Assert.That(lines[1].Done, Is.False);
            Assert.That(lines[1].Detail, Is.EqualTo("25%"));
        }

        [Test]
        public void GettingOutTicksTheLastLine()
        {
            var run = new MissionProgress(10, 1f);
            run.Collect(10);
            run.TickExtraction(2f, inZone: true);

            IReadOnlyList<TaskLine> lines = Lines(run);

            Assert.That(lines[1].Done, Is.True);
            Assert.That(lines[1].Detail, Is.EqualTo("OUT"));
            Assert.That(TaskLines.AllDone(lines), Is.True);
        }

        [Test]
        public void ALostSquadLeavesTheLineOpenAndSaysWhy()
        {
            var run = new MissionProgress(10, 1f);
            run.Collect(10);
            run.Fail();

            IReadOnlyList<TaskLine> lines = Lines(run);

            Assert.That(lines[1].Done, Is.False);
            Assert.That(lines[1].Detail, Is.EqualTo("LOST"));
        }

        [Test]
        public void AnAlmostFinishedHoldNeverReadsAsAHundred()
        {
            // Otherwise the card says the squad is out for a frame before they are, which is the
            // one frame in a run where that matters.
            IReadOnlyList<TaskLine> lines =
                MissionTasks.Describe(0, 0, MissionState.Extracting, 0.999f);

            Assert.That(lines[1].Detail, Is.EqualTo("99%"));
        }
    }
}
