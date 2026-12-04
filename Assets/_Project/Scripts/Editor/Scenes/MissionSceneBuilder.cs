#nullable enable
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieGame.AI;
using ZombieGame.Characters;
using ZombieGame.Core.Rendering;
using ZombieGame.Editor.Art;
using ZombieGame.Editor.Content;
using ZombieGame.Economy;
using ZombieGame.Missions;
using ZombieGame.Waves;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Builds the depot: the first zone with something to do in it.
    /// </summary>
    /// <remarks>
    /// The handcrafted half of PROJECT.md §7. The rooms come from a drawn map, the systems come
    /// from <see cref="ZoneSceneParts"/>, and what is placed on top — shelves worth going
    /// through and a gate to leave by — is what makes it a mission rather than a room.
    /// Run from the menu, or with
    /// <c>-executeMethod ZombieGame.Editor.Scenes.MissionSceneBuilder.Build</c>.
    /// </remarks>
    public static class MissionSceneBuilder
    {
        private const string DepotMissionPath = "Assets/_Project/Data/Missions/DepotRun.asset";
        private const string FarmMissionPath = "Assets/_Project/Data/Missions/FarmRun.asset";
        private const string TownMissionPath = "Assets/_Project/Data/Missions/TownRun.asset";
        private const string CastleMissionPath = "Assets/_Project/Data/Missions/CastleRun.asset";
        private const string CrateSprite = "Assets/_Project/Art/Sprites/Items/placeholder_crate.png";
        private const string PadSprite = "Assets/_Project/Art/Sprites/FX/extraction_pad.png";

        /// <summary>Generates any missing placeholders and (re)builds every mission zone.</summary>
        [MenuItem("ZombieGame/Scenes/Build Mission Zones")]
        public static void Build()
        {
            BuildTown();
            BuildDepot();
            BuildFarm();
            BuildCastle();
        }

        /// <summary>(Re)builds the town, which is the zone a new player starts in.</summary>
        [MenuItem("ZombieGame/Scenes/Build Town Mission")]
        public static void BuildTown() =>
            BuildZone(
                ProjectScenes.MissionTown,
                ZoneMaps.TownZone,
                TownMissionPath,
                "Town Run",
                "Find forty supplies and leave through the park",
                suppliesWanted: 40,
                zombies: 26);

        /// <summary>(Re)builds the depot.</summary>
        [MenuItem("ZombieGame/Scenes/Build Depot Mission")]
        public static void BuildDepot() =>
            BuildZone(
                ProjectScenes.MissionDepot,
                ZoneMaps.DepotZone,
                DepotMissionPath,
                "Depot Run",
                "Strip the depot and get out through the yard",
                suppliesWanted: 30,
                zombies: 18);

        /// <summary>(Re)builds the farmstead: open ground with two buildings on it.</summary>
        /// <remarks>
        /// Fewer supplies than the town and fewer zombies, because the map hides almost nothing:
        /// what makes this one hard is the distance between the two places worth looting and the
        /// scrub either side of the track they are reached across.
        /// </remarks>
        [MenuItem("ZombieGame/Scenes/Build Farm Mission")]
        public static void BuildFarm() =>
            BuildZone(
                ProjectScenes.MissionFarm,
                ZoneMaps.FarmZone,
                FarmMissionPath,
                "Farm Run",
                "Strip the farmhouse and the barn, then leave by the north track",
                suppliesWanted: 30,
                zombies: 16);

        /// <summary>
        /// (Re)builds Schloss Schwanstein: a ruined castle on three floors, with a room list that
        /// says what each room's containers hold.
        /// </summary>
        /// <remarks>
        /// The first zone with floors. The squad starts on the road below the gatehouse, searches
        /// the castle from the cellar to the throne room, and leaves by the east postern.
        /// </remarks>
        [MenuItem("ZombieGame/Scenes/Build Castle Mission")]
        public static void BuildCastle() =>
            BuildZone(
                ProjectScenes.MissionCastle,
                ZoneMaps.Castle,
                CastleMissionPath,
                "Schloss Schwanstein",
                "Search the castle from the cellar to the throne room, then leave by the east postern",
                suppliesWanted: 100,
                zombies: 72);

        /// <summary>
        /// Assembles one mission zone: a drawn map, the shared systems, and what makes it a run.
        /// </summary>
        private static void BuildZone(
            string scenePath,
            ZoneLayout layout,
            string missionPath,
            string missionName,
            string objective,
            int suppliesWanted,
            int zombies)
        {
            PlaceholderSpriteGenerator.GenerateAll();
            ZombieSkinLibrary.Rebuild();

            SceneBuilder.Build(scenePath, scene =>
            {
                // Loaded inside the callback on purpose. Opening a new scene unloads assets that
                // nothing in the project is holding on to, and an asset fetched before that call
                // comes back as a dead reference — which then saves into the scene as "none"
                // and leaves a mission with no objective in it.
                MissionDefinition mission =
                    RequireMission(missionPath, missionName, objective, suppliesWanted, zombies);

                ZoneSceneParts.CreateStandaloneBootstrap(scene);
                ZoneSceneParts.CreateGlobalLight(scene);

                ZoneMap map = ZoneSceneParts.PaintFloors(scene, layout);

                Transform? player = ZoneSceneParts.CreateActors(scene, map.PlayerStart);
                Camera camera = CameraRigBuilder.Create(scene, player);
                CameraRigBuilder.KeepInside(camera, map.Ground);
                ZoneSceneParts.WireAim(player, camera);

                // Scattered around the rooms the map marked, not evenly over the whole zone:
                // zombies spread by the square would end up standing inside the walls.
                // A zone with a place of its own for the director keeps the heat-spawns ring inside
                // it: the middle of a castle map is a roof, and a zombie walked in at the rim of
                // the default ring would be standing in a wall.
                Vector3 hordeAt = Vector3.zero;
                var hordeArea = new Vector2(10f, 8f);
                if (layout.HasHordeSpot)
                {
                    Vector2 spot = map.Floors[layout.EntryFloor]
                        .Centre(layout.HordeColumn, layout.HordeRow);
                    hordeAt = new Vector3(spot.x, spot.y, 0f);
                    hordeArea = new Vector2(layout.HordeAcross, layout.HordeDown);
                }

                ZombieDirector horde = ZoneSceneParts.CreateHorde(
                    scene,
                    player,
                    hordeAt,
                    hordeArea,
                    mission.ZombiesOnStart,
                    map.ZombieNests,
                    map.Bosses.Count > 0 ? layout.Boss : null);

                if (map.Bosses.Count > 0 && layout.Boss is string crowned)
                {
                    ZoneSceneParts.CreateBosses(scene, horde, crowned, map.Bosses);
                }

                // After the horde, because the companion needs to be able to see it, and it is
                // the only thing in the zone they are given a reference to.
                ZoneSceneParts.CreateCompanion(scene, player, horde, map.PlayerStart);

                ZoneHeat heat = ZoneSceneParts.CreateZoneHeat(scene, player);

                // The zone's temperament, from the mission rather than from the zone: the same
                // streets run cold on a first job and already stirred on a later one.
                heat.Profile(mission.StartingHeat, mission.NoiseFactor);
                EditorUtility.SetDirty(heat);
                ZoneSceneParts.CreateAudio(scene, player);
                ZoneSceneParts.CreateProjectileRunner(scene);
                ZoneSceneParts.CreateSwingFlash(scene);
                ZoneSceneParts.CreateHud(scene, camera, player);

                CreateLoot(scene, map, mission, layout);
                ZoneFurnishing.Dress(scene, map, layout);
                CreateStairs(scene, map, player, camera);
                ExtractionPoint extraction = CreateExtraction(scene, map.Extraction, player);
                CreateMissionRunner(scene, mission, extraction, heat, player);
                SceneBuilder.CreateObject(scene, "Mission End").AddComponent<MissionEndFlow>();
            });

            Debug.Log($"[Mission] built {scenePath}");
        }

        /// <summary>Puts a container on every spot the map marked.</summary>
        /// <remarks>
        /// Each one carries a trigger collider, which is how the character finds what is within
        /// reach: a physics overlap around whoever is holding the button, rather than a list that
        /// something has to keep up to date.
        /// </remarks>
        private static void CreateLoot(
            Scene scene, ZoneMap map, MissionDefinition mission, ZoneLayout layout)
        {
            // A container in a room draws from that room's table, dealt round the room's own
            // containers in the order the map lists them. One outside every room, and every
            // container of a zone with no rooms, draws from the mission as it always did.
            var tables = new Dictionary<string, LootTable?>();
            var dealt = new Dictionary<string, int>();

            Sprite? fallback = CainosArt.Chest() ?? AssetDatabase.LoadAssetAtPath<Sprite>(CrateSprite);
            if (fallback is null && !RuinsArt.IsInstalled)
            {
                Debug.LogWarning($"[Mission] no crate sprite at '{CrateSprite}'.");
            }

            for (int i = 0; i < map.Loot.Count; i++)
            {
                // What is in it comes from the mission, not from the map and not from this
                // builder: the same streets are worth running twice when the table changes.
                string? roomName = i < map.LootRooms.Count ? map.LootRooms[i] : null;
                ZoneRoom? room = roomName is null ? null : RoomNamed(layout, roomName);
                string? tableId = room?.LootTable;

                GameObject container = SceneBuilder.CreateObject(scene, $"Crate {i + 1}");
                container.transform.position = new Vector3(map.Loot[i].x, map.Loot[i].y, 0f);

                // A cupboard in a kitchen and a weapon rack in the armoury, chosen from where it
                // stands so that the zone is the same zone every time it is built.
                int column = Mathf.RoundToInt(map.Loot[i].x);
                int row = Mathf.RoundToInt(map.Loot[i].y);
                string? piece = RuinsArt.IsInstalled
                    ? RuinsArt.Variant(RuinsArt.LootFor(room?.Theme), column, row, 31)
                    : null;
                Sprite? drawing = piece is null ? fallback : RuinsArt.Named(piece) ?? fallback;

                // The art hangs off a child: furniture is pivoted at its foot, the way a thing
                // standing on a floor is, and the container itself has to stay on the cell the
                // map put it on for the reach check to mean anything.
                var art = new GameObject("Art", typeof(SpriteRenderer));
                art.transform.SetParent(container.transform, worldPositionStays: false);
                SpriteRenderer renderer = art.GetComponent<SpriteRenderer>();
                renderer.sprite = drawing;
                renderer.sortingOrder = SortingBands.ForGround(map.Loot[i].y);

                if (drawing is not null)
                {
                    float foot = drawing.pivot.y / drawing.pixelsPerUnit;
                    float middle = drawing.rect.height / drawing.pixelsPerUnit / 2f;
                    art.transform.localPosition = new Vector3(0f, foot - middle, 0f);
                }

                SpriteRenderer? marker = Outline(piece, art.transform, renderer);

                // On the art, not the container: furniture is pivoted at its foot, and where it
                // stands is what decides whether the player walks in front of it or behind it.
                // The ring is sorted first and the furniture on top of it, so the green shows
                // only where it sticks out past the piece.
                GroundSorting sorting = art.AddComponent<GroundSorting>();
                if (marker is not null)
                {
                    var serializedSorting = new SerializedObject(sorting);
                    serializedSorting.FindProperty("_renderer").objectReferenceValue = marker;
                    SerializedProperty layers = serializedSorting.FindProperty("_layers");
                    layers.arraySize = 1;
                    layers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                    serializedSorting.ApplyModifiedPropertiesWithoutUndo();
                }

                var reach = container.AddComponent<CircleCollider2D>();
                reach.isTrigger = true;
                reach.radius = 0.5f;

                LootContainer held = container.AddComponent<LootContainer>();
                if (marker is not null)
                {
                    var serializedMarker = new SerializedObject(held);
                    serializedMarker.FindProperty("_marker").objectReferenceValue = marker;
                    serializedMarker.ApplyModifiedPropertiesWithoutUndo();
                }

                ResourceAmount[] contents;
                int ammo = 0;
                if (tableId is not null)
                {
                    if (!tables.TryGetValue(tableId, out LootTable? table))
                    {
                        table = LootTables.Require(tableId);
                        tables[tableId] = table;
                    }

                    dealt.TryGetValue(roomName!, out int already);
                    dealt[roomName!] = already + 1;

                    LootRoll roll = table != null ? table.RollFor(already) : default;
                    contents = roll.Contents;
                    ammo = roll.Ammo;
                }
                else
                {
                    contents = mission.LootFor(i);
                    ammo = mission.AmmoFor(i);
                }

                var serializedHeld = new SerializedObject(held);
                serializedHeld.FindProperty("_ammo").intValue = ammo;
                SerializedProperty inside = serializedHeld.FindProperty("_contents");
                inside.arraySize = contents.Length;
                for (int line = 0; line < contents.Length; line++)
                {
                    SerializedProperty entry = inside.GetArrayElementAtIndex(line);
                    entry.FindPropertyRelative("_kind").enumValueIndex = (int)contents[line].Kind;
                    entry.FindPropertyRelative("_amount").intValue = contents[line].Amount;
                }

                serializedHeld.ApplyModifiedPropertiesWithoutUndo();
                // Named after what is in it, so a zone can be checked by reading the hierarchy
                // rather than by clicking twenty crates.
                string prefix = roomName is null ? string.Empty : $"{roomName}: ";
                container.name = contents.Length == 0
                    ? $"{prefix}Empty Crate {i + 1}"
                    : $"{prefix}{ResourceNames.Long(contents[0].Kind)} {i + 1}";
            }
        }

        /// <summary>
        /// Draws the light-green ring that says a piece of furniture is worth searching.
        /// </summary>
        /// <remarks>
        /// A sprite rather than a shader: the ring is cut beside its piece, two pixels of flat
        /// colour hugging the silhouette, so it is exactly the shape of the thing it is marking
        /// and costs the zone nothing at all to draw. It sits one order behind the furniture and
        /// two pixels lower, which is where the bigger sprite's foot lands once both are
        /// pivoted at the bottom.
        /// </remarks>
        private static SpriteRenderer? Outline(
            string? piece, Transform art, SpriteRenderer renderer)
        {
            Sprite? ring = piece is null ? null : RuinsArt.OutlineOf(piece);
            if (ring is null || renderer.sprite == null)
            {
                return null;
            }

            var marked = new GameObject("Worth searching", typeof(SpriteRenderer));
            marked.transform.SetParent(art, worldPositionStays: false);

            SpriteRenderer outline = marked.GetComponent<SpriteRenderer>();
            outline.sprite = ring;
            outline.sortingLayerID = renderer.sortingLayerID;
            outline.sortingOrder = renderer.sortingOrder;
            renderer.sortingOrder++;

            float grown = (ring.rect.height - renderer.sprite.rect.height) / ring.pixelsPerUnit;
            marked.transform.localPosition = new Vector3(0f, -grown * 0.5f, 0f);
            return outline;
        }

        private static ZoneRoom? RoomNamed(ZoneLayout layout, string name)
        {
            foreach (ZoneRoom room in layout.Rooms)
            {
                if (room.Name == name)
                {
                    return room;
                }
            }

            return null;
        }

        /// <summary>
        /// Puts a staircase on every cell of the map that is one, each knowing where it puts the
        /// squad down and what the camera is held inside once it is there.
        /// </summary>
        private static void CreateStairs(Scene scene, ZoneMap map, Transform? squad, Camera camera)
        {
            CameraFollow? follow = camera.GetComponent<CameraFollow>();
            for (int i = 0; i < map.Stairs.Count; i++)
            {
                StairSpot spot = map.Stairs[i];
                string direction = spot.TargetFloor > spot.Floor ? "up" : "down";
                GameObject stairs = SceneBuilder.CreateObject(
                    scene, $"Stairs {direction} {i + 1} ({map.Floors[spot.Floor].Name})");
                stairs.transform.position = new Vector3(spot.At.x, spot.At.y, 0f);

                StairPoint point = stairs.AddComponent<StairPoint>();
                var serialized = new SerializedObject(point);
                serialized.FindProperty("_squad").objectReferenceValue = squad;
                serialized.FindProperty("_landing").vector2Value = spot.Landing;
                serialized.FindProperty("_camera").objectReferenceValue = follow;
                serialized.FindProperty("_arrivalGround").rectValue = spot.TargetGround;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Marks the way out and tells it who it is waiting for.</summary>
        private static ExtractionPoint CreateExtraction(
            Scene scene, Vector2 at, Transform? squad)
        {
            GameObject point = SceneBuilder.CreateObject(scene, "Extraction");
            point.transform.position = new Vector3(at.x, at.y, 0f);

            // Painted on the ground, because a way out the player cannot find is a mission with
            // its last decision missing.
            var pad = new GameObject("Pad", typeof(SpriteRenderer));
            pad.transform.SetParent(point.transform, worldPositionStays: false);
            SpriteRenderer padRenderer = pad.GetComponent<SpriteRenderer>();
            padRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PadSprite);

            // Under the bodies but over the floor: it is floor paint, not a thing to walk round.
            padRenderer.sortingOrder = SortingBands.Markings;

            ExtractionPoint extraction = point.AddComponent<ExtractionPoint>();
            var serialized = new SerializedObject(extraction);
            serialized.FindProperty("_squad").objectReferenceValue = squad;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return extraction;
        }

        /// <summary>Puts the mission's bookkeeping in the scene.</summary>
        private static void CreateMissionRunner(
            Scene scene,
            MissionDefinition mission,
            ExtractionPoint extraction,
            ZoneHeat heat,
            Transform? squad)
        {
            GameObject runnerObject = SceneBuilder.CreateObject(scene, "Mission");
            MissionRunner runner = runnerObject.AddComponent<MissionRunner>();

            var serialized = new SerializedObject(runner);
            serialized.FindProperty("_mission").objectReferenceValue = mission;
            serialized.FindProperty("_extraction").objectReferenceValue = extraction;
            serialized.FindProperty("_heat").objectReferenceValue = heat;

            // The run ends when the squad does, so the thing that can be lost has to be the
            // thing the runner is watching.
            serialized.FindProperty("_squadTransform").objectReferenceValue = squad;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The pouch needs the run, and only this method has both. Medicine found in the zone
            // is carried loot, so using a dose has to come off what the run is taking home.
            PlayerMedkit? medkit = squad == null ? null : squad.GetComponent<PlayerMedkit>();
            if (medkit != null)
            {
                var serializedMedkit = new SerializedObject(medkit);
                serializedMedkit.FindProperty("_runner").objectReferenceValue = runner;
                serializedMedkit.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// Loads a mission, creating one if it is missing.
        /// </summary>
        /// <remarks>
        /// What this writes into a new asset is what the zone <i>is</i> — its name, its objective
        /// and how much it asks for — rather than how it feels to play. An asset that already
        /// exists is left alone entirely, so tuning a mission in the inspector survives the next
        /// time somebody rebuilds the scene.
        /// </remarks>
        private static MissionDefinition RequireMission(
            string assetPath, string displayName, string objective, int suppliesWanted, int zombies)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MissionDefinition>(assetPath);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath)!);
            MissionDefinition mission = ScriptableObject.CreateInstance<MissionDefinition>();

            var serialized = new SerializedObject(mission);
            serialized.FindProperty("_displayName").stringValue = displayName;
            serialized.FindProperty("_objectiveText").stringValue = objective;
            serialized.FindProperty("_suppliesWanted").intValue = suppliesWanted;
            serialized.FindProperty("_zombiesOnStart").intValue = zombies;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(mission, assetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mission] created {assetPath}.");
            return mission;
        }
    }
}
