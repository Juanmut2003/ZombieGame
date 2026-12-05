#nullable enable
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ZombieGame.AI;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Physics;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Economy;
using ZombieGame.Missions;
using ZombieGame.UI;

namespace ZombieGame.Tests.PlayMode
{
    /// <summary>
    /// The depot as a mission: shelves that can be gone through, and a gate that ends the run.
    /// </summary>
    /// <remarks>
    /// The rules are settled in edit mode. What only the built zone shows is that the pieces are
    /// actually in it and wired to each other — a map with no crates in it, or an extraction
    /// point watching nobody, looks exactly like a working mission until it is played.
    /// </remarks>
    [TestFixture]
    public sealed class MissionPlayTests
    {
        private MissionRunner _mission = null!;
        private ExtractionPoint _extraction = null!;
        private PlayerInputReader _input = null!;
        private Transform _player = null!;

        [UnitySetUp]
        public IEnumerator LoadDepot()
        {
            yield return SceneManager.LoadSceneAsync("Mission_Depot", LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();

            GameObject? playerObject = GameObject.Find("MC");
            Assert.That(playerObject, Is.Not.Null, "the depot should have an MC in it");
            _player = playerObject!.transform;
            _input = playerObject.GetComponent<PlayerInputReader>();

            GameObject? missionObject = GameObject.Find("Mission");
            Assert.That(missionObject, Is.Not.Null, "and a mission to run");
            _mission = missionObject!.GetComponent<MissionRunner>();

            GameObject? extractionObject = GameObject.Find("Extraction");
            Assert.That(extractionObject, Is.Not.Null, "and a way out");
            _extraction = extractionObject!.GetComponent<ExtractionPoint>();

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSquadCanBeHurtAndTheRunCanBeLost()
        {
            var vitals = _player.GetComponent<CharacterVitals>();
            Assert.That(vitals, Is.Not.Null, "a squad that cannot be hurt cannot lose a run");

            // Enough to finish anybody. The point is not the number — it is that losing the
            // squad is what ends the mission, which nothing in the zone could do before.
            vitals!.TakeDamage(new DamageInfo(9999f));
            yield return null;

            Assert.That(vitals.IsAlive, Is.False);
            Assert.That(_mission.Progress.State, Is.EqualTo(MissionState.Failed));
        }

        [UnityTest]
        public IEnumerator WhatWasCarriedDoesNotComeHome()
        {
            LootContainer crate =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude)[0];
            while (!crate.Advance(1f))
            {
                yield return null;
            }

            int carried = _mission.Progress.Carried;
            Assert.That(carried, Is.GreaterThan(0), "something has to be in hand to be lost");

            _player.GetComponent<CharacterVitals>()!.TakeDamage(new DamageInfo(9999f));
            yield return null;

            // The one rule the whole mission layer exists for: nothing counts until you are out.
            Assert.That(_mission.Progress.Banked, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheZoneIsFullOfThingsToGoThrough()
        {
            LootContainer[] crates =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude);

            Assert.That(crates, Has.Length.GreaterThanOrEqualTo(5));
            yield break;
        }

        [UnityTest]
        public IEnumerator TheCratesHoldNamedStoresAndNotJustSalvage()
        {
            LootContainer[] crates =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude);

            var kinds = new HashSet<ResourceKind>();
            foreach (LootContainer crate in crates)
            {
                Assert.That(crate.Contents, Is.Not.Empty, $"{crate.name} holds nothing");
                foreach (ResourceAmount amount in crate.Contents)
                {
                    Assert.That(amount.Amount, Is.GreaterThan(0), $"{crate.name} holds a zero");
                    kinds.Add(amount.Kind);
                }
            }

            // The loot table was dealt round the containers, so a zone with crates in it has
            // more than one store in it. One kind everywhere means the table never reached them.
            Assert.That(
                kinds.Count,
                Is.GreaterThan(1),
                "every crate in the zone holds the same thing");

            yield break;
        }

        [UnityTest]
        public IEnumerator SearchingACrateTakesTimeAndThenPaysOut()
        {
            LootContainer crate =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude)[0];

            // Standing next to it and holding the button, which is what a player does.
            _player.position = crate.transform.position + new Vector3(0.4f, 0f, 0f);
            _input.SetInputOverride(Vector2.zero, sprint: false, interact: true);

            yield return null;
            Assert.That(crate.IsEmpty, Is.False, "it should not empty in a single frame");
            Assert.That(_mission.Progress.Carried, Is.Zero);

            yield return new WaitForSeconds(2.5f);

            Assert.That(crate.IsEmpty, Is.True, "holding the button should have emptied it");
            Assert.That(_mission.Progress.Carried, Is.GreaterThan(0), "and the run should count it");
        }

