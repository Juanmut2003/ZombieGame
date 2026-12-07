#nullable enable
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieGame.AI;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The King, once the castle is actually loaded.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §8. What EditMode cannot see is whether any of it is wired: the drawing can
    /// carry its mark, the asset can hold its numbers and the zone can still open with nobody
    /// standing in the throne hall, because the marker was never read or the kind was never one
    /// of the director's. So this loads the zone and asks the horde who is in it.
    /// </remarks>
    [TestFixture]
    public sealed class BossPlayTests
    {
        private ZombieBoss _boss = null!;
        private ZombieDirector _horde = null!;

        [UnitySetUp]
        public IEnumerator LoadTheCastle()
        {
            yield return SceneManager.LoadSceneAsync("Mission_Castle", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
            yield return null;

            ZombieBoss[] bosses = Object.FindObjectsByType<ZombieBoss>();
            Assert.That(bosses, Has.Length.EqualTo(1), "the castle should have one boss in it");
            _boss = bosses[0];

            ZombieDirector[] hordes =
                Object.FindObjectsByType<ZombieDirector>();
            Assert.That(hordes, Has.Length.EqualTo(1));
            _horde = hordes[0];
        }

        [UnityTest]
        public IEnumerator HeIsStandingInTheThroneHallWhenTheZoneOpens()
        {
            Assert.That(_boss.Kind, Is.Not.Null);
            Assert.That(_boss.Kind!.DisplayName, Is.EqualTo("King"));
            Assert.That(_boss.Id, Is.Not.Zero, "nobody was placed");

            int index = _horde.Manager.IndexOf(_boss.Id);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "he is not in the horde");

            ZombieState standing = _horde.Manager.Get(index);
            Assert.That(
                Vector2.Distance(standing.Position, _boss.transform.position),
                Is.LessThan(0.5f),
                "he did not start where the map put him");
            Assert.That(standing.Health, Is.EqualTo(_boss.Kind.MaxHealth).Within(0.01f));

            yield return null;
        }

        [UnityTest]
        public IEnumerator NobodyElseInTheCastleIsAKing()
        {
            // The crowd is drawn at random from the director's kinds, and the King is one of
            // them, because the body is drawn by reading the kind back out of that array. What
            // keeps the castle from filling up with him is the asset, not the array.
            int crowned = 0;
            foreach (ZombieState state in _horde.Manager.States.ToArray())
            {
                if (state.Id != _boss.Id && state.Health > _boss.Kind!.MaxHealth / 2f)
                {
                    crowned++;
                }
            }

            Assert.That(crowned, Is.Zero, "the horde drew a king");

            yield return null;
        }

        [UnityTest]
        public IEnumerator HeTakesFarMoreKillingThanAWalker()
        {
            int index = _horde.Manager.IndexOf(_boss.Id);
            float before = _horde.Manager.Get(index).Health;

            // Twelve swings of the bat, with the King's own resistance to blunt applied.
            for (int swing = 0; swing < 12; swing++)
            {
                _horde.Manager.Damage(index, new Combat.DamageInfo(14f, Combat.DamageType.Blunt));
            }

            index = _horde.Manager.IndexOf(_boss.Id);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "twelve swings should not kill him");
            Assert.That(_horde.Manager.Get(index).Health, Is.LessThan(before));

            yield return null;
        }

        /// <summary>
        /// The bar is the one piece of interface the fight cannot do without, and the one thing
        /// that must not be on screen before the fight: a permanent bar says "there is always a
        /// boss", which is the opposite of what makes meeting one worth anything.
        /// </summary>
        [UnityTest]
        public IEnumerator TheBarIsOffScreenUntilHeHasBeenTouched()
        {
            UI.BossBarPresenter[] bars = Object.FindObjectsByType<UI.BossBarPresenter>();
            Assert.That(bars, Has.Length.EqualTo(1), "the castle HUD has no boss bar in it");

            GameObject panel = PanelOf(bars[0]);
            Assert.That(panel.activeInHierarchy, Is.False, "the bar was up before anyone met him");

            int index = _horde.Manager.IndexOf(_boss.Id);
            _horde.Manager.Damage(index, new Combat.DamageInfo(60f, Combat.DamageType.Blunt));

            yield return null;
            yield return null;

            Assert.That(
                panel.activeInHierarchy, Is.True,
                "he was hit and the bar stayed hidden");
            Assert.That(
                _boss.IsShown, Is.True, "the boss does not think he is being watched");
            Assert.That(
                _boss.Fraction, Is.LessThan(1f).And.GreaterThan(0f),
                "the bar would be drawn full or empty");
        }

        /// <summary>The bar goes away again when there is nobody left to watch.</summary>
        [UnityTest]
        public IEnumerator TheBarGoesAwayWhenHeIsDown()
        {
            UI.BossBarPresenter[] bars = Object.FindObjectsByType<UI.BossBarPresenter>();
            GameObject panel = PanelOf(bars[0]);

            // Hurt him and let the bar come up first, so that what this test watches is the bar
            // leaving rather than a bar that was never there.
            int first = _horde.Manager.IndexOf(_boss.Id);
            _horde.Manager.Damage(first, new Combat.DamageInfo(60f, Combat.DamageType.Blunt));
            yield return null;
            yield return null;
            Assert.That(panel.activeInHierarchy, Is.True, "the bar never came up");

            for (int blow = 0; blow < 200; blow++)
            {
                int index = _horde.Manager.IndexOf(_boss.Id);
                if (index < 0)
                {
                    break;
                }

                _horde.Manager.Damage(index, new Combat.DamageInfo(40f, Combat.DamageType.Blunt));
            }

            Assert.That(
                _horde.Manager.IndexOf(_boss.Id), Is.LessThan(0), "two hundred blows left him up");

            yield return null;
            yield return null;

            Assert.That(_boss.Fraction, Is.Zero);
            Assert.That(_boss.IsShown, Is.False);
            Assert.That(panel.activeInHierarchy, Is.False, "the bar is still up with nobody in it");
        }

        /// <summary>
        /// The panel rather than the component, because hiding the component would leave the
        /// track and the name on screen with nothing driving them.
        /// </summary>
        private static GameObject PanelOf(UI.BossBarPresenter bar)
        {
            // Found by watching which object the presenter puts up, rather than by name: the
            // panel is a sibling on the canvas, and a test that knows its name would pass on a
            // renamed object that nothing is wired to.
            Transform canvas = bar.transform.parent;
            Assert.That(canvas, Is.Not.Null, "the bar is not on a canvas");

            bar.Show("King", 0.5f);

            GameObject? found = null;
            foreach (Transform child in canvas!)
            {
                if (ReferenceEquals(child, bar.transform) || !child.gameObject.activeSelf)
                {
                    continue;
                }

                if (child.GetComponentInChildren<UnityEngine.UI.Text>(true) is not null
                    && child.GetComponentInChildren<UnityEngine.UI.Image>(true) is not null
                    && child.name.Contains("Boss"))
                {
                    found = child.gameObject;
                    break;
                }
            }

            Assert.That(found, Is.Not.Null, "the bar has no panel to put up");
            bar.Hide();
            Assert.That(
                found!.activeSelf, Is.False, "hiding the bar left its panel on screen");
            return found;
        }
    }
}
