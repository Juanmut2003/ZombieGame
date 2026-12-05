#nullable enable
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Economy;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// The shelf the hammer opens: what each slot says, and which ones can be pressed.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Building was six number keys and a line of help text, which meant the
    /// only way to find out that building was possible at all was to be told. These cover what
    /// the replacement puts on screen: a name, a price, and whether the colony can pay it.
    /// </remarks>
    [TestFixture]
    public sealed class BuildBarTests
    {
        private static BuildingDefinition Building(string name, int price)
        {
            var what = ScriptableObject.CreateInstance<BuildingDefinition>();
            var serialized = new SerializedObject(what);
            serialized.FindProperty("_displayName").stringValue = name;

            SerializedProperty cost = serialized.FindProperty("_cost");
            cost.arraySize = 1;
            cost.GetArrayElementAtIndex(0).FindPropertyRelative("_kind").enumValueIndex =
                (int)ResourceKind.Materials;
            cost.GetArrayElementAtIndex(0).FindPropertyRelative("_amount").intValue = price;

            SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 1;
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("_width").intValue = 1;
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("_height").intValue = 1;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return what;
        }

        [Test]
        public void AnEmptySlotOffersNothing()
        {
            BuildOffer offer = BuildBar.Offer(null, null);

            Assert.That(offer.Exists, Is.False);
            Assert.That(offer.Title, Is.Empty, "a slot with nothing in it is drawn as nothing");
            Assert.That(offer.Price, Is.Empty);
        }

        [Test]
        public void ASlotSaysWhatItIsAndWhatItCosts()
        {
            BuildingDefinition fence = Building("Wooden Fence", 8);
            try
            {
                BuildOffer offer = BuildBar.Offer(fence, null);

                Assert.That(offer.Exists, Is.True);
                Assert.That(offer.Title, Is.EqualTo("WOODEN FENCE"), "the HUD shouts");
                Assert.That(offer.Price, Does.Contain("8"));
                Assert.That(
                    offer.Affordable,
                    Is.True,
                    "a scene with no economy lets everything be built");
            }
            finally
            {
                Object.DestroyImmediate(fence);
            }
        }

        [Test]
        public void AColonyThatCannotPayStillSeesThePrice()
        {
            BuildingDefinition tower = Building("Watchtower", 45);
            try
            {
                var stores = new Stockpile();
                stores.Add(ResourceKind.Materials, 20);

                BuildOffer offer = BuildBar.Offer(tower, stores);

                // The whole point of dimming rather than hiding: the price is the answer to why
                // the slot is dim, and a slot gone blank would read as a broken menu.
                Assert.That(offer.Affordable, Is.False);
                Assert.That(offer.Price, Does.Contain("45"));
                Assert.That(offer.Title, Is.EqualTo("WATCHTOWER"));
            }
            finally
            {
                Object.DestroyImmediate(tower);
            }
        }

        [Test]
        public void ASlotTheColonyCanAffordIsOffered()
        {
            BuildingDefinition fence = Building("Wooden Fence", 8);
            try
            {
                var stores = new Stockpile();
                stores.Add(ResourceKind.Materials, 8);

                Assert.That(
                    BuildBar.Offer(fence, stores).Affordable,
                    Is.True,
                    "exactly enough is enough");
            }
            finally
            {
                Object.DestroyImmediate(fence);
            }
        }
    }
}
