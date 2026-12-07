#nullable enable
using NUnit.Framework;
using ZombieGame.Waves;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// How many walk in on a given night.
    /// </summary>
    /// <remarks>
    /// The curve the whole of M3 hangs off. What matters is that it climbs — a colony that is
    /// never pressed has no reason to build anything — and that it stops climbing somewhere a
    /// machine can still draw.
    /// </remarks>
    [TestFixture]
    public sealed class WaveScheduleTests
    {
        private static readonly WaveSettings Settings = new WaveSettings(3, 2, 40);

        [Test]
        public void TheFirstNightIsAHandful()
        {
            Assert.That(WaveSchedule.ArrivingOn(1, Settings), Is.EqualTo(3));
        }

        [Test]
        public void EveryNightIsWorseThanTheOneBefore()
        {
            int last = 0;
            for (int night = 1; night <= 10; night++)
            {
                int many = WaveSchedule.ArrivingOn(night, Settings);
                Assert.That(many, Is.GreaterThan(last), $"night {night} is a night off");
                last = many;
            }
        }

        [Test]
        public void ItStopsClimbingAtTheCeiling()
        {
            // Otherwise night forty is a thousand bodies and the frame rate decides the fight.
            Assert.That(WaveSchedule.ArrivingOn(500, Settings), Is.EqualTo(40));
            Assert.That(WaveSchedule.ArrivingOn(100000, Settings), Is.EqualTo(40));
        }

        [Test]
        public void ThereIsNoNightZero()
        {
            Assert.That(WaveSchedule.ArrivingOn(0, Settings), Is.EqualTo(0));
            Assert.That(WaveSchedule.ArrivingOn(-4, Settings), Is.EqualTo(0));
        }

        [Test]
        public void ANightWithNobodyComingSaysSo()
        {
            var quiet = new WaveSettings(firstNight: 0, perNight: 0, most: 1);

            Assert.That(WaveSchedule.ArrivingOn(1, quiet), Is.EqualTo(0));
            Assert.That(WaveSchedule.Estimate(1, quiet), Is.EqualTo("QUIET"));
        }

        [Test]
        public void TheEstimateIsARangeAroundTheTruth()
        {
            // Vague on purpose: §6 makes an accurate count a scouting job, and a scout tower
            // nobody has built yet cannot already be paying out.
            Assert.That(WaveSchedule.Estimate(1, Settings), Is.EqualTo("2-5"));
            Assert.That(WaveSchedule.Estimate(3, Settings), Is.EqualTo("6-9"));
        }

        [Test]
        public void AWaveCannotBeNegativeAndANightCannotBeEmptyByCeiling()
        {
            Assert.That(
                () => new WaveSettings(firstNight: -1),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
            Assert.That(
                () => new WaveSettings(perNight: -1),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
            Assert.That(
                () => new WaveSettings(most: 0),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }
    }
}
