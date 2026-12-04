#nullable enable
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core.Config;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Editor.Art;
using ZombieGame.Editor.Content;
using ZombieGame.UI;
using ZombieGame.World;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Builds the strategic map: the painted map of Europe for choosing a region, and the same
    /// map magnified onto one region for choosing a place in it.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §7. The map is drawn as UI rather than as a world of its own, because a pin
    /// has to stay the same size however big the window is — a map that scales with a pixel
    /// camera is a map whose towns are four pixels across on a laptop.
    /// The picture lives inside a window that crops it. Going into a region magnifies the
    /// picture by a whole number and slides the region under the window; the pins and the names
    /// sit in a second layer over that window and are placed, not scaled, so a dot stays the
    /// size of a dot at every magnification.
    /// Run with
    /// <c>-executeMethod ZombieGame.Editor.Scenes.WorldMapSceneBuilder.Build</c>.
    /// </remarks>
    public static class WorldMapSceneBuilder
    {
        private static readonly Color Ink = new(0.84f, 0.85f, 0.83f, 1f);
        private static readonly Color Muted = new(0.56f, 0.58f, 0.55f, 1f);
        private static readonly Color Dim = new(0.38f, 0.40f, 0.38f, 1f);
        private static readonly Color Chosen = new(0.70f, 0.86f, 0.55f, 1f);
        private static readonly Color ButtonFill = new(0.17f, 0.19f, 0.19f, 1f);
        private static readonly Color PanelFill = new(0.10f, 0.12f, 0.11f, 0.94f);
        private static readonly Color Sea = new(0.05f, 0.07f, 0.08f, 1f);
        private static readonly Color Edge = new(0.05f, 0.06f, 0.06f, 0.9f);

        /// <summary>Where the window onto the map sits, and how big it is.</summary>
        private static readonly Vector2 WindowCentre = new(-236f, 6f);

        private static readonly Vector2 WindowSize = new(440f, 300f);

        /// <summary>Where the panel beside it sits, and how big it is.</summary>
        private static readonly Vector2 PanelCentre = new(248f, 6f);

        private static readonly Vector2 PanelSize = new(400f, 340f);

        /// <summary>Where the packing numbers come from.</summary>
        private const string BalanceConfigPath = "Assets/_Project/Data/BalanceConfig.asset";

        /// <summary>Builds the world map scene.</summary>
        [MenuItem("ZombieGame/Scenes/Build World Map Scene")]
        public static void Build()
        {
            // Written before the scene is opened so the folder exists, and read again inside:
            // opening a new scene unloads assets nothing is holding, and a reference taken
            // before that comes back as a destroyed object with nothing on it.
            WorldLibrary.Build();

            SceneBuilder.Build(ProjectScenes.WorldMap, scene =>
            {
                WorldAtlas atlas = WorldLibrary.Build();
                Camera camera = CameraRigBuilder.Create(scene);
                UiSceneParts.CreateEventSystem(scene);

                Canvas canvas = UiSceneParts.CreateCanvas(scene, camera);
                Transform root = canvas.transform;

                RectTransform window = CreateWindow(root);
                RectTransform picture = CreatePicture(window);
                RectTransform markers = CreateLayer(window, "Markers");

                UiSceneParts.CreateLabel(
                    root, "Title", "WHERE TO", new Vector2(WindowCentre.x, 184f),
                    new Vector2(400f, 28f), 20, Ink).raycastTarget = false;

                // The washes belong to the picture, because they are map art and have to move
                // and magnify with the coastline they trace. Their names do not: a name three
                // times the size is a name across half the continent.
                var overlays = new List<WorldRegionView>();
                foreach (RegionDefinition region in atlas.Regions)
                {
                    if (region != null)
                    {
                        overlays.Add(CreateRegion(picture, markers, region));
                    }
                }

                // Names go under one pin and over the next, counted per region. Seven places in
                // Central Europe still sit close together once the map is magnified, and two
                // names on the same line touch; two lines is enough to keep them apart.
                var rowsUsed = new Dictionary<string, int>();

                var pins = new List<WorldNodeView>();
                foreach (NodeDefinition node in atlas.Nodes)
                {
                    if (node == null)
                    {
                        continue;
                    }

                    string region = node.Region == null ? string.Empty : node.Region.Id;
                    rowsUsed.TryGetValue(region, out int taken);
                    rowsUsed[region] = taken + 1;

                    pins.Add(CreatePin(
                        markers, node, above: NameGoesAbove(atlas, node, taken)));
                }

                var panelObject = new GameObject("Trip", typeof(RectTransform));
                panelObject.transform.SetParent(root, worldPositionStays: false);
                var panelRect = (RectTransform)panelObject.transform;
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.anchoredPosition = PanelCentre;
                panelRect.sizeDelta = PanelSize;
                panelObject.AddComponent<Image>().color = PanelFill;
                Transform panel = panelObject.transform;

                Text name = UiSceneParts.CreateLabel(
                    panel, "Name", "EUROPE", new Vector2(0f, 112f),
                    new Vector2(376f, 28f), 18, Ink);
                Text detail = UiSceneParts.CreateLabel(
                    panel, "Detail", "PICK A PART OF IT", new Vector2(0f, 86f),
                    new Vector2(376f, 20f), 12, Muted);
                Text regionLine = UiSceneParts.CreateLabel(
                    panel, "Region", string.Empty, new Vector2(0f, 66f),
                    new Vector2(376f, 20f), 12, Muted);
                Text blurb = UiSceneParts.CreateLabel(
                    panel, "Blurb", string.Empty, new Vector2(0f, 18f),
                    new Vector2(352f, 64f), 12, Ink);
                blurb.horizontalOverflow = HorizontalWrapMode.Wrap;

                Text cost = UiSceneParts.CreateLabel(
                    panel, "Cost", string.Empty, new Vector2(0f, -34f),
                    new Vector2(376f, 24f), 16, Ink);
                Text fuel = UiSceneParts.CreateLabel(
                    panel, "Fuel", string.Empty, new Vector2(0f, -56f),
                    new Vector2(376f, 20f), 12, Muted);

                // The line is the button. Who is coming along is one decision with one control,
                // and a label with a separate button beside it would be two rows for it.
                Button takeAlong = UiSceneParts.CreateButton(
                    panel, "Take Along", "GOING ALONE", new Vector2(0f, -78f),
                    new Vector2(376f, 24f), ButtonFill, Muted,
                    widestLabel: "TAKING  SOMEBODY  (00 ROUNDS)");
                Text companion = takeAlong.GetComponentInChildren<Text>();

                // DRIVE OUT and LOOK CLOSER share a slot: only one of them is ever the thing
                // to do next, and two buttons where there is one decision reads as a choice.
                Button go = UiSceneParts.CreateButton(
                    panel, "Go", "DRIVE OUT", new Vector2(0f, -114f),
                    new Vector2(220f, 36f), ButtonFill, Ink);
                Button enter = UiSceneParts.CreateButton(
                    panel, "Enter", "LOOK CLOSER", new Vector2(0f, -114f),
                    new Vector2(220f, 36f), ButtonFill, Ink);
                Button back = UiSceneParts.CreateButton(
                    panel, "Back", "BACK TO THE PLOT", new Vector2(0f, -152f),
                    new Vector2(220f, 32f), ButtonFill, Muted,
                    widestLabel: "BACK TO THE PLOT");

                GameObject departureObject = SceneBuilder.CreateObject(scene, "World Departure");
                WorldDeparture departure = departureObject.AddComponent<WorldDeparture>();
                var serializedDeparture = new SerializedObject(departure);
                serializedDeparture.FindProperty("_atlas").objectReferenceValue = atlas;
                serializedDeparture.FindProperty("_homeScene").stringValue = GameScenes.Base;

                // Without this the yard packs nothing: no medkits and no rounds, because both
                // counts are read off the balance asset and a null one is zero of everything.
                // The medicine and the ammunition both shipped with this reference missing, so
                // the two systems were dead on the only route that reaches them — and the tests
                // did not see it, because a zone opened on its own never asks the yard at all.
                var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);
                if (balance == null)
                {
                    Debug.LogWarning(
                        $"[World] no balance asset at '{BalanceConfigPath}'; the yard will pack nothing.");
                }

                serializedDeparture.FindProperty("_balance").objectReferenceValue = balance;
                serializedDeparture.ApplyModifiedPropertiesWithoutUndo();

                GameObject presenterObject = SceneBuilder.CreateObject(scene, "World Map Presenter");
                WorldMapPresenter presenter = presenterObject.AddComponent<WorldMapPresenter>();
                var serialized = new SerializedObject(presenter);
                serialized.FindProperty("_atlas").objectReferenceValue = atlas;
                serialized.FindProperty("_departure").objectReferenceValue = departure;
                serialized.FindProperty("_picture").objectReferenceValue = picture;
                serialized.FindProperty("_viewport").objectReferenceValue = window;

                Fill(serialized.FindProperty("_pins"), pins);
                Fill(serialized.FindProperty("_regions"), overlays);

                serialized.FindProperty("_name").objectReferenceValue = name;
                serialized.FindProperty("_detail").objectReferenceValue = detail;
                serialized.FindProperty("_region").objectReferenceValue = regionLine;
                serialized.FindProperty("_blurb").objectReferenceValue = blurb;
                serialized.FindProperty("_cost").objectReferenceValue = cost;
                serialized.FindProperty("_fuel").objectReferenceValue = fuel;
                serialized.FindProperty("_companion").objectReferenceValue = companion;
                serialized.FindProperty("_takeAlong").objectReferenceValue = takeAlong;
                serialized.FindProperty("_go").objectReferenceValue = go;
                serialized.FindProperty("_enter").objectReferenceValue = enter;
                serialized.FindProperty("_back").objectReferenceValue = back;
                serialized.FindProperty("_backLabel").objectReferenceValue =
                    back.GetComponentInChildren<Text>();
                serialized.FindProperty("_ink").colorValue = Ink;
                serialized.FindProperty("_dim").colorValue = Dim;
                serialized.FindProperty("_chosen").colorValue = Chosen;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // The hand on the map. On the window rather than on the picture, because the
                // picture is what moves and a handle that moves with what it moves is a handle
                // that slides out from under the cursor.
                MapPanZoom hand = window.gameObject.AddComponent<MapPanZoom>();
                var serializedHand = new SerializedObject(hand);
                serializedHand.FindProperty("_map").objectReferenceValue = presenter;
                serializedHand.ApplyModifiedPropertiesWithoutUndo();

                // What the scene looks like before anything runs: Europe, with the colony's own
                // region named in the panel. Laid in by hand so the scene can be worked on by
                // eye rather than only by starting the game.
                NodeDefinition? home = atlas.Home;
                RegionDefinition? opening = home == null ? null : home.Region;
                if (opening != null)
                {
                    name.text = opening.DisplayName.ToUpperInvariant();
                    detail.text =
                        $"{opening.Character.ToUpperInvariant()}   DANGER {opening.Danger}";
                    detail.color = opening.Tint;
                    blurb.text = opening.Blurb;
                    cost.text = "WITHIN REACH";
                }

                go.gameObject.SetActive(false);
                foreach (WorldNodeView pin in pins)
                {
                    pin.gameObject.SetActive(false);
                }

                // Through the views' own Draw rather than by setting the pieces here, so what a
                // stopped editor shows is what the first frame of the game shows.
                int reach = atlas.Rules == null ? 0 : atlas.Rules.Range;
                foreach (WorldRegionView overlay in overlays)
                {
                    overlay.Draw(
                        opening,
                        naming: true,
                        open: overlay.Region == null || overlay.Region.OpenAt(reach),
                        Dim);
                }
            });

            Debug.Log($"[Scenes] built {ProjectScenes.WorldMap}");
        }

        /// <summary>
        /// The window the map is seen through.
        /// </summary>
        /// <remarks>
        /// It crops. Magnified three times, the painted continent is far wider than the screen,
        /// and without something cutting it off, Portugal would be drawn over the trip panel.
        /// </remarks>
        private static RectTransform CreateWindow(Transform root)
        {
            var windowObject = new GameObject("Map Window", typeof(RectTransform));
            windowObject.transform.SetParent(root, worldPositionStays: false);
            var rect = (RectTransform)windowObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = WindowCentre;
            rect.sizeDelta = WindowSize;

            // Something has to be behind the picture: the map's own sea stops at the edge of
            // the image, and a magnified map leaves no gap but an unmagnified one does.
            Image backing = windowObject.AddComponent<Image>();
            backing.color = Sea;

            // The one thing on the map that takes the pointer. The picture and its washes do
            // not, so a wheel turned over Spain and a drag begun over the sea both land here,
            // which is where the map is zoomed and dragged from.
            backing.raycastTarget = true;

            windowObject.AddComponent<RectMask2D>();
            return rect;
        }

        /// <summary>The painted map itself, which is what gets moved and magnified.</summary>
        private static RectTransform CreatePicture(Transform window)
        {
            var pictureObject = new GameObject("Europe", typeof(RectTransform));
            pictureObject.transform.SetParent(window, worldPositionStays: false);
            var rect = (RectTransform)pictureObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = MapArt.Size;

            Image picture = pictureObject.AddComponent<Image>();
            Sprite? europe = MapArt.Europe();
            if (europe == null)
            {
                // Without the art the map is a flat field. Said out loud, because a map that
                // quietly loses its picture still builds and still runs.
                Debug.LogWarning("[Scenes] no map art — the world map will be a blank field.");
                picture.color = Sea;
            }
            else
            {
                picture.sprite = europe;
                picture.color = Color.white;
            }

            picture.raycastTarget = false;
            return rect;
        }

        /// <summary>A layer over the window that nothing magnifies.</summary>
        private static RectTransform CreateLayer(Transform window, string name)
        {
            var layerObject = new GameObject(name, typeof(RectTransform));
            layerObject.transform.SetParent(window, worldPositionStays: false);
            var rect = (RectTransform)layerObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>
        /// One region: its wash of light over the picture, and its name over the window.
        /// </summary>
        private static WorldRegionView CreateRegion(
            Transform picture, Transform markers, RegionDefinition region)
        {
            var glowObject = new GameObject($"Glow {region.Id}", typeof(RectTransform));
            glowObject.transform.SetParent(picture, worldPositionStays: false);
            var glowRect = (RectTransform)glowObject.transform;
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = Vector2.zero;
            glowRect.offsetMax = Vector2.zero;

            Image glow = glowObject.AddComponent<Image>();
            glow.sprite = MapArt.Highlight(region.Id);

            // Held back a little. The overlay already carries its own faint fill, and at full
            // strength the region's colour reads as the land rather than as a selection.
            glow.color = new Color(region.Tint.r, region.Tint.g, region.Tint.b, 0.8f);
            glow.raycastTarget = false;
            glow.enabled = false;

            var markerObject = new GameObject($"Region {region.Id}", typeof(RectTransform));
            markerObject.transform.SetParent(markers, worldPositionStays: false);
            var markerRect = (RectTransform)markerObject.transform;
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.anchoredPosition = region.Marker;
            markerRect.sizeDelta = new Vector2(130f, 22f);

            // The name is the target, with no invisible pad behind it. A disabled graphic takes
            // no clicks, so switching the name off inside a region also stops it swallowing
            // clicks meant for the places underneath.
            Text label = UiSceneParts.CreateLabel(
                markerObject.transform, "Label", region.DisplayName.ToUpperInvariant(),
                Vector2.zero, new Vector2(130f, 22f), 12, region.Tint);
            label.raycastTarget = true;
            Outline(label);

            Button button = markerObject.AddComponent<Button>();
            button.targetGraphic = label;

            WorldRegionView view = markerObject.AddComponent<WorldRegionView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_glow").objectReferenceValue = glow;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.FindProperty("_button").objectReferenceValue = button;
            serialized.FindProperty("_region").objectReferenceValue = region;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>
        /// One pin: a marker on the map with the name beside it.
        /// </summary>
        /// <param name="above">Whether the name goes over the marker rather than under it.</param>
        private static WorldNodeView CreatePin(
            Transform markers, NodeDefinition node, bool above)
        {
            var pinObject = new GameObject($"Pin {node.Id}", typeof(RectTransform));
            pinObject.transform.SetParent(markers, worldPositionStays: false);
            var rect = (RectTransform)pinObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(18f, 18f);

            // An invisible pad over the marker takes the clicks and the pointer. The dot itself
            // is a few pixels across, and a pin that has to be hit to the pixel is a map people
            // stop using.
            Image pad = pinObject.AddComponent<Image>();
            pad.color = new Color(1f, 1f, 1f, 0f);
            pad.raycastTarget = true;

            // Two squares, not one: a pale dot inside a dark surround, so it stands off a map
            // that is green in one place and near-black in another. Squares rather than a drawn
            // circle, because a smooth circle shrunk to six pixels on a painted pixel map is
            // the one blurred thing on the screen.
            float mark = node.IsHome ? 11f : 9f;
            CreateSquare(pinObject.transform, "Edge", mark, Edge);
            Image dot = CreateSquare(pinObject.transform, "Dot", mark - 4f, Ink);

            Text label = UiSceneParts.CreateLabel(
                pinObject.transform, "Label", node.DisplayName.ToUpperInvariant(),
                new Vector2(0f, above ? 13f : -13f), new Vector2(110f, 16f), 11, Ink);
            label.raycastTarget = false;
            Outline(label);

            Button button = pinObject.AddComponent<Button>();
            button.targetGraphic = dot;

            WorldNodeView view = pinObject.AddComponent<WorldNodeView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_dot").objectReferenceValue = dot;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.FindProperty("_button").objectReferenceValue = button;
            serialized.FindProperty("_node").objectReferenceValue = node;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        /// <summary>
        /// Whether a place's name goes over its marker rather than under it.
        /// </summary>
        /// <remarks>
        /// Two rules, in order. A place near the bottom of its region's view always takes the
        /// name above it, because the window crops and a name hung below the last row of
        /// pixels is a name the player never reads — Rome and Athens both sit on that edge.
        /// Everything else alternates, which is what keeps two places on the same line from
        /// writing over each other.
        /// </remarks>
        private static bool NameGoesAbove(WorldAtlas atlas, NodeDefinition node, int taken)
        {
            RegionDefinition? region = node.Region;
            if (region == null)
            {
                return taken % 2 == 1;
            }

            // The name hangs about this far from the marker, measured back into map units at
            // the magnification this region is seen at.
            float reachOfALabel = 26f / Mathf.Max(1, region.ZoomInto(WindowSize));
            float bottom = region.FrameCentre.y - (region.FrameSize.y / 2f);

            return atlas.PointFor(node).y < bottom + reachOfALabel || taken % 2 == 1;
        }

        /// <summary>A name on a painted map has to survive the forest behind it.</summary>
        private static void Outline(Text label)
        {
            Shadow shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>A plain square of colour, centred on its parent.</summary>
        private static Image CreateSquare(
            Transform parent, string name, float size, Color colour)
        {
            var squareObject = new GameObject(name, typeof(RectTransform));
            squareObject.transform.SetParent(parent, worldPositionStays: false);
            var rect = (RectTransform)squareObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);

            Image image = squareObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static void Fill<T>(SerializedProperty array, List<T> items)
            where T : Object
        {
            array.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
