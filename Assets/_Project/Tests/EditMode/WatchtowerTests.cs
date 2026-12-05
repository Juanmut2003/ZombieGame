#nullable enable
using NUnit.Framework;
using UnityEngine;
using ZombieGame.AI;
using ZombieGame.Base;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The watchtower: who shoots from it, at what, and what it looks like once it is chewed.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4. The tower is the only defence structure with a worker, so it is the
    /// one place on the plot where the colony fights back without the player standing there.
    /// These cover the two decisions that rest on: whether somebody counts as a guard, and
    /// which of the wave they shoot at.
    /// </remarks>
    [TestFixture]
    public sealed class WatchtowerTests
    {
        /// <summary>A one-rung building, optionally a guard post, optionally with damaged art.</summary>
        private static BuildingDefinition Built(
            string name,
            int hitPoints,
            bool guardPost,
            bool withWornArt = false)
        {
            var what = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new UnityEditor.SerializedObject(what);
            serialized.FindProperty("_displayName").stringValue = name;

            UnityEditor.SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 1;

            UnityEditor.SerializedProperty rung = levels.GetArrayElementAtIndex(0);
            rung.FindPropertyRelative("_width").intValue = 2;
            rung.FindPropertyRelative("_height").intValue = 2;
            rung.FindPropertyRelative("_workPosts").intValue = guardPost ? 1 : 0;
            rung.FindPropertyRelative("_hitPoints").intValue = hitPoints;
            rung.FindPropertyRelative("_guardPost").boolValue = guardPost;

            if (withWornArt)
            {
                rung.FindPropertyRelative("_hurtSprite").objectReferenceValue = Drawn();
                rung.FindPropertyRelative("_wreckedSprite").objectReferenceValue = Drawn();
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return what;
        }

        /// <summary>A sprite with nothing in it. Only its identity is ever looked at.</summary>
        private static Sprite Drawn()
        {
            var texture = new Texture2D(2, 2);
            return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0f));
        }

        private static PlacedBuilding Standing(BuildingDefinition what, int damage = 0) =>
            new(1, Vector2Int.zero, new BuildingFootprint(2, 2), what, 1, damage);

        private static ZombieState[] Horde(params Vector2[] where)
        {
            var horde = new ZombieState[where.Length];
            for (int i = 0; i < where.Length; i++)
            {
                horde[i].Position = where[i];
            }

            return horde;
        }

        [Test]
        public void AGuardShootsTheNearestOfTheWave()
        {
            ZombieState[] horde = Horde(
                new Vector2(0f, 8f), new Vector2(0f, 3f), new Vector2(0f, 12f));

            int target = TowerGuards.NearestTo(Vector2.zero, reach: 20f, horde);

            Assert.That(target, Is.EqualTo(1), "the one about to reach the ladder");
        }

        [Test]
        public void NothingWithinReachIsNothingToShootAt()
        {
            ZombieState[] horde = Horde(new Vector2(0f, 30f));

            Assert.That(
                TowerGuards.NearestTo(Vector2.zero, reach: 20f, horde),
                Is.EqualTo(-1),
                "out past the gun's reach");

            Assert.That(
                TowerGuards.NearestTo(Vector2.zero, reach: 20f, System.Array.Empty<ZombieState>()),
                Is.EqualTo(-1),
                "a quiet night");

            Assert.That(
                TowerGuards.NearestTo(Vector2.zero, reach: 0f, Horde(Vector2.one)),
                Is.EqualTo(-1),
                "no gun, no shot");
        }

        [Test]
        public void OnlyAGuardPostIsAFiringPosition()
        {
            BuildingDefinition tower = Built("Watchtower", hitPoints: 150, guardPost: true);
            BuildingDefinition farm = Built("Farm", hitPoints: 0, guardPost: false);

            Assert.That(TowerGuards.IsAPost(Standing(tower)), Is.True);
            Assert.That(TowerGuards.IsAPost(Standing(farm)), Is.False, "a farmhand is not a guard");
        }

        [Test]
        public void NobodyStandsWatchOnARuin()
        {
            BuildingDefinition tower = Built("Watchtower", hitPoints: 150, guardPost: true);

            Assert.That(TowerGuards.IsAPost(Standing(tower, damage: 149)), Is.True, "still up");
            Assert.That(TowerGuards.IsAPost(Standing(tower, damage: 150)), Is.False, "a heap of boards");
        }

        [Test]
        public void AGuardPostIsWorkEvenThoughItYieldsNothing()
        {
            BuildingDefinition tower = Built("Watchtower", hitPoints: 150, guardPost: true);
            BuildingDefinition shed = Built("Shed", hitPoints: 20, guardPost: false);

            Assert.That(tower.Level(1)!.HasWork, Is.True, "a night held is what it brings in");
            Assert.That(shed.Level(1)!.HasWork, Is.False);
        }

        [Test]
        public void DamageShowsAsADrawingWhereThereIsOne()
        {
            BuildingDefinition tower =
                Built("Watchtower", hitPoints: 100, guardPost: true, withWornArt: true);

            BuildingLevel rung = tower.Level(1)!;

            Assert.That(
                BuildingView.Worn(Standing(tower, damage: 10), hurtBelow: 0.6f),
                Is.Null,
                "a scratch is still the whole tower");

            Assert.That(
                BuildingView.Worn(Standing(tower, damage: 60), hurtBelow: 0.6f),
                Is.SameAs(rung.HurtSprite),
                "battered");

            Assert.That(
                BuildingView.Worn(Standing(tower, damage: 100), hurtBelow: 0.6f),
                Is.SameAs(rung.WreckedSprite),
                "collapsed");
        }

        [Test]
        public void AnythingNobodyHasDrawnTwiceIsStillTinted()
        {
            BuildingDefinition fence = Built("Wooden Fence", hitPoints: 60, guardPost: false);

            Assert.That(
                BuildingView.Worn(Standing(fence, damage: 59), hurtBelow: 0.6f),
                Is.Null,
                "no damaged art: the tint is the answer");

            Assert.That(
                BuildingView.Worn(Standing(fence, damage: 60), hurtBelow: 0.6f),
                Is.Null);
        }
        /// <summary>
        /// PROJECT.md 4.2.4. Without a perch the shipped tower draws its guard standing on the
        /// grass at its foot, which reads as somebody loitering beside a tower rather than
        /// manning it — the whole reason the field exists.
        /// </summary>
        [Test]
        public void TheShippedTowerPutsItsGuardOnThePlatform()
        {
            var tower = UnityEditor.AssetDatabase.LoadAssetAtPath<BuildingDefinition>(
                "Assets/_Project/Data/Buildings/Watchtower.asset");

            Assert.That(tower, Is.Not.Null, "the watchtower is not in the catalogue");

            BuildingLevel? rung = tower!.Level(1);
            Assert.That(rung, Is.Not.Null);
            Assert.That(rung!.IsGuardPost, Is.True, "the tower stopped being a guard post");
            Assert.That(rung.HasAPerch, Is.True, "the tower has no platform to stand on");

            // The sheet is two units square around its middle, so a perch outside that would
            // put the guard beside the tower rather than on it.
            Assert.That(rung.Perch.y, Is.GreaterThan(0f), "the platform is below the middle");
            Assert.That(rung.Perch.y, Is.LessThan(1f), "the guard is drawn above the tower");
            Assert.That(
                Mathf.Abs(rung.Perch.x), Is.LessThan(1f), "the guard is drawn beside the tower");
        }

        /// <summary>
        /// Every room keeps the behaviour it had: no perch, so nothing is lifted anywhere.
        /// </summary>
        [Test]
        public void ARoomHasNoPerch()
        {
            foreach (string name in new[] { "Barracks", "Farm", "Well", "Generator" })
            {
                var what = UnityEditor.AssetDatabase.LoadAssetAtPath<BuildingDefinition>(
                    $"Assets/_Project/Data/Buildings/{name}.asset");

                Assert.That(what, Is.Not.Null, $"{name} is not in the catalogue");

                BuildingLevel? rung = what!.Level(1);
                Assert.That(rung, Is.Not.Null);
                Assert.That(
                    rung!.HasAPerch, Is.False, $"{name} lifts its workers off its own floor");
            }
        }
    }
}