        [UnityTest]
        public IEnumerator WalkingAwayLosesTheSearch()
        {
            LootContainer crate =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude)[0];

            _player.position = crate.transform.position + new Vector3(0.4f, 0f, 0f);
            _input.SetInputOverride(Vector2.zero, sprint: false, interact: true);
            yield return new WaitForSeconds(0.8f);

            Assert.That(crate.SearchFraction, Is.GreaterThan(0f));

            _input.SetInputOverride(Vector2.zero, sprint: false, interact: false);
            yield return null;

            Assert.That(crate.SearchFraction, Is.Zero, "a search in instalments is not a search");
            Assert.That(crate.IsEmpty, Is.False);
        }

        [UnityTest]
        public IEnumerator StandingOnTheGateEndsTheRun()
        {
            _player.position = _extraction.transform.position;
            yield return null;

            Assert.That(_extraction.SquadInside, Is.True);

            // Long enough for the hold the mission asset asks for.
            yield return new WaitForSeconds(5f);

            Assert.That(_mission.Progress.State, Is.EqualTo(MissionState.Extracted));
        }

        [UnityTest]
        public IEnumerator LootOnlyCountsOnceTheSquadIsOut()
        {
            LootContainer crate =
                Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude)[0];

            _player.position = crate.transform.position + new Vector3(0.4f, 0f, 0f);
            _input.SetInputOverride(Vector2.zero, sprint: false, interact: true);
            yield return new WaitForSeconds(2.5f);

            int carried = _mission.Progress.Carried;
            Assert.That(carried, Is.GreaterThan(0));
            Assert.That(_mission.Progress.Banked, Is.Zero, "nothing counts out in the zone");

            _input.SetInputOverride(Vector2.zero, sprint: false, interact: false);
            _player.position = _extraction.transform.position;
            yield return new WaitForSeconds(5f);

