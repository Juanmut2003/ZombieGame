#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using ZombieGame.Editor.Art;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The ruins set: that the art a zone asks for is there, and that it means one thing.
    /// </summary>
    /// <remarks>
    /// The furniture is cut art referred to by name, so the one way it can break is a name: a
    /// piece renamed or dropped leaves a zone with a hole in it, and a lootable piece without
    /// its ring leaves the player trying every cupboard in a castle. Neither shows up in a
    /// scene build, which falls back to a crate and says nothing, so it is checked here.
    /// </remarks>
    public sealed class RuinsFurnitureTests
    {
        [Test]
        public void EveryPieceAZoneCanAskForIsInTheProject()
        {
            if (!RuinsArt.IsInstalled)
            {
                Assert.Ignore("the ruins set is not in this project");
            }

            var missing = new List<string>();
            foreach (string piece in EveryPiece())
            {
                if (RuinsArt.Named(piece) == null)
                {
                    missing.Add(piece);
                }
            }

            Assert.That(missing, Is.Empty, "named furniture with no sprite behind it");
        }

        [Test]
        public void EveryLootablePieceHasItsRing()
        {
            if (!RuinsArt.IsInstalled)
            {
                Assert.Ignore("the ruins set is not in this project");
            }

            var bare = new List<string>();
            foreach (string piece in RuinsArt.EveryLootPiece())
            {
                if (RuinsArt.OutlineOf(piece) == null)
                {
                    bare.Add(piece);
                }
            }

            Assert.That(
                bare,
                Is.Empty,
                "containers the player cannot tell from the furniture around them");
        }

        /// <summary>
        /// A piece is a container or it is scenery, and the player learns which from the first
        /// one they see. A shelf that can be searched in the kitchen and cannot in the hall is
        /// the one fault no amount of art fixes.
        /// </summary>
        [Test]
        public void NothingIsBothAContainerAndScenery()
        {
            var containers = new HashSet<string>(RuinsArt.EveryLootPiece());
            var both = new List<string>();
            foreach (string piece in Dressing())
            {
                if (containers.Contains(piece))
                {
                    both.Add(piece);
                }
            }

            Assert.That(both, Is.Empty, "pieces that are sometimes searchable");
        }

        [Test]
        public void TheFillingStationsDrumsAreContainersAndThePumpsAreNot()
        {
            var containers = new HashSet<string>(RuinsArt.LootFor("Pumps"));
            Assert.That(containers, Is.Not.Empty, "the station has nothing to loot");

            foreach (string pump in RuinsArt.Pumps)
            {
                Assert.That(
                    containers.Contains(pump),
                    Is.False,
                    $"{pump} looks openable, and there is nothing left in a pump");
            }
        }

        /// <summary>Every piece named anywhere, container or scenery.</summary>
        private static IEnumerable<string> EveryPiece()
        {
            var all = new List<string>(RuinsArt.EveryLootPiece());
            all.AddRange(Dressing());
            return all;
        }

        private static IEnumerable<string> Dressing()
        {
            var all = new List<string>();
            all.AddRange(RuinsArt.Beds);
            all.AddRange(RuinsArt.Seats);
            all.AddRange(RuinsArt.Tables);
            all.AddRange(RuinsArt.Fittings);
            all.AddRange(RuinsArt.Wreckage);
            all.AddRange(RuinsArt.Overgrowth);
            all.AddRange(RuinsArt.Street);
            all.AddRange(RuinsArt.Pumps);
            return all;
        }
    }
}
