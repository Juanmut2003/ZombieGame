#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ZombieGame.Core.Roster;
using ZombieGame.Editor.Content;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Characters built out of parts: what fits what, and who a seed turns out to be.
    /// </summary>
    /// <remarks>
    /// The point of the parts is that a colony of twenty people does not need twenty drawings.
    /// What that buys is only real if the layers agree with each other — one reading of the
    /// direction, one frame count per view — and if a person comes back the same after a save.
    /// Both are the kind of thing that looks fine in one screenshot and is wrong all game.
    /// </remarks>
    [TestFixture]
    public sealed class CharacterPartTests
    {
        private static CharacterWardrobe Wardrobe()
        {
            CharacterWardrobe wardrobe = CharacterPartLibrary.Load();
            Assert.That(
                wardrobe,
                Is.Not.Null,
                "no wardrobe — run ZombieGame/Content/Rebuild Character Parts");
            return wardrobe;
        }

        [Test]
        public void TheWardrobeHasSomethingForEveryLayer()
        {
            CharacterWardrobe wardrobe = Wardrobe();

            foreach (CharacterPartKind kind in new[]
                     { CharacterPartKind.Legs, CharacterPartKind.Body, CharacterPartKind.Head })
            {
                Assert.That(
                    wardrobe.Parts(kind).Count,
                    Is.GreaterThan(1),
                    $"nothing to choose from for the {kind}");
            }
        }

        [Test]
        public void EveryPartWalksInEveryDirection()
        {
            foreach (CharacterPart part in Wardrobe().All)
            {
                // A part with a hole in a view is a person who flickers out of existence for
                // one frame of their own walk, every walk, which no screenshot would catch.
                foreach (CharacterView view in new[]
                         {
                             CharacterView.Front, CharacterView.Back,
                             CharacterView.Left, CharacterView.Right,
                         })
                {
                    Sprite[] frames = part.ViewFor(view);
                    Assert.That(frames.Length, Is.GreaterThan(0), $"{part.Id} has no {view}");
                    foreach (Sprite frame in frames)
                    {
                        Assert.That(frame, Is.Not.Null, $"{part.Id} has a hole in its {view}");
                    }
                }
            }
        }

        [Test]
        public void ThePartsDrawnAsLayersAgreeOnHowLongAWalkIs()
        {
            // The six parts drawn as layers are cut from one grid and must stay in step: a
            // four-frame head over an eight-frame body nods at half the rate of the walk.
            var counts = new Dictionary<CharacterView, int>();
            foreach (CharacterPart part in Wardrobe().All)
            {
                if (!part.Id.StartsWith("legs_") && !part.Id.StartsWith("body_")
                                                 && !part.Id.StartsWith("head_"))
                {
                    continue;
                }

                foreach (CharacterView view in new[]
                         {
                             CharacterView.Front, CharacterView.Back,
                             CharacterView.Left, CharacterView.Right,
                         })
                {
                    int length = part.ViewFor(view).Length;
                    if (counts.TryGetValue(view, out int known))
                    {
                        Assert.That(length, Is.EqualTo(known), $"{part.Id} is out of step on {view}");
                    }
                    else
                    {
                        counts[view] = length;
                    }
                }
            }

            Assert.That(counts.Count, Is.EqualTo(4), "the drawn parts are missing");
        }

        [Test]
        public void EveryPartIsDrawnOnTheProjectsCanvas()
        {
            // Measured off the drawings rather than trusted: a layer cut at another scale lines
            // up on its own and is a head floating over a body the moment it is worn.
            foreach (CharacterPart part in Wardrobe().All)
            {
                Sprite pose = part.Front[0];
                Assert.That(pose.rect.height, Is.EqualTo(64f), $"{part.Id} is the wrong size");
                Assert.That(pose.rect.width, Is.EqualTo(64f), $"{part.Id} is the wrong size");
                Assert.That(
                    pose.pixelsPerUnit,
                    Is.EqualTo(64f),
                    $"{part.Id} would stand a different size on the same ground");
            }
        }

        [Test]
        public void ThePartAssetsAreWhereTheWardrobeSaysTheyAre()
        {
            foreach (CharacterPart part in Wardrobe().All)
            {
                string path = AssetDatabase.GetAssetPath(part);
                Assert.That(path, Does.StartWith("Assets/_Project/Data/Characters/Parts/"));
            }
        }

        [Test]
        public void TheSameSeedIsAlwaysTheSamePerson()
        {
            CharacterWardrobe wardrobe = Wardrobe();

            // A colonist is stored as a number, so this is the whole of their identity: if it
            // drifted, every survivor would be a stranger after a reload.
            Assert.That(wardrobe.Random(7), Is.EqualTo(wardrobe.Random(7)));
            Assert.That(wardrobe.Random(7), Is.Not.EqualTo(default(CharacterBuild)));
        }

        [Test]
        public void ARowOfSeedsIsNotARowOfClones()
        {
            CharacterWardrobe wardrobe = Wardrobe();

            var seen = new HashSet<CharacterBuild>();
            for (int seed = 0; seed < 8; seed++)
            {
                seen.Add(wardrobe.Random(seed));
            }

            // The colony's people stand next to each other all day. Counting from one to eight
            // and getting two faces is the failure the whole layered business exists to avoid.
            Assert.That(seen.Count, Is.GreaterThan(3), "the colony is a row of clones");
        }

        [Test]
        public void EverySeedProducesSomebodyWhoCanBeDrawn()
        {
            CharacterWardrobe wardrobe = Wardrobe();

            for (int seed = -4; seed < 12; seed++)
            {
                CharacterBuild build = wardrobe.Random(seed);
                foreach (CharacterPartKind kind in new[]
                         {
                             CharacterPartKind.Legs, CharacterPartKind.Body,
                             CharacterPartKind.Head,
                         })
                {
                    Assert.That(
                        wardrobe.Find(kind, build.Wearing(kind)),
                        Is.Not.Null,
                        $"seed {seed} has no {kind}");
                }
            }
        }

        [Test]
        public void ANameThatIsGoneStillProducesSomebody()
        {
            CharacterWardrobe wardrobe = Wardrobe();

            // A save written before a part was renamed still has to produce a person. Somebody
            // in the wrong trousers is a bug worth having; somebody with no legs is not.
            CharacterPart? found = wardrobe.Find(CharacterPartKind.Legs, "nothing_like_this");
            Assert.That(found, Is.Not.Null);
            Assert.That(found!.Kind, Is.EqualTo(CharacterPartKind.Legs));
        }

        [Test]
        public void TheArrowsGoBothWaysAndComeBack()
        {
            var ids = new[] { "a", "b", "c" };

            Assert.That(CharacterCreator.Next(ids, "a", 1), Is.EqualTo("b"));
            Assert.That(CharacterCreator.Next(ids, "c", 1), Is.EqualTo("a"), "forward does not wrap");
            Assert.That(CharacterCreator.Next(ids, "a", -1), Is.EqualTo("c"), "back does not wrap");

            // A name that is not in the list at all — an older save, a renamed part — has to go
            // somewhere rather than leaving the arrow dead.
            Assert.That(CharacterCreator.Next(ids, "gone", 1), Is.EqualTo("b"));
            Assert.That(CharacterCreator.Next(System.Array.Empty<string>(), "a", 1), Is.Empty);
        }

        [Test]
        public void TheCreatorOpensOnSomebodyAndChangesOneLayerAtATime()
        {
            var creator = new CharacterCreator(Wardrobe());

            CharacterBuild opened = creator.Build;
            Assert.That(opened.IsEmpty, Is.False, "the creator opens on nobody");

            creator.Cycle(CharacterPartKind.Head, 1);

            Assert.That(creator.Build.Head, Is.Not.EqualTo(opened.Head), "the head did not change");
            Assert.That(creator.Build.Body, Is.EqualTo(opened.Body), "changing the head moved the body");
            Assert.That(creator.Build.Legs, Is.EqualTo(opened.Legs), "changing the head moved the legs");
        }

        [Test]
        public void MakingSomebodyIsRememberedAndCanBeTakenBack()
        {
            var creation = new CharacterCreation();
            Assert.That(creation.HasBuild, Is.False);

            creation.Make(default(CharacterBuild));
            Assert.That(creation.HasBuild, Is.False, "nobody is somebody");

            var somebody = new CharacterBuild("legs_jeans", "body_tank", "head_short");
            creation.Make(somebody);
            Assert.That(creation.HasBuild, Is.True);
            Assert.That(creation.Build, Is.EqualTo(somebody));

            creation.Clear();
            Assert.That(creation.HasBuild, Is.False);
        }

        [Test]
        public void AViewWithNoDrawingsFallsBackToTheFront()
        {
            var front = new[] { Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero) };
            Sprite[] none = System.Array.Empty<Sprite>();

            Assert.That(CharacterViews.Pick(CharacterView.Back, front, none, none, none), Is.EqualTo(front));
            Assert.That(CharacterViews.Pick(CharacterView.Left, front, none, none, none), Is.EqualTo(front));
        }

        [Test]
        public void WhichWayAFigureIsDrawnFollowsWhereItIsGoing()
        {
            Assert.That(CharacterViews.Facing(Vector2.right, 0.35f), Is.EqualTo(CharacterView.Right));
            Assert.That(CharacterViews.Facing(Vector2.left, 0.35f), Is.EqualTo(CharacterView.Left));
            Assert.That(CharacterViews.Facing(Vector2.up, 0.35f), Is.EqualTo(CharacterView.Back));
            Assert.That(CharacterViews.Facing(Vector2.down, 0.35f), Is.EqualTo(CharacterView.Front));

            // Walking mostly up with a lean in it stays a back view, or a figure crossing the
            // plot diagonally would flicker between two drawings every few steps.
            Assert.That(
                CharacterViews.Facing(new Vector2(0.2f, 0.98f), 0.35f),
                Is.EqualTo(CharacterView.Back));
        }
    }
}
