#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ZombieGame.AI;
using ZombieGame.Base;
using ZombieGame.Characters;
using ZombieGame.Core.Config;
using ZombieGame.Core.Rendering;
using ZombieGame.Core.Roster;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Economy;
using ZombieGame.Editor.Art;
using ZombieGame.Editor.Content;
using ZombieGame.UI;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Builds the colony scene: a claimed plot and the means to build on it.
    /// </summary>
    /// <remarks>
    /// The first half of M2. What is here is the ground and free placement — pick a building,
    /// hold it over the plot, turn it, put it down. What is deliberately not here is everything
    /// that makes a building <i>do</i> something: no costs, no power, no jobs, nobody living in
    /// it. Those are the next steps, and a scene that pretended to have them would be harder to
    /// take apart than one that plainly does not.
    /// There is no MC walking about either. The base will want one once there is work to do in
    /// it; until then a character with nothing to do is a thing to maintain rather than a thing
    /// to use.
    /// The plot is sized to fit on one screen on purpose. PROJECT.md 4.1 calls a Tier-1 site a
    /// small plot, and a plot that fits is a plot that needs no camera panning — which is a
    /// whole feature this step does not have to grow.
    /// </remarks>
    public static class BaseSceneBuilder
    {
        /// <summary>
        /// How many cells across the paved plot in the middle of the site is.
        /// </summary>
        /// <remarks>
        /// Sized by its lots. Three lots of five cells with a cell of path between them and a
        /// cell of path at each end is 1 + 5 + 1 + 5 + 1 + 5 + 1 = 19, and the paths are what
        /// makes a base walkable: a plot packed edge to edge with buildings is a plot where the
        /// way to the barracks is through the farm.
        /// This is the paving and the lots on it, not the limit of what can be built: see
        /// <see cref="SiteWidth"/>.
        /// </remarks>
        private const int PlotWidth = 19;

        /// <summary>
        /// How many cells up the paved plot is: two rows of six-cell lots, with a path above,
        /// between and below them.
        /// </summary>
        private const int PlotHeight = 15;

        /// <summary>How many cells across one building lot is. PROJECT.md 4.2.6.</summary>
        private const int LotWidth = 5;

        /// <summary>How many cells up one building lot is.</summary>
        private const int LotHeight = 6;

        /// <summary>
        /// Where the building lots are, by their bottom-left cell.
        /// </summary>
        /// <remarks>
        /// Six of them in two rows of three, which is one more than the colony needs to run
        /// everything it can currently build — farm, barracks, factory, armory, generator and
        /// well. Not fewer on purpose: a tier-one site that cannot hold a working colony is a
        /// dead end rather than a decision, and there is no tier-two site to move to yet.
        /// The front row is nearest the road, which is also where the wave comes from, so the
        /// choice of what to put where is already a choice about what gets chewed on first.
        /// </remarks>
        private static readonly Vector2Int[] Lots =
        {
            new(1, 1), new(7, 1), new(13, 1),
            new(1, 8), new(7, 8), new(13, 8),
        };

        /// <summary>
        /// The world position of the plot's bottom-left corner.
        /// </summary>
        /// <remarks>
        /// Half a cell out, which lines the plot's cells up with the tilemap's. The grid below
        /// is shifted the same way so that a whole world coordinate is the middle of a tile, the
        /// convention the zones already keep.
        /// </remarks>
        private static readonly Vector2 PlotOrigin = new(-0.5f, -0.5f);

        /// <summary>How far the grass runs past the plot to each side, in cells.</summary>
        /// <remarks>
        /// Wide enough that the ground still reaches the sides of the window on an ultrawide
        /// monitor. The camera shows one tile per 64 screen pixels while the pixel-perfect zoom is
        /// one, which it is for every window under 1080 tall — so a 3840-wide window looks at 60
        /// cells, and ground painted any narrower ends partway across the screen with the camera's
        /// background colour beyond it. The HUD is anchored to the window rather than to the
        /// ground, so that gap is where its edge lines end up sitting.
        /// </remarks>
        private const int MarginX = 24;

        /// <summary>How far the grass runs past the plot above and below, in cells.</summary>
        /// <remarks>
        /// Smaller than <see cref="MarginX"/> because height is what the zoom is computed from:
        /// a window tall enough to need more than this has already stepped up to zoom two, which
        /// halves the cells on screen again.
        /// </remarks>
        private const int MarginY = 8;

        /// <summary>The leftmost cell inside the fence, in tilemap columns.</summary>
        private const int GroundLeft = -MarginX + 1;

        /// <summary>The bottom cell inside the fence, in tilemap rows.</summary>
        private const int GroundBottom = -MarginY + 1;

        /// <summary>
        /// How many cells across the buildable site is: everything inside the fence.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.6. The site used to be the paved plot and nothing else, which made
        /// the grass around it scenery — a player who wanted a tower out by the trees, or a
        /// fence across the gap the wave walks through, was told there was no ground there.
        /// There plainly was: they were looking at it. So the site is now the whole of the
        /// ground the fence encloses, and what cannot be built on is named instead of assumed:
        /// the road, and the lots, which are spoken for.
        /// That is what a base is supposed to be about. A site is a piece of country with
        /// something already on it, and using what is there — walling the gap between two
        /// houses, putting the tower where the road bends — is the decision the layer is for.
        /// The fence itself is left out: it is the edge of the world here, not ground.
        /// </remarks>
        private const int SiteWidth = PlotWidth + (MarginX * 2) - 2;

        /// <summary>How many cells up the buildable site is: everything inside the fence.</summary>
        private const int SiteHeight = PlotHeight + (MarginY * 2) - 2;

        /// <summary>The world position of the site's bottom-left corner.</summary>
        private static readonly Vector2 SiteOrigin =
            new(PlotOrigin.x + GroundLeft, PlotOrigin.y + GroundBottom);

        /// <summary>Where a tilemap cell sits on the site, which starts further out.</summary>
        private static Vector2Int SiteCell(int column, int row) =>
            new(column - GroundLeft, row - GroundBottom);

        /// <summary>Where the wheel's pieces are kept.</summary>
        private const string UiSprites = "Assets/_Project/Art/Sprites/UI";

        /// <summary>Where the marks drawn on the ground are kept.</summary>
        private const string FxSprites = "Assets/_Project/Art/Sprites/FX";

        /// <summary>Where the people are drawn.</summary>
        private const string CharacterSprites = "Assets/_Project/Art/Sprites/Characters";

        /// <summary>Where the colony's starting amounts come from.</summary>
        private const string BalanceConfigPath = "Assets/_Project/Data/BalanceConfig.asset";

        /// <summary>
        /// What the HUD's text is written in.
        /// </summary>
        /// <remarks>
        /// Near-black. PROJECT.md 4.2.5: everything read over the ground is black, because the
        /// plot is grass, paving and pale stone, and a colour that holds up over the grass
        /// disappears into the darker tiles. A label's glyphs are drawn white and multiplied by
        /// one vertex colour, so this is the whole appearance of the text.
        /// Not a flat zero: a hair of blue keeps it from reading as a hole in the picture, which
        /// pure black over pixel art does.
        /// </remarks>
        private static readonly Color HudInk = new(0.06f, 0.06f, 0.08f, 1f);

        /// <summary>
        /// What text sitting on one of the HUD's own dark plates is written in.
        /// </summary>
        /// <remarks>
        /// The rule is the surface, not the kind of text: a button's label is read over its
        /// plate, and black on a plate this dark is not read at all.
        /// </remarks>
        private static readonly Color PlateInk = new(0.78f, 0.79f, 0.75f, 1f);

        /// <summary>
        /// The size the HUD's body text is set at.
        /// </summary>
        /// <remarks>
        /// Twice a seven-pixel body, so a pixel of the face lands on a whole number of screen
        /// pixels. A size that is not a whole multiple gives some columns of a letter one pixel
        /// and others two, which on a five-pixel-wide glyph is the difference between an E and
        /// an F.
        /// </remarks>
        private const int BodyText = 14;

        /// <summary>
        /// How wide one character of <see cref="BodyText"/> is taken to be.
        /// </summary>
        /// <remarks>
        /// The widest character, not the average: the face is proportional, so a rect measured
        /// as length times this is roomy for most lines and too small for none. A rect that
        /// fits the average line clips the one line that matters.
        /// </remarks>
        private const float BodyAdvance = 12f;

        /// <summary>Baseline to baseline for <see cref="BodyText"/>, from the font's line spacing.</summary>
        private const float BodyLine = 20f;

        /// <summary>
        /// Where the orders card's top-left corner sits, measured in from the screen's.
        /// </summary>
        /// <remarks>
        /// Top left, under the four store lines, which is the same corner a zone puts it in
        /// under the minimap. The base has no map to sit under, so the stores take that job.
        /// </remarks>
        private static readonly Vector2 TaskCardCorner = new(40f, 120f);

        /// <summary>
        /// How wide the orders card is.
        /// </summary>
        /// <remarks>
        /// Under a third of the window, which is as much of it as a list of four has any claim
        /// to: the plot is what the player is looking at. The longest order runs to about twenty
        /// characters, and the face is proportional — nearer seven pixels to the character than
        /// the twelve a worst-case monospaced rect is measured from — so twenty characters, a
        /// tick box and a count fit inside this with room to spare.
        /// </remarks>
        private const float TaskCardWidth = 300f;

        /// <summary>
        /// The corner of the plot the road runs onto, which is paved as road rather than as
        /// plot and is not built on.
        /// </summary>
        private static readonly Vector2Int[] ForecourtCells =
        {
            new(0, 0), new(1, 0), new(2, 0),
            new(0, 1), new(0, 2),
        };

        /// <summary>
        /// Every cell of the site nothing may be built on: the road, and only the road.
        /// </summary>
        /// <remarks>
        /// Worked out from the same two rules the ground is painted from rather than listed by
        /// hand, so the tarmac the player can see and the ground the placer refuses are the
        /// same cells by construction. A hand-written list would be two descriptions of one
        /// thing, and the day they disagreed the player would be told there was a road where
        /// the grass is.
        /// The road is barred because it is where the night walks in. Everything else inside
        /// the fence is the player's: that is the whole of this rule, and it is meant to be
        /// explainable in one line to somebody holding a fence.
        /// </remarks>
        private static Vector2Int[] BarredGround()
        {
            var barred = new List<Vector2Int>();

            for (int row = GroundBottom; row < GroundBottom + SiteHeight; row++)
            {
                for (int column = GroundLeft; column < GroundLeft + SiteWidth; column++)
                {
                    if (OnStreet(column, row) || OnForecourt(column, row))
                    {
                        barred.Add(SiteCell(column, row));
                    }
                }
            }

            return barred.ToArray();
        }

        /// <summary>Builds the colony scene.</summary>
        [MenuItem("ZombieGame/Scenes/Build Base Scene")]
        public static void Build()
        {
            SceneBuilder.Build(ProjectScenes.Base, scene =>
            {
                PlaceholderSpriteGenerator.GenerateAll();
                BuildingCatalogueBuilder.EnsureAll();

                Camera camera = CameraRigBuilder.Create(scene);

                // On the middle of the plot to start with. The walker takes it over below, once
                // there is somebody for it to follow.
                camera.transform.position = new Vector3(
                    PlotOrigin.x + (PlotWidth * 0.5f),
                    PlotOrigin.y + (PlotHeight * 0.5f),
                    camera.transform.position.z);

                ZoneSceneParts.CreateStandaloneBootstrap(scene);

                // Gathered afresh: the builder runs more than once in an editor session.
                ColonyParts.Clear();

                PaintGround(scene);
                (BuildPlacer placer, BuildSiteView site, Transform built) =
                    CreatePlacement(scene, camera);
                (Canvas canvas, RectTransform dayHud, ColonyStockpile stores) =
                    CreateStoresHud(scene, camera, placer);
                (ColonyRuntime colony, ColonyPresenter presenter,
                        MonoBehaviour[] dayHands, RaidLauncher launcher) =
                    CreateColony(scene, camera, canvas, dayHud, placer, site, built);
                CreateBuildModeFocus(scene, placer);
                (Transform? mc, MonoBehaviour[] weapons) = CreateWalker(scene);
                WatchTheWalker(camera, mc);
                SurvivorBody[] folk = CreateSurvivors(scene, colony, site, built);
                ZoneSceneParts.WireAim(mc, camera);
                CreateNight(
                    scene, colony, placer, presenter, mc, weapons, folk,
                    canvas, dayHud, dayHands, launcher, stores, site, built);
            });

            Debug.Log($"[Scenes] built {ProjectScenes.Base}");
        }

        /// <summary>
        /// Builds the switch that clears the colony's readouts off the screen while the hammer
        /// is down.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.2.5. Called once everything that fills <see cref="ColonyParts"/> has
        /// been built; a warning rather than silence when the list is empty, because an empty
        /// list is a build mode that looks exactly like no build mode at all.
        /// </remarks>
        private static void CreateBuildModeFocus(Scene scene, BuildPlacer placer)
        {
            if (ColonyParts.Count == 0)
            {
                Debug.LogWarning("[Base] nothing to clear in build mode; the HUD will not change.");
                return;
            }

            GameObject focusObject = SceneBuilder.CreateObject(scene, "Build Mode Focus");
            BuildModeFocus focus = focusObject.AddComponent<BuildModeFocus>();

            var serialized = new SerializedObject(focus);
            serialized.FindProperty("_placer").objectReferenceValue = placer;

            SerializedProperty parts = serialized.FindProperty("_colonyParts");
            parts.arraySize = ColonyParts.Count;
            for (int i = 0; i < ColonyParts.Count; i++)
            {
                parts.GetArrayElementAtIndex(i).objectReferenceValue = ColonyParts[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Puts the camera on the MC, inside the fence.
        /// </summary>
        /// <remarks>
        /// The base used to be a parked camera on a plot that filled the window, which made the
        /// whole colony look like a board rather than a place: everything there was, was on
        /// screen, and walking changed nothing. The camera follows now, and the ground reaches
        /// well past what fits on screen, so the plot is somewhere inside a site rather than the
        /// site itself.
        /// Held inside <see cref="GroundBounds"/>, which is the painted ground exactly: without
        /// that the first walk to the fence puts the camera's clear colour on screen.
        /// A slacker follow than a zone's — the base is not a fight, and a camera that answers
        /// every step is restless to build on.
        /// </remarks>
        private static void WatchTheWalker(Camera camera, Transform? mc)
        {
            // The rig already carries one, parked with nothing to watch. A second would be
            // refused outright: the component allows only one per object.
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow>();
            }

            var serialized = new SerializedObject(follow);
            serialized.FindProperty("_target").objectReferenceValue = mc;
            serialized.FindProperty("_sharpness").floatValue = 5f;
            serialized.FindProperty("_deadzoneRadius").floatValue = 1.5f;
            serialized.FindProperty("_bounded").boolValue = true;
            serialized.FindProperty("_ground").rectValue = GroundBounds;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (mc is not null)
            {
                follow.SnapToTarget();
            }
        }

        /// <summary>Lays the plot down as tiles, with grass running off round it.</summary>
        private static void PaintGround(Scene scene)
        {
            Tile[] grass = TownArt.Grass();
            Tile[] pavement = TownArt.Pavement();
            Tile[] road = TownArt.Road();

            if (grass.Length == 0 || pavement.Length == 0)
            {
                Debug.LogWarning("[Base] no town tiles; the plot stays bare.");
                return;
            }

            GameObject gridObject = SceneBuilder.CreateObject(scene, "Grid");
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            // The same half-cell shift the zones use, so a whole world coordinate is the middle
            // of a tile — and so the plot's cells and the tilemap's are the same cells.
            gridObject.transform.position = new Vector3(-0.5f, -0.5f, 0f);

            Tilemap floor = ZoneSceneParts.CreateTilemapLayer(
                gridObject.transform, "Tilemap_Floor", SortingBands.Floor);
            Tilemap markings = ZoneSceneParts.CreateTilemapLayer(
                gridObject.transform, "Tilemap_Markings", SortingBands.Markings);
            Tilemap walls = ZoneSceneParts.CreateTilemapLayer(
                gridObject.transform, "Tilemap_Walls", SortingBands.Walls);
            Tilemap scrubMap = ZoneSceneParts.CreateTilemapLayer(
                gridObject.transform, "Tilemap_Scrub", SortingBands.Scrub);

            Tile[] scrub = TownArt.Scrub();
            Tile[] fence = TownArt.Fence();
            Tile[] wrecks = TownArt.Wrecks();
            Tile? line = TownArt.CentreLine(across: true);

            for (int row = -MarginY; row < PlotHeight + MarginY; row++)
            {
                for (int column = -MarginX; column < PlotWidth + MarginX; column++)
                {
                    var cell = new Vector3Int(column, row, 0);
                    bool onPlot = (uint)column < (uint)PlotWidth && (uint)row < (uint)PlotHeight;
                    bool onStreet = OnStreet(column, row);

                    Tile[] set = onPlot
                        ? OnForecourt(column, row) && road.Length > 0 ? road : pavement
                        : onStreet && road.Length > 0 ? road : grass;

                    floor.SetTile(cell, Pick(set, column, row));

                    if (line is not null && row == StreetMiddle)
                    {
                        markings.SetTile(cell, line);
                    }

                    if (OnTheEdge(column, row) && fence.Length > 0)
                    {
                        walls.SetTile(cell, Pick(fence, column, row));
                        continue;
                    }

                    if (Barricaded(column, row) && wrecks.Length > 0)
                    {
                        walls.SetTile(cell, Pick(wrecks, column, row));
                        continue;
                    }

                    if (scrub.Length > 0 && Overgrown(column, row))
                    {
                        scrubMap.SetTile(cell, Pick(scrub, column, row));
                    }
                }
            }

            // After the tiles, never before: a collider added to an empty tilemap outside a
            // running editor loop keeps the zero shapes it found there. See AddWallCollision.
            ZoneSceneParts.AddWallCollision(walls.gameObject);
        }

        /// <summary>The ground, in world units, from the plot and the grass around it.</summary>
        /// <remarks>
        /// What the camera is held inside. Worked out from the same two margins the ground is
        /// painted from, so the view can never reach past the last tile and show the clear
        /// colour.
        /// </remarks>
        private static Rect GroundBounds =>
            new(
                PlotOrigin.x - MarginX,
                PlotOrigin.y - MarginY,
                PlotWidth + (MarginX * 2),
                PlotHeight + (MarginY * 2));

        /// <summary>The row the road's centre line is painted along.</summary>
        private const int StreetMiddle = -4;

        /// <summary>How many rows of road there are, centred on <see cref="StreetMiddle"/>.</summary>
        private const int StreetHalf = 1;

        /// <summary>The street along the front of the plot, which is where the night comes from.</summary>
        private static bool OnStreet(int column, int row) =>
            Mathf.Abs(row - StreetMiddle) <= StreetHalf || OnDriveway(column, row);

        /// <summary>
        /// The way in: the road from the street up to the forecourt.
        /// </summary>
        /// <remarks>
        /// As wide as the mouth the wave actually walks in through, which is the lane plus the
        /// two cells either side it is scattered over — see <c>BalanceConfig.LaneSpread</c>.
        /// Narrower than that and the night starts with bodies standing on buildable grass
        /// beside the drive, which since the whole site became buildable could mean standing
        /// inside somebody's fence.
        /// </remarks>
        private static bool OnDriveway(int column, int row) =>
            column >= -1 && column <= 3 && row > StreetMiddle + StreetHalf && row < 0;

        /// <summary>The outermost ring of the ground, which is fenced.</summary>
        private static bool OnTheEdge(int column, int row) =>
            column == -MarginX
            || column == PlotWidth + MarginX - 1
            || row == -MarginY
            || row == PlotHeight + MarginY - 1;

        /// <summary>
        /// Where the street meets the fence, which is blocked with wrecks rather than fenced.
        /// </summary>
        /// <remarks>
        /// A fence alone across a road reads as a mistake. Burnt-out cars pulled across it in
        /// front of the fence read as something the colony did, and answer the question the
        /// fence raises: why the street does not simply carry on to the next town.
        /// </remarks>
        private static bool Barricaded(int column, int row) =>
            Mathf.Abs(row - StreetMiddle) <= StreetHalf
            && (column == -MarginX + 1 || column == PlotWidth + MarginX - 2);

        /// <summary>
        /// Where bushes and trees have taken the grass back.
        /// </summary>
        /// <remarks>
        /// Everything outside the plot except a cell's clearance around it, the street and the
        /// way in. Scattered by a hash of the cell rather than at random, so the same ground
        /// comes out of every rebuild and a screenshot can be compared with the one before it.
        /// </remarks>
        private static bool Overgrown(int column, int row)
        {
            bool nearPlot = column >= -1 && column <= PlotWidth
                            && row >= -1 && row <= PlotHeight;
            if (nearPlot || OnStreet(column, row))
            {
                return false;
            }

            // One cell in six, which from inside the plot reads as a wood thinning out towards
            // the fence rather than as a lawn with shrubs parked on it.
            return Scatter(column, row) % 6 == 0;
        }

        /// <summary>A stable number per cell, for anything that has to look scattered.</summary>
        private static int Scatter(int column, int row)
        {
            unchecked
            {
                int hash = (column * 73856093) ^ (row * 19349663);
                return Mathf.Abs(hash);
            }
        }

        /// <summary>Puts the plot, the ghost and the placer into the scene and ties them up.</summary>
        private static (BuildPlacer Placer, BuildSiteView Site, Transform Built) CreatePlacement(
            Scene scene, Camera camera)
        {
            GameObject siteObject = SceneBuilder.CreateObject(scene, "Build Site");
            BuildSiteView site = siteObject.AddComponent<BuildSiteView>();

            var serializedSite = new SerializedObject(site);
            // The whole of the ground inside the fence, not the paving in the middle of it.
            serializedSite.FindProperty("_origin").vector2Value = SiteOrigin;
            serializedSite.FindProperty("_width").intValue = SiteWidth;
            serializedSite.FindProperty("_height").intValue = SiteHeight;

            Vector2Int[] barred = BarredGround();
            SerializedProperty blocked = serializedSite.FindProperty("_blocked");
            blocked.arraySize = barred.Length;
            for (int i = 0; i < barred.Length; i++)
            {
                blocked.GetArrayElementAtIndex(i).vector2IntValue = barred[i];
            }

            serializedSite.FindProperty("_lotWidth").intValue = LotWidth;
            serializedSite.FindProperty("_lotHeight").intValue = LotHeight;

            // The lots are written down where they are paved, in tilemap cells, and moved onto
            // the site here. Keeping them in the coordinates of the picture is what makes them
            // checkable against it: lot one starts one cell in from the corner of the paving.
            SerializedProperty lots = serializedSite.FindProperty("_lots");
            lots.arraySize = Lots.Length;
            for (int i = 0; i < Lots.Length; i++)
            {
                lots.GetArrayElementAtIndex(i).vector2IntValue =
                    SiteCell(Lots[i].x, Lots[i].y);
            }

            serializedSite.ApplyModifiedPropertiesWithoutUndo();

            // What the wave cannot walk through. Every other wall map in the game is baked off
            // a tilemap when a zone loads; this one is laid out from the buildings themselves,
            // because the plot is the one place where a wall can go up while somebody is
            // looking at it. Without it the horde walked straight through the barracks.
            GameObject wallObject = SceneBuilder.CreateObject(scene, "Site Walls");
            SiteWalls walls = wallObject.AddComponent<SiteWalls>();

            var serializedWalls = new SerializedObject(walls);
            serializedWalls.FindProperty("_siteView").objectReferenceValue = site;
            serializedWalls.ApplyModifiedPropertiesWithoutUndo();

            GameObject ghostObject = SceneBuilder.CreateObject(scene, "Build Ghost");
            SpriteRenderer ghostRenderer = ghostObject.AddComponent<SpriteRenderer>();
            ghostRenderer.enabled = false;
            BuildGhost ghost = ghostObject.AddComponent<BuildGhost>();

            var serializedGhost = new SerializedObject(ghost);
            serializedGhost.FindProperty("_renderer").objectReferenceValue = ghostRenderer;
            serializedGhost.ApplyModifiedPropertiesWithoutUndo();

            // Everything put up goes under here, so the scene stays readable after an hour of
            // building rather than becoming a hundred loose objects at the root.
            GameObject built = SceneBuilder.CreateObject(scene, "Buildings");

            GameObject placerObject = SceneBuilder.CreateObject(scene, "Build Placer");
            BuildPlacer placer = placerObject.AddComponent<BuildPlacer>();

            // The green pluses and outlines that say where a building may go. Built here, beside
            // the ghost, because it answers the same question the ghost does — where would this
            // stand — and the player sees both at the same moment.
            GameObject lotsObject = SceneBuilder.CreateObject(scene, "Build Lots");
            BuildLotOverlay overlay = lotsObject.AddComponent<BuildLotOverlay>();

            var serializedOverlay = new SerializedObject(overlay);
            serializedOverlay.FindProperty("_siteView").objectReferenceValue = site;
            serializedOverlay.FindProperty("_placer").objectReferenceValue = placer;
            serializedOverlay.FindProperty("_plus").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>($"{FxSprites}/lot_plus.png");
            serializedOverlay.FindProperty("_edge").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>($"{FxSprites}/lot_edge.png");

            serializedOverlay.ApplyModifiedPropertiesWithoutUndo();

            var serializedPlacer = new SerializedObject(placer);
            serializedPlacer.FindProperty("_camera").objectReferenceValue = camera;
            serializedPlacer.FindProperty("_siteView").objectReferenceValue = site;
            serializedPlacer.FindProperty("_ghost").objectReferenceValue = ghost;
            serializedPlacer.FindProperty("_builtParent").objectReferenceValue = built.transform;

            SerializedProperty catalogue = serializedPlacer.FindProperty("_catalogue");
            catalogue.arraySize = BuildingCatalogueBuilder.Names.Length;
            for (int i = 0; i < BuildingCatalogueBuilder.Names.Length; i++)
            {
                var building = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(
                    BuildingCatalogueBuilder.PathOf(BuildingCatalogueBuilder.Names[i]));

                if (building == null)
                {
                    Debug.LogWarning(
                        $"[Base] '{BuildingCatalogueBuilder.Names[i]}' is missing from the "
                        + "catalogue; it cannot be built.");
                }

                catalogue.GetArrayElementAtIndex(i).objectReferenceValue = building;
            }

            serializedPlacer.ApplyModifiedPropertiesWithoutUndo();
            return (placer, site, built.transform);
        }

        /// <summary>
        /// The stores in one corner and a line saying what is in hand in the other.
        /// </summary>
        /// <remarks>
        /// Both are needed before a price is a decision rather than a refusal: the numbers say
        /// what the colony has, and the line says which of the four reasons a spot is red.
        /// </remarks>
        /// <summary>
        /// A full-screen layer under the canvas holding everything that is only for daytime.
        /// </summary>
        /// <remarks>
        /// One object so that the night can put the whole colony away with a single switch, and
        /// so that a widget added to the base HUD later lands on the right side of that switch
        /// without anybody remembering to add it to a list. The one thing kept out of it is the
        /// day line, which is also the night line.
        /// </remarks>
        private static RectTransform CreateDayLayer(Transform canvas)
        {
            var layerObject = new GameObject("Day HUD", typeof(RectTransform));
            layerObject.transform.SetParent(canvas, worldPositionStays: false);

            var rect = (RectTransform)layerObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static (Canvas Canvas, RectTransform DayHud, ColonyStockpile Stores) CreateStoresHud(
            Scene scene, Camera camera, BuildPlacer placer)
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            GameObject storesObject = SceneBuilder.CreateObject(scene, "Colony Stockpile");
            ColonyStockpile stores = storesObject.AddComponent<ColonyStockpile>();

            var serializedStores = new SerializedObject(stores);
            serializedStores.FindProperty("_balance").objectReferenceValue = balance;
            serializedStores.ApplyModifiedPropertiesWithoutUndo();

            // What the readout will say the moment the scene starts. Written into the saved
            // scene as well, so the HUD can be laid out by looking at it rather than by
            // entering play mode and squinting at four lines that were blank a second ago.
            string[] opening = balance == null
                ? new[] { "SALVAGE", "FOOD", "WATER", "FUEL", "MEDICINE", "ROUNDS" }
                : new[]
                {
                    $"SALVAGE  {balance.StartingMaterials}",
                    $"FOOD  {balance.StartingFood}",
                    $"WATER  {balance.StartingWater}",
                    $"FUEL  {balance.StartingFuel}",
                    $"MEDICINE  {balance.StartingMedicine}",
                    $"ROUNDS  {balance.StartingRounds}",
                };

            Canvas canvas = UiSceneParts.CreateCanvas(scene, camera);
            UiSceneParts.CreateEventSystem(scene);

            // Everything the colony reads by day hangs off this, and nothing else does.
            RectTransform dayHud = CreateDayLayer(canvas.transform);

            // One per store, in the order of the stores. The readout showed four of them for a
            // long time, which is how medicine came to be written into the fuel line.
            var lines = new Text[Stockpile.Kinds];
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = UiSceneParts.CreateLabel(
                    dayHud,
                    $"Store {i}",
                    opening[i],
                    // Far enough in that the first letter clears the edge of the screen: the
                    // label is anchored at its middle and reaches half its width to the left.
                    // Spaced by the font's own line height, so the four read as one block.
                    anchoredPosition: new Vector2(-340f, 238f - (i * BodyLine)),
                    size: new Vector2(200f, BodyLine),
                    fontSize: BodyText,
                    colour: HudInk,
                    alignment: TextAnchor.MiddleLeft);

                ColonyParts.Add(lines[i].gameObject);
            }

            GameObject storesPresenterObject =
                SceneBuilder.CreateObject(scene, "Stockpile Presenter");
            StockpilePresenter storesPresenter =
                storesPresenterObject.AddComponent<StockpilePresenter>();

            var serializedPresenter = new SerializedObject(storesPresenter);
            SerializedProperty storeLines = serializedPresenter.FindProperty("_lines");
            storeLines.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                storeLines.GetArrayElementAtIndex(i).objectReferenceValue = lines[i];
            }

            serializedPresenter.ApplyModifiedPropertiesWithoutUndo();

            // The hammer and the shelf it opens. Built into the day layer, so the night takes
            // it away with the rest of the colony's furniture.
            BuildBarParts.Create(dayHud, placer);

            // The other half of the shelf: what needs a lot, reached by pressing the plus on
            // one. Also in the day layer, so the night takes it away with the bar.
            LotShelfParts.Create(dayHud, placer);

            Text hint = UiSceneParts.CreateLabel(
                dayHud,
                "Build Hint",
                // Blank in the saved scene as well, or the yard shows a line of keys for
                // the frame before the presenter gets its first Update. The box is still as
                // wide as the longest line the presenter can write into it.
                string.Empty,
                // The lowest of the three bottom rows, under the build shelf. Sixty-two
                // characters wide at twelve pixels, so it still gets a row to itself. Twenty-two
                // pixels of clearance under it: the frame ends at 270 and the row is 20 tall.
                anchoredPosition: new Vector2(0f, -248f),
                size: new Vector2(62f * BodyAdvance, BodyLine),
                fontSize: BodyText,
                colour: HudInk);

            GameObject hintPresenterObject = SceneBuilder.CreateObject(scene, "Build Hint Presenter");
            BuildHintPresenter hintPresenter =
                hintPresenterObject.AddComponent<BuildHintPresenter>();

            var serializedHint = new SerializedObject(hintPresenter);
            serializedHint.FindProperty("_placer").objectReferenceValue = placer;
            serializedHint.FindProperty("_line").objectReferenceValue = hint;
            serializedHint.ApplyModifiedPropertiesWithoutUndo();

            _hintPresenter = hintPresenter;
            return (canvas, dayHud, stores);
        }

        /// <summary>
        /// Held on to so that the colony step can finish wiring the hint line, which needs the
        /// building actions that do not exist until then.
        /// </summary>
        private static BuildHintPresenter? _hintPresenter;

        /// <summary>
        /// The colony's own readouts, collected as they are built so that build mode can take
        /// them off the screen (PROJECT.md 4.2.5).
        /// </summary>
        /// <remarks>
        /// Gathered here rather than looked up by name afterwards: the builder is the one thing
        /// that knows which of the day HUD's children are the colony's and which are the
        /// hammer's, and a list built from the objects themselves cannot go stale when one of
        /// them is renamed.
        /// </remarks>
        private static readonly List<GameObject> ColonyParts = new();

        /// <summary>
        /// The people, the day, and the two ways of telling them what to do.
        /// </summary>
        /// <remarks>
        /// Days here do not pass on their own — the clock only moves when the player says the
        /// day is over. That is what makes the base turn-shaped against the zones' real time,
        /// and it means there has to be a button for it or the colony never eats.
        /// </remarks>
        private static (ColonyRuntime Colony, ColonyPresenter Presenter,
            MonoBehaviour[] DayHands, RaidLauncher Launcher) CreateColony(
            Scene scene,
            Camera camera,
            Canvas canvas,
            RectTransform dayHud,
            BuildPlacer placer,
            BuildSiteView site,
            Transform built)
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            GameObject colonyObject = SceneBuilder.CreateObject(scene, "Colony");
            ColonyRuntime colony = colonyObject.AddComponent<ColonyRuntime>();

            var serializedColony = new SerializedObject(colony);
            serializedColony.FindProperty("_siteView").objectReferenceValue = site;
            serializedColony.FindProperty("_balance").objectReferenceValue = balance;

            // So that a colony coming home from a raid can look its buildings up and raise them
            // the same way a click does.
            serializedColony.FindProperty("_placer").objectReferenceValue = placer;
            serializedColony.ApplyModifiedPropertiesWithoutUndo();

            GameObject actionsObject = SceneBuilder.CreateObject(scene, "Building Actions");
            BuildingActions actions = actionsObject.AddComponent<BuildingActions>();

            var serializedActions = new SerializedObject(actions);
            serializedActions.FindProperty("_camera").objectReferenceValue = camera;
            serializedActions.FindProperty("_siteView").objectReferenceValue = site;
            serializedActions.FindProperty("_colony").objectReferenceValue = colony;
            serializedActions.FindProperty("_placer").objectReferenceValue = placer;
            serializedActions.FindProperty("_balance").objectReferenceValue = balance;
            serializedActions.FindProperty("_built").objectReferenceValue = built;
            serializedActions.ApplyModifiedPropertiesWithoutUndo();

            if (_hintPresenter != null)
            {
                var serializedHint = new SerializedObject(_hintPresenter);
                serializedHint.FindProperty("_actions").objectReferenceValue = actions;
                serializedHint.FindProperty("_siteView").objectReferenceValue = site;
                serializedHint.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject assignerObject = SceneBuilder.CreateObject(scene, "Job Assigner");
            JobAssigner assigner = assignerObject.AddComponent<JobAssigner>();

            var serializedAssigner = new SerializedObject(assigner);
            serializedAssigner.FindProperty("_camera").objectReferenceValue = camera;
            serializedAssigner.FindProperty("_siteView").objectReferenceValue = site;
            serializedAssigner.FindProperty("_colony").objectReferenceValue = colony;
            serializedAssigner.FindProperty("_placer").objectReferenceValue = placer;
            serializedAssigner.ApplyModifiedPropertiesWithoutUndo();

            Text roster = UiSceneParts.CreateLabel(
                dayHud,
                "Colony Roster",
                "COLONY",
                // Set against the right edge rather than from a left margin, so a long line —
                // a full name beside a building and its level — grows inwards across the plot
                // instead of off the side of the frame. The longest it can reach is about forty
                // characters, which is why the box is as wide as it is.
                anchoredPosition: new Vector2(229f, 150f),
                size: new Vector2(470f, 200f),
                fontSize: BodyText,
                colour: HudInk,
                alignment: TextAnchor.UpperRight);

            Text day = UiSceneParts.CreateLabel(
                dayHud,
                "Colony Day",
                // Blank until there is a day to report, for the same reason as the hint.
                string.Empty,
                // Written from the left edge rather than out from the middle. A day with all
                // three of its troubles to report runs to about seventy characters — the longest
                // line the HUD can produce — so it gets its own row above the hint, clear of the
                // buttons rather than squeezed in beside them.
                anchoredPosition: new Vector2(-29f, -222f),
                size: new Vector2(870f, BodyLine),
                fontSize: BodyText,
                colour: HudInk,
                alignment: TextAnchor.MiddleLeft);

            Button endDay = UiSceneParts.CreateButton(
                dayHud,
                "End Day Button",
                "END DAY",
                // Pinned by its right edge, a margin in from the side of the frame.
                anchoredPosition: new Vector2(464f, -184f),
                size: new Vector2(180f, 40f),
                background: new Color(0.17f, 0.19f, 0.19f, 1f),
                labelColour: PlateInk,
                pivot: new Vector2(1f, 0.5f));

            GameObject presenterObject = SceneBuilder.CreateObject(scene, "Colony Presenter");
            ColonyPresenter presenter = presenterObject.AddComponent<ColonyPresenter>();

            var serializedPresenter = new SerializedObject(presenter);
            serializedPresenter.FindProperty("_colony").objectReferenceValue = colony;
            serializedPresenter.FindProperty("_assigner").objectReferenceValue = assigner;
            serializedPresenter.FindProperty("_siteView").objectReferenceValue = site;
            serializedPresenter.FindProperty("_roster").objectReferenceValue = roster;
            serializedPresenter.FindProperty("_day").objectReferenceValue = day;
            serializedPresenter.FindProperty("_endDay").objectReferenceValue = endDay;
            serializedPresenter.ApplyModifiedPropertiesWithoutUndo();

            // All three are about running the colony, so all three go while the hammer is down.
            ColonyParts.Add(roster.gameObject);
            ColonyParts.Add(day.gameObject);
            ColonyParts.Add(endDay.gameObject);

            CreateBuildingWheel(scene, camera, canvas, dayHud, site, actions);
            RaidLauncher launcher = CreateOrders(scene, dayHud, colony, site, balance);
            // The two things a click means by day. Switched off for a night, so that the one
            // mouse button is a swing and not a job order given to somebody who is dead.
            return (colony, presenter, new MonoBehaviour[] { assigner, actions }, launcher);
        }

        /// <summary>
        /// The character the player steers, standing on the plot.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.6. The same wiring a zone's MC gets minus the belt: there is nothing on
        /// the plot to shoot, the mouse button is already building, and a weapon that can only
        /// ever hit your own farm is worse than none.
        /// They start on the forecourt — the road in, the one patch of the plot nothing can be
        /// built on — so that a colony whose every cell is spoken for still has somebody at the
        /// gate rather than inside a barracks.
        /// The camera follows them — see <see cref="WatchTheWalker"/>. It has to: the site is
        /// the whole field now and no window shows all of it, so walking out to the trees is
        /// how the player gets to the ground they are going to build on.
        /// </remarks>
        private static (Transform? Mc, MonoBehaviour[] Weapons) CreateWalker(Scene scene)
        {
            CharacterRosterBuilder.EnsureAll();

            var who = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.DrifterPath);
            if (who == null)
            {
                Debug.LogWarning("[Base] no drifter on the roster; nobody walks the plot.");
            }

            Transform? walker = ZoneSceneParts.AddActor(
                scene,
                "MC",
                $"{CharacterSprites}/drifter_front_walk_0.png",
                new Vector3(PlotOrigin.x + 1.5f, PlotOrigin.y + 0.5f, 0f));

            if (walker is null)
            {
                return (null, System.Array.Empty<MonoBehaviour>());
            }

            ZoneSceneParts.Walker body = ZoneSceneParts.MakeWalkable(walker.gameObject, who);
            if (body.Input == null)
            {
                return (walker, System.Array.Empty<MonoBehaviour>());
            }

            // The belt is wired now and carried only at night (PROJECT.md 4.6): by day the
            // weapons are switched off, so the one mouse button stays the building button.
            MonoBehaviour[] weapons =
                ZoneSceneParts.MakeArmed(walker.gameObject, body.Input, body.Stamina);
            foreach (MonoBehaviour weapon in weapons)
            {
                weapon.enabled = false;
            }

            return (walker, weapons);
        }

        /// <summary>
        /// The night: the road they come up, the horde that walks it, and what holds the plot.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.6 and 6. The lane starts below the forecourt, which is the one patch of
        /// the plot nothing can be built on and already drawn as road — so they come in where
        /// the road comes in, and what the player builds across it is their own business.
        /// The horde puts nobody down at the start: a colony scene opened in the editor is a
        /// quiet afternoon, and the wave arrives only when somebody calls it a day.
        /// </remarks>
        private static void CreateNight(
            Scene scene,
            ColonyRuntime colony,
            BuildPlacer placer,
            ColonyPresenter presenter,
            Transform? mc,
            MonoBehaviour[] weapons,
            SurvivorBody[] folk,
            Canvas canvas,
            RectTransform dayHud,
            MonoBehaviour[] dayHands,
            RaidLauncher launcher,
            ColonyStockpile stores,
            BuildSiteView site,
            Transform built)
        {
            var lane = new Vector2(PlotOrigin.x + 1.5f, PlotOrigin.y - 2.5f);

            ZombieDirector director = ZoneSceneParts.CreateHorde(
                scene,
                mc,
                new Vector3(lane.x, lane.y, 0f),
                area: new Vector2(2f, 1f),
                onStart: 0);

            // What the player needs while holding the plot and at no other time. Switched on
            // with the weapons, and built here rather than in the day layer so that hiding the
            // colony cannot take the health bar with it.
            RectTransform nightHud = CreateDayLayer(canvas.transform);
            nightHud.gameObject.name = "Night HUD";

            // The same four the zone puts up, because holding the plot is the same act as
            // clearing a zone and the player should not have to learn it twice. Stamina above
            // all: swinging and running come out of one pool, and a pool nobody can see is a
            // player caught mid-stride wondering why the bat stopped working.
            ZoneSceneParts.CreateHealthBar(nightHud);
            ZoneSceneParts.CreateStaminaBar(nightHud);
            ZoneSceneParts.CreateAmmoLabel(nightHud);
            ZoneSceneParts.CreateHotbar(nightHud);

            // Top centre, exactly where a mission writes its objective. Along the bottom it ran
            // straight through the stamina label the line above it had just put there.
            Text nightLine = UiSceneParts.CreateLabel(
                nightHud,
                "Night Line",
                string.Empty,
                anchoredPosition: new Vector2(0f, 236f),
                size: new Vector2(620f, 24f),
                fontSize: 16,
                // Light, not the day HUD's black: by night the plot is lit by what the colony
                // has burning, and black on a dark field is not read at all. PROJECT.md 4.2.5
                // puts the rule on the surface rather than on the kind of text.
                colour: PlateInk);

            nightHud.gameObject.SetActive(false);

            // The arc the bat draws. A swing with nothing to see is a swing the player cannot
            // tell from a missed click, which is most of what "I cannot fight" turns out to be.
            ZoneSceneParts.CreateSwingFlash(scene);

            // Who the wave can go for. Without this the horde walks at the MC alone and the
            // colony watches its own defence from two metres away, unhurt.
            GameObject crowdObject = SceneBuilder.CreateObject(scene, "Colony Quarries");
            ColonyQuarries crowd = crowdObject.AddComponent<ColonyQuarries>();

            var serializedCrowd = new SerializedObject(crowd);
            serializedCrowd.FindProperty("_colony").objectReferenceValue = colony;
            serializedCrowd.FindProperty("_mc").objectReferenceValue = mc;

            SerializedProperty bodies = serializedCrowd.FindProperty("_bodies");
            bodies.arraySize = folk.Length;
            for (int i = 0; i < folk.Length; i++)
            {
                bodies.GetArrayElementAtIndex(i).objectReferenceValue = folk[i];
            }

            serializedCrowd.ApplyModifiedPropertiesWithoutUndo();

            var serializedDirector = new SerializedObject(director);
            serializedDirector.FindProperty("_quarries").objectReferenceValue = crowd;
            serializedDirector.ApplyModifiedPropertiesWithoutUndo();

            // What the wave does to the walls. Separate from the night because chewing is not
            // a thing that only happens after dark: anything that ever shoves at a fence takes
            // a bite out of it, and the night is only when there is a crowd of them.
            GameObject siegeObject = SceneBuilder.CreateObject(scene, "Site Siege");
            SiteSiege siege = siegeObject.AddComponent<SiteSiege>();

            var serializedSiege = new SerializedObject(siege);
            serializedSiege.FindProperty("_siteView").objectReferenceValue = site;
            serializedSiege.FindProperty("_director").objectReferenceValue = director;
            serializedSiege.FindProperty("_built").objectReferenceValue = built;
            serializedSiege.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            serializedSiege.ApplyModifiedPropertiesWithoutUndo();

            // Rounds fly on the plot now. The MC has carried a pistol here since the belt was
            // wired, but nothing in the colony scene ever put a round in the air, so slot two
            // was a gun that went click. The towers need the same pool.
            ZoneSceneParts.CreateProjectileRunner(scene);

            // PROJECT.md 4.2.4: whoever is posted on a tower fights the wave. Outside the night
            // for the same reason the siege is: a guard shoots at whatever is on the plot, and
            // the night is only when there is anything there to shoot at.
            GameObject guardObject = SceneBuilder.CreateObject(scene, "Tower Guards");
            TowerGuards guards = guardObject.AddComponent<TowerGuards>();

            var serializedGuards = new SerializedObject(guards);
            serializedGuards.FindProperty("_siteView").objectReferenceValue = site;
            serializedGuards.FindProperty("_director").objectReferenceValue = director;
            serializedGuards.FindProperty("_weapon").objectReferenceValue =
                ZoneSceneParts.RequirePistol();

            serializedGuards.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            SerializedProperty watch = serializedGuards.FindProperty("_bodies");
            watch.arraySize = folk.Length;
            for (int i = 0; i < folk.Length; i++)
            {
                watch.GetArrayElementAtIndex(i).objectReferenceValue = folk[i];
            }

            serializedGuards.ApplyModifiedPropertiesWithoutUndo();

            GameObject nightObject = SceneBuilder.CreateObject(scene, "Night Watch");
            NightWatch night = nightObject.AddComponent<NightWatch>();

            var serializedNight = new SerializedObject(night);
            serializedNight.FindProperty("_colony").objectReferenceValue = colony;
            serializedNight.FindProperty("_director").objectReferenceValue = director;
            serializedNight.FindProperty("_placer").objectReferenceValue = placer;
            serializedNight.FindProperty("_lane").vector2Value = lane;
            serializedNight.FindProperty("_balance").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            serializedNight.FindProperty("_crowd").objectReferenceValue = crowd;
            serializedNight.FindProperty("_stores").objectReferenceValue = stores;
            serializedNight.FindProperty("_dayHud").objectReferenceValue = dayHud.gameObject;
            serializedNight.FindProperty("_nightHud").objectReferenceValue = nightHud.gameObject;

            SerializedProperty hands = serializedNight.FindProperty("_dayHands");
            hands.arraySize = dayHands.Length;
            for (int i = 0; i < dayHands.Length; i++)
            {
                hands.GetArrayElementAtIndex(i).objectReferenceValue = dayHands[i];
            }

            SerializedProperty carried = serializedNight.FindProperty("_weapons");
            carried.arraySize = weapons.Length;
            for (int i = 0; i < weapons.Length; i++)
            {
                carried.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            }

            serializedNight.ApplyModifiedPropertiesWithoutUndo();

            // The night is wired into the launcher rather than the other way round: the orders
            // are built before there is a night to tell them about.
            var serializedLauncher = new SerializedObject(launcher);
            serializedLauncher.FindProperty("_night").objectReferenceValue = night;
            serializedLauncher.ApplyModifiedPropertiesWithoutUndo();

            // The button says END DAY either way; with a night in the scene it starts one
            // instead of turning the day over.
            var serializedPresenter = new SerializedObject(presenter);
            serializedPresenter.FindProperty("_night").objectReferenceValue = night;
            serializedPresenter.FindProperty("_nightLine").objectReferenceValue = nightLine;
            serializedPresenter.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Where each of the founders is standing when a run opens.</summary>
        /// <remarks>
        /// Spread across the plot and clear of the gate, so that nobody starts the first frame
        /// standing inside anybody else. They walk off from here within a few seconds anyway.
        /// </remarks>
        private static readonly Vector2[] FounderSpots =
        {
            new Vector2(7.5f, 4.5f),
            new Vector2(10.5f, 2.5f),
            new Vector2(4.5f, 6.5f),
        };

        /// <summary>
        /// The colony's people: a body on the plot for each of them, walking about on their own.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.6. The first of them is whoever the player did not pick in the menu — the
        /// roster offers a choice between people, and the one left behind was already here when
        /// the MC arrived. Everybody after them is nobody in particular and wears the colonist
        /// art, so a colony of three reads as three people rather than as one person and a list.
        /// Each body is tied to its own name on the roster (§4.2.2): put that person to work and
        /// their figure walks in through the building's door to a post, and nobody else moves.
        /// </remarks>
        private static SurvivorBody[] CreateSurvivors(
            Scene scene, ColonyRuntime colony, BuildSiteView site, Transform built)
        {
            CharacterRosterBuilder.EnsureAll();

            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);

            // The soldier for the first one in the saved scene, because the MC is built as the
            // drifter: opening the colony from the editor should show a pair, not one person
            // beside a copy of themselves. In a run, both are dressed again from the menu.
            var spare = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.SoldierPath);
            var nobody = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.ColonistPath);
            var drifter = AssetDatabase.LoadAssetAtPath<PlayableCharacter>(
                CharacterRosterBuilder.DrifterPath);

            var plot = new Rect(
                PlotOrigin.x + 0.5f, PlotOrigin.y + 0.5f, PlotWidth - 1f, PlotHeight - 1f);

            var raised = new List<SurvivorBody>();

            for (int i = 0; i < FounderSpots.Length; i++)
            {
                bool first = i == 0;
                string sprite = first ? "soldier_front_walk" : "scavenger_front_walk_0";

                var spot = new Vector3(
                    PlotOrigin.x + FounderSpots[i].x, PlotOrigin.y + FounderSpots[i].y, 0f);

                Transform? colonist = ZoneSceneParts.AddActor(
                    scene,
                    first ? "First Survivor" : $"Survivor {i + 1}",
                    $"{CharacterSprites}/{sprite}.png",
                    spot);

                if (colonist is null)
                {
                    continue;
                }

                ZoneSceneParts.MakeStroller(
                    colonist.gameObject,
                    plot,
                    first ? spare : nobody,
                    drifter,
                    first ? ZoneSceneParts.Dressing.TheSpare : ZoneSceneParts.Dressing.AsBuilt);

                if (!first)
                {
                    // Nobody in particular, rolled out of the wardrobe. PROJECT.md 4.7: the
                    // people the player watches all day have to be a crowd, and a crowd that
                    // is one drawing repeated reads as a rendering fault rather than a colony.
                    // The seed is the survivor's own number, so they come back the same person
                    // every time the scene is opened and every time a save is loaded.
                    ZoneSceneParts.AddLayers(colonist.gameObject, seed: i);
                }

                // The thread between one name on the colony's roster and this figure.
                // What puts them on a watchtower's platform once they get there. On every
                // survivor, because any of them may be sent to a tower (PROJECT.md 4.2.4).
                CharacterPerch perch = colonist.gameObject.AddComponent<CharacterPerch>();
                var serializedPerch = new SerializedObject(perch);
                serializedPerch.FindProperty("_drawing").objectReferenceValue =
                    colonist.Find(ZoneSceneParts.ActorSpriteName);
                serializedPerch.ApplyModifiedPropertiesWithoutUndo();

                SurvivorBody body = colonist.gameObject.AddComponent<SurvivorBody>();
                var serializedBody = new SerializedObject(body);
                serializedBody.FindProperty("_colony").objectReferenceValue = colony;
                serializedBody.FindProperty("_siteView").objectReferenceValue = site;
                serializedBody.FindProperty("_built").objectReferenceValue = built;
                serializedBody.FindProperty("_stroll").objectReferenceValue =
                    colonist.GetComponent<CharacterStroll>();
                serializedBody.FindProperty("_perch").objectReferenceValue = perch;
                serializedBody.FindProperty("_balance").objectReferenceValue = balance;
                serializedBody.FindProperty("_survivorId").intValue = i + 1;
                serializedBody.ApplyModifiedPropertiesWithoutUndo();

                raised.Add(body);
            }

            return raised.ToArray();
        }

        /// <summary>
        /// The colony's orders, the way out, and what comes back in.
        /// </summary>
        /// <remarks>
        /// PROJECT.md 4.6. The list is derived from the plot and the people every frame, so what
        /// is written into the saved scene is only what an empty colony reads — which is also
        /// exactly what the player sees a frame after a new run starts.
        /// </remarks>
        private static RaidLauncher CreateOrders(
            Scene scene,
            Transform parent,
            ColonyRuntime colony,
            BuildSiteView site,
            BalanceConfig? balance)
        {
            GameObject launcherObject = SceneBuilder.CreateObject(scene, "Raid Launcher");
            RaidLauncher launcher = launcherObject.AddComponent<RaidLauncher>();

            var serializedLauncher = new SerializedObject(launcher);
            serializedLauncher.FindProperty("_siteView").objectReferenceValue = site;
            serializedLauncher.FindProperty("_colony").objectReferenceValue = colony;
            serializedLauncher.FindProperty("_zoneScene").stringValue = GameScenes.MissionTown;
            serializedLauncher.ApplyModifiedPropertiesWithoutUndo();

            GameObject returnObject = SceneBuilder.CreateObject(scene, "Raid Return");
            RaidReturn came = returnObject.AddComponent<RaidReturn>();

            // Needed to strike a companion who did not come home off the roster (PROJECT.md §9).
            // Without it the person is lost from the squad and still standing on the plot.
            var serializedReturn = new SerializedObject(came);
            serializedReturn.FindProperty("_colony").objectReferenceValue = colony;
            serializedReturn.ApplyModifiedPropertiesWithoutUndo();

            TaskCardView card = TaskCardParts.CreateCard(
                parent,
                "Colony Orders",
                ColonyTaskPresenter.Heading,
                // Under the four store lines and flush with their left edge, which is where the
                // list has always been. A card of four lines reaches about a hundred and forty
                // down from there, clear of the hint line along the bottom.
                TaskCardCorner,
                TaskCardWidth,
                rows: ColonyTasks.Count,
                fontSize: BodyText);

            // What an empty colony reads, written into the saved scene so the card is a list
            // rather than four blank lines on the frame before the presenter first runs. Read
            // off a throwaway plot rather than spelled out here: the orders have one author.
            card.Show(
                ColonyTaskPresenter.Heading,
                ColonyTasks.Describe(
                    new BuildSite(SiteOrigin, SiteWidth, SiteHeight),
                    colony: null,
                    run: null,
                    balance == null ? 0 : balance.FirstRaidHaul));

            Text haul = UiSceneParts.CreateLabel(
                parent,
                "Colony Haul",
                string.Empty,
                // Just under the card, flush with its left edge. Blank until the squad is back,
                // which is why nothing is written into the saved scene.
                anchoredPosition: new Vector2(-160f, -6f),
                size: new Vector2(560f, BodyLine),
                fontSize: BodyText,
                colour: HudInk,
                alignment: TextAnchor.MiddleLeft);

            Button raid = UiSceneParts.CreateButton(
                parent,
                "Raid Button",
                "HIT THE ROAD",
                // Pinned by its right edge to the left of the end-day button, so the wider label
                // it carries once the squad has been out grows into the gap rather than over it.
                anchoredPosition: new Vector2(268f, -184f),
                size: new Vector2(160f, 40f),
                background: new Color(0.21f, 0.17f, 0.15f, 1f),
                labelColour: PlateInk,
                widestLabel: "BACK TOMORROW",
                pivot: new Vector2(1f, 0.5f));

            GameObject presenterObject = SceneBuilder.CreateObject(scene, "Colony Task Presenter");
            ColonyTaskPresenter presenter = presenterObject.AddComponent<ColonyTaskPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_siteView").objectReferenceValue = site;
            serialized.FindProperty("_colony").objectReferenceValue = colony;
            serialized.FindProperty("_raid").objectReferenceValue = launcher;
            serialized.FindProperty("_return").objectReferenceValue = came;
            serialized.FindProperty("_balance").objectReferenceValue = balance;
            serialized.FindProperty("_card").objectReferenceValue = card;
            serialized.FindProperty("_haul").objectReferenceValue = haul;
            serialized.FindProperty("_raidButton").objectReferenceValue = raid;
            serialized.FindProperty("_raidLabel").objectReferenceValue =
                raid.GetComponentInChildren<Text>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The card, what the squad brought back and the button that sends them: the
            // colony's business, not the builder's.
            ColonyParts.Add(card.gameObject);
            ColonyParts.Add(haul.gameObject);
            ColonyParts.Add(raid.gameObject);

            return launcher;
        }

        /// <summary>
        /// The ring of options that opens on the building the player clicks.
        /// </summary>
        /// <remarks>
        /// Only the wiring is here. The ring itself builds its own slices at runtime, because
        /// four quarters that have to meet exactly is geometry rather than layout, and geometry
        /// saved into a scene file is geometry waiting to be nudged out of true.
        /// </remarks>
        private static void CreateBuildingWheel(
            Scene scene,
            Camera camera,
            Canvas canvas,
            Transform parent,
            BuildSiteView site,
            BuildingActions actions)
        {
            GameObject wheelObject = SceneBuilder.CreateObject(scene, "Building Wheel");
            BuildingWheelView wheel = wheelObject.AddComponent<BuildingWheelView>();

            var wedge = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSprites}/ui_wheel_wedge.png");
            var hub = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSprites}/ui_wheel_hub.png");
            if (wedge == null || hub == null)
            {
                Debug.LogWarning("[Base] no wheel sprites; the building menu will be invisible.");
            }

            var serialized = new SerializedObject(wheel);
            serialized.FindProperty("_actions").objectReferenceValue = actions;
            serialized.FindProperty("_siteView").objectReferenceValue = site;
            serialized.FindProperty("_camera").objectReferenceValue = camera;
            serialized.FindProperty("_canvas").objectReferenceValue = canvas;
            serialized.FindProperty("_wedge").objectReferenceValue = wedge;
            serialized.FindProperty("_hub").objectReferenceValue = hub;
            serialized.FindProperty("_font").objectReferenceValue =
                HudArt.PixelFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The road where it runs onto the plot.</summary>
        private static bool OnForecourt(int column, int row)
        {
            foreach (Vector2Int cell in ForecourtCells)
            {
                if (cell.x == column && cell.y == row)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Picks one of a tile set for a cell, the same way every time.
        /// </summary>
        /// <remarks>
        /// Hashed from the coordinates rather than drawn at random, so rebuilding the scene does
        /// not reshuffle the whole plot and turn every rebuild into a large meaningless diff.
        /// </remarks>
        private static Tile? Pick(Tile[] set, int column, int row)
        {
            if (set.Length == 0)
            {
                return null;
            }

            int hash = (column * 73856093) ^ (row * 19349663);
            return set[(hash & 0x7fffffff) % set.Length];
        }
    }
}
