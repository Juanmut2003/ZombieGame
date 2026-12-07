#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Base;
using ZombieGame.Combat;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// A wave that goes for the colony, not only for the player.
    /// </summary>
    /// <remarks>
    /// The night existed long before any of this and was a chore with no outcome: the horde
    /// walked at the MC alone, so the three people standing on the plot could not be touched and
    /// there was nothing to lose by holding badly. These cover the two halves of fixing that —
    /// the horde being able to hunt a crowd, and the colony being able to lose somebody.
    /// </remarks>
    [TestFixture]
    public sealed class NightCrowdTests
    {
        private ZombieDefinition _walker = null!;

        /// <summary>
        /// A walker that can see all round it and a long way.
        /// </summary>
        /// <remarks>
        /// Both widened from the real numbers so that these tests are about who a zombie picks
        /// and not about which way it happens to be facing when it is put down. Where the cone
        /// itself is the question, that is PerceptionMathTests' business.
        /// </remarks>
        [SetUp]
        public void MakeWalker()
        {
            _walker = ScriptableObject.CreateInstance<ZombieDefinition>();
            var serialized = new UnityEditor.SerializedObject(_walker);
            serialized.FindProperty("_viewDistance").floatValue = 20f;
            serialized.FindProperty("_viewHalfAngleDegrees").floatValue = 180f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void DropWalker() => Object.DestroyImmediate(_walker);

        private static ZombieManager Horde() =>
            new(capacity: 16, crowd: CrowdSettings.None, seed: 4242);

        [Test]
        public void EachZombieGoesForWhoeverIsNearestIt()
        {
            ZombieManager horde = Horde();

            // One by each person, so "nearest" and "the one the horde agreed on" cannot be the
            // same answer by accident.
            horde.Spawn(_walker, new Vector2(0f, 1f));
            horde.Spawn(_walker, new Vector2(10f, 1f));

            var people = new[]
            {
                new Quarry(new Vector2(0f, 0f), 0.25f, 1),
                new Quarry(new Vector2(10f, 0f), 0.25f, 2),
            };

            horde.Perceive(people);

            Assert.That(horde.Get(0).Quarry, Is.EqualTo(1));
            Assert.That(horde.Get(1).Quarry, Is.EqualTo(2), "the far one filed past somebody closer");
        }

        [Test]
        public void SeveralPeopleAreBittenInTheSameStep()
        {
            ZombieManager horde = Horde();

            horde.Spawn(_walker, new Vector2(0f, 0.3f));
            horde.Spawn(_walker, new Vector2(10f, 0.3f));

            var people = new[]
            {
                new Quarry(new Vector2(0f, 0f), 0.25f, 1),
                new Quarry(new Vector2(10f, 0f), 0.25f, 2),
            };

            horde.Perceive(people);
            horde.Decide(people, 0.02f);

            var hurt = new float[2];
            var kinds = new DamageType[2];
            horde.BiteEach(people, 0.02f, hurt, kinds);

            // Both, in one step. A night where the wave takes turns is a night the colony can
            // always win by standing in a line.
            Assert.That(hurt[0], Is.GreaterThan(0f), "the first was not bitten");
            Assert.That(hurt[1], Is.GreaterThan(0f), "the second was not bitten");
        }

        [Test]
        public void NobodyBitesSomebodyWhoIsNoLongerThere()
        {
            ZombieManager horde = Horde();
            horde.Spawn(_walker, new Vector2(0f, 0.3f));

            var both = new[]
            {
                new Quarry(new Vector2(0f, 0f), 0.25f, 1),
                new Quarry(new Vector2(10f, 0f), 0.25f, 2),
            };

            horde.Perceive(both);
            horde.Decide(both, 0.02f);
            Assert.That(horde.Get(0).Quarry, Is.EqualTo(1));

            // Number one is dead and off the list, which is exactly what the plot looks like a
            // frame after somebody falls. The zombie standing over them must move on rather
            // than keep chewing a patch of ground.
            var left = new[] { both[1] };
            horde.Decide(left, 0.02f);

            var hurt = new float[1];
            var kinds = new DamageType[1];
            horde.BiteEach(left, 0.02f, hurt, kinds);

            Assert.That(horde.Get(0).Quarry, Is.EqualTo(0), "it is still hunting the dead");
            Assert.That(hurt[0], Is.EqualTo(0f), "it bit somebody ten metres away");
        }

        [Test]
        public void AHordeWithNobodyToHuntDoesNotChase()
        {
            ZombieManager horde = Horde();
            horde.Spawn(_walker, new Vector2(0f, 0.3f));

            // The plot after the last person is gone. It has to be a quiet horde, not a crash
            // and not one chasing index zero of an empty list.
            Assert.That(horde.Perceive(System.ReadOnlySpan<Quarry>.Empty), Is.EqualTo(0));
            Assert.That(horde.Decide(System.ReadOnlySpan<Quarry>.Empty, 0.02f), Is.EqualTo(0));
        }

        [Test]
        public void TheSingleTargetHordeIsUntouched()
        {
            ZombieManager horde = Horde();
            horde.Spawn(_walker, new Vector2(0f, 0.3f));

            // Every mission zone still goes down this path. The crowd work was added beside it
            // rather than through it, and this is the test that says so.
            Assert.That(horde.Perceive(Vector2.zero, 0.25f), Is.EqualTo(1));
            Assert.That(horde.Decide(Vector2.zero, 0.02f), Is.EqualTo(1));
            Assert.That(
                horde.BiteAt(Vector2.zero, 0.25f, 0.02f, out DamageType _),
                Is.GreaterThan(0f));
        }

        [Test]
        public void SomebodyWhoGoesDownCanBeBroughtRoundBadly()
        {
            var health = new Health(100f);
            health.TakeDamage(new DamageInfo(100f, DamageType.Sharp));
            Assume.That(health.IsAlive, Is.False);

            // PROJECT.md 3.4, Survival: going down is a severe injury, not the end of the run.
            // A quarter of their health is the difference between standing up and being whole,
            // and it has to be above zero or they fall over again on the same frame.
            Assert.That(health.Revive(0.25f), Is.True);
            Assert.That(health.IsAlive, Is.True);
            Assert.That(health.Current, Is.EqualTo(25f).Within(0.001f));
        }

        [Test]
        public void RevivingSomebodyStillOnTheirFeetChangesNothing()
        {
            var health = new Health(100f);
            health.TakeDamage(new DamageInfo(40f, DamageType.Sharp));

            // Otherwise a second bite on the way down would top the MC back up to a quarter,
            // which would make being nearly dead safer than being hurt.
            Assert.That(health.Revive(0.25f), Is.False);
            Assert.That(health.Current, Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void HealingStillRefusesTheDead()
        {
            var health = new Health(100f);
            health.Kill();

            // Revive is a decision somebody makes; a bandage is not. The two must not blur.
            Assert.That(health.Heal(50f), Is.EqualTo(0f));
            Assert.That(health.IsAlive, Is.False);
        }

        [Test]
        public void AColonyCanLoseSomebody()
        {
            var site = new BuildSite(Vector2.zero, 12, 12);
            var colony = new Colony(site);
            colony.AddFounder("Ada");
            Survivor bram = colony.AddFounder("Bram");
            colony.AddFounder("Cato");

            Survivor? lost = colony.Lose(bram.Id);

            Assert.That(lost, Is.SameAs(bram));
            Assert.That(colony.Count, Is.EqualTo(2));
            Assert.That(colony.Find(bram.Id), Is.Null, "the dead are still on the roster");
        }

        [Test]
        public void TheDeadDoNotHoldAJobOpen()
        {
            var shedKind = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new UnityEditor.SerializedObject(shedKind);
            serialized.FindProperty("_displayName").stringValue = "Shed";
            UnityEditor.SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 1;
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("_width").intValue = 2;
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("_height").intValue = 2;
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("_workPosts").intValue = 2;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var site = new BuildSite(Vector2.zero, 12, 12);
            site.TryPlace(new BuildingFootprint(2, 2), new Vector2Int(1, 1), shedKind, out int shed);

            var colony = new Colony(site);
            Survivor bram = colony.AddFounder("Bram");
            colony.Assign(bram.Id, shed);
            Assume.That(colony.WorkersAt(shed), Is.EqualTo(1));

            colony.Lose(bram.Id);

            Assert.That(colony.WorkersAt(shed), Is.EqualTo(0), "a dead man is still at work");
            Assert.That(bram.Workplace, Is.EqualTo(0));
        }

        [Test]
        public void ANumberIsNeverHandedOutTwice()
        {
            var site = new BuildSite(Vector2.zero, 12, 12);
            var colony = new Colony(site);
            Survivor ada = colony.AddFounder("Ada");
            colony.Lose(ada.Id);

            Survivor newcomer = colony.AddFounder("Dagny");

            // A figure on the plot and a line in a save file both remember people by number.
            // Reusing a dead one's number makes the newcomer walk in wearing their job.
            Assert.That(newcomer.Id, Is.Not.EqualTo(ada.Id), "the newcomer is wearing a dead name");
        }
    }
}