            Assert.That(_mission.Progress.Banked, Is.EqualTo(carried));
        }

        [UnityTest]
        public IEnumerator GettingOutTakesTheSquadHome()
        {
            GameObject? flowObject = GameObject.Find("Mission End");
            Assert.That(flowObject, Is.Not.Null, "a finished run has to lead somewhere");
            MissionEndFlow flow = flowObject!.GetComponent<MissionEndFlow>();

            Assert.That(flow.IsLeaving, Is.False);

            _player.position = _extraction.transform.position;
            yield return new WaitForSeconds(5f);

            // The zone leads somewhere, but it is the debrief that decides when. Five seconds
            // is comfortably past the countdown this used to run on, and the run is still here
            // because nobody has read the screen yet.
            Assert.That(
                flow.IsLeaving,
                Is.False,
                "the zone counted down over the top of the debrief");

            Assert.That(
                flow.IsWaitingOnTheDebrief,
                Is.True,
                "a finished run has to lead somewhere");

            // And pressing the button is what actually sends the squad home.
            GameObject? buttonObject = GameObject.Find("Debrief Continue");
            Assert.That(buttonObject, Is.Not.Null);
            buttonObject!.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(GameServices.TryGet(out SceneLoader? loader), Is.True);
            Assert.That(
                loader!.PendingScene,
                Is.EqualTo(GameScenes.MainMenu),
                "the squad was left standing in a zone that was over");

            // Let the load land inside this test rather than halfway through the next one's
            // setup, where it would tear the zone down around whatever is running.
            for (int frame = 0; frame < 300; frame++)
            {
                if (SceneManager.GetActiveScene().name == GameScenes.MainMenu)
                {
                    break;
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheZoneKnowsWhereItsWallsAre()
        {
            Assert.That(GameServices.TryGet(out IWallMap? walls), Is.True, "the walls were never baked");

            // The corner of the map, which every drawing walls in.
            GameObject? wallsObject = GameObject.Find("Zone Walls");
            Assert.That(wallsObject, Is.Not.Null);

            // The outer wall, which every drawing has all the way round. Counted rather than
            // sampled once: it is the band being checked, not one particular tile.
            int solid = 0;
            for (float x = -12f; x <= 12f; x += 1f)
            {
                if (walls!.IsSolid(new Vector2(x, 10f)))
                {
                    solid++;
                }
            }

            Assert.That(solid, Is.GreaterThan(20), "the top edge is not solid");

            // And the yard inside it is not.
            Assert.That(walls!.IsSolid(_extraction.transform.position), Is.False);
            yield break;
        }

        [UnityTest]
        public IEnumerator TheBatWorksInThisZoneToo()
        {
            // It did not, once. The horde subscribed to swings in Awake, which runs before the
            // bootstrap has registered the bus in a scene where the objects happen to sit the
            // other way round — so the bat did nothing here while the pistol, which travels a
            // different path, was fine. One zone working is not the same as the game working.
            GameObject? directorObject = GameObject.Find("Zombie Director");
            Assert.That(directorObject, Is.Not.Null);
            ZombieManager horde = directorObject!.GetComponent<ZombieDirector>().Manager;
            Assert.That(horde.Count, Is.GreaterThan(0), "an empty zone proves nothing");

            PlayerMelee melee = _player.GetComponent<PlayerMelee>();
            Loadout loadout = _player.GetComponent<Loadout>();
            Assert.That(loadout.Select(0), Is.True, "slot one is the bat");

            int id = horde.Get(0).Id;
            horde.Teleport(0, (Vector2)_player.position + new Vector2(0.7f, 0f));

            Camera camera = Camera.main;
            _input.SetAimOverride(
                camera.WorldToScreenPoint((Vector2)_player.position + new Vector2(3f, 0f)));
            yield return null;

            float before = horde.Get(horde.IndexOf(id)).Health;
            Assert.That(melee.TrySwing(), Is.True);
            yield return null;

            int index = horde.IndexOf(id);
            float after = index < 0 ? 0f : horde.Get(index).Health;
            Assert.That(after, Is.LessThan(before), "the swing went nowhere");
        }

        [UnityTest]
        public IEnumerator TheHudSaysWhatTheRunIsFor()
        {
            // After a frame, not before: the run announces itself on its first update, and the
            // card keeps itself off the screen until something asks it for anything.
            yield return null;
            yield return null;

            GameObject? briefing = GameObject.Find("Objective Label");
            Assert.That(briefing, Is.Not.Null, "the HUD should carry the briefing");
            Assert.That(briefing!.GetComponent<Text>().text, Is.Not.Empty);

            GameObject? card = GameObject.Find("Task Card");
            Assert.That(card, Is.Not.Null, "the HUD should carry the task card");

            TaskCardView view = card!.GetComponent<TaskCardView>();
            Assert.That(view, Is.Not.Null, "the card should be a card");
            Assert.That(view.HeadingText, Is.EqualTo(MissionTaskPresenter.Heading));
            Assert.That(
                view.RowsShown,
                Is.EqualTo(MissionTasks.Count),
                "the run's objectives should be on it");
            Assert.That(view.LineAt(0).Title, Is.Not.Empty, "the first line says what it is for");
            Assert.That(
                view.LineAt(1).Title,
                Is.EqualTo(MissionTasks.ExtractionTitle),
                "and the last one says how to finish");
        }

        [UnityTest]
        public IEnumerator TheCameraNeverLooksPastThePaintedGround()
        {
            yield return null;

            Camera camera = Camera.main;
            var follow = camera.GetComponent<ZombieGame.Core.Rendering.CameraFollow>();
            Assert.That(follow, Is.Not.Null, "the zone camera follows nothing");

            Rect ground = follow.Ground;
            Assert.That(
                ground.width,
                Is.GreaterThan(40f),
                "the ground stops at the drawing, so a wide window shows black beside it");
            Assert.That(ground.height, Is.GreaterThan(camera.orthographicSize * 2f));

            // Shoved at the far corner of the map, the view still has ground under all of it.
            _player.position = new Vector3(ground.xMin, ground.yMin, 0f);
            for (int frame = 0; frame < 240; frame++)
            {
                yield return null;
            }

            float half = camera.orthographicSize * camera.aspect;
            Assert.That(camera.transform.position.x - half, Is.GreaterThanOrEqualTo(ground.xMin - 0.01f));
            Assert.That(
                camera.transform.position.y - camera.orthographicSize,
                Is.GreaterThanOrEqualTo(ground.yMin - 0.01f));
        }

        [UnityTest]
        public IEnumerator TheTaskCardSitsUnderTheMap()
        {
            yield return null;

            GameObject? card = GameObject.Find("Task Card");
            GameObject? minimap = GameObject.Find("Minimap");
            Assert.That(card, Is.Not.Null);
            Assert.That(minimap, Is.Not.Null);

            var cardRect = (RectTransform)card!.transform;
            var mapRect = (RectTransform)minimap!.transform;

            // Both are hung off the top-left corner, so their anchored positions can be compared
            // directly: same left edge, and the card's top below the map's bottom.
            Assert.That(
                cardRect.anchoredPosition.x,
                Is.EqualTo(mapRect.anchoredPosition.x).Within(0.01f),
                "the card and the map should line up on the left");
            Assert.That(
                cardRect.anchoredPosition.y,
                Is.LessThanOrEqualTo(mapRect.anchoredPosition.y - mapRect.sizeDelta.y),
                "the card should start below the map, not over it");
        }

        [UnityTest]
        public IEnumerator TheTaskCardFoldsAwayWhenItsHeadingIsClicked()
        {
            TaskCardView? card =
                Object.FindAnyObjectByType<TaskCardView>(FindObjectsInactive.Include);
            Assert.That(card, Is.Not.Null, "the zone has no task card");
            card!.Reveal();
            yield return null;

            GameObject? heading = GameObject.Find("Card Heading Button");
            Assert.That(heading, Is.Not.Null, "the card's heading is not something to click");

            Canvas canvas = card.GetComponentInParent<Canvas>();
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            Assert.That(raycaster, Is.Not.Null, "the HUD takes no clicks at all");

            // A click at the heading has to reach the heading. The card's own paper takes clicks
            // too — so that a building is not placed through a sheet of paper — and a card built
            // with the paper in front of the heading would look exactly the same and never fold.
            var rect = (RectTransform)heading!.transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(
                canvas.worldCamera, rect.TransformPoint(rect.rect.center));

            var pointer = new PointerEventData(EventSystem.current) { position = screen };
            var hits = new List<RaycastResult>();
            raycaster!.Raycast(pointer, hits);

            Assert.That(hits, Is.Not.Empty, "a click on the heading lands on nothing");
            Assert.That(
                hits[0].gameObject,
                Is.EqualTo(heading),
                $"{hits[0].gameObject.name} is in front of the card's heading");

            bool before = card.Folded;
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return null;

            Assert.That(card.Folded, Is.Not.EqualTo(before), "the heading does not fold the card");
            Assert.That(card.RowsShown, Is.EqualTo(0), "a folded card is still showing its list");

            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return null;

            Assert.That(card.Folded, Is.EqualTo(before), "it does not come back");
        }
    }
}
