#nullable enable
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Editor.Scenes;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// Which parts of the HUD answer a click, and which let it through to the plot.
    /// </summary>
    /// <remarks>
    /// The plot asks one question before it acts on a click — is the pointer on the HUD — and
    /// anything that answers yes while looking like empty air is a piece of the base the player
    /// cannot build on. The colony roster was exactly that: a 470 by 200 label in the top right
    /// with four short lines of text in it, swallowing every click in the quarter of the screen
    /// around them while the ghost under the cursor still showed green.
    /// </remarks>
    [TestFixture]
    public sealed class HudClickTests
    {
        private GameObject _parent = null!;

        [SetUp]
        public void MakeParent() => _parent = new GameObject("HUD", typeof(RectTransform));

        [TearDown]
        public void DropParent() => Object.DestroyImmediate(_parent);

        [Test]
        public void ALabelLetsAClickThrough()
        {
            Text label = UiSceneParts.CreateLabel(
                _parent.transform,
                "Colony Roster",
                "COLONY",
                anchoredPosition: Vector2.zero,
                size: new Vector2(470f, 200f),
                fontSize: 12,
                colour: Color.white);

            Assert.That(
                label.raycastTarget,
                Is.False,
                "a label is not a control, and this one covers a quarter of the base");
        }

        [Test]
        public void AButtonTakesTheClickAndItsLabelDoesNot()
        {
            Button button = UiSceneParts.CreateButton(
                _parent.transform,
                "End Day Button",
                "END DAY",
                anchoredPosition: Vector2.zero,
                size: new Vector2(180f, 40f),
                background: Color.black,
                labelColour: Color.white);

            Assert.That(button.targetGraphic, Is.Not.Null, "a button needs something to press");
            Assert.That(
                button.targetGraphic.raycastTarget,
                Is.True,
                "the plate under the words is what is pressed");

            // The words on top must not be, or the press lands on the label instead of the
            // button and the button never hears about it.
            Text? label = button.GetComponentInChildren<Text>();
            Assert.That(label, Is.Not.Null);
            Assert.That(label!.raycastTarget, Is.False);
        }
    }
}
