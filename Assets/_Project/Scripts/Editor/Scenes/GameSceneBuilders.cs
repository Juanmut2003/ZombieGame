#nullable enable
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZombieGame.Core;
using ZombieGame.Core.Config;
using ZombieGame.Core.Roster;
using ZombieGame.Core.SceneFlow;
using ZombieGame.Editor.Content;
using ZombieGame.UI;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Builds the scenes the game actually boots through, and registers them in the build
    /// settings in the right order.
    /// </summary>
    /// <remarks>
    /// Run with
    /// <c>-executeMethod ZombieGame.Editor.Scenes.GameSceneBuilders.BuildAll</c>.
    /// </remarks>
    public static class GameSceneBuilders
    {
        private const string BalanceConfigPath = "Assets/_Project/Data/BalanceConfig.asset";

        private static readonly Color Ink = new(0.84f, 0.85f, 0.83f, 1f);
        private static readonly Color Muted = new(0.45f, 0.47f, 0.45f, 1f);
        private static readonly Color ButtonFill = new(0.17f, 0.19f, 0.19f, 1f);
        private static readonly Color CardFill = new(0.12f, 0.14f, 0.13f, 1f);
        private static readonly Color CardPicked = new(0.55f, 0.72f, 0.44f, 1f);
        private static readonly Color ScreenFill = new(0.07f, 0.08f, 0.08f, 1f);

        /// <summary>Builds Boot, MainMenu and the sandbox, then fixes up the build settings.</summary>
        [MenuItem("ZombieGame/Scenes/Build All Scenes")]
        public static void BuildAll()
        {
            BuildBoot();
            BuildMainMenu();
            BaseSceneBuilder.Build();
            WorldMapSceneBuilder.Build();
            SandboxSceneBuilder.Build();
            MissionSceneBuilder.Build();
            RegisterInBuildSettings();
        }

        /// <summary>
        /// Builds the Boot scene: a camera and the bootstrap that brings the services up.
        /// </summary>
        [MenuItem("ZombieGame/Scenes/Build Boot Scene")]
        public static void BuildBoot()
        {
            BalanceConfig balance = GetOrCreateBalanceConfig();

            SceneBuilder.Build(ProjectScenes.Boot, scene =>
            {
                CameraRigBuilder.Create(scene);

                GameObject bootstrapObject = SceneBuilder.CreateObject(scene, "Game Bootstrap");
                GameBootstrap bootstrap = bootstrapObject.AddComponent<GameBootstrap>();

                // The fields are private and serialized, as they should be, so the reference is
                // wired the same way the inspector would do it.
                var serialized = new SerializedObject(bootstrap);
                serialized.FindProperty("_balance").objectReferenceValue = balance;
                serialized.FindProperty("_creationCatalogue").objectReferenceValue =
                    CreationLibrary.Build();
                serialized.FindProperty("_firstScene").stringValue = GameScenes.MainMenu;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });

            Debug.Log($"[Scenes] built {ProjectScenes.Boot}");
        }

        /// <summary>
        /// One card in the character select: a frame, a face, a name and a line underneath.
        /// </summary>
        /// <remarks>
        /// The whole card is the button, because a card with a small button inside it is a thing
        /// people click on and nothing happens. The highlight is the first child, so it sits
        /// behind the picture and reads as a frame round the card rather than a pane over it.
        /// </remarks>
        private static CharacterCardView CreateCharacterCard(
            Transform parent, string name, Vector2 position, PlayableCharacter? character)
        {
            // The frame goes in before the card and beside it, not inside it. A child would be
            // drawn over the card's own background and flood it; a slightly larger sibling made
            // first is drawn behind, and all that shows is the border.
            var highlightObject = new GameObject($"{name} Highlight", typeof(RectTransform));
            highlightObject.transform.SetParent(parent, worldPositionStays: false);
            var highlightRect = (RectTransform)highlightObject.transform;
            highlightRect.anchorMin = new Vector2(0.5f, 0.5f);
            highlightRect.anchorMax = new Vector2(0.5f, 0.5f);
            highlightRect.pivot = new Vector2(0.5f, 0.5f);
            highlightRect.anchoredPosition = position;
            highlightRect.sizeDelta = new Vector2(228f, 238f);
            Image highlight = highlightObject.AddComponent<Image>();
            highlight.color = CardPicked;
            highlight.raycastTarget = false;
            highlight.enabled = false;

            var cardObject = new GameObject(name, typeof(RectTransform));
            cardObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)cardObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(220f, 230f);

            Image face = cardObject.AddComponent<Image>();
            face.color = CardFill;

            Button button = cardObject.AddComponent<Button>();
            button.targetGraphic = face;

            var portraitObject = new GameObject("Portrait", typeof(RectTransform));
            portraitObject.transform.SetParent(cardObject.transform, worldPositionStays: false);
            var portraitRect = (RectTransform)portraitObject.transform;
            portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(0f, 34f);
            portraitRect.sizeDelta = new Vector2(128f, 128f);
            Image portrait = portraitObject.AddComponent<Image>();
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;

            Text label = UiSceneParts.CreateLabel(
                cardObject.transform, "Name", string.Empty,
                new Vector2(0f, -56f), new Vector2(200f, 28f), 20, Ink);
            label.raycastTarget = false;

            Text blurb = UiSceneParts.CreateLabel(
                cardObject.transform, "Blurb", string.Empty,
                new Vector2(0f, -88f), new Vector2(188f, 48f), 12, Muted);
            blurb.raycastTarget = false;

            // The one label in the game with a sentence in it rather than a word, so it is also
            // the one that has to wrap instead of running off the side of what it sits on.
            blurb.horizontalOverflow = HorizontalWrapMode.Wrap;
            blurb.alignment = TextAnchor.UpperCenter;

            CharacterCardView view = cardObject.AddComponent<CharacterCardView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_button").objectReferenceValue = button;
            serialized.FindProperty("_portrait").objectReferenceValue = portrait;
            serialized.FindProperty("_name").objectReferenceValue = label;
            serialized.FindProperty("_blurb").objectReferenceValue = blurb;
            serialized.FindProperty("_highlight").objectReferenceValue = highlight;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Filled in here as well as at runtime, so that the saved scene already shows who
            // is on the card. A menu that is only correct once the game is running is a menu
            // nobody can lay out, and a blank white square is what it looks like meanwhile.
            view.Show(character);

            return view;
        }

        /// <summary>
        /// The screen where the player builds somebody instead of picking them.
        /// </summary>
        /// <remarks>
        /// PROJECT.md §3.1, §3.2 and §4.7: a name, six numbers, a trait, a past and a figure
        /// made of three drawings. It is a screen of its own over the menu rather than a strip
        /// under the cards, because six numbers and two pickers squeezed beside the roster are
        /// a row of digits nobody reads. The menu is still underneath, exactly as it was.
        /// Three columns: who they look like on the left, what they are made of in the middle,
        /// who they were on the right.
        /// </remarks>
        private static CharacterCreatorPresenter CreateCreator(Transform parent)
        {
            var panelObject = new GameObject("CreatorScreen", typeof(RectTransform));
            panelObject.transform.SetParent(parent, worldPositionStays: false);
            var panelRect = (RectTransform)panelObject.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero;

            // Opaque, and over the whole canvas: the menu behind it must not read through, or
            // the cards and the creator argue for the player's attention at the same time.
            Image face = panelObject.AddComponent<Image>();
            face.color = ScreenFill;
            Transform root = panelObject.transform;

            UiSceneParts.CreateLabel(
                root, "Creator Title", "MAKE YOUR OWN", new Vector2(0f, 228f),
                new Vector2(600f, 32f), 24, Ink).raycastTarget = false;

            // The figure, three images in one place, in the order the game draws them.
            var preview = new Image[3];
            for (int i = 0; i < preview.Length; i++)
            {
                var layerObject = new GameObject(
                    ((CharacterPartKind)i).ToString(), typeof(RectTransform));
                layerObject.transform.SetParent(root, worldPositionStays: false);
                var layerRect = (RectTransform)layerObject.transform;
                layerRect.anchorMin = new Vector2(0.5f, 0.5f);
                layerRect.anchorMax = new Vector2(0.5f, 0.5f);
                layerRect.pivot = new Vector2(0.5f, 0.5f);
                layerRect.anchoredPosition = new Vector2(-300f, 112f);
                layerRect.sizeDelta = new Vector2(144f, 144f);

                preview[i] = layerObject.AddComponent<Image>();
                preview[i].raycastTarget = false;
                preview[i].preserveAspect = true;
                preview[i].enabled = false;
            }

            var rows = new CharacterPartRow[3];
            for (int i = 0; i < rows.Length; i++)
            {
                // Head at the top and legs at the bottom, which is the way round a person is.
                var kind = (CharacterPartKind)(rows.Length - 1 - i);
                rows[i] = CreatePartRow(root, kind, new Vector2(-300f, 8f - (i * 34f)));
            }

            UiSceneParts.CreateLabel(
                root, "Name Heading", "NAME", new Vector2(0f, 176f),
                new Vector2(280f, 20f), 14, Muted).raycastTarget = false;
            InputField nameField = UiSceneParts.CreateInput(
                root, "Name Field", "WHO ARE YOU?", new Vector2(0f, 148f),
                new Vector2(280f, 32f), 16, ButtonFill, Ink, Muted);

            var attributes = new AttributeRow[CharacterAttributes.Count];
            for (int i = 0; i < attributes.Length; i++)
            {
                attributes[i] = CreateAttributeRow(
                    root, CharacterAttributes.All[i], new Vector2(0f, 104f - (i * 32f)));
            }

            Text points = UiSceneParts.CreateLabel(
                root, "Points", "POINTS LEFT  0", new Vector2(0f, -100f),
                new Vector2(280f, 24f), 16, Ink);
            points.raycastTarget = false;

            // Under the six numbers and across the screen: what the whole sheet is worth, so
            // the player can see a point move something before they commit to it.
            Text effects = UiSceneParts.CreateLabel(
                root, "Effects", string.Empty, new Vector2(0f, -126f),
                new Vector2(900f, 20f), 11, Muted);
            effects.raycastTarget = false;

            PickerRow trait = CreatePicker(root, "Trait", "TRAIT", new Vector2(300f, 128f));
            PickerRow background = CreatePicker(
                root, "Background", "BACKGROUND", new Vector2(300f, -8f));

            Button surprise = UiSceneParts.CreateButton(
                root, "Surprise Button", "SURPRISE ME", new Vector2(-300f, -196f),
                new Vector2(220f, 36f), ButtonFill, Ink);
            Button use = UiSceneParts.CreateButton(
                root, "Use Button", "BE THIS ONE", new Vector2(0f, -196f),
                new Vector2(220f, 36f), ButtonFill, Ink);
            Button back = UiSceneParts.CreateButton(
                root, "Back To Menu", "BACK", new Vector2(300f, -196f),
                new Vector2(220f, 36f), ButtonFill, Ink);

            Text taken = UiSceneParts.CreateLabel(
                root, "Taken", "NOT TAKEN YET", new Vector2(0f, -160f),
                new Vector2(400f, 20f), 14, Muted);
            taken.raycastTarget = false;

            CharacterCreatorPresenter presenter =
                panelObject.AddComponent<CharacterCreatorPresenter>();
            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_wardrobe").objectReferenceValue =
                CharacterPartLibrary.Load();
            serialized.FindProperty("_catalogue").objectReferenceValue = CreationLibrary.Build();

            SerializedProperty previewProperty = serialized.FindProperty("_preview");
            previewProperty.arraySize = preview.Length;
            for (int i = 0; i < preview.Length; i++)
            {
                previewProperty.GetArrayElementAtIndex(i).objectReferenceValue = preview[i];
            }

            SerializedProperty rowProperty = serialized.FindProperty("_rows");
            rowProperty.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                rowProperty.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            }

            SerializedProperty attributeProperty = serialized.FindProperty("_attributes");
            attributeProperty.arraySize = attributes.Length;
            for (int i = 0; i < attributes.Length; i++)
            {
                attributeProperty.GetArrayElementAtIndex(i).objectReferenceValue = attributes[i];
            }

            serialized.FindProperty("_name").objectReferenceValue = nameField;
            serialized.FindProperty("_points").objectReferenceValue = points;
            serialized.FindProperty("_effects").objectReferenceValue = effects;
            serialized.FindProperty("_trait").objectReferenceValue = trait;
            serialized.FindProperty("_background").objectReferenceValue = background;
            serialized.FindProperty("_surprise").objectReferenceValue = surprise;
            serialized.FindProperty("_use").objectReferenceValue = use;
            serialized.FindProperty("_taken").objectReferenceValue = taken;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Filled in here as well as at runtime, for the same reason the cards are: a menu
            // that is only correct once the game is running is a menu nobody can lay out, and
            // empty rows beside an empty square is what it looks like meanwhile.
            CharacterWardrobe wardrobe = CharacterPartLibrary.Load();
            if (wardrobe != null && !wardrobe.IsEmpty)
            {
                CharacterBuild opening = wardrobe.Default();
                foreach (CharacterPartRow row in rows)
                {
                    row.Show(wardrobe.Find(row.Kind, opening.Wearing(row.Kind)));
                }

                for (int i = 0; i < preview.Length; i++)
                {
                    var kind = (CharacterPartKind)i;
                    CharacterPart? part = wardrobe.Find(kind, opening.Wearing(kind));
                    Sprite? pose = part == null || part.Front.Length == 0 ? null : part.Front[0];
                    preview[i].sprite = pose;
                    preview[i].enabled = pose != null;
                }
            }

            CreationCatalogue catalogue = CreationLibrary.Build();
            if (catalogue != null && !catalogue.IsEmpty)
            {
                TraitDefinition? firstTrait =
                    catalogue.Traits.Count == 0 ? null : catalogue.Traits[0];
                trait.Show(
                    firstTrait?.DisplayName, firstTrait?.Upside, firstTrait?.Downside);

                BackgroundDefinition? firstPast =
                    catalogue.Backgrounds.Count == 0 ? null : catalogue.Backgrounds[0];
                background.Show(
                    firstPast?.DisplayName, firstPast?.SkillLine, firstPast?.Passive);

                CreationRules? rules = catalogue.Rules;
                if (rules != null)
                {
                    AttributeSpread opening = rules.Opening();
                    AttributeSpread shown = firstPast == null
                        ? opening
                        : opening.Plus(firstPast.Lean);
                    foreach (AttributeRow row in attributes)
                    {
                        row.Show(shown.Get(row.Attribute), true, false);
                    }

                    points.text = $"POINTS LEFT  {rules.Left(opening)}";

                    // The same line the presenter writes at runtime, laid in here so the screen
                    // can be worked on — and photographed — without starting the game.
                    var sheet = new CharacterSheet(
                        string.Empty, default, shown, firstTrait?.Id, firstPast?.Id);
                    effects.text = Knacks.Line(catalogue.AptitudeFor(sheet));
                }
            }

            // Closed until somebody asks for it, so the menu opens on the roster.
            PanelToggle toggle = parent.gameObject.AddComponent<PanelToggle>();
            var toggled = new SerializedObject(toggle);
            toggled.FindProperty("_panel").objectReferenceValue = panelObject;
            toggled.FindProperty("_close").objectReferenceValue = back;
            toggled.FindProperty("_openAtStart").boolValue = false;
            toggled.ApplyModifiedPropertiesWithoutUndo();
            CreatorToggle = toggle;

            panelObject.SetActive(false);
            return presenter;
        }

        /// <summary>The toggle the menu wires its own button to, set by the last creator built.</summary>
        private static PanelToggle? CreatorToggle { get; set; }

        /// <summary>One of the six numbers: a name, a value, and a button either side.</summary>
        private static AttributeRow CreateAttributeRow(
            Transform parent, CharacterAttribute attribute, Vector2 position)
        {
            var rowObject = new GameObject($"{attribute} Row", typeof(RectTransform));
            rowObject.transform.SetParent(parent, worldPositionStays: false);
            var rect = (RectTransform)rowObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(300f, 28f);

            Text label = UiSceneParts.CreateLabel(
                rowObject.transform, "Name", CharacterAttributes.Label(attribute),
                new Vector2(-72f, 0f), new Vector2(140f, 20f), 14, Muted, TextAnchor.MiddleLeft);
            label.raycastTarget = false;

            Text value = UiSceneParts.CreateLabel(
                rowObject.transform, "Value", "1",
                new Vector2(72f, 0f), new Vector2(32f, 20f), 16, Ink);
            value.raycastTarget = false;

            Button less = UiSceneParts.CreateButton(
                rowObject.transform, "Less", "-", new Vector2(36f, 0f),
                new Vector2(26f, 24f), ButtonFill, Ink);
            Button more = UiSceneParts.CreateButton(
                rowObject.transform, "More", "+", new Vector2(110f, 0f),
                new Vector2(26f, 24f), ButtonFill, Ink);

            AttributeRow row = rowObject.AddComponent<AttributeRow>();
            var serialized = new SerializedObject(row);
            serialized.FindProperty("_attribute").enumValueIndex = (int)attribute;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.FindProperty("_value").objectReferenceValue = value;
            serialized.FindProperty("_less").objectReferenceValue = less;
            serialized.FindProperty("_more").objectReferenceValue = more;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return row;
        }

        /// <summary>A thing picked by arrows, with two lines saying what it does to you.</summary>
        private static PickerRow CreatePicker(
            Transform parent, string name, string heading, Vector2 position)
        {
            var rowObject = new GameObject($"{name} Picker", typeof(RectTransform));
            rowObject.transform.SetParent(parent, worldPositionStays: false);
            var rect = (RectTransform)rowObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(320f, 120f);

            Text headingText = UiSceneParts.CreateLabel(
                rowObject.transform, "Heading", heading,
                new Vector2(0f, 48f), new Vector2(300f, 20f), 14, Muted);
            headingText.raycastTarget = false;

            Text picked = UiSceneParts.CreateLabel(
                rowObject.transform, "Picked", string.Empty,
                new Vector2(0f, 20f), new Vector2(220f, 24f), 16, Ink);
            picked.raycastTarget = false;

            // Two lines rather than one: what it gives and what it costs are different answers
            // to different questions, and a player skimming one line reads only the first.
            Text first = UiSceneParts.CreateLabel(
                rowObject.transform, "First", string.Empty,
                new Vector2(0f, -12f), new Vector2(300f, 32f), 11, Ink);
            first.raycastTarget = false;
            first.horizontalOverflow = HorizontalWrapMode.Wrap;

            Text second = UiSceneParts.CreateLabel(
                rowObject.transform, "Second", string.Empty,
                new Vector2(0f, -44f), new Vector2(300f, 32f), 11, Muted);
            second.raycastTarget = false;
            second.horizontalOverflow = HorizontalWrapMode.Wrap;

            Button back = UiSceneParts.CreateButton(
                rowObject.transform, "Back", "<", new Vector2(-136f, 20f),
                new Vector2(26f, 26f), ButtonFill, Ink);
            Button forward = UiSceneParts.CreateButton(
                rowObject.transform, "Forward", ">", new Vector2(136f, 20f),
                new Vector2(26f, 26f), ButtonFill, Ink);

            PickerRow row = rowObject.AddComponent<PickerRow>();
            var serialized = new SerializedObject(row);
            serialized.FindProperty("_heading").objectReferenceValue = headingText;
            serialized.FindProperty("_picked").objectReferenceValue = picked;
            serialized.FindProperty("_first").objectReferenceValue = first;
            serialized.FindProperty("_second").objectReferenceValue = second;
            serialized.FindProperty("_back").objectReferenceValue = back;
            serialized.FindProperty("_forward").objectReferenceValue = forward;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return row;
        }

        private static CharacterPartRow CreatePartRow(
            Transform parent, CharacterPartKind kind, Vector2 position)
        {
            var rowObject = new GameObject($"{kind} Row", typeof(RectTransform));
            rowObject.transform.SetParent(parent, worldPositionStays: false);
            var rect = (RectTransform)rowObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(300f, 28f);

            Text label = UiSceneParts.CreateLabel(
                rowObject.transform, "Layer", kind.ToString().ToUpperInvariant(),
                new Vector2(-120f, 0f), new Vector2(72f, 20f), 12, Muted, TextAnchor.MiddleLeft);
            label.raycastTarget = false;

            Text worn = UiSceneParts.CreateLabel(
                rowObject.transform, "Worn", string.Empty,
                new Vector2(8f, 0f), new Vector2(150f, 20f), 14, Ink);
            worn.raycastTarget = false;

            Button back = UiSceneParts.CreateButton(
                rowObject.transform, "Back", "<", new Vector2(-60f, 0f),
                new Vector2(26f, 24f), ButtonFill, Ink);
            Button forward = UiSceneParts.CreateButton(
                rowObject.transform, "Forward", ">", new Vector2(120f, 0f),
                new Vector2(26f, 24f), ButtonFill, Ink);

            CharacterPartRow row = rowObject.AddComponent<CharacterPartRow>();
            var serialized = new SerializedObject(row);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_label").objectReferenceValue = label;
            serialized.FindProperty("_worn").objectReferenceValue = worn;
            serialized.FindProperty("_back").objectReferenceValue = back;
            serialized.FindProperty("_forward").objectReferenceValue = forward;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return row;
        }

        /// <summary>Builds the main menu: a title, two buttons and the presenter behind them.</summary>
        [MenuItem("ZombieGame/Scenes/Build Main Menu Scene")]
        public static void BuildMainMenu()
        {
            SceneBuilder.Build(ProjectScenes.MainMenu, scene =>
            {
                Camera camera = CameraRigBuilder.Create(scene);
                UiSceneParts.CreateEventSystem(scene);

                Canvas canvas = UiSceneParts.CreateCanvas(scene, camera);
                Transform root = canvas.transform;

                CharacterRosterBuilder.EnsureAll();

                UiSceneParts.CreateLabel(
                    root, "Title", "ZOMBIEGAME", new Vector2(0f, 240f), new Vector2(800f, 48f), 36, Ink);
                UiSceneParts.CreateLabel(
                    root,
                    "Subtitle",
                    "CHOOSE YOUR SURVIVOR",
                    new Vector2(0f, 208f),
                    new Vector2(800f, 28f),
                    16,
                    Muted);

                // The drifter first, because the first one who can be picked is the one the menu
                // starts on, and they are who the colony scene is built around.
                PlayableCharacter[] roster = CharacterRosterBuilder.LoadAll();

                // Spread from the middle rather than from a fixed left edge, so that adding
                // somebody to the roster moves the row instead of running it off the screen.
                const float CardPitch = 250f;
                float firstCard = -CardPitch * (roster.Length - 1) * 0.5f;

                var cards = new CharacterCardView[roster.Length];
                for (int i = 0; i < roster.Length; i++)
                {
                    float x = firstCard + (i * CardPitch);
                    cards[i] = CreateCharacterCard(
                        root, $"Character Card {i}", new Vector2(x, 76f), roster[i]);
                }

                Text chosen = UiSceneParts.CreateLabel(
                    root, "Chosen", string.Empty, new Vector2(0f, -62f),
                    new Vector2(600f, 28f), 20, Ink);

                // Above START rather than beside it: the two are the same question — which
                // colony are you playing — and the one that keeps a colony alive goes first.
                Button carryOn = UiSceneParts.CreateButton(
                    root, "Continue Button", "CARRY ON", new Vector2(-300f, -186f),
                    new Vector2(260f, 44f), ButtonFill, Ink);

                Button newRun = UiSceneParts.CreateButton(
                    root, "New Run Button", "START", new Vector2(-300f, -242f),
                    new Vector2(260f, 48f), ButtonFill, Ink);
                Button makeOwn = UiSceneParts.CreateButton(
                    root, "Make Own Button", "MAKE YOUR OWN", new Vector2(0f, -242f),
                    new Vector2(260f, 48f), ButtonFill, Ink);
                Button quit = UiSceneParts.CreateButton(
                    root, "Quit Button", "Quit", new Vector2(300f, -242f),
                    new Vector2(260f, 48f), ButtonFill, Muted);

                // The other way of answering the same question, on a screen of its own: the
                // parts the people on the cards were drawn out of, and who they are besides.
                CreateCreator(root);
                if (CreatorToggle != null)
                {
                    var toggled = new SerializedObject(CreatorToggle);
                    toggled.FindProperty("_open").objectReferenceValue = makeOwn;
                    toggled.ApplyModifiedPropertiesWithoutUndo();
                }

                GameObject presenterObject = SceneBuilder.CreateObject(scene, "Main Menu Presenter");
                MainMenuPresenter presenter = presenterObject.AddComponent<MainMenuPresenter>();

                var serialized = new SerializedObject(presenter);
                serialized.FindProperty("_newRunButton").objectReferenceValue = newRun;
                serialized.FindProperty("_continueButton").objectReferenceValue = carryOn;
                serialized.FindProperty("_quitButton").objectReferenceValue = quit;

                // The base, not a zone. A run starts at home and leaves from there one trip at
                // a time, PROJECT.md 4.6 — starting in a zone was the stand-in for a base that
                // had nothing in it to come back to.
                serialized.FindProperty("_firstRunScene").stringValue = GameScenes.Base;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                GameObject selectObject = SceneBuilder.CreateObject(scene, "Character Select");
                CharacterSelectPresenter select =
                    selectObject.AddComponent<CharacterSelectPresenter>();

                var serializedSelect = new SerializedObject(select);
                SerializedProperty rosterProperty = serializedSelect.FindProperty("_roster");
                rosterProperty.arraySize = roster.Length;
                SerializedProperty cardProperty = serializedSelect.FindProperty("_cards");
                cardProperty.arraySize = cards.Length;
                for (int i = 0; i < roster.Length; i++)
                {
                    rosterProperty.GetArrayElementAtIndex(i).objectReferenceValue = roster[i];
                    cardProperty.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
                }

                serializedSelect.FindProperty("_chosenLabel").objectReferenceValue = chosen;
                serializedSelect.FindProperty("_startButton").objectReferenceValue = newRun;
                serializedSelect.ApplyModifiedPropertiesWithoutUndo();

                // Shown as picked in the saved scene too, for the same reason the cards are
                // filled in: the menu is laid out by looking at it, and at rest it should look
                // like what the player will see a frame after it opens.
                for (int i = 0; i < roster.Length; i++)
                {
                    bool first = roster[i] != null && roster[i].Available;
                    cards[i].SetPicked(first);
                    if (first)
                    {
                        chosen.text = roster[i].DisplayName.ToUpperInvariant();
                        break;
                    }
                }
            });

            Debug.Log($"[Scenes] built {ProjectScenes.MainMenu}");
        }

        /// <summary>
        /// Puts the scenes into the build settings, Boot first.
        /// </summary>
        /// <remarks>
        /// Order matters: index 0 is what a built game starts with, and loading a scene by name
        /// only works if it is listed here at all.
        /// </remarks>
        [MenuItem("ZombieGame/Scenes/Register Scenes In Build Settings")]
        public static void RegisterInBuildSettings()
        {
            string[] ordered =
            {
                ProjectScenes.Boot,
                ProjectScenes.MainMenu,
                ProjectScenes.Base,
                ProjectScenes.WorldMap,
                ProjectScenes.Sandbox,
                ProjectScenes.MissionTown,
                ProjectScenes.MissionDepot,
                ProjectScenes.MissionFarm,
                ProjectScenes.MissionCastle,
            };

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in ordered)
            {
                if (File.Exists(path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, enabled: true));
                }
                else
                {
                    Debug.LogWarning($"[Scenes] '{path}' does not exist and was not registered.");
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[Scenes] {scenes.Count} scene(s) in the build settings.");
        }

        private static BalanceConfig GetOrCreateBalanceConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalanceConfigPath);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(BalanceConfigPath)!);
            BalanceConfig created = ScriptableObject.CreateInstance<BalanceConfig>();
            AssetDatabase.CreateAsset(created, BalanceConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Scenes] created {BalanceConfigPath}");
            return created;
        }
    }
}
