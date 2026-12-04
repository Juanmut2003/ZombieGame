#nullable enable
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZombieGame.Core.Rendering;
using ZombieGame.Editor.Art;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The handful of UI objects a scene built from code needs: a canvas, an event system, labels
    /// and buttons.
    /// </summary>
    /// <remarks>
    /// Assembling uGUI by hand is fiddly and easy to get subtly wrong — a missing raycaster, a
    /// canvas that does not scale, an event system that cannot read the new Input System. Doing it
    /// in one place means getting it right once.
    /// TODO: placeholder styling with the built-in font. The pixel font and diegetic framing come
    /// with the UX pass.
    /// </remarks>
    public static class UiSceneParts
    {
        /// <summary>
        /// The design resolution the UI is laid out against — the same one the world renders at, so
        /// a UI pixel and a world pixel are the same size on screen.
        /// </summary>
        public static readonly Vector2 ReferenceResolution =
            new(PixelPerfectSettings.ReferenceWidth, PixelPerfectSettings.ReferenceHeight);

        /// <summary>Creates a screen-space canvas that scales with the window.</summary>
        /// <param name="camera">
        /// The camera the canvas renders through. Required: an Overlay canvas draws straight to
        /// the screen and never appears in a camera's render texture, which would make every
        /// automated screenshot of a menu come back empty.
        /// </param>
        public static Canvas CreateCanvas(Scene scene, Camera camera, string name = "UI Canvas")
        {
            GameObject canvasObject = SceneBuilder.CreateObject(scene, name);

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            // Above everything in the world. Sprites and tilemaps sort in the same default layer,
            // and a HUD at order zero disappears behind whatever wall the character walks past —
            // which is exactly when the player needs to read it.
            canvas.sortingOrder = 1000;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            // The HUD art is drawn at eighteen pixels to the unit, and a nine-slice border is
            // measured in those. Leave this at the default hundred and a two-pixel border is
            // stretched to eleven, which on a bar ten pixels tall is the whole bar.
            scaler.referencePixelsPerUnit = HudArt.PixelsPerUnit;

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Creates the event system that turns input into clicks.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="InputSystemUIInputModule"/>, not the legacy standalone module: the
        /// project runs on the new Input System only, and the old module would silently do
        /// nothing.
        /// </remarks>
        /// <remarks>
        /// Gives back the one the scene already has rather than adding a second. Two event
        /// systems in a scene is not an error Unity raises; it is one that shows up as clicks
        /// landing roughly half the time, and more than one thing in a zone needs clicking now.
        /// </remarks>
        public static EventSystem CreateEventSystem(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                EventSystem existing = root.GetComponentInChildren<EventSystem>(includeInactive: true);
                if (existing != null)
                {
                    return existing;
                }
            }

            GameObject eventSystemObject = SceneBuilder.CreateObject(scene, "EventSystem");
            EventSystem eventSystem = eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
            return eventSystem;
        }

        /// <summary>Creates a text label.</summary>
        public static Text CreateLabel(
            Transform parent,
            string name,
            string content,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize,
            Color colour,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)labelObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = labelObject.AddComponent<Text>();
            text.text = content;

            // The pack's pixel font where it is installed. A HUD drawn at 64 pixels to the tile
            // and then labelled in a smooth system face reads as two games at once.
            text.font = HudArt.PixelFont()
                        ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = colour;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            // A label is not a control. Taking clicks was Unity's default rather than anybody's
            // decision, and in the base it cost a quarter of the plot: the colony roster is a
            // 470 by 200 box of mostly empty air in the top right, and while the pointer was
            // anywhere inside it the plot was told the mouse was on the HUD. The ghost reads the
            // ground under the cursor and so still showed green, and the click went nowhere.
            // Anything that really is pressable says so itself — a button has its own
            // background, and the task card has its sheet of paper.
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Creates a bar pinned to the bottom-left corner and returns the part that fills it.
        /// </summary>
        /// <remarks>
        /// Anchored to the corner rather than positioned by hand, so it stays where it belongs at
        /// any window size. The fill is a plain image resized by its anchors; see
        /// <c>StaminaBarPresenter</c> for why it is not a filled image.
        /// </remarks>
        /// <param name="parent">The canvas the bar belongs to.</param>
        /// <param name="name">Name of the bar's root object.</param>
        /// <param name="size">Width and height of the bar in reference pixels.</param>
        /// <param name="margin">Distance from the bottom-left corner of the screen.</param>
        /// <param name="trackColour">The empty bar behind the fill.</param>
        /// <param name="fillColour">Starting colour of the fill.</param>
        public static Image CreateCornerBar(
            Transform parent,
            string name,
            Vector2 size,
            Vector2 margin,
            Color trackColour,
            Color fillColour)
        {
            var barObject = new GameObject(name, typeof(RectTransform));
            barObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)barObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = margin;
            rect.sizeDelta = size;

            Image track = barObject.AddComponent<Image>();
            track.color = trackColour;
            track.raycastTarget = false;

            // The pack's own track and fill, stretched by their nine-slice borders so the ends
            // keep their shape at any width. Without the art both stay flat rectangles, which is
            // what the HUD looked like before.
            Sprite? trackSprite = HudArt.BarTrack();
            if (trackSprite is not null)
            {
                track.sprite = trackSprite;
                track.type = Image.Type.Sliced;
                track.color = Color.white;
            }

            var fillObject = new GameObject($"{name} Fill", typeof(RectTransform));
            fillObject.transform.SetParent(barObject.transform, worldPositionStays: false);

            var fillRect = (RectTransform)fillObject.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = Vector2.zero;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fill = fillObject.AddComponent<Image>();
            fill.color = fillColour;
            fill.raycastTarget = false;

            Sprite? fillSprite = HudArt.BarFill();
            if (fillSprite is not null)
            {
                fill.sprite = fillSprite;
                fill.type = Image.Type.Sliced;
            }

            // Inset, so the track reads as a frame with something inside it rather than as a
            // second bar behind the first.
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            return fill;
        }

        /// <summary>
        /// Creates a bar pinned to the top middle of the screen and returns its fill.
        /// </summary>
        /// <remarks>
        /// The corner is where the player's own numbers go, and this is not one of them: it
        /// belongs to whatever is trying to kill them, so it is drawn where they are already
        /// looking instead of where they check between fights.
        /// Returns the fill, and hands back the bar's root in <paramref name="panel"/>, which
        /// is what gets switched off when there is nothing to show.
        /// </remarks>
        /// <param name="parent">The canvas the bar belongs to.</param>
        /// <param name="name">Name of the bar's root object.</param>
        /// <param name="size">Width and height of the bar in reference pixels.</param>
        /// <param name="top">How far below the top edge it hangs.</param>
        /// <param name="trackColour">The empty bar behind the fill.</param>
        /// <param name="fillColour">Starting colour of the fill.</param>
        /// <param name="panel">The root to switch off when the bar is not wanted.</param>
        public static Image CreateTopBar(
            Transform parent,
            string name,
            Vector2 size,
            float top,
            Color trackColour,
            Color fillColour,
            out GameObject panel)
        {
            var barObject = new GameObject(name, typeof(RectTransform));
            barObject.transform.SetParent(parent, worldPositionStays: false);
            panel = barObject;

            var rect = (RectTransform)barObject.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = size;

            Image track = barObject.AddComponent<Image>();
            track.color = trackColour;
            track.raycastTarget = false;

            Sprite? trackSprite = HudArt.BarTrack();
            if (trackSprite is not null)
            {
                track.sprite = trackSprite;
                track.type = Image.Type.Sliced;
                track.color = Color.white;
            }

            var fillObject = new GameObject($"{name} Fill", typeof(RectTransform));
            fillObject.transform.SetParent(barObject.transform, worldPositionStays: false);

            var fillRect = (RectTransform)fillObject.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = Vector2.zero;

            Image fill = fillObject.AddComponent<Image>();
            fill.color = fillColour;
            fill.raycastTarget = false;

            Sprite? fillSprite = HudArt.BarFill();
            if (fillSprite is not null)
            {
                fill.sprite = fillSprite;
                fill.type = Image.Type.Sliced;
            }

            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            return fill;
        }

        /// <summary>Space kept between a button's label and its edge, on each side.</summary>
        private const float ButtonPadding = 14f;

        /// <summary>
        /// The size a button's label is set at.
        /// </summary>
        /// <remarks>
        /// Three times a seven-pixel body, so the face lands on whole screen pixels.
        /// Four times reads as a headline rather than a control beside a HUD set at twice.
        /// </remarks>
        private const int ButtonText = 21;

        /// <summary>Creates a button with a centred label and returns it.</summary>
        /// <param name="size">
        /// The button's smallest size. It is widened if the label does not fit, never narrowed.
        /// </param>
        /// <param name="widestLabel">
        /// The longest text this button will ever show, when that is not <paramref name="label"/>.
        /// A button measured against the text it starts with is the wrong width for every other
        /// text a presenter puts on it later.
        /// </param>
        /// <param name="pivot">
        /// Which point of the button <paramref name="anchoredPosition"/> places. The default
        /// centres it; a pivot on an edge pins that edge, so a button that has to grow grows away
        /// from it rather than over whatever sits on that side.
        /// </param>
        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition,
            Vector2 size,
            Color background,
            Color labelColour,
            string? widestLabel = null,
            Vector2? pivot = null)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform));
            buttonObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)buttonObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image image = buttonObject.AddComponent<Image>();
            image.color = background;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            Text text = CreateLabel(
                buttonObject.transform,
                $"{name} Label",
                label,
                Vector2.zero,
                size,
                ButtonText,
                labelColour);
            text.raycastTarget = false;

            // The background is sized to the text rather than the text fitted into the
            // background: labels here overflow instead of wrapping, so a button narrower than its
            // label does not clip the ends, it lets them run out over the HUD on both sides.
            var grown = new Vector2(
                Mathf.Max(size.x, WidthNeededFor(text, widestLabel ?? label)),
                size.y);

            rect.sizeDelta = grown;
            ((RectTransform)text.transform).sizeDelta = grown;

            return button;
        }

        /// <summary>
        /// How wide a button has to be for <paramref name="content"/> to sit inside it.
        /// </summary>
        /// <remarks>
        /// Measured from the font the label actually uses rather than estimated from the character
        /// count, which is only right for a fixed-width face. Returns zero when the text generator
        /// has nothing to say — an empty label, or a font that failed to load — leaving the caller
        /// with the width it asked for.
        /// </remarks>
        private static float WidthNeededFor(Text label, string content)
        {
            string shown = label.text;
            label.text = content;
            float preferred = label.preferredWidth;
            label.text = shown;

            return preferred <= 0f ? 0f : preferred + (ButtonPadding * 2f);
        }

        /// <summary>
        /// Creates a box the player can type into, with a prompt showing while it is empty.
        /// </summary>
        /// <remarks>
        /// The legacy <see cref="InputField"/> rather than TextMeshPro's, because everything
        /// else on this canvas is a legacy <see cref="Text"/> drawn in the pack's pixel font,
        /// and one field in a different text stack would be one field in a different game.
        /// </remarks>
        /// <param name="parent">What the field hangs under.</param>
        /// <param name="name">Name of the field's object.</param>
        /// <param name="prompt">What stands in the box while it is empty.</param>
        /// <param name="anchoredPosition">Where the box sits.</param>
        /// <param name="size">How big the box is.</param>
        /// <param name="fontSize">Size of the typed text.</param>
        /// <param name="background">The box behind the text.</param>
        /// <param name="ink">Colour of the typed text.</param>
        /// <param name="faded">Colour of the prompt.</param>
        public static InputField CreateInput(
            Transform parent,
            string name,
            string prompt,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize,
            Color background,
            Color ink,
            Color faded)
        {
            var fieldObject = new GameObject(name, typeof(RectTransform));
            fieldObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)fieldObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image box = fieldObject.AddComponent<Image>();
            box.color = background;

            Text placeholder = CreateLabel(
                fieldObject.transform, $"{name} Prompt", prompt,
                Vector2.zero, size, fontSize, faded);
            placeholder.raycastTarget = false;

            Text typed = CreateLabel(
                fieldObject.transform, $"{name} Text", string.Empty,
                Vector2.zero, size, fontSize, ink);
            typed.raycastTarget = false;
            typed.supportRichText = false;

            InputField field = fieldObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = typed;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }
    }
}
