#nullable enable
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Editor.Art;
using ZombieGame.UI;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The sheet of paper the player's tasks are written on, built out of flat images.
    /// </summary>
    /// <remarks>
    /// A card rather than a line of text, because the colony's orders and a run's objectives are
    /// the one part of the HUD the player reads rather than glances at, and a list that looks
    /// like something somebody wrote down is read. It is pinned by its top-left corner so it can
    /// grow downwards as lines appear instead of walking up the screen.
    /// Composed from plain rectangles — two offset shadows, a dark border, paper inside it —
    /// rather than from a nine-sliced sprite: the card changes height every time a line is
    /// added, and a stretched one-pixel border thickens as it stretches.
    /// </remarks>
    public static class TaskCardParts
    {
        private const string UiSprites = "Assets/_Project/Art/Sprites/UI";

        /// <summary>Paper, border and the pencil it is written in.</summary>
        private static readonly Color Paper = new(0.867f, 0.816f, 0.682f, 1f);
        private static readonly Color Border = new(0.16f, 0.13f, 0.11f, 1f);
        private static readonly Color Ink = new(0.18f, 0.15f, 0.12f, 1f);

        /// <summary>Two shadows rather than one, which is what makes it look like paper.</summary>
        private static readonly Color NearShadow = new(0f, 0f, 0f, 0.3f);
        private static readonly Color FarShadow = new(0f, 0f, 0f, 0.16f);

        /// <summary>The dotted rules, which are the same ink held back.</summary>
        private static readonly Color Rule = new(0.18f, 0.15f, 0.12f, 0.45f);

        /// <summary>Thickness of the dark edge around the paper.</summary>
        private const float Edge = 3f;

        /// <summary>Paper left clear on the left and right of every line.</summary>
        private const float SidePadding = 10f;

        /// <summary>Height of the heading block, measured from the top of the paper.</summary>
        private const float HeadingHeight = 30f;

        /// <summary>Height of one line.</summary>
        private const float RowHeight = 20f;

        /// <summary>Paper left below the last line.</summary>
        private const float BottomPadding = 8f;

        /// <summary>How wide the right-hand count on a line may be.</summary>
        private const float DetailWidth = 70f;

        /// <summary>Side of the tick box.</summary>
        private const float BoxSide = 12f;

        /// <summary>
        /// Builds a card and its rows, and gives back the view that writes to them.
        /// </summary>
        /// <param name="canvas">The HUD the card hangs off.</param>
        /// <param name="name">Name of the card's root object in the scene.</param>
        /// <param name="heading">What the heading says before anything has been published.</param>
        /// <param name="corner">
        /// Where the card's top-left corner sits, measured in from the top-left of the screen.
        /// </param>
        /// <param name="width">How wide the paper is.</param>
        /// <param name="rows">How many lines the card can ever show.</param>
        /// <param name="fontSize">Size of a line's text. The heading is set two points larger.</param>
        public static TaskCardView CreateCard(
            Canvas canvas,
            string name,
            string heading,
            Vector2 corner,
            float width,
            int rows,
            int fontSize)
        {
            int many = Mathf.Max(1, rows);

            var cardObject = new GameObject(name, typeof(RectTransform));
            cardObject.transform.SetParent(canvas.transform, worldPositionStays: false);

            var card = (RectTransform)cardObject.transform;
            card.anchorMin = new Vector2(0f, 1f);
            card.anchorMax = new Vector2(0f, 1f);
            card.pivot = new Vector2(0f, 1f);
            card.anchoredPosition = new Vector2(corner.x, -corner.y);
            card.sizeDelta = new Vector2(
                width, HeadingHeight + (many * RowHeight) + BottomPadding);

            // Furthest first: children draw in order, so the shadows have to be laid down before
            // the paper that casts them.
            Stretch(cardObject.transform, "Card Shadow Far", FarShadow, new Vector2(7f, -7f));
            Stretch(cardObject.transform, "Card Shadow Near", NearShadow, new Vector2(3f, -3f));
            Stretch(cardObject.transform, "Card Border", Border, Vector2.zero);

            // The paper takes clicks — not because anything on it is clickable, but because the
            // plot behind it is: a building placed through a sheet of paper is a building the
            // player did not mean to place.
            Stretch(cardObject.transform, "Card Paper", Paper, Vector2.zero, inset: Edge)
                .raycastTarget = true;

            Text headingText = CreateText(
                cardObject.transform,
                "Card Heading",
                heading,
                fontSize + 2,
                Ink,
                TextAnchor.MiddleLeft);

            var headingRect = (RectTransform)headingText.transform;
            headingRect.anchorMin = new Vector2(0f, 1f);
            headingRect.anchorMax = new Vector2(0f, 1f);
            headingRect.pivot = new Vector2(0f, 1f);
            headingRect.anchoredPosition = new Vector2(SidePadding, -8f);
            headingRect.sizeDelta = new Vector2(width - (SidePadding * 2f), 20f);

            Text countText = CreateText(
                cardObject.transform,
                "Card Count",
                string.Empty,
                fontSize,
                Ink,
                TextAnchor.MiddleRight);

            var countRect = (RectTransform)countText.transform;
            countRect.anchorMin = new Vector2(1f, 1f);
            countRect.anchorMax = new Vector2(1f, 1f);
            countRect.pivot = new Vector2(1f, 1f);
            countRect.anchoredPosition = new Vector2(-SidePadding, -8f);
            countRect.sizeDelta = new Vector2(DetailWidth, 20f);

            // The heading is the fold button. No extra control for it: the whole strip across
            // the top of the card is the biggest, most obvious thing to click on it, and a card
            // that folds is a card the player can keep out of the way of the plot.
            Button fold = HeadingButton(cardObject.transform, width);

            // The rule under the heading is solid, not dotted: it separates the title of the list
            // from the list, where the dotted ones separate one line from the next.
            CreateRule(
                cardObject.transform,
                "Card Heading Rule",
                dotted: false,
                top: HeadingHeight - 8f,
                width: width - (SidePadding * 2f));

            var built = new TaskCardRow[many];
            for (int i = 0; i < many; i++)
            {
                built[i] = CreateRow(cardObject.transform, i, width, fontSize);
            }

            TaskCardView view = cardObject.AddComponent<TaskCardView>();

            var serialized = new SerializedObject(view);
            serialized.FindProperty("_card").objectReferenceValue = card;
            serialized.FindProperty("_heading").objectReferenceValue = headingText;
            serialized.FindProperty("_count").objectReferenceValue = countText;
            serialized.FindProperty("_fold").objectReferenceValue = fold;
            serialized.FindProperty("_headingHeight").floatValue = HeadingHeight;
            serialized.FindProperty("_rowHeight").floatValue = RowHeight;
            serialized.FindProperty("_bottomPadding").floatValue = BottomPadding;

            SerializedProperty list = serialized.FindProperty("_rows");
            list.arraySize = many;
            for (int i = 0; i < many; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = built[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>
        /// One line: a tick box, what to do, what it stands at, and the rule under it.
        /// </summary>
        /// <remarks>
        /// The row is placed here only so the card saved into the scene file looks right before
        /// anything has run; the view moves it when it writes to it, because where a line sits
        /// depends on how many lines there are.
        /// </remarks>
        private static TaskCardRow CreateRow(
            Transform card, int index, float cardWidth, int fontSize)
        {
            float inner = cardWidth - (SidePadding * 2f);

            var rowObject = new GameObject($"Card Row {index + 1}", typeof(RectTransform));
            rowObject.transform.SetParent(card, worldPositionStays: false);

            var rect = (RectTransform)rowObject.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(
                SidePadding, -(HeadingHeight + (index * RowHeight)));
            rect.sizeDelta = new Vector2(inner, RowHeight);

            var boxObject = new GameObject("Box", typeof(RectTransform));
            boxObject.transform.SetParent(rowObject.transform, worldPositionStays: false);

            var boxRect = (RectTransform)boxObject.transform;
            boxRect.anchorMin = new Vector2(0f, 1f);
            boxRect.anchorMax = new Vector2(0f, 1f);
            boxRect.pivot = new Vector2(0f, 1f);
            boxRect.anchoredPosition = new Vector2(0f, -4f);
            boxRect.sizeDelta = new Vector2(BoxSide, BoxSide);

            Image box = boxObject.AddComponent<Image>();
            box.color = Ink;
            box.raycastTarget = false;

            Sprite? open = UiSprite("ui_task_box");
            Sprite? ticked = UiSprite("ui_task_box_ticked");
            if (open == null || ticked == null)
            {
                Debug.LogWarning(
                    "[HUD] no tick box sprites; the task card's boxes will be solid squares.");
            }
            else
            {
                box.sprite = open;
            }

            Text title = CreateText(
                rowObject.transform,
                "Title",
                string.Empty,
                fontSize,
                Ink,
                TextAnchor.MiddleLeft);

            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(BoxSide + 8f, 0f);
            titleRect.sizeDelta = new Vector2(
                inner - BoxSide - 8f - DetailWidth, RowHeight - 4f);

            Text detail = CreateText(
                rowObject.transform,
                "Detail",
                string.Empty,
                fontSize,
                Ink,
                TextAnchor.MiddleRight);

            var detailRect = (RectTransform)detail.transform;
            detailRect.anchorMin = new Vector2(1f, 1f);
            detailRect.anchorMax = new Vector2(1f, 1f);
            detailRect.pivot = new Vector2(1f, 1f);
            detailRect.anchoredPosition = Vector2.zero;
            detailRect.sizeDelta = new Vector2(DetailWidth, RowHeight - 4f);

            Image rule = CreateRule(
                rowObject.transform, "Rule", dotted: true, top: RowHeight - 2f, width: inner);

            TaskCardRow row = rowObject.AddComponent<TaskCardRow>();

            var serialized = new SerializedObject(row);
            serialized.FindProperty("_box").objectReferenceValue = box;
            serialized.FindProperty("_title").objectReferenceValue = title;
            serialized.FindProperty("_detail").objectReferenceValue = detail;
            serialized.FindProperty("_rule").objectReferenceValue = rule;
            serialized.FindProperty("_open").objectReferenceValue = open;
            serialized.FindProperty("_ticked").objectReferenceValue = ticked;
            serialized.FindProperty("_ink").colorValue = Ink;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return row;
        }

        /// <summary>
        /// The strip across the top of the card, as something to click.
        /// </summary>
        /// <remarks>
        /// Invisible on purpose — the heading is already drawn, and a button frame around it
        /// would make the card look like a window rather than a piece of paper. It still takes
        /// clicks, because an <see cref="Image"/> with no colour in it is still a target.
        /// </remarks>
        private static Button HeadingButton(Transform card, float width)
        {
            var buttonObject = new GameObject("Card Heading Button", typeof(RectTransform));
            buttonObject.transform.SetParent(card, worldPositionStays: false);

            var rect = (RectTransform)buttonObject.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, HeadingHeight);

            Image surface = buttonObject.AddComponent<Image>();
            surface.color = new Color(1f, 1f, 1f, 0f);
            surface.raycastTarget = true;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.transition = Selectable.Transition.None;
            return button;
        }

        /// <summary>A horizontal rule, dotted or solid, hung a given distance below the top.</summary>
        private static Image CreateRule(
            Transform parent, string name, bool dotted, float top, float width)
        {
            var ruleObject = new GameObject(name, typeof(RectTransform));
            ruleObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)ruleObject.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, 2f);

            Image image = ruleObject.AddComponent<Image>();
            image.color = dotted ? Rule : Border;
            image.raycastTarget = false;

            if (!dotted)
            {
                return image;
            }

            Sprite? dots = UiSprite("ui_task_rule");
            if (dots == null)
            {
                // A solid hairline instead. Readable, just not paper.
                return image;
            }

            image.sprite = dots;
            image.type = Image.Type.Tiled;
            return image;
        }

        /// <summary>A rectangle filling its parent, optionally offset or inset.</summary>
        private static Image Stretch(
            Transform parent, string name, Color colour, Vector2 offset, float inset = 0f)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)imageObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(offset.x + inset, offset.y + inset);
            rect.offsetMax = new Vector2(offset.x - inset, offset.y - inset);

            Image image = imageObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// A label in the HUD's own face.
        /// </summary>
        /// <remarks>
        /// Anchors are left to the caller: everything on the card is placed from its top-left
        /// corner, which is the one thing <see cref="UiSceneParts.CreateLabel"/> does not do.
        /// </remarks>
        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color colour,
            TextAnchor alignment)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, worldPositionStays: false);

            Text text = labelObject.AddComponent<Text>();
            text.text = content;
            text.font = HudArt.PixelFont()
                        ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = colour;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite? UiSprite(string file) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSprites}/{file}.png");
    }
}
