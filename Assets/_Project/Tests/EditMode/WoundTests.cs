#nullable enable
using NUnit.Framework;
using ZombieGame.Base;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Wounds that outlive a run: what is kept, and what it means when it is read back.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.3. The whole point of this type is that a run costs something after it is
    /// over, so what is tested is the arithmetic the player feels across days rather than the
    /// moment of being hit.
    /// </remarks>
    public sealed class WoundTests
    {
        private const float Full = 120f;

        [Test]
        public void AFreshWoundIsNoWound()
        {
            var wound = new Wound();

            Assert.That(wound.IsHurt, Is.False);
            Assert.That(wound.Missing, Is.Zero);
            Assert.That(wound.HealthLeft(Full), Is.EqualTo(Full));
        }

        [Test]
        public void ComingHomeHurtIsRememberedAsWhatIsMissing()
        {
            var wound = new Wound();

            wound.Record(healthLeft: 30f, fullHealth: Full);

            Assert.That(wound.Missing, Is.EqualTo(90f));
            Assert.That(wound.HealthLeft(Full), Is.EqualTo(30f));
            Assert.That(wound.FractionOf(Full), Is.EqualTo(0.75f).Within(0.0001f));
        }

        /// <summary>
        /// A save written before wounds existed has no field for one, so it reads back as zero.
        /// Zero missing has to mean a whole MC; zero health left would mean every old save opens
        /// onto a corpse.
        /// </summary>
        [Test]
        public void AnOldSaveReadsBackAsAWholeCharacter()
        {
            var wound = new Wound();

            wound.SetMissing(0f);

            Assert.That(wound.IsHurt, Is.False);
            Assert.That(wound.HealthLeft(Full), Is.EqualTo(Full));
        }

        /// <summary>
        /// Whether to go out hurt is the player's decision, so the save file may never make it
        /// for them by handing the zone a character who is already dead.
        /// </summary>
        [Test]
        public void SomebodyOnTheirLastLegsIsStillSentOutAlive()
        {
            var wound = new Wound();

            wound.Record(healthLeft: 0f, fullHealth: Full);

            Assert.That(wound.Missing, Is.EqualTo(Full));
            Assert.That(wound.HealthLeft(Full), Is.GreaterThan(0f));
        }

        [Test]
        public void MendingTakesOffWhatItSaysAndNeverOvershoots()
        {
            var wound = new Wound();
            wound.Record(healthLeft: Full - 10f, fullHealth: Full);

            Assert.That(wound.Mend(4f), Is.EqualTo(4f));
            Assert.That(wound.Missing, Is.EqualTo(6f));

            Assert.That(wound.Mend(100f), Is.EqualTo(6f), "mended more than was missing");
            Assert.That(wound.IsHurt, Is.False);
            Assert.That(wound.Mend(5f), Is.Zero, "mended somebody who was already whole");
        }
    }
}
