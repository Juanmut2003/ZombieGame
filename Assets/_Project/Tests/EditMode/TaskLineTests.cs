#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using ZombieGame.Core.Tasks;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// What a list of tasks adds up to.
    /// </summary>
    /// <remarks>
    /// The card on the HUD draws these, and the heading it draws depends on whether the list is
    /// finished. An empty list counting as finished would put "ALL DONE" over a colony that has
    /// been asked for nothing, which is the one case worth pinning down.
    /// </remarks>
    [TestFixture]
    public sealed class TaskLineTests
    {
        private static readonly TaskLine Open = new("BUILD A FARM", false);
        private static readonly TaskLine Ticked = new("BUILD A BARRACKS", true, "UP");

        [Test]
        public void AListWithSomethingLeftIsNotDone()
        {
            var lines = new List<TaskLine> { Ticked, Open };

            Assert.That(TaskLines.AllDone(lines), Is.False);
            Assert.That(TaskLines.Done(lines), Is.EqualTo(1));
        }

        [Test]
        public void AListWithNothingLeftIsDone()
        {
            var lines = new List<TaskLine> { Ticked, Ticked };

            Assert.That(TaskLines.AllDone(lines), Is.True);
            Assert.That(TaskLines.Done(lines), Is.EqualTo(2));
        }

        [Test]
        public void NothingToDoIsNotTheSameAsDone()
        {
            Assert.That(TaskLines.AllDone(new List<TaskLine>()), Is.False);
            Assert.That(TaskLines.AllDone(null), Is.False);
            Assert.That(TaskLines.Done(null), Is.EqualTo(0));
        }

        [Test]
        public void ALineReadsAsATickBoxAndWhatItStandsAt()
        {
            Assert.That(TaskLines.Row(Open), Is.EqualTo("[ ] BUILD A FARM"));
            Assert.That(TaskLines.Row(Ticked), Is.EqualTo("[X] BUILD A BARRACKS   UP"));
        }

        [Test]
        public void ACardIsItsHeadingAndThenOneLineEach()
        {
            string card = TaskLines.Card("SURVIVOR TASKS", new List<TaskLine> { Ticked, Open });

            Assert.That(
                card,
                Is.EqualTo("SURVIVOR TASKS\n[X] BUILD A BARRACKS   UP\n[ ] BUILD A FARM"));
            Assert.That(TaskLines.Card("SURVIVOR TASKS", null), Is.EqualTo("SURVIVOR TASKS"));
        }
    }
}
