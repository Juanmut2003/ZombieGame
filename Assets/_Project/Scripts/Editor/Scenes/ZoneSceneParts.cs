#nullable enable
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ZombieGame.AI;
using ZombieGame.Audio;
using ZombieGame.Characters;
using ZombieGame.Combat;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Physics;
using ZombieGame.Core.Rendering;
using ZombieGame.Core.Roster;
using ZombieGame.Editor.Art;
using ZombieGame.Editor.Content;
using ZombieGame.Editor.Input;
using ZombieGame.Missions;
using ZombieGame.UI;
using ZombieGame.Waves;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The pieces every playable zone is made of: floor and walls, the character, the camera,
    /// the horde, the systems that tick them and the HUD that reports on them.
    /// </summary>
    /// <remarks>
    /// Shared on purpose. The sandbox and a mission zone are the same zone with different rooms
    /// in them, and the moment the two are assembled by two different files they start to drift:
    /// a fix to the walls in one, a component added to the character in the other, and a bug that
    /// only shows up in the scene nobody was looking at.
    /// What is left to each builder is the part that really differs — the map, the mission, and
    /// how many zombies are standing in it.
    /// </remarks>
    internal static class ZoneSceneParts
    {
        private const string FloorSprite = "Assets/_Project/Art/Sprites/Tiles/placeholder_floor.png";
        private const string WallSprite = "Assets/_Project/Art/Sprites/Tiles/placeholder_wall.png";
        private const string GrassSprite = "Assets/_Project/Art/Sprites/Tiles/placeholder_grass.png";
        private const string RoadSprite = "Assets/_Project/Art/Sprites/Tiles/placeholder_road.png";
        private const string PavementSprite =
            "Assets/_Project/Art/Sprites/Tiles/placeholder_pavement.png";
        private const string TreeSprite = "Assets/_Project/Art/Sprites/Tiles/placeholder_tree.png";
        private const string PlayerSprite =
            "Assets/_Project/Art/Sprites/Characters/soldier_front_walk.png";
        private const string SwingArcSprite = "Assets/_Project/Art/Sprites/FX/swing_arc.png";

        private const string BalanceConfigPath = "Assets/_Project/Data/BalanceConfig.asset";
        private const string CreationCataloguePath =
            "Assets/_Project/Data/Characters/Creation/CreationCatalogue.asset";
        private const string BatWeaponPath = "Assets/_Project/Data/Weapons/Bat.asset";
        private const string PistolWeaponPath = "Assets/_Project/Data/Weapons/Pistol.asset";
        private const string BulletSprite = "Assets/_Project/Art/Sprites/FX/bullet.png";

        // The array is sized for a real horde whatever the zone puts down to start with.
        private const int HordeCapacity = 300;

        /// <summary>The child of an actor that holds its sprite, and nothing else.</summary>
        internal const string ActorSpriteName = "Body";

        /// <summary>
        /// The kinds of zombie the sandbox puts out, by asset name.
        /// </summary>
        /// <remarks>
        /// Four silhouettes rather than one. A crowd of the same figure repeated reads as a
        /// rendering fault even when every one of them walks its own way, and telling two kinds
        /// apart at a glance is what lets a player decide whether to fight or leave.
        /// Neither numbers nor art here on purpose: the numbers live in the assets, and the looks
        /// are found by name — see <see cref="RequireDefinition"/> and
        /// <see cref="ZombieSkinLibrary"/>.
        /// </remarks>
        private static readonly string[] ZombieKinds =
        {
            "Walker",
            "Stumbler",
            "Bloater",
            "Nurse",
        };

        // Dim enough to read as part of the world rather than a web page laid over it.
        private static readonly Color HudTrack = new(0.09f, 0.1f, 0.1f, 0.78f);
        private static readonly Color HudStamina = new(0.55f, 0.72f, 0.44f, 1f);
        private static readonly Color HudMuted = new(0.6f, 0.62f, 0.59f, 1f);
        private static readonly Color HudHealth = new(0.74f, 0.26f, 0.24f, 1f);
        private static readonly Color HudButton = new(0.16f, 0.17f, 0.16f, 1f);
        private static readonly Color HudButtonText = new(0.86f, 0.86f, 0.82f, 1f);

        /// <summary>
        /// Which of the pack's framed icons each belt slot wears: a club, a pistol, and the third
        /// slot left empty until there is a third weapon to put in it.
        /// </summary>
        private static readonly int[] HotbarIcons = { 1, 4, 9 };
        private static readonly Color HudCalm = new(0.45f, 0.55f, 0.62f, 1f);
        private static readonly Color HudAmmo = new(0.82f, 0.81f, 0.76f, 1f);

        /// <summary>The medicine count. Green, and the only green on the HUD.</summary>
        private static readonly Color HudMedkit = new(0.55f, 0.78f, 0.56f, 1f);

        /// <summary>The boss bar: the one red thing on a HUD that is otherwise all greens.</summary>
        private static readonly Color HudBoss = new(0.72f, 0.22f, 0.24f, 1f);

        /// <summary>The companion's health. Green, so it is not mistaken for the player's own.</summary>
        private static readonly Color HudCompanion = new(0.42f, 0.62f, 0.36f, 1f);
        private static readonly Vector2 HotbarSlot = new(86f, 22f);

        /// <summary>
        /// Gives the zone its own bootstrap, so it can be opened and played on its own.
        /// </summary>
        /// <remarks>
        /// Without this, opening a zone scene directly leaves the services unregistered: there is
        /// no event bus, so a swing is published to nobody and melee silently does nothing. That
        /// is a miserable thing to debug, and it is exactly what a developer does all day —
        /// open the scene they are working on and press play.
        /// Arriving from Boot is still the normal path; the bootstrap destroys itself when the
        /// services are already up, so the two never fight.
        /// </remarks>
        internal static void CreateStandaloneBootstrap(Scene scene)
        {
            GameObject bootstrapObject = SceneBuilder.CreateObject(scene, "Zone Bootstrap");
            GameBootstrap bootstrap = bootstrapObject.AddComponent<GameBootstrap>();

            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            // So that a zone opened on its own still plays a saved character as themselves.
            serialized.FindProperty("_creationCatalogue").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<CreationCatalogue>(CreationCataloguePath);

            // No scene to hand over to: this one is already the zone.
            serialized.FindProperty("_firstScene").stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Puts the swing arc in the scene, listening for anyone swinging anything.
        /// </summary>
        internal static void CreateSwingFlash(Scene scene)
        {
            GameObject flashObject = SceneBuilder.CreateObject(scene, "Swing Flash");
            SwingFlashView view = flashObject.AddComponent<SwingFlashView>();

            var spriteObject = new GameObject("Arc", typeof(SpriteRenderer));
            spriteObject.transform.SetParent(flashObject.transform, worldPositionStays: false);

            SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(SwingArcSprite);
            renderer.enabled = false;

            // Above every body on the floor: a swing that disappears behind the zombie it just
            // hit is worse than no swing at all.
            renderer.sortingOrder = SortingBands.Projectile;

            if (renderer.sprite is null)
            {
                Debug.LogWarning($"[Sandbox] no sprite at '{SwingArcSprite}'; swings stay invisible.");
            }

            var serialized = new SerializedObject(view);
            serialized.FindProperty("_renderer").objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Builds the in-game HUD: for now the stamina bar and nothing else.
        /// </summary>
        /// <remarks>
        /// Stamina is the one number the player has to watch while playing — sprinting away and
        /// swinging come out of the same pool, so an invisible pool means being caught mid-stride
        /// with no warning. Health gets its bar when the MC can be hurt.
        /// TODO: placeholder framing. The diegetic HUD from PROJECT.md 13 comes with the UX pass.
        /// </remarks>
        internal static void CreateHud(Scene scene, Camera camera, Transform? squad = null)
        {
            Canvas canvas = UiSceneParts.CreateCanvas(scene, camera, "HUD Canvas");

            CreateStaminaBar(canvas.transform);
            CreateHealthBar(canvas.transform);
            CreateHeatBar(canvas);
            CreateMinimap(scene, canvas, squad);
            CreateAmmoLabel(canvas.transform);
            CreateMedkitLabel(canvas.transform);
            CreateBossBar(canvas.transform);
            CreateCompanionRow(canvas.transform);
            CreateHotbar(canvas.transform);
            CreateMissionLines(canvas);
            CreateResultPanel(canvas);
        }

        /// <summary>
        /// The screen that covers the zone the moment a run ends.
        /// </summary>
        /// <remarks>
        /// Built switched off and raised by an event. Not its own scene: changing scene would
        /// throw the zone away, and seeing where you died is half of what a result is for.
        /// </remarks>
        private static void CreateResultPanel(Canvas canvas)
        {
            var panelObject = new GameObject("Mission Result", typeof(RectTransform));
            panelObject.transform.SetParent(canvas.transform, worldPositionStays: false);

            var panelRect = (RectTransform)panelObject.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            // Dark rather than opaque: the zone stays readable behind it, which is the point of
            // not changing scene.
            Image shade = panelObject.AddComponent<Image>();
            shade.color = new Color(0.03f, 0.04f, 0.04f, 0.82f);

            // It does take clicks, so that a stray press on the zone behind it does nothing
            // while the debrief is up. The button sits in front and is hit first.
            shade.raycastTarget = true;

            Text verdict = UiSceneParts.CreateLabel(
                panelObject.transform,
                "Verdict",
                string.Empty,
                anchoredPosition: new Vector2(0f, 96f),
                size: new Vector2(600f, 48f),
                fontSize: 34,
                colour: HudMuted);

            // One sentence of plain language under the shouting. The figures below say what
            // happened; this says what it was.
            Text summary = UiSceneParts.CreateLabel(
                panelObject.transform,
                "Summary",
                string.Empty,
                anchoredPosition: new Vector2(0f, 56f),
                size: new Vector2(620f, 24f),
                fontSize: 13,
                colour: HudMuted);

            // Two columns rather than one padded line: the pack's font is not monospaced, so a
            // line spaced out with blanks lines up in the source and nowhere else.
            Text labels = UiSceneParts.CreateLabel(
                panelObject.transform,
                "Debrief Labels",
                string.Empty,
                anchoredPosition: new Vector2(-90f, 0f),
                size: new Vector2(160f, 92f),
                fontSize: 14,
                colour: HudMuted,
                alignment: TextAnchor.UpperRight);

            Text values = UiSceneParts.CreateLabel(
                panelObject.transform,
                "Debrief Values",
                string.Empty,
                anchoredPosition: new Vector2(80f, 0f),
                size: new Vector2(160f, 92f),
                fontSize: 14,
                colour: HudAmmo,
                alignment: TextAnchor.UpperLeft);

            // The run waits here. Nothing leaves the zone until this is pressed, which is why
            // the zone needs an event system — see CreateMinimap, which first needed one.
            Button carryOn = UiSceneParts.CreateButton(
                panelObject.transform,
                "Debrief Continue",
                "CARRY ON",
                anchoredPosition: new Vector2(0f, -96f),
                size: new Vector2(240f, 44f),
                background: HudButton,
                labelColour: HudButtonText);

            var presenterObject = new GameObject("Mission Result Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            MissionResultPanel presenter = presenterObject.AddComponent<MissionResultPanel>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_panel").objectReferenceValue = panelObject;
            serialized.FindProperty("_verdict").objectReferenceValue = verdict;
            serialized.FindProperty("_summary").objectReferenceValue = summary;
            serialized.FindProperty("_labels").objectReferenceValue = labels;
            serialized.FindProperty("_values").objectReferenceValue = values;
            serialized.FindProperty("_continue").objectReferenceValue = carryOn;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The debrief is the second thing in a zone that can be clicked, and the first one
            // that the run cannot finish without. Asked for here too rather than relied upon
            // from the minimap: a zone built without a map would otherwise never let go.
            UiSceneParts.CreateEventSystem(canvas.gameObject.scene);

            panelObject.SetActive(false);
        }

        /// <summary>
        /// How far the ground runs past a zone's drawing, in cells.
        /// </summary>
        /// <remarks>
        /// Enough to cover the widest window anybody is likely to play in: at one tile to
        /// sixty-four screen pixels, twelve cells each side adds more than fifteen hundred
        /// pixels to the drawing's own width.
        /// </remarks>
        private const int Skirt = 12;

        /// <summary>
        /// How far apart two floors of a zone are laid, edge to edge past their own skirts.
        /// </summary>
        /// <remarks>
        /// More than a zombie can hear a gunshot across and more than it can see, so nothing on one
        /// floor ever reacts to anything on another.
        /// </remarks>
        private const int FloorGap = 64;

        /// <summary>Where the task card's top-left corner sits, measured from the screen's.</summary>
        /// <remarks>
        /// Under the minimap, which is a hundred and twenty-four tall at a ten pixel margin.
        /// Changing either without the other leaves a gap or an overlap, so they are written
        /// next to each other on purpose.
        /// </remarks>
        private static readonly Vector2 TaskCardCorner = new(10f, 142f);

        /// <summary>How wide the card is in a zone.</summary>
        private const float TaskCardWidth = 260f;

        /// <summary>
        /// What the run is for: the briefing across the top, the two things to do on the card
        /// under the map, and the prompt by whatever is in reach.
        /// </summary>
        /// <remarks>
        /// The briefing is a sentence — what the place is and where to leave from — and stays a
        /// sentence. What the squad has to do with it is a list of two, and goes on the same card
        /// in the same corner as the colony's orders in the base, so a player who learned to read
        /// one already knows where to look for the other. The supply count moved onto the card
        /// with them: a HUD that said it twice would be telling the player the same thing in two
        /// places while they are being chased.
        /// Harmless in a zone with no mission in it: the card starts hidden and nothing ever
        /// publishes to it, so a sandbox shows bare screen rather than an empty sheet of paper.
        /// </remarks>
        private static void CreateMissionLines(Canvas canvas)
        {
            Text objective = UiSceneParts.CreateLabel(
                canvas.transform,
                "Objective Label",
                string.Empty,
                anchoredPosition: new Vector2(0f, 236f),
                size: new Vector2(520f, 24f),
                fontSize: 16,
                colour: HudMuted);

            TaskCardView card = TaskCardParts.CreateCard(
                canvas.transform,
                "Task Card",
                MissionTaskPresenter.Heading,
                TaskCardCorner,
                TaskCardWidth,
                rows: MissionTasks.Count,
                fontSize: 14);

            var cardPresenterObject = new GameObject("Mission Task Presenter", typeof(RectTransform));
            cardPresenterObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            MissionTaskPresenter cardPresenter =
                cardPresenterObject.AddComponent<MissionTaskPresenter>();

            var serializedCard = new SerializedObject(cardPresenter);
            serializedCard.FindProperty("_card").objectReferenceValue = card;
            serializedCard.ApplyModifiedPropertiesWithoutUndo();

            Text prompt = UiSceneParts.CreateLabel(
                canvas.transform,
                "Prompt Label",
                string.Empty,
                anchoredPosition: new Vector2(0f, -196f),
                size: new Vector2(360f, 22f),
                fontSize: 14,
                colour: HudAmmo);

            var presenterObject = new GameObject("Mission Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            MissionPresenter presenter = presenterObject.AddComponent<MissionPresenter>();

            // The briefing and the prompt. The supply count is on the card now, so nothing is
            // wired to the count this presenter would otherwise write.
            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_objective").objectReferenceValue = objective;
            serialized.FindProperty("_prompt").objectReferenceValue = prompt;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The belt along the bottom of the screen, one plate per slot.
        /// </summary>
        /// <remarks>
        /// Centred at the bottom, where every game with a hotbar puts one. That is not a lack of
        /// imagination: it is the one place a player already looks for it, and the HUD is not
        /// where a game should be original.
        /// </remarks>
        internal static void CreateHotbar(Transform parent)
        {
            const int slotCount = 3;
            var plates = new Image[slotCount];
            var labels = new Text[slotCount];

            for (int i = 0; i < slotCount; i++)
            {
                float x = ((i - ((slotCount - 1) / 2f)) * (HotbarSlot.x + 6f));

                var plateObject = new GameObject($"Hotbar Slot {i + 1}", typeof(RectTransform));
                plateObject.transform.SetParent(parent, worldPositionStays: false);

                var rect = (RectTransform)plateObject.transform;
                rect.anchoredPosition = new Vector2(x, -228f);
                rect.sizeDelta = HotbarSlot;

                Image plate = plateObject.AddComponent<Image>();
                plate.color = HudTrack;
                plate.raycastTarget = false;

                Sprite? panel = HudArt.Panel();
                if (panel is not null)
                {
                    plate.sprite = panel;
                    plate.type = Image.Type.Sliced;
                    plate.color = Color.white;
                }

                plates[i] = plate;

                // The pack's framed item icons. A club for the bat and a pistol for the pistol;
                // the slot number stays as a label underneath, because the keys are what the
                // player actually presses.
                Sprite? icon = HudArt.Icon(HotbarIcons[i]);
                if (icon is not null)
                {
                    var iconObject = new GameObject("Icon", typeof(RectTransform));
                    iconObject.transform.SetParent(plateObject.transform, worldPositionStays: false);

                    var iconRect = (RectTransform)iconObject.transform;
                    iconRect.anchoredPosition = new Vector2(0f, 3f);
                    iconRect.sizeDelta = new Vector2(26f, 26f);

                    Image art = iconObject.AddComponent<Image>();
                    art.sprite = icon;
                    art.raycastTarget = false;
                }

                labels[i] = UiSceneParts.CreateLabel(
                    plateObject.transform,
                    "Label",
                    string.Empty,
                    anchoredPosition: new Vector2(0f, -13f),
                    size: HotbarSlot,
                    fontSize: 10,
                    colour: HudMuted);
            }

            var presenterObject = new GameObject("Hotbar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            HotbarPresenter presenter = presenterObject.AddComponent<HotbarPresenter>();

            var serialized = new SerializedObject(presenter);
            SerializedProperty slotLabels = serialized.FindProperty("_slots");
            SerializedProperty slotPlates = serialized.FindProperty("_plates");
            slotLabels.arraySize = slotCount;
            slotPlates.arraySize = slotCount;
            for (int i = 0; i < slotCount; i++)
            {
                slotLabels.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
                slotPlates.GetArrayElementAtIndex(i).objectReferenceValue = plates[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The ammunition count, in the opposite corner from the bars.
        /// </summary>
        /// <remarks>
        /// Bottom right rather than next to stamina: it is read at a different moment. Stamina and
        /// heat are watched while moving; the count is looked at between fights.
        /// </remarks>
        internal static void CreateAmmoLabel(Transform parent)
        {
            Text label = UiSceneParts.CreateLabel(
                parent,
                "Ammo Label",
                "-- / --",
                anchoredPosition: new Vector2(330f, -222f),
                size: new Vector2(140f, 22f),
                fontSize: 18,
                colour: HudAmmo,
                alignment: TextAnchor.MiddleRight);

            var presenterObject = new GameObject("Ammo Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            AmmoPresenter presenter = presenterObject.AddComponent<AmmoPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// What is left to patch up with, directly under the ammunition count.
        /// </summary>
        /// <remarks>
        /// Together with the rounds rather than next to the health bar on purpose. The bar says
        /// how badly the player is doing; these two say what they have left to do anything about
        /// it with, and they are read in the same glance between fights.
        /// </remarks>
        internal static void CreateMedkitLabel(Transform parent)
        {
            Text label = UiSceneParts.CreateLabel(
                parent,
                "Medkit Label",
                "MEDS 0",
                anchoredPosition: new Vector2(330f, -244f),
                size: new Vector2(140f, 20f),
                fontSize: 15,
                colour: HudMedkit,
                alignment: TextAnchor.MiddleRight);

            var presenterObject = new GameObject("Medkit Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            MedkitPresenter presenter = presenterObject.AddComponent<MedkitPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The bar a boss fight is read from, across the top. Hidden until there is one.
        /// </summary>
        /// <remarks>
        /// Built into every zone rather than only into the castle. It costs one hidden object
        /// in a zone with no boss, and the alternative is a builder that has to be told which
        /// zones have one — which is the same fact written down twice, and the second copy is
        /// the one that goes stale when a boss moves.
        /// </remarks>
        /// <summary>
        /// The companion's name and health, above the MC's own bars.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. Above the player's health rather than beside it, so the corner reads
        /// downwards as "them, then me": a row that appears only on the runs somebody came along
        /// must not shift the bars the player reads on every run.
        /// </remarks>
        internal static void CreateCompanionRow(Transform parent)
        {
            Image fill = UiSceneParts.CreateCornerBar(
                parent,
                "Companion Bar",
                size: new Vector2(184f, 12f),
                margin: new Vector2(24f, 120f),
                trackColour: HudTrack,
                fillColour: HudCompanion);

            GameObject panel = fill.transform.parent.gameObject;

            Text label = UiSceneParts.CreateLabel(
                panel.transform,
                "Companion Name",
                string.Empty,
                anchoredPosition: new Vector2(92f, 20f),
                size: new Vector2(184f, 16f),
                fontSize: 12,
                colour: HudMuted,
                alignment: TextAnchor.MiddleLeft);

            var presenterObject = new GameObject("Companion Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            CompanionPresenter presenter = presenterObject.AddComponent<CompanionPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_panel").objectReferenceValue = panel;
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateBossBar(Transform parent)
        {
            Image fill = UiSceneParts.CreateTopBar(
                parent,
                "Boss Bar",
                size: new Vector2(420f, 18f),
                top: 26f,
                trackColour: HudTrack,
                fillColour: HudBoss,
                out GameObject panel);

            Text label = UiSceneParts.CreateLabel(
                panel.transform,
                "Boss Name",
                string.Empty,
                anchoredPosition: new Vector2(0f, 16f),
                size: new Vector2(420f, 18f),
                fontSize: 13,
                colour: HudMuted,
                alignment: TextAnchor.MiddleCenter);

            var presenterObject = new GameObject("Boss Bar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            BossBarPresenter presenter = presenterObject.AddComponent<BossBarPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_panel").objectReferenceValue = panel;
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Where the minimap's render texture lives.</summary>
        private const string MinimapTexturePath = "Assets/_Project/Settings/Minimap.renderTexture";

        /// <summary>
        /// A second camera looking down on the zone, shown in the corner.
        /// </summary>
        /// <remarks>
        /// The map is the world, not a drawing of it. A drawn one would be a second copy of every
        /// zone to keep correct and the first thing to go stale when one changes; a camera cannot
        /// be wrong about a zone it is looking at.
        /// It does show the horde, because it shows whatever is there. That makes it a radar as
        /// much as a map, which is a real cost to the stealth in PROJECT.md 9 — hiding what the
        /// zone's perception says you should not see needs a layer of its own, and that is a
        /// project settings change to ask about rather than make.
        /// </remarks>
        internal static void CreateMinimap(Scene scene, Canvas canvas, Transform? squad)
        {
            RenderTexture? target = RequireMinimapTexture();
            if (target is null)
            {
                return;
            }

            GameObject cameraObject = SceneBuilder.CreateObject(scene, "Minimap Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, -40f);

            Camera view = cameraObject.AddComponent<Camera>();
            view.orthographic = true;
            // Close in. At twice this the town is a grey mosaic in a 112 pixel window: too small
            // to tell a house from a hedge, which makes it decoration rather than a map.
            view.orthographicSize = 7f;
            view.targetTexture = target;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.06f, 0.07f, 0.06f, 1f);
            // Everything the map is allowed to show, which is everything except the horde. A map
            // that listed every zombie in the zone would undo the sight cones, the line of sight
            // and the crouching all at once: you would never need to look, only to glance.
            view.cullingMask = GameLayers.EverythingButTheHorde;

            // Rendered before the camera the player is looking through, so the texture the HUD
            // samples is this frame's rather than last frame's.
            view.depth = -10f;

            // URP will not render a camera it has no data for, and a camera added from code has
            // none. Without this the minimap is a texture that never gets written to.
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderType =
                CameraRenderType.Base;

            MinimapFollow follow = cameraObject.AddComponent<MinimapFollow>();
            var serializedFollow = new SerializedObject(follow);
            serializedFollow.FindProperty("_squad").objectReferenceValue = squad;
            serializedFollow.ApplyModifiedPropertiesWithoutUndo();

            var frameObject = new GameObject("Minimap", typeof(RectTransform));
            frameObject.transform.SetParent(canvas.transform, worldPositionStays: false);

            var frameRect = (RectTransform)frameObject.transform;
            frameRect.anchorMin = new Vector2(0f, 1f);
            frameRect.anchorMax = new Vector2(0f, 1f);
            frameRect.pivot = new Vector2(0f, 1f);
            frameRect.anchoredPosition = new Vector2(10f, -10f);
            frameRect.sizeDelta = new Vector2(124f, 124f);

            Image frame = frameObject.AddComponent<Image>();
            frame.raycastTarget = false;
            Sprite? panel = HudArt.Panel();
            if (panel is not null)
            {
                frame.sprite = panel;
                frame.type = Image.Type.Sliced;
            }

            // Dark either way. The pack's panel is near white, which beside a night-time street
            // is a lamp rather than a frame.
            frame.color = HudTrack;

            var viewObject = new GameObject("Minimap View", typeof(RectTransform));
            viewObject.transform.SetParent(frameObject.transform, worldPositionStays: false);

            var viewRect = (RectTransform)viewObject.transform;
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = new Vector2(6f, 6f);
            viewRect.offsetMax = new Vector2(-6f, -6f);

            RawImage picture = viewObject.AddComponent<RawImage>();
            picture.texture = target;
            picture.raycastTarget = false;

            // The button hangs off the frame, so it follows the panel when the map opens out
            // instead of being left behind in the corner.
            var buttonObject = new GameObject("Minimap Toggle", typeof(RectTransform));
            buttonObject.transform.SetParent(frameObject.transform, worldPositionStays: false);

            var buttonRect = (RectTransform)buttonObject.transform;
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = new Vector2(0f, -2f);
            buttonRect.sizeDelta = new Vector2(54f, 18f);

            // Opaque, unlike the frame: a translucent button on dark asphalt is a smudge, and
            // the one thing a button has to do before it does anything is look like one.
            Image face = buttonObject.AddComponent<Image>();
            face.color = HudButton;
            if (panel is not null)
            {
                face.sprite = panel;
                face.type = Image.Type.Sliced;
            }

            Button toggle = buttonObject.AddComponent<Button>();
            toggle.targetGraphic = face;

            Text toggleLabel = UiSceneParts.CreateLabel(
                buttonObject.transform,
                "Label",
                "MAP",
                anchoredPosition: Vector2.zero,
                size: new Vector2(54f, 18f),
                fontSize: 10,
                colour: HudButtonText);
            toggleLabel.raycastTarget = false;

            var presenterObject = new GameObject("Minimap Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            MinimapPresenter presenter = presenterObject.AddComponent<MinimapPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_frame").objectReferenceValue = frameRect;
            serialized.FindProperty("_view").objectReferenceValue = view;
            serialized.FindProperty("_toggle").objectReferenceValue = toggle;
            serialized.FindProperty("_toggleLabel").objectReferenceValue = toggleLabel;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // A zone had no event system, because until now nothing in it could be clicked.
            // Without one the button is a picture of a button.
            UiSceneParts.CreateEventSystem(scene);
        }

        /// <summary>The texture the minimap camera draws into, created on first use.</summary>
        private static RenderTexture? RequireMinimapTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapTexturePath);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(MinimapTexturePath)!);

            var created = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32)
            {
                name = "Minimap",

                // Point, because everything it is looking at is pixel art and a smoothed minimap
                // of a pixel-art town looks like a smear.
                filterMode = FilterMode.Point,
            };

            AssetDatabase.CreateAsset(created, MinimapTexturePath);
            AssetDatabase.SaveAssetIfDirty(created);
            return created;
        }

        /// <summary>
        /// The pool that sprinting and swinging both come out of.
        /// </summary>
        /// <remarks>
        /// The one number the player has to watch while playing: an invisible pool means being
        /// caught mid-stride with no warning. Taken out of <see cref="CreateHud"/> so the base
        /// can put the same bar on screen for a night without taking a minimap and a mission
        /// panel with it.
        /// </remarks>
        internal static void CreateStaminaBar(Transform parent)
        {
            UiSceneParts.CreateLabel(
                parent,
                "Stamina Label",
                "STAMINA",
                anchoredPosition: new Vector2(-404f, -226f),
                size: new Vector2(120f, 18f),
                fontSize: 12,
                colour: HudMuted,
                alignment: TextAnchor.MiddleLeft);

            Image fill = UiSceneParts.CreateCornerBar(
                parent,
                "Stamina Bar",
                size: new Vector2(184f, 16f),
                margin: new Vector2(24f, 24f),
                trackColour: HudTrack,
                fillColour: HudStamina);

            var presenterObject = new GameObject("Stamina Bar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            StaminaBarPresenter presenter =
                presenterObject.AddComponent<StaminaBarPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The squad's health, at the top of the stack of bars.
        /// </summary>
        /// <remarks>
        /// Topmost because it is the only one of the three that does not come back. Stamina
        /// refills, heat cools, and this is the bar that ends the run.
        /// </remarks>
        internal static void CreateHealthBar(Transform parent)
        {
            UiSceneParts.CreateLabel(
                parent,
                "Health Label",
                "HEALTH",
                anchoredPosition: new Vector2(-404f, -162f),
                size: new Vector2(120f, 18f),
                fontSize: 12,
                colour: HudMuted,
                alignment: TextAnchor.MiddleLeft);

            Image fill = UiSceneParts.CreateCornerBar(
                parent,
                "Health Bar",
                size: new Vector2(184f, 16f),
                margin: new Vector2(24f, 88f),
                trackColour: HudTrack,
                fillColour: HudHealth);

            var presenterObject = new GameObject("Health Bar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            HealthBarPresenter presenter = presenterObject.AddComponent<HealthBarPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The zone's heat meter, above the stamina bar.
        /// </summary>
        /// <remarks>
        /// Deliberately next to stamina rather than off in a corner: the two are the same
        /// decision seen from both ends. Sprinting spends one and fills the other.
        /// </remarks>
        internal static void CreateHeatBar(Canvas canvas)
        {
            Text label = UiSceneParts.CreateLabel(
                canvas.transform,
                "Heat Label",
                "CALM",
                anchoredPosition: new Vector2(-404f, -194f),
                size: new Vector2(120f, 18f),
                fontSize: 12,
                colour: HudMuted,
                alignment: TextAnchor.MiddleLeft);

            Image fill = UiSceneParts.CreateCornerBar(
                canvas.transform,
                "Heat Bar",
                size: new Vector2(184f, 16f),
                margin: new Vector2(24f, 56f),
                trackColour: HudTrack,
                fillColour: HudCalm);

            var presenterObject = new GameObject("Heat Bar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            HeatBarPresenter presenter = presenterObject.AddComponent<HeatBarPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_fill").objectReferenceValue = fill;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts the thing that flies the rounds in the scene.</summary>
        /// <remarks>
        /// One per zone, not one per gun: survivors, raiders and turrets all fire into the same
        /// pool, and a pool per shooter would mean a hundred half-empty pools in a firefight.
        /// </remarks>
        internal static void CreateProjectileRunner(Scene scene)
        {
            GameObject runnerObject = SceneBuilder.CreateObject(scene, "Projectiles");
            ProjectileRunner runner = runnerObject.AddComponent<ProjectileRunner>();

            var serialized = new SerializedObject(runner);
            serialized.FindProperty("_bulletSprite").objectReferenceValue = LoadSprite(BulletSprite);

            // Rounds stop at the same walls that stop sight, for the same reason: it is the one
            // thing in the scene that is actually solid.
            serialized.FindProperty("_barriers").intValue = GameLayers.WallsMask;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Loads the pistol, creating an untuned one if it is missing.
        /// </summary>
        /// <remarks>
        /// Same rule as everywhere else: the asset owns the numbers. The one thing set here is
        /// that it is a firearm, which is not a balance value but what the thing <i>is</i> —
        /// a pistol asset left on Melee would silently never fire.
        /// </remarks>
        internal static WeaponDefinition RequirePistol()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(PistolWeaponPath);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(PistolWeaponPath)!);
            WeaponDefinition pistol = ScriptableObject.CreateInstance<WeaponDefinition>();

            var serialized = new SerializedObject(pistol);
            serialized.FindProperty("_displayName").stringValue = "Pistol";
            serialized.FindProperty("_kind").enumValueIndex = (int)WeaponKind.Firearm;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(pistol, PistolWeaponPath);
            AssetDatabase.SaveAssets();
            Debug.LogWarning(
                $"[Sandbox] {PistolWeaponPath} was missing and has been created untuned. "
                + "Its numbers are the definition's defaults until someone sets them.");
            return pistol;
        }

        /// <summary>Puts the zone's heat meter in the scene, listening to the bus.</summary>
        internal static ZoneHeat CreateZoneHeat(Scene scene, Transform? squad = null)
        {
            GameObject heatObject = SceneBuilder.CreateObject(scene, "Zone Heat");
            ZoneHeat heat = heatObject.AddComponent<ZoneHeat>();

            var serialized = new SerializedObject(heat);
            serialized.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            // Who the zone is looking for. Without it nowhere counts as hidden, which is the
            // right answer for a zone with nobody in it rather than a quiet failure.
            serialized.FindProperty("_squad").objectReferenceValue = squad;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return heat;
        }

        /// <summary>
        /// The speakers and the thing that decides what they play.
        /// </summary>
        /// <remarks>
        /// Two objects on purpose. The service owns the audio sources and knows nothing about the
        /// game; the router knows what a swing is and nothing about speakers. Keeping them apart
        /// is what lets a zone be silenced without changing anything that makes a noise.
        /// </remarks>
        internal static void CreateAudio(Scene scene, Transform? squad)
        {
            GameObject audioObject = SceneBuilder.CreateObject(scene, "Audio");
            AudioService service = audioObject.AddComponent<AudioService>();

            var serializedService = new SerializedObject(service);
            serializedService.FindProperty("_bank").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankBuilder.AssetPath);
            serializedService.ApplyModifiedPropertiesWithoutUndo();

            SoundRouter router = audioObject.AddComponent<SoundRouter>();
            var serializedRouter = new SerializedObject(router);
            serializedRouter.FindProperty("_squad").objectReferenceValue = squad;
            serializedRouter.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateGlobalLight(Scene scene)
        {
            // Without a global 2D light a URP 2D scene renders black, which looks exactly like a
            // broken build. It is the single easiest thing to forget when assembling a scene.
            GameObject lightObject = SceneBuilder.CreateObject(scene, "Global Light 2D");
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        /// <summary>
        /// Paints one hand-drawn map into a floor tilemap and a wall tilemap.
        /// </summary>
        /// <remarks>
        /// Two tilemaps on one grid: a tilemap holds hundreds of cells in a few kilobytes and
        /// draws them in one batch, where a GameObject per cell would bloat the scene file and
        /// cost a draw call each. Keeping walls separate is what lets them carry collision and a
        /// layer of their own while the floor carries neither.
        /// </remarks>
        /// <returns>Where the map's markers ended up, in world coordinates.</returns>
        internal static ZoneMap PaintTiles(Scene scene, string[] rows) =>
            PaintFloors(scene, ZoneLayout.Single(rows));

        /// <summary>
        /// Paints a zone of one or more floors into the same four tilemaps.
        /// </summary>
        /// <remarks>
        /// Each floor is painted exactly as a single drawing is, shifted along by its own offset,
        /// so a floor of a castle and a street of the town share every rule about walls, roofs and
        /// ground. What a floor adds is the stairs between it and the next, which the builder turns
        /// into <see cref="StairPoint"/> objects from <see cref="ZoneMap.Stairs"/>.
        /// </remarks>
        internal static ZoneMap PaintFloors(Scene scene, ZoneLayout layout)
        {
            var map = new ZoneMap();
            string[] entry = layout.Entry;

            Tile? floor = TileAssetFactory.GetOrCreate(FloorSprite, Tile.ColliderType.None);
            Tile? wall = TileAssetFactory.GetOrCreate(WallSprite, Tile.ColliderType.Grid);
            Tile? grass = TileAssetFactory.GetOrCreate(GrassSprite, Tile.ColliderType.None);
            Tile? road = TileAssetFactory.GetOrCreate(RoadSprite, Tile.ColliderType.None);
            Tile? pavement = TileAssetFactory.GetOrCreate(PavementSprite, Tile.ColliderType.None);
            Tile? tree = TileAssetFactory.GetOrCreate(TreeSprite, Tile.ColliderType.Grid);

            // The dressed look, where it is installed. Each kind of ground comes as a set rather
            // than a tile, and the cell decides which of the set it gets: one sprite repeated over
            // a thousand cells reads as a texture error, not as a field.
            // The town set where it is installed, the borrowed one where it is not. Two complete
            // sets rather than a mixture: half a town in one style and half in another looks
            // worse than either on its own.
            Tile[] grassSet = Prefer(TownArt.Grass(), CainosArt.Grass());
            Tile[] roadSet = Prefer(TownArt.Road(), CainosArt.Road());
            Tile[] pavementSet = Prefer(TownArt.Pavement(), CainosArt.Pavement());
            Tile[] floorSet = Prefer(TownArt.Floor(), CainosArt.Floor());
            Tile[] wallSet = Prefer(TownArt.Roof(), CainosArt.Wall());
            Tile[] facadeSet = Prefer(TownArt.Facade(), wallSet);
            Tile[] bushSet = Prefer(TownArt.Scrub(), CainosArt.Bushes());
            Tile[] doorwaySet = Prefer(TownArt.Doorway(), CainosArt.Doorway());
            Tile[] wreckSet = TownArt.Wrecks();
            Tile[] fenceSet = TownArt.Fence();

            // The town's second material and the pieces that are placed rather than scattered.
            // Each falls back to what the map would have drawn without it, so a zone built from
            // a borrowed tile set still comes out whole: a timber house as a brick one, a
            // garage as a front wall, bins as nothing at all rather than as a hole in the map.
            Tile[] cornerSet = Prefer(TownArt.FacadeCorner(), facadeSet);
            Tile[] cornerLeftSet = Prefer(TownArt.FacadeCornerFlipped(), cornerSet);
            Tile[] timberSet = Prefer(TownArt.TimberFacade(), facadeSet);
            Tile[] timberCornerSet = Prefer(TownArt.TimberCorner(), timberSet);
            Tile[] timberLeftSet = Prefer(TownArt.TimberCornerFlipped(), timberCornerSet);
            Tile[] garageSet = Prefer(TownArt.Garage(), facadeSet);
            Tile[] ruinSet = Prefer(TownArt.RuinedRoof(), wallSet);
            Tile[] stepsSet = Prefer(TownArt.Steps(), pavementSet);
            Tile[] crossingSet = Prefer(TownArt.Crossing(), roadSet);
            Tile[] gateSet = TownArt.Gate();
            Tile[] binSet = TownArt.Bins();
            Tile[] lampSet = TownArt.LampPost();

            // The castle's own pieces, made only for a zone with floors: a rebuild of the town has
            // no business adding tile assets to the project. Each falls back to the town piece it
            // is a tinted copy of, so a clone without the art still builds a whole zone.
            bool castle = layout.Floors.Count > 1;
            Tile[] stoneSet = castle ? Prefer(TownArt.StoneFacade(), facadeSet) : facadeSet;
            Tile[] stoneCornerSet = castle ? Prefer(TownArt.StoneCorner(), stoneSet) : cornerSet;
            Tile[] stoneLeftSet =
                castle ? Prefer(TownArt.StoneCornerFlipped(), stoneCornerSet) : cornerLeftSet;
            Tile[] checkerSet = castle ? TownArt.CheckerFloor() : System.Array.Empty<Tile>();
            Tile[] carpetSet = castle ? Prefer(TownArt.Carpet(), floorSet) : floorSet;
            Tile[] stairsUpSet = castle ? Prefer(TownArt.StairsUp(), stepsSet) : stepsSet;
            Tile[] stairsDownSet = castle ? Prefer(TownArt.StairsDown(), stepsSet) : stepsSet;
            Tile[] fountainSet = castle ? Prefer(TownArt.Fountain(), binSet) : binSet;
            Tile? voidTile = castle ? TownArt.Void() : null;
            // The pieces no character places: a kerb and a roof edge are not things a person
            // draws, they are what the shape of the street and of the building imply. One asset
            // per quarter turn, looked up once here rather than once per cell.
            var kerbVerge = new Tile?[4];
            var kerbLine = new Tile?[4];
            var kerbCurve = new Tile?[4];
            var eaves = new Tile?[4];
            var ridges = new Tile?[4];
            var hips = new Tile?[4];
            var gables = new Tile?[4];
            for (int turn = 0; turn < 4; turn++)
            {
                kerbVerge[turn] = TownArt.Kerb(verge: true, turn);
                kerbLine[turn] = TownArt.Kerb(verge: false, turn);
                kerbCurve[turn] = TownArt.RoadCurve(turn);
                eaves[turn] = TownArt.Eave(turn);
                ridges[turn] = TownArt.Ridge(turn);
                hips[turn] = TownArt.Hip(turn);
                gables[turn] = TownArt.Gable(turn);
            }

            Tile[] junctionSet = TownArt.RoadJunction();
            Tile? lineAlong = TownArt.CentreLine(across: false) ?? CainosArt.RoadLine(across: false);
            Tile? lineAcross = TownArt.CentreLine(across: true) ?? CainosArt.RoadLine(across: true);

            if (floor is null || wall is null || entry.Length == 0)
            {
                Debug.LogWarning("[Zone] tile placeholders are missing; the floor stays empty.");
                return map;
            }

            GameObject gridObject = SceneBuilder.CreateObject(scene, "Grid");
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            // Unity's cell (0,0) spans 0..1, so its centre sits at (0.5, 0.5) and no tile centre
            // lands on a whole world coordinate. Shifting the grid by half a cell makes
            // "integer world position == centre of a tile", which is the convention the base
            // building grid, placement checks and pathfinding will all want.
            gridObject.transform.position = new Vector3(-0.5f, -0.5f, 0f);

            Tilemap floorMap =
                CreateTilemapLayer(gridObject.transform, "Tilemap_Floor", SortingBands.Floor);
            Tilemap markingMap =
                CreateTilemapLayer(gridObject.transform, "Tilemap_Markings", SortingBands.Markings);
            Tilemap wallMap =
                CreateTilemapLayer(gridObject.transform, "Tilemap_Walls", SortingBands.Walls);
            Tilemap scrubMap =
                CreateTilemapLayer(gridObject.transform, "Tilemap_Scrub", SortingBands.Scrub);

            // Empty, and left empty: this is the layer a person paints into from the Tile
            // Palette, and the one a rebuild carries across instead of throwing away.
            HandPaintedLayer.Create(scene);

            // Floors are laid side by side in the one scene, the entry floor at the middle and the
            // others a floor's width and a gap away. Far enough that nothing on one floor can see
            // or hear anything on another, which is the whole of keeping zombies on their floor.
            int pitch = entry[0].Length + (Skirt * 2) + FloorGap;
            var stairCells = new List<(int Level, int Column, int Row)>();
            for (int level = 0; level < layout.Floors.Count; level++)
            {
                string[] rows = layout.Floors[level];
                int originX = (level - layout.EntryFloor) * pitch;
                int originY = 0;
                bool checkered = layout.IsCheckered(level);
                int height = rows.Length;
                int width = rows[0].Length;

                // Ground past the drawing, and the camera held inside all of it. A zone is a drawing
                // with an edge; a window wider or taller than that drawing would otherwise show the
                // camera's clear colour down the side, which in a fullscreen game reads as black
                // bars rather than as the end of the map. The walls round the drawing still stop
                // anybody walking out into it — this is backdrop, not somewhere to go.
                int left = -(width / 2) - Skirt + originX;
                int bottom = -(height / 2) - Skirt + originY;
                var floorGround = new Rect(
                    left - 0.5f, bottom - 0.5f, width + (Skirt * 2), height + (Skirt * 2));
                map.Floors.Add(new ZoneFloor(
                    level < layout.FloorNames.Count ? layout.FloorNames[level] : $"Floor {level}",
                    width,
                    height,
                    originX,
                    originY,
                    floorGround));
                if (level == layout.EntryFloor)
                {
                    map.Ground = floorGround;
                }

                // Outside is grass on the floor the squad walks in on. On every other floor it is
                // the dark past the edge of the building: grass under an upper storey is a lie.
                bool outdoors = level == layout.EntryFloor || voidTile is null;

                for (int row = bottom; row < bottom + height + (Skirt * 2); row++)
                {
                    for (int column = left; column < left + width + (Skirt * 2); column++)
                    {
                        floorMap.SetTile(
                            new Vector3Int(column, row, 0),
                            outdoors ? Variant(grassSet, grass ?? floor, column, row, 1) : voidTile);
                    }
                }

                for (int row = 0; row < height; row++)
                {
                    for (int column = 0; column < width && column < rows[row].Length; column++)
                    {
                        char marker = rows[row][column];
                        if (marker == ' ')
                        {
                            continue;
                        }

                        // Rows read downwards the way they are written; the world counts y upwards.
                        var cell = new Vector3Int(
                            column - (width / 2) + originX, ((height - 1 - row) - (height / 2)) + originY, 0);
                        var at = new Vector2(cell.x, cell.y);

                        if (marker == ZoneGround.Brick || marker == ZoneGround.Timber
                            || marker == ZoneGround.Stone)
                        {
                            // The one side of a building you are actually looking at gets its front;
                            // the rest of it is roof. The art is drawn from slightly above, with an
                            // eave along the top, so it only reads right on the wall whose outside
                            // is below it on the screen.
                            // Where that front stops, it gets the corner post instead of another
                            // window, so a terrace ends in an edge rather than in mid-brick.
                            bool timber = marker == ZoneGround.Timber;
                            bool stone = marker == ZoneGround.Stone;
                            if (!ZoneGround.IsFrontWall(rows, column, row))
                            {
                                // Everything that is not the front is roof, and which piece of roof
                                // follows from how deep into the building the cell sits.
                                ZoneGround.RoofPiece shape =
                                    ZoneGround.ShapeOfRoof(rows, column, row, out int roofTurns);
                                Tile? piece = shape switch
                                {
                                    ZoneGround.RoofPiece.Eave => eaves[roofTurns],
                                    ZoneGround.RoofPiece.Ridge => ridges[roofTurns],
                                    ZoneGround.RoofPiece.Hip => hips[roofTurns],
                                    ZoneGround.RoofPiece.Gable => gables[roofTurns],
                                    _ => null,
                                };

                                wallMap.SetTile(
                                    cell, piece ?? Variant(wallSet, wall, column, row, 3));
                                continue;
                            }

                            if (ZoneGround.IsFrontEnd(rows, column, row, out bool mirrored))
                            {
                                // The post is drawn facing right, so the left-hand end of a run gets
                                // the same drawing turned over.
                                Tile[] posts = stone
                                    ? (mirrored ? stoneLeftSet : stoneCornerSet)
                                    : timber
                                        ? (mirrored ? timberLeftSet : timberCornerSet)
                                        : (mirrored ? cornerLeftSet : cornerSet);

                                wallMap.SetTile(cell, Variant(posts, wall, column, row, 11));
                                continue;
                            }

                            wallMap.SetTile(
                                cell,
                                stone
                                    ? Variant(stoneSet, wall, column, row, 21)
                                    : timber
                                        ? Variant(timberSet, wall, column, row, 12)
                                        : Variant(facadeSet, wall, column, row, 8));
                            continue;
                        }

                        // A garage door and a weathered roof: pieces of a building that are put
                        // where somebody drew them rather than scattered by a hash.
                        if (marker == ZoneGround.Garage)
                        {
                            wallMap.SetTile(cell, Variant(garageSet, wall, column, row, 13));
                            continue;
                        }

                        if (marker == ZoneGround.Ruin)
                        {
                            wallMap.SetTile(cell, Variant(ruinSet, wall, column, row, 14));
                            continue;
                        }

                        // The gap in a fence, drawn on the layer that stops nobody: a gate the
                        // colony cannot walk through is a fence with a picture of a gate on it.
                        if (marker == 'G')
                        {
                            floorMap.SetTile(cell, Variant(grassSet, grass ?? floor, column, row, 1));
                            scrubMap.SetTile(cell, Variant(gateSet, tree, column, row, 17));
                            continue;
                        }

                        // Steps and a crossing: ground in their own right, walked over like any
                        // other. Written before the general case because each is its own drawing
                        // rather than a variant of the ground it sits in.
                        if (marker == ZoneGround.Steps)
                        {
                            floorMap.SetTile(cell, Variant(stepsSet, pavement ?? floor, column, row, 18));
                            continue;
                        }

                        if (marker == ZoneGround.Crossing)
                        {
                            floorMap.SetTile(cell, Variant(crossingSet, road ?? floor, column, row, 19));
                            continue;
                        }

                        // A burnt-out car blocks a street without walling it off, which is the kind
                        // of obstacle a town needs and a drawn map cannot say with '#'.
                        if (marker == 'v' || marker == 'f')
                        {
                            floorMap.SetTile(
                                cell,
                                marker == 'v'
                                    ? Variant(roadSet, road ?? floor, column, row, 4)
                                    : Variant(grassSet, grass ?? floor, column, row, 1));

                            wallMap.SetTile(
                                cell,
                                marker == 'v'
                                    ? Variant(wreckSet, wall, column, row, 9)
                                    : Variant(fenceSet, wall, column, row, 10));
                            continue;
                        }

                        // Scrub stands on the ground it grew out of, so the grass carries on
                        // underneath it and the edge of a wood stops looking like a cut-out. It is
                        // painted on a layer of its own, above the walls and with no collision:
                        // the scrub layer is what the zone later reads as cover.
                        if (marker == 't')
                        {
                            floorMap.SetTile(cell, Variant(grassSet, grass ?? floor, column, row, 1));
                            scrubMap.SetTile(cell, Variant(bushSet, tree, column, row, 2));
                            continue;
                        }

                        // A carpet is a floor of its own, and a staircase is a floor that carries the
                        // squad somewhere else: both are drawn where somebody wrote them and neither
                        // takes its ground from the cells around it.
                        if (marker == ZoneGround.Carpet)
                        {
                            floorMap.SetTile(cell, Variant(carpetSet, floor, column, row, 23));
                            continue;
                        }

                        if (ZoneStairs.IsStair(marker))
                        {
                            floorMap.SetTile(
                                cell,
                                Variant(
                                    marker == ZoneStairs.Up ? stairsUpSet : stairsDownSet,
                                    floor,
                                    column,
                                    row,
                                    24));
                            stairCells.Add((level, column, row));
                            continue;
                        }

                        // What a cell is standing on, which is not the same as what is standing on
                        // it: a crate, a nest or the way out keeps the road or grass it was put on.
                        char ground = ZoneGround.Under(rows, column, row);

                        floorMap.SetTile(cell, ground switch
                        {
                            'g' => Variant(grassSet, grass ?? floor, column, row, 1),
                            'r' => Variant(roadSet, road ?? floor, column, row, 4),
                            'p' => Variant(pavementSet, pavement ?? floor, column, row, 5),
                            'd' => Variant(doorwaySet, pavement ?? floor, column, row, 7),
                            ZoneGround.Carpet =>
                                Variant(carpetSet, floor, column, row, 23),
                            _ => checkered && checkerSet.Length == 2
                                ? checkerSet[(column + row) & 1]
                                : Variant(floorSet, floor, column, row, 6),
                        });

                        if (ground == 'r')
                        {
                            // Where the carriageway stops, it stops at a kerb rather than at the
                            // edge of a tile.
                            ZoneGround.RoadEdge edge =
                                ZoneGround.EdgeOfRoad(rows, column, row, out int kerbTurns);
                            Tile? kerb = edge switch
                            {
                                ZoneGround.RoadEdge.KerbGrass => kerbVerge[kerbTurns],
                                ZoneGround.RoadEdge.KerbLine => kerbLine[kerbTurns],
                                ZoneGround.RoadEdge.Curve => kerbCurve[kerbTurns],
                                ZoneGround.RoadEdge.Junction =>
                                    Variant(junctionSet, road ?? floor, column, row, 20),
                                _ => null,
                            };

                            if (kerb != null)
                            {
                                floorMap.SetTile(cell, kerb);
                            }

                            // A broken line down the middle of the street, every second cell.
                            if (ZoneGround.IsStreetCentre(rows, column, row, out bool northSouth)
                                && (northSouth ? row : column) % 2 == 0)
                            {
                                markingMap.SetTile(cell, northSouth ? lineAlong : lineAcross);
                            }
                        }

                        switch (marker)
                        {
                            case 'P':
                                map.PlayerStart = at;
                                break;
                            case 'X':
                                map.Extraction = at;
                                break;
                            case 'L':
                                map.Loot.Add(at);
                                map.LootRooms.Add(layout.RoomAt(level, column, row)?.Name);
                                break;
                            case 'Z':
                                map.ZombieNests.Add(at);
                                break;

                            // One body, where the map put it. A nest would scatter several and
                            // shuffle them between builds, which is the opposite of a boss.
                            case 'K':
                                map.Bosses.Add(at);
                                break;

                            // Bins and a lamp post stand on whatever ground they were put on, which
                            // the line above has just painted, and block it like a wreck does.
                            case 'b':
                                wallMap.SetTile(cell, Variant(binSet, wall, column, row, 15));
                                break;
                            case 'l':
                                wallMap.SetTile(cell, Variant(lampSet, wall, column, row, 16));
                                break;

                            // A fountain stands on the pavement it was put on and blocks it like bins.
                            case ZoneGround.Fountain:
                                wallMap.SetTile(cell, Variant(fountainSet, wall, column, row, 22));
                                break;
                        }
                    }
                }

            }

            // Every staircase knows where it puts the squad down. Worked out once every floor is
            // placed, because the landing is on another floor.
            foreach ((int stairLevel, int stairColumn, int stairRow) in stairCells)
            {
                char stair = layout.Floors[stairLevel][stairRow][stairColumn];
                int target = ZoneStairs.TargetFloor(stair, stairLevel);
                if (target < 0 || target >= layout.Floors.Count
                    || !ZoneStairs.TryLanding(
                        layout.Floors[target], stairColumn, stairRow, out int landColumn, out int landRow))
                {
                    Debug.LogWarning(
                        $"[Zone] the stairs at {stairColumn},{stairRow} on floor {stairLevel} lead nowhere.");
                    continue;
                }

                map.Stairs.Add(new StairSpot(
                    map.Floors[stairLevel].Centre(stairColumn, stairRow),
                    map.Floors[target].Centre(landColumn, landRow),
                    stairLevel,
                    target,
                    map.Floors[target].Ground));
            }

            AddWallCollision(wallMap.gameObject);

            // The same walls, a third time: drawn, collided with, and now baked flat for the
            // horde to read. Hundreds of bodies cannot each ask the physics engine every step.
            GameObject wallsObject = SceneBuilder.CreateObject(scene, "Zone Walls");
            ZoneWalls walls = wallsObject.AddComponent<ZoneWalls>();
            var serializedWalls = new SerializedObject(walls);
            serializedWalls.FindProperty("_walls").objectReferenceValue = wallMap;
            serializedWalls.ApplyModifiedPropertiesWithoutUndo();

            // The scrub, baked the same way: not to stop anyone, but so the zone knows where it
            // cannot see.
            GameObject coverObject = SceneBuilder.CreateObject(scene, "Zone Cover");
            ZoneCover cover = coverObject.AddComponent<ZoneCover>();
            var serializedCover = new SerializedObject(cover);
            serializedCover.FindProperty("_scrub").objectReferenceValue = scrubMap;
            serializedCover.ApplyModifiedPropertiesWithoutUndo();

            return map;
        }

        /// <summary>
        /// Gives the wall layer its physics shape. Must run <b>after</b> the tiles are painted.
        /// </summary>
        /// <remarks>
        /// A TilemapCollider2D builds its shapes from the tiles present at the time, and outside a
        /// running editor loop it never recomputes. Added to an empty tilemap it reports zero
        /// shapes for good, the walls stop nothing, and nothing in the scene looks wrong — the
        /// tiles still render. This cost an afternoon; the order is the whole trick.
        /// </remarks>
        internal static void AddWallCollision(GameObject wallObject)
        {
            // What makes this tilemap "the walls" to the rest of the game: a sight query asks for
            // the Walls layer and gets the walls, and nothing else in the scene has to be excluded
            // one object at a time.
            int walls = GameLayers.WallsIndex;
            if (walls < 0)
            {
                Debug.LogWarning(
                    $"[Sandbox] the project has no '{GameLayers.Walls}' layer; "
                    + "sight will not be blocked by anything.");
            }
            else
            {
                wallObject.layer = walls;
            }

            var body = wallObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;

            // The composite has to exist before the tilemap collider is told to merge into it,
            // for the same reason: a collider handing its shapes to a composite that is not there
            // hands them nowhere.
            CompositeCollider2D composite = wallObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

            TilemapCollider2D tilemapCollider = wallObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            // Merging the per-tile boxes into a few outlines is faster, and removes the hairline
            // seams between neighbouring boxes that characters otherwise snag on.
            composite.GenerateGeometry();
        }

        /// <summary>
        /// Puts a small horde in the room, driven by one director rather than by itself.
        /// </summary>
        internal static ZombieDirector CreateHorde(
            Scene scene,
            Transform? target,
            Vector3 at,
            Vector2 area,
            int onStart,
            IReadOnlyList<Vector2>? nests = null,
            string? boss = null)
        {
            // Two kinds, so a crowd reads as a crowd. One silhouette repeated eighteen times looks
            // like a rendering bug even when every one of them is walking its own way.
            // A boss kind goes in the same array, last: the body is drawn by reading the kind
            // back out of it by TypeId, so a kind the director has never heard of would come
            // out wearing whatever sits at that index. It is kept out of the random draw by the
            // asset itself (ZombieDefinition.InTheCrowd), not by being kept out of this list.
            bool crowned = boss is not null;
            var kinds = new ZombieDefinition[ZombieKinds.Length + (crowned ? 1 : 0)];
            for (int i = 0; i < ZombieKinds.Length; i++)
            {
                kinds[i] = RequireDefinition(ZombieKinds[i]);
            }

            if (crowned)
            {
                kinds[^1] = RequireDefinition(boss!);
            }

            GameObject directorObject = SceneBuilder.CreateObject(scene, "Zombie Director");
            directorObject.transform.position = at;
            ZombieDirector director = directorObject.AddComponent<ZombieDirector>();

            var serialized = new SerializedObject(director);
            SerializedProperty definitions = serialized.FindProperty("_definitions");
            definitions.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                definitions.GetArrayElementAtIndex(i).objectReferenceValue = kinds[i];
            }

            serialized.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);
            serialized.FindProperty("_target").objectReferenceValue = target;
            serialized.FindProperty("_capacity").intValue = HordeCapacity;
            serialized.FindProperty("_spawnOnStart").intValue = onStart;
            serialized.FindProperty("_spawnArea").vector2Value = area;

            // Only the walls stop sight. Naming the layer is what makes that true: on the default
            // layer the query would also return the floor, the props and the character being
            // looked at, and every zombie would decide it was standing behind a wall.
            serialized.FindProperty("_sightBlockers").intValue = GameLayers.WallsMask;

            SerializedProperty nestList = serialized.FindProperty("_nests");
            nestList.arraySize = nests?.Count ?? 0;
            for (int i = 0; i < (nests?.Count ?? 0); i++)
            {
                nestList.GetArrayElementAtIndex(i).vector2Value = nests![i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return director;
        }

        /// <summary>
        /// Stands one boss on every spot the map marked, and returns how many were placed.
        /// </summary>
        /// <remarks>
        /// Deliberately an object in the scene rather than a number on the director. A boss is
        /// a place as much as it is a kind — the player should walk into the same room and find
        /// the same thing standing in it — and a transform in the scene is the one version of
        /// that which can be looked at, moved and seen in the editor without playing the zone.
        /// </remarks>
        internal static int CreateBosses(
            Scene scene, ZombieDirector horde, string kindName, IReadOnlyList<Vector2> spots)
        {
            if (spots.Count == 0)
            {
                return 0;
            }

            ZombieDefinition kind = RequireDefinition(kindName);
            for (int i = 0; i < spots.Count; i++)
            {
                GameObject standing = SceneBuilder.CreateObject(
                    scene, spots.Count == 1 ? kindName : $"{kindName} {i + 1}");
                standing.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);

                var serialized = new SerializedObject(standing.AddComponent<ZombieBoss>());
                serialized.FindProperty("_horde").objectReferenceValue = horde;
                serialized.FindProperty("_kind").objectReferenceValue = kind;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return spots.Count;
        }

        /// <summary>
        /// Loads a zombie asset, creating an untuned one with its art wired up if it is missing.
        /// </summary>
        /// <remarks>
        /// The builder deliberately sets no numbers. Health, speed and body radius belong to the
        /// asset and to whoever is tuning it; a scene builder that wrote them would be a second,
        /// invisible source of truth that quietly disagrees with the asset the moment either one
        /// is edited. What it does wire is the art, which is not a balance value and is tedious
        /// to click together by hand.
        /// A fresh asset therefore comes out at the definition's own declared defaults, with a
        /// warning saying so.
        /// </remarks>
        internal static ZombieDefinition RequireDefinition(string displayName)
        {
            string assetPath = $"Assets/_Project/Data/Zombies/{displayName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ZombieDefinition>(assetPath);

            // The art is rewired even on an existing asset: new poses arrive with new packs, and
            // an asset that kept pointing at only the sprites it was born with would quietly stay
            // half-dressed. Numbers are never touched.
            ZombieDefinition definition = existing is not null
                ? existing
                : ScriptableObject.CreateInstance<ZombieDefinition>();

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_displayName").stringValue = displayName;

            ZombieSkin[] skins = ZombieSkinLibrary.SkinsFor(displayName);
            if (skins.Length == 0)
            {
                Debug.LogWarning(
                    $"[Sandbox] no skins named '{displayName.ToLowerInvariant()}' in "
                    + $"{ZombieSkinLibrary.SkinFolder}; the {displayName} stays invisible.");
            }

            SerializedProperty list = serialized.FindProperty("_skins");
            list.arraySize = skins.Length;
            for (int i = 0; i < skins.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (existing is not null)
            {
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssets();
                return definition;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath)!);
            AssetDatabase.CreateAsset(definition, assetPath);
            AssetDatabase.SaveAssets();
            Debug.LogWarning(
                $"[Sandbox] {assetPath} was missing and has been created untuned. "
                + "Its numbers are the definition's defaults until someone sets them.");
            return definition;
        }

        /// <summary>
        /// Loads the weapon the MC starts with, creating an untuned one if it is missing.
        /// </summary>
        /// <remarks>Same rule as the zombies: the asset owns the numbers, not this file.</remarks>
        internal static WeaponDefinition RequireBat()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(BatWeaponPath);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(BatWeaponPath)!);
            WeaponDefinition bat = ScriptableObject.CreateInstance<WeaponDefinition>();

            var serialized = new SerializedObject(bat);
            serialized.FindProperty("_displayName").stringValue = "Bat";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(bat, BatWeaponPath);
            AssetDatabase.SaveAssets();
            Debug.LogWarning(
                $"[Sandbox] {BatWeaponPath} was missing and has been created untuned. "
                + "Its numbers are the definition's defaults until someone sets them.");
            return bat;
        }

        /// <summary>Hands the aim component the camera it reads the pointer through.</summary>
        internal static void WireAim(Transform? player, Camera camera)
        {
            PlayerAim? aim = player is null ? null : player.GetComponent<PlayerAim>();
            if (aim is null)
            {
                return;
            }

            var serialized = new SerializedObject(aim);
            serialized.FindProperty("_camera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Picks one tile out of a set for a given cell, or falls back when the set is empty.
        /// </summary>
        /// <remarks>
        /// Deterministic on purpose. A scene is a file in git, so a rebuild that shuffled the
        /// grass would show up as a diff of several thousand changed cells with no change in it,
        /// and the one real edit would be impossible to find.
        /// </remarks>
        /// <summary>The first set that has anything in it.</summary>
        private static Tile[] Prefer(Tile[] first, Tile[] second) =>
            first.Length > 0 ? first : second;

        /// <param name="salt">Separates the streams, so grass and road do not vary in step.</param>
        private static Tile? Variant(Tile[] set, Tile? fallback, int column, int row, int salt)
        {
            if (set.Length == 0)
            {
                return fallback;
            }

            unchecked
            {
                int mixed = (column * 73856093) ^ (row * 19349663) ^ (salt * 83492791);
                mixed ^= mixed >> 13;
                return set[(mixed & 0x7FFFFFFF) % set.Length];
            }
        }

        internal static Sprite? LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        /// <summary>
        /// Writes a run of sprites into a serialized array, skipping the ones that are missing.
        /// </summary>
        /// <remarks>
        /// A hole in a walk cycle would be drawn as nothing at all for a sixth of every stride,
        /// which reads as the character blinking out rather than as a missing file.
        /// </remarks>
        internal static void FillSprites(SerializedProperty array, IReadOnlyList<Sprite?> sprites)
        {
            var found = new List<Sprite>(sprites.Count);
            foreach (Sprite? sprite in sprites)
            {
                if (sprite != null)
                {
                    found.Add(sprite);
                }
            }

            array.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            }
        }

        internal static Tilemap CreateTilemapLayer(Transform parent, string name, int sortingOrder)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, worldPositionStays: false);

            Tilemap tilemap = layer.AddComponent<Tilemap>();
            TilemapRenderer renderer = layer.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        /// <summary>Places the stand-in actors and returns the player, for the camera to follow.</summary>
        internal static Transform? CreateActors(Scene scene, Vector2 at)
        {
            // The MC's poses are made from the archer pack's rather than shipped, so a clone
            // that has never run the art menu still gets a figure instead of a warning. The
            // roster that points at those poses is built on the same terms.
            SurvivorArt.EnsureAll();
            CharacterRosterBuilder.EnsureAll();

            Transform? player = AddActor(
                scene, "MC", PlayerSprite, new Vector3(at.x, at.y, 0f));
            if (player is not null)
            {
                MakePlayable(player.gameObject);
            }

            return player;
        }

        /// <summary>
        /// Puts the companion in the zone, a step behind the MC.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. Built into every zone and switched off again at runtime by
        /// <see cref="CompanionPresence"/> when nobody was brought along: the scenes are saved in
        /// the editor and who comes along is a runtime fact, so the figure has to be in the scene
        /// already and be taken away rather than conjured into it.
        /// A step behind rather than on the mark, so the two do not start inside each other and
        /// get shoved apart by the physics solver on the first frame.
        /// </remarks>
        internal static Transform? CreateCompanion(
            Scene scene, Transform? leader, ZombieDirector? horde, Vector2 at)
        {
            if (leader == null)
            {
                return null;
            }

            Transform? companion = AddActor(
                scene, "Companion", PlayerSprite, new Vector3(at.x - 0.9f, at.y - 0.4f, 0f));

            if (companion is not null)
            {
                MakeCompanion(companion.gameObject, leader, horde);
            }

            return companion;
        }

        /// <summary>Who drives a figure's legs.</summary>
        internal enum Steering
        {
            /// <summary>The player's own devices. Exactly one figure per scene.</summary>
            Keys = 0,

            /// <summary>An input override written by an AI. The companion.</summary>
            Code = 1,

            /// <summary>Nothing: the legs are moved by something that is not a reader.</summary>
            None = 2,
        }

        /// <summary>Who a figure turns out to be once a run is under way.</summary>
        internal enum Dressing
        {
            /// <summary>Whoever the player picked in the menu. The MC.</summary>
            ThePick = 0,

            /// <summary>Whoever the player did not pick. The colony's first survivor.</summary>
            TheSpare = 1,

            /// <summary>Nobody else: they stay as the scene was built. The rest of the colony.</summary>
            AsBuilt = 2,
        }

        /// <summary>
        /// The pieces of a walking character that anything else needs a reference to.
        /// </summary>
        /// <remarks>
        /// Handed back rather than searched for again: the combat half is wired to the same
        /// input reader and the same stamina as the legs, and a second <c>GetComponent</c> is a
        /// second chance to wire up a different one.
        /// </remarks>
        internal readonly struct Walker
        {
            public Walker(PlayerInputReader? input, CharacterStamina stamina, CharacterStance stance)
            {
                Input = input;
                Stamina = stamina;
                Stance = stance;
            }

            /// <summary>What the player is pressing, or null for somebody nobody steers.</summary>
            public PlayerInputReader? Input { get; }

            /// <summary>What is left in their legs.</summary>
            public CharacterStamina Stamina { get; }

            /// <summary>Standing or keeping low.</summary>
            public CharacterStance Stance { get; }
        }

        /// <summary>
        /// Turns a placeholder into somebody who walks: steered, stopped by walls, and drawn
        /// facing the way they are going.
        /// </summary>
        /// <remarks>
        /// The half of a character that is true wherever they are standing. A zone adds a belt
        /// and a weapon on top of this; the colony scene does not, because there is nothing on
        /// the plot to shoot and the mouse button there is already spoken for by building.
        /// Written once for both, which is the whole of CLAUDE.md 7.7: a second copy of the
        /// wiring is a second place for the collider to be the wrong size.
        /// </remarks>
        /// <param name="player">The actor, with its sprite child already on it.</param>
        /// <param name="cast">Who they are. Null draws them as whatever sprite they were made with.</param>
        /// <param name="steering">
        /// Who drives the legs. <see cref="Steering.Keys"/> binds the devices, which exactly one
        /// figure in a scene may do — two bound readers would read the same keys and walk both
        /// about together. <see cref="Steering.Code"/> puts a reader on with nothing bound, for a
        /// companion whose AI holds the input override. <see cref="Steering.None"/> leaves the
        /// reader off, for a stroller that is moved by something else entirely.
        /// </param>
        /// <param name="dressing">Who they turn out to be once a run is under way.</param>
        internal static Walker MakeWalkable(
            GameObject player,
            PlayableCharacter? cast,
            Steering steering = Steering.Keys,
            Dressing dressing = Dressing.ThePick)
        {
            var body = player.AddComponent<Rigidbody2D>();

            // Dynamic, because only a dynamic body is pushed out of walls by the solver. There is
            // no gravity in a top-down world, and rotation is frozen so a shove against a corner
            // cannot spin the character.
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Only the feet collide, not the whole figure. In a top-down view the sprite is drawn
            // standing up but occupies a small patch of floor, so the body is free to overlap a
            // wall it is standing in front of. The art is 58 px tall at 64 pixels per unit, so the
            // figure is about 0.9 units — roughly one tile — and the collider is a fraction of that.
            var collider = player.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Horizontal;
            collider.size = new Vector2(0.35f, 0.2f);
            collider.offset = new Vector2(0f, 0.1f);

            PlayerInputReader? input = null;
            if (steering != Steering.None)
            {
                input = player.AddComponent<PlayerInputReader>();

                // Nothing bound for a figure the code drives. The reader still holds everything
                // the movement, the stance and the gun ask it for, and its own Update returns
                // early while an override is set — so the AI writes to exactly the same surface
                // the keys write to, and the character stack cannot tell the two apart.
                InputActionAsset? actions = steering == Steering.Keys
                    ? AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                        InputActionsGenerator.AssetPath)
                    : null;

                if (actions is null && steering == Steering.Keys)
                {
                    Debug.LogWarning("[Sandbox] no input actions asset; the MC will not move.");
                }

                var serializedInput = new SerializedObject(input);
                serializedInput.FindProperty("_actions").objectReferenceValue = actions;
                serializedInput.FindProperty("_mapName").stringValue =
                    steering == Steering.Keys ? InputActionsGenerator.GameplayMap : string.Empty;
                serializedInput.FindProperty("_drivenByCode").boolValue =
                    steering == Steering.Code;
                serializedInput.ApplyModifiedPropertiesWithoutUndo();
            }

            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            CharacterStamina stamina = player.AddComponent<CharacterStamina>();
            var serializedStamina = new SerializedObject(stamina);
            serializedStamina.FindProperty("_balance").objectReferenceValue = balance;
            serializedStamina.ApplyModifiedPropertiesWithoutUndo();

            CharacterVitals vitals = player.AddComponent<CharacterVitals>();
            var serializedVitals = new SerializedObject(vitals);
            serializedVitals.FindProperty("_balance").objectReferenceValue = balance;
            serializedVitals.ApplyModifiedPropertiesWithoutUndo();

            // Standing or keeping low. Added before the movement and the footsteps, because both
            // of them ask it what the character is doing.
            CharacterStance stance = player.AddComponent<CharacterStance>();
            var serializedStance = new SerializedObject(stance);
            serializedStance.FindProperty("_balance").objectReferenceValue = balance;
            serializedStance.FindProperty("_input").objectReferenceValue = input;
            serializedStance.ApplyModifiedPropertiesWithoutUndo();

            CharacterMovement movement = player.AddComponent<CharacterMovement>();
            var serializedMovement = new SerializedObject(movement);
            serializedMovement.FindProperty("_balance").objectReferenceValue = balance;
            serializedMovement.FindProperty("_input").objectReferenceValue = input;
            serializedMovement.FindProperty("_stamina").objectReferenceValue = stamina;
            serializedMovement.FindProperty("_stance").objectReferenceValue = stance;
            serializedMovement.ApplyModifiedPropertiesWithoutUndo();

            // The child that carries the picture. Everything visual is pointed at it by hand
            // rather than searched for, so that anything parented to the MC later — a torch, a
            // carried crate — cannot quietly become the thing that gets animated.
            Transform? sprite = player.transform.Find(ActorSpriteName);
            SpriteRenderer? spriteRenderer =
                sprite == null ? null : sprite.GetComponent<SpriteRenderer>();

            if (sprite == null)
            {
                Debug.LogWarning($"[Sandbox] {player.name} has no '{ActorSpriteName}' child.");
            }

            // What stops the MC sliding about like a counter on a board: the sprite rises and
            // rocks on the beat of the footsteps below, from the same timing. Added before the
            // facing, which reads its phase to decide which drawing of the walk to show.
            CharacterGait gait = player.AddComponent<CharacterGait>();
            var serializedGait = new SerializedObject(gait);
            serializedGait.FindProperty("_balance").objectReferenceValue = balance;
            serializedGait.FindProperty("_input").objectReferenceValue = input;
            serializedGait.FindProperty("_stance").objectReferenceValue = stance;
            serializedGait.FindProperty("_sprite").objectReferenceValue = sprite;
            serializedGait.ApplyModifiedPropertiesWithoutUndo();

            // Four views, picked from the direction of travel, each with as many drawings as
            // the character's own asset carries. The frames come from the roster rather than
            // from paths here, so a new character is an asset and nothing else.
            CharacterFacing facing = player.AddComponent<CharacterFacing>();
            var serializedFacing = new SerializedObject(facing);
            serializedFacing.FindProperty("_spriteRenderer").objectReferenceValue = spriteRenderer;
            serializedFacing.FindProperty("_gait").objectReferenceValue = gait;
            if (cast != null)
            {
                FillSprites(serializedFacing.FindProperty("_front"), cast.Front);
                FillSprites(serializedFacing.FindProperty("_back"), cast.Back);
                FillSprites(serializedFacing.FindProperty("_left"), cast.Left);
                FillSprites(serializedFacing.FindProperty("_right"), cast.Right);
            }
            else
            {
                Debug.LogWarning("[Sandbox] no character roster; the MC will show one pose.");
                FillSprites(
                    serializedFacing.FindProperty("_front"), new[] { LoadSprite(PlayerSprite)! });
            }

            serializedFacing.ApplyModifiedPropertiesWithoutUndo();

            // Who the player picked in the menu, if they came that way. The scene is built with
            // somebody in it either way, so it is worth opening on its own.
            if (dressing == Dressing.ThePick)
            {
                // Three empty layers, waiting. The MC is drawn as the scene built them unless
                // the player made somebody of their own in the menu, and then the outfit
                // hands the build to these and takes the whole-figure drawing away.
                CharacterLayers? layers = AddLayers(player, seed: 0, dressNow: false);

                CharacterOutfit outfit = player.AddComponent<CharacterOutfit>();
                var serializedOutfit = new SerializedObject(outfit);
                serializedOutfit.FindProperty("_fallback").objectReferenceValue = cast;
                serializedOutfit.FindProperty("_layers").objectReferenceValue = layers;
                serializedOutfit.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (dressing == Dressing.TheSpare)
            {
                SpareOutfit spare = player.AddComponent<SpareOutfit>();
                var serializedSpare = new SerializedObject(spare);
                FillRoster(serializedSpare.FindProperty("_roster"));
                serializedSpare.ApplyModifiedPropertiesWithoutUndo();
            }

            // Walking is quiet, sprinting is not. The whole stealth half of the game hangs off
            // this component being on the thing the player steers.
            FootstepNoise steps = player.AddComponent<FootstepNoise>();
            var serializedSteps = new SerializedObject(steps);
            serializedSteps.FindProperty("_balance").objectReferenceValue = balance;
            serializedSteps.FindProperty("_input").objectReferenceValue = input;
            serializedSteps.FindProperty("_stance").objectReferenceValue = stance;
            serializedSteps.ApplyModifiedPropertiesWithoutUndo();

            return new Walker(input, stamina, stance);
        }

        /// <summary>
        /// Turns the MC placeholder into something that can be steered, that walls can stop, and
        /// that is carrying something to fight with.
        /// </summary>
        internal static void MakePlayable(GameObject player)
        {
            var cast = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.SoldierPath);

            Walker walker = MakeWalkable(player, cast);

            // Never null here: the MC is steered, so MakeWalkable put a reader on them. Said
            // out loud rather than assumed, because the one who is not steered shares this code.
            PlayerInputReader? input = walker.Input;
            if (input == null)
            {
                Debug.LogWarning($"[Sandbox] {player.name} has no input reader; no belt wired.");
                return;
            }

            CharacterStamina stamina = walker.Stamina;

            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            SquadStandDown standDown = player.AddComponent<SquadStandDown>();
            var serializedStandDown = new SerializedObject(standDown);
            serializedStandDown.FindProperty("_input").objectReferenceValue = input;
            serializedStandDown.ApplyModifiedPropertiesWithoutUndo();

            PlayerTakedown takedown = player.AddComponent<PlayerTakedown>();
            var serializedTakedown = new SerializedObject(takedown);
            serializedTakedown.FindProperty("_balance").objectReferenceValue = balance;
            serializedTakedown.FindProperty("_input").objectReferenceValue = input;
            serializedTakedown.FindProperty("_stamina").objectReferenceValue = stamina;
            serializedTakedown.ApplyModifiedPropertiesWithoutUndo();

            // Going through shelves and crates. Nothing to do in a zone without any.
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            var serializedInteractor = new SerializedObject(interactor);
            serializedInteractor.FindProperty("_input").objectReferenceValue = input;
            serializedInteractor.ApplyModifiedPropertiesWithoutUndo();

            // Patching up. The run itself is wired in later, by whoever creates it: this is
            // built for the base scene as well, where there is no run to spend medicine from.
            PlayerMedkit medkit = player.AddComponent<PlayerMedkit>();
            var serializedMedkit = new SerializedObject(medkit);
            serializedMedkit.FindProperty("_input").objectReferenceValue = input;
            serializedMedkit.FindProperty("_balance").objectReferenceValue = balance;
            serializedMedkit.FindProperty("_vitals").objectReferenceValue =
                player.GetComponent<CharacterVitals>();
            serializedMedkit.ApplyModifiedPropertiesWithoutUndo();

            MakeArmed(player, input, stamina);
        }

        /// <summary>
        /// Hangs a belt on somebody: where they point, what they carry, and the two things that
        /// answer the attack button.
        /// </summary>
        /// <remarks>
        /// Written once for the zone and for the base. The colony scene wants exactly this and
        /// none of the rest of <see cref="MakePlayable"/> — no shelves to search on the plot and
        /// nothing to creep up on — and it wants the weapons switched off until a night starts,
        /// which is what the returned components are for.
        /// </remarks>
        /// <returns>The two components that swing and fire, for switching on and off.</returns>
        internal static MonoBehaviour[] MakeArmed(
            GameObject player, PlayerInputReader input, CharacterStamina stamina)
        {
            // Where the player points. Its camera is filled in once the rig exists.
            PlayerAim aim = player.AddComponent<PlayerAim>();
            var serializedAim = new SerializedObject(aim);
            serializedAim.FindProperty("_input").objectReferenceValue = input;
            serializedAim.ApplyModifiedPropertiesWithoutUndo();

            // The belt. One attack button, and this decides what it does — slot one is the quiet
            // option, slot two the loud one.
            Loadout loadout = player.AddComponent<Loadout>();
            var serializedLoadout = new SerializedObject(loadout);
            SerializedProperty slots = serializedLoadout.FindProperty("_slots");
            slots.arraySize = 2;
            slots.GetArrayElementAtIndex(0).objectReferenceValue = RequireBat();
            slots.GetArrayElementAtIndex(1).objectReferenceValue = RequirePistol();
            serializedLoadout.FindProperty("_input").objectReferenceValue = input;
            serializedLoadout.ApplyModifiedPropertiesWithoutUndo();

            PlayerGun gun = player.AddComponent<PlayerGun>();
            var serializedGun = new SerializedObject(gun);
            serializedGun.FindProperty("_loadout").objectReferenceValue = loadout;
            serializedGun.FindProperty("_input").objectReferenceValue = input;
            serializedGun.FindProperty("_aim").objectReferenceValue = aim;
            serializedGun.ApplyModifiedPropertiesWithoutUndo();

            PlayerMelee melee = player.AddComponent<PlayerMelee>();
            var serializedMelee = new SerializedObject(melee);
            serializedMelee.FindProperty("_loadout").objectReferenceValue = loadout;
            serializedMelee.FindProperty("_input").objectReferenceValue = input;
            serializedMelee.FindProperty("_stamina").objectReferenceValue = stamina;
            serializedMelee.FindProperty("_aim").objectReferenceValue = aim;
            serializedMelee.ApplyModifiedPropertiesWithoutUndo();

            return new MonoBehaviour[] { gun, melee };
        }

        /// <summary>
        /// Turns a placeholder into the survivor who came along: the MC's body, driven by code.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §9. Everything about walking and shooting is <see cref="MakeWalkable"/> and
        /// <see cref="MakeArmed"/>, the same two calls the MC gets — the companion is the same
        /// character with <see cref="Steering.Code"/> instead of the keys, and
        /// <see cref="CompanionDriver"/> holding the override. What is left here is the three
        /// things that are theirs rather than the player's: who they are, whose pockets the gun
        /// spends, and who they are following.
        /// Dressed as the spare so the pair are never the same person standing twice.
        /// </remarks>
        /// <param name="companion">The actor, with its sprite child already on it.</param>
        /// <param name="leader">The MC, who they follow.</param>
        /// <param name="horde">The zone's horde, for what is worth shooting at.</param>
        internal static void MakeCompanion(
            GameObject companion, Transform leader, ZombieDirector? horde)
        {
            CharacterRosterBuilder.EnsureAll();

            var cast = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.SoldierPath);

            Walker walker = MakeWalkable(companion, cast, Steering.Code, Dressing.TheSpare);

            PlayerInputReader? input = walker.Input;
            if (input == null)
            {
                Debug.LogWarning($"[Companion] {companion.name} has no reader; nobody will drive.");
                return;
            }

            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            // Who they are, and the component that takes them away again when the player did
            // not bring anybody. Added before the belt, because the gun and the vitals both ask
            // whether this object is a companion.
            CompanionPresence presence = companion.AddComponent<CompanionPresence>();
            var serializedPresence = new SerializedObject(presence);
            serializedPresence.FindProperty("_vitals").objectReferenceValue =
                companion.GetComponent<CharacterVitals>();
            serializedPresence.ApplyModifiedPropertiesWithoutUndo();

            // They are dressed as the spare, which needs to know who the MC is wearing so the
            // two are never the same face.
            SpareOutfit spare = companion.GetComponent<SpareOutfit>();
            if (spare != null)
            {
                var serializedSpare = new SerializedObject(spare);
                serializedSpare.FindProperty("_insteadOf").objectReferenceValue = cast;
                serializedSpare.ApplyModifiedPropertiesWithoutUndo();
            }

            MonoBehaviour[] arms = MakeArmed(companion, input, walker.Stamina);

            PlayerGun gun = companion.GetComponent<PlayerGun>();
            var serializedGun = new SerializedObject(gun);
            serializedGun.FindProperty("_pockets").enumValueIndex = (int)PlayerGun.Pockets.TheCompanion;
            serializedGun.ApplyModifiedPropertiesWithoutUndo();

            // Stood down with the MC, so a finished run does not leave them shooting at a zone
            // that has stopped counting.
            SquadStandDown standDown = companion.AddComponent<SquadStandDown>();
            var serializedStandDown = new SerializedObject(standDown);
            serializedStandDown.FindProperty("_input").objectReferenceValue = input;
            serializedStandDown.ApplyModifiedPropertiesWithoutUndo();

            CompanionDriver driver = companion.AddComponent<CompanionDriver>();
            var serializedDriver = new SerializedObject(driver);
            serializedDriver.FindProperty("_input").objectReferenceValue = input;
            serializedDriver.FindProperty("_gun").objectReferenceValue = gun;
            serializedDriver.FindProperty("_aim").objectReferenceValue =
                companion.GetComponent<PlayerAim>();
            serializedDriver.FindProperty("_leader").objectReferenceValue = leader;
            serializedDriver.FindProperty("_horde").objectReferenceValue = horde;
            serializedDriver.FindProperty("_balance").objectReferenceValue = balance;
            serializedDriver.ApplyModifiedPropertiesWithoutUndo();

            // The bat is the quiet option and the companion has no reason to prefer it: the AI
            // only ever pulls the trigger, so the loud slot is the one in hand.
            Loadout loadout = companion.GetComponent<Loadout>();
            var serializedLoadout = new SerializedObject(loadout);
            serializedLoadout.FindProperty("_selected").intValue = 1;
            serializedLoadout.ApplyModifiedPropertiesWithoutUndo();

            if (arms.Length == 0)
            {
                Debug.LogWarning($"[Companion] {companion.name} has nothing to fight with.");
            }
        }

        /// <summary>
        /// Turns a placeholder into a survivor who walks a patch of ground on their own.
        /// </summary>
        /// <remarks>
        /// The same body as the MC without the keys and without the belt: stopped by the same
        /// walls, drawn by the same gait, dressed as whoever the player left on the menu.
        /// </remarks>
        /// <param name="colonist">The actor, with its sprite child already on it.</param>
        /// <param name="area">The ground they keep to, in world units.</param>
        /// <param name="cast">
        /// Who they are drawn as in the saved scene, so that it is worth opening on its own.
        /// Who they turn out to be in a run is settled by <see cref="SpareOutfit"/>, from
        /// whoever the player did not pick.
        /// </param>
        /// <param name="insteadOf">
        /// Who the MC beside them is dressed as when nobody has picked, so the pair are never
        /// the same person. Never worn by this figure, and only read when they are the spare.
        /// </param>
        /// <param name="dressing">
        /// <see cref="Dressing.TheSpare"/> for the first survivor, who is whoever the player
        /// turned down. <see cref="Dressing.AsBuilt"/> for everybody after them, who are nobody
        /// in particular and stay as the scene drew them.
        /// </param>
        internal static void MakeStroller(
            GameObject colonist,
            Rect area,
            PlayableCharacter? cast,
            PlayableCharacter? insteadOf,
            Dressing dressing = Dressing.TheSpare)
        {
            CharacterRosterBuilder.EnsureAll();

            MakeWalkable(colonist, cast, Steering.None, dressing);

            if (dressing == Dressing.TheSpare)
            {
                SpareOutfit spare = colonist.GetComponent<SpareOutfit>();
                var serializedSpare = new SerializedObject(spare);
                serializedSpare.FindProperty("_insteadOf").objectReferenceValue = insteadOf;
                serializedSpare.ApplyModifiedPropertiesWithoutUndo();
            }

            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);
            CharacterMovement movement = colonist.GetComponent<CharacterMovement>();

            CharacterStroll stroll = colonist.AddComponent<CharacterStroll>();
            var serializedStroll = new SerializedObject(stroll);
            serializedStroll.FindProperty("_balance").objectReferenceValue = balance;
            serializedStroll.FindProperty("_movement").objectReferenceValue = movement;
            serializedStroll.FindProperty("_area").rectValue = area;
            serializedStroll.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Rebuilds a figure as three stacked sprites — legs, body, head — out of the wardrobe.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.7. The whole-figure drawing the actor was placed with stays on the
        /// object and is simply emptied: the facing keeps reading the velocity and saying which
        /// way everybody is looking, and the three layers are the picture. The sprites are also
        /// written here, not only at runtime, so the saved scene shows the colony as a row of
        /// different people instead of a row of identical ones.
        /// </remarks>
        /// <param name="actor">A figure already made walkable.</param>
        /// <param name="seed">Which person to roll. The same number is the same face.</param>
        /// <param name="build">Somebody in particular, or empty to use the seed.</param>
        /// <param name="dressNow">
        /// False leaves the figure wearing the drawing it was placed with and the layers empty,
        /// which is what the MC wants: they are only taken apart if the player made somebody.
        /// </param>
        internal static CharacterLayers? AddLayers(
            GameObject actor, int seed, CharacterBuild build = default, bool dressNow = true)
        {
            CharacterWardrobe wardrobe = CharacterPartLibrary.Load();
            if (wardrobe == null || wardrobe.IsEmpty)
            {
                Debug.LogWarning(
                    $"[Sandbox] no wardrobe; {actor.name} keeps the drawing they were placed with.");
                return null;
            }

            Transform? body = actor.transform.Find(ActorSpriteName);
            if (body is null)
            {
                Debug.LogWarning($"[Sandbox] {actor.name} has no '{ActorSpriteName}' child.");
                return null;
            }

            var under = body.GetComponent<SpriteRenderer>();
            SpriteRenderer legs = AddLayer(body, "Legs", under);
            SpriteRenderer torso = AddLayer(body, "Torso", under);
            SpriteRenderer head = AddLayer(body, "Head", under);

            CharacterBuild worn = build.IsEmpty ? wardrobe.Random(seed) : build;

            CharacterLayers layers = actor.AddComponent<CharacterLayers>();
            var serialized = new SerializedObject(layers);
            serialized.FindProperty("_wardrobe").objectReferenceValue = wardrobe;
            serialized.FindProperty("_legs").objectReferenceValue = legs;
            serialized.FindProperty("_body").objectReferenceValue = torso;
            serialized.FindProperty("_head").objectReferenceValue = head;
            serialized.FindProperty("_seed").intValue = seed;
            serialized.FindProperty("_dressOnStart").boolValue = dressNow;
            serialized.FindProperty("_build").FindPropertyRelative("Legs").stringValue = worn.Legs;
            serialized.FindProperty("_build").FindPropertyRelative("Body").stringValue = worn.Body;
            serialized.FindProperty("_build").FindPropertyRelative("Head").stringValue = worn.Head;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The three layers sort with the figure rather than each on their own, or a head
            // would slide behind its own body as the colonist walks down the screen.
            var sorting = actor.GetComponent<GroundSorting>();
            if (sorting != null)
            {
                var serializedSorting = new SerializedObject(sorting);
                SerializedProperty array = serializedSorting.FindProperty("_layers");
                array.arraySize = 3;
                array.GetArrayElementAtIndex(0).objectReferenceValue = legs;
                array.GetArrayElementAtIndex(1).objectReferenceValue = torso;
                array.GetArrayElementAtIndex(2).objectReferenceValue = head;
                serializedSorting.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!dressNow)
            {
                return layers;
            }

            // What the scene is saved looking like: the standing frame of each worn part, with
            // the whole-figure drawing underneath taken away.
            Stand(legs, wardrobe.Find(CharacterPartKind.Legs, worn.Legs));
            Stand(torso, wardrobe.Find(CharacterPartKind.Body, worn.Body));
            Stand(head, wardrobe.Find(CharacterPartKind.Head, worn.Head));
            if (under != null)
            {
                under.sprite = null;
            }

            CharacterFacing facing = actor.GetComponent<CharacterFacing>();
            if (facing != null)
            {
                var serializedFacing = new SerializedObject(facing);
                serializedFacing.FindProperty("_front").arraySize = 0;
                serializedFacing.FindProperty("_back").arraySize = 0;
                serializedFacing.FindProperty("_left").arraySize = 0;
                serializedFacing.FindProperty("_right").arraySize = 0;
                serializedFacing.ApplyModifiedPropertiesWithoutUndo();
            }

            return layers;
        }

        private static SpriteRenderer AddLayer(
            Transform under, string name, SpriteRenderer? like)
        {
            var layer = new GameObject(name, typeof(SpriteRenderer));
            layer.transform.SetParent(under, worldPositionStays: false);

            SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
            if (like != null)
            {
                renderer.sortingLayerID = like.sortingLayerID;
                renderer.sortingOrder = like.sortingOrder;
            }

            return renderer;
        }

        private static void Stand(SpriteRenderer renderer, CharacterPart? part)
        {
            if (part != null && part.Front.Length > 0)
            {
                renderer.sprite = part.Front[0];
            }
        }

        /// <summary>Fills a serialized array with everybody on the roster, in menu order.</summary>
        private static void FillRoster(SerializedProperty array)
        {
            PlayableCharacter[] everybody = CharacterRosterBuilder.LoadAll();
            array.arraySize = everybody.Length;
            for (int i = 0; i < everybody.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = everybody[i];
            }
        }

        internal static Transform? AddActor(
            Scene scene, string name, string spritePath, Vector3 position)
        {
            Sprite? sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite is null)
            {
                Debug.LogWarning($"[Sandbox] no sprite at '{spritePath}'; skipping {name}.");
                return null;
            }

            GameObject actor = SceneBuilder.CreateObject(scene, name);
            actor.transform.position = position;

            // The picture hangs off the actor instead of sitting on it. The collider is a small
            // patch at the figure's feet and must stay put, while the sprite is lifted a couple
            // of pixels on every footfall — see CharacterGait. One object cannot do both.
            var spriteObject = new GameObject(ActorSpriteName, typeof(SpriteRenderer));
            spriteObject.transform.SetParent(actor.transform, worldPositionStays: false);

            SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            // Everything that stands on the floor sorts by how far down the screen it is, so a
            // figure lower in the scene draws in front of one further back. Kept up to date as
            // it walks, inside the same band the horde sorts in — otherwise the player and the
            // zombie standing next to them would be sorted by two different rules.
            renderer.sortingOrder = SortingBands.ForGround(position.y);

            // Sorting sits on the actor and is pointed at the child, so the order follows the
            // feet rather than the bobbing sprite. Sorting by the sprite would let two figures
            // standing side by side swap places in time with their own footsteps.
            GroundSorting sorting = actor.AddComponent<GroundSorting>();
            var serializedSorting = new SerializedObject(sorting);
            serializedSorting.FindProperty("_renderer").objectReferenceValue = renderer;
            serializedSorting.ApplyModifiedPropertiesWithoutUndo();

            return actor.transform;
        }
    }
}
