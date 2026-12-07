#nullable enable
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Base;
using ZombieGame.UI;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The panel down the side of the screen listing what can go on a lot.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Built here rather than by hand for the same reason the build bar is: a
    /// column of identical rows whose spacing has to come out even at any catalogue length, and
    /// a column like that laid out with a mouse is a column that drifts.
    /// A row is wide and short where a bar slot is square: the panel has the height of the
    /// screen to work with and none of its width, so the picture sits beside the name instead of
    /// above it. The view is the bar's <see cref="BuildSlotView"/> all the same — what a slot
    /// says is one answer in both menus.
    /// </remarks>
    internal static class LotShelfParts
    {
        /// <summary>How big one row is, in reference pixels.</summary>
        private static readonly Vector2 Row = new(168f, 34f);

        /// <summary>The gap between two rows.</summary>
        private const float Gutter = 4f;

        /// <summary>How tall the line naming the lot is.</summary>
        private const float HeaderHeight = 20f;

        /// <summary>How far in from the left edge the panel sits.</summary>
        private const float Margin = 16f;

        /// <summary>The padding inside the panel's plate.</summary>
        private const float Padding = 6f;

        private static readonly Color Plate = new(0.09f, 0.1f, 0.1f, 0.82f);
        private static readonly Color Ink = new(0.74f, 0.75f, 0.71f, 1f);
        private static readonly Color Coin = new(0.78f, 0.72f, 0.46f, 1f);

        /// <summary>
        /// Puts the panel into a HUD layer and wires it to the placer.
        /// </summary>
        /// <param name="parent">The layer it belongs to — the daytime HUD.</param>
        /// <param name="placer">Who holds the building and knows which lot is open.</param>
        internal static LotShelfPresenter Create(Transform parent, BuildPlacer placer)
        {
            placer.SortTheShelves();
            BuildingDefinition[] catalogue = placer.OnALot;
            int count = catalogue.Length;

            float inside = HeaderHeight + (count * (Row.y + Gutter));

            // Down the left edge, vertically centred: the stores sit in the top corner and the
            // build bar across the bottom, so the middle of the left side is the one stretch of
            // screen the colony's own panels leave alone.
            var panelObject = new GameObject("Lot Shelf", typeof(RectTransform));
            panelObject.transform.SetParent(parent, worldPositionStays: false);

            var panelRect = (RectTransform)panelObject.transform;
            panelRect.anchorMin = new Vector2(0f, 0.5f);
            panelRect.anchorMax = new Vector2(0f, 0.5f);
            panelRect.pivot = new Vector2(0f, 0.5f);
            panelRect.anchoredPosition = new Vector2(Margin, 0f);
            panelRect.sizeDelta = new Vector2(Row.x + (Padding * 2f), inside + (Padding * 2f));

            Image plate = panelObject.AddComponent<Image>();
            plate.color = Plate;

            // The top of the inside of the plate, measured from the middle, so the rows hang off
            // the header whatever the catalogue length.
            float top = inside * 0.5f;

            Text header = UiSceneParts.CreateLabel(
                panelObject.transform,
                "Header",
                "LOT",
                anchoredPosition: new Vector2(0f, top - (HeaderHeight * 0.5f)),
                size: new Vector2(Row.x, HeaderHeight),
                fontSize: 10,
                colour: Ink);

            header.raycastTarget = false;

            var rows = new BuildSlotView[count];
            for (int i = 0; i < count; i++)
            {
                float y = top - HeaderHeight - (Row.y * 0.5f) - (i * (Row.y + Gutter));
                rows[i] = CreateRow(panelObject.transform, i, y, catalogue[i]);
            }

            var presenterObject = new GameObject("Lot Shelf Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            LotShelfPresenter presenter = presenterObject.AddComponent<LotShelfPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_placer").objectReferenceValue = placer;
            serialized.FindProperty("_panel").objectReferenceValue = panelObject;
            serialized.FindProperty("_header").objectReferenceValue = header;

            SerializedProperty column = serialized.FindProperty("_rows");
            column.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                column.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Shut in the saved scene: nothing is open until a lot is pressed.
            panelObject.SetActive(false);
            return presenter;
        }

        /// <summary>One row: a picture on the left, the name and the price beside it.</summary>
        private static BuildSlotView CreateRow(
            Transform parent, int index, float y, BuildingDefinition? what)
        {
            var rowObject = new GameObject($"Lot Row {index + 1}", typeof(RectTransform));
            rowObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)rowObject.transform;
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = Row;

            Image plate = rowObject.AddComponent<Image>();
            plate.color = Plate;

            Button button = rowObject.AddComponent<Button>();
            button.targetGraphic = plate;

            var artObject = new GameObject("Art", typeof(RectTransform));
            artObject.transform.SetParent(rowObject.transform, worldPositionStays: false);

            var artRect = (RectTransform)artObject.transform;
            artRect.anchoredPosition = new Vector2((Row.x - 34f) * -0.5f, 0f);
            artRect.sizeDelta = new Vector2(30f, 26f);

            BuildOffer offer = BuildBar.Offer(what, null);

            Image art = artObject.AddComponent<Image>();
            art.raycastTarget = false;
            art.preserveAspect = true;
            art.sprite = offer.Art;

            // An Image with no sprite draws as a white rectangle.
            art.enabled = offer.Art != null;

            // The name on the upper line and the price under it, both set from the left so a
            // long name and a short one start in the same place.
            Text title = UiSceneParts.CreateLabel(
                rowObject.transform,
                "Title",
                offer.Title,
                anchoredPosition: new Vector2(14f, 6f),
                size: new Vector2(Row.x - 44f, 12f),
                fontSize: 9,
                colour: Ink,
                alignment: TextAnchor.MiddleLeft);

            Text price = UiSceneParts.CreateLabel(
                rowObject.transform,
                "Price",
                offer.Price,
                anchoredPosition: new Vector2(14f, -7f),
                size: new Vector2(Row.x - 44f, 12f),
                fontSize: 9,
                colour: Coin,
                alignment: TextAnchor.MiddleLeft);

            title.raycastTarget = false;
            price.raycastTarget = false;

            BuildSlotView view = rowObject.AddComponent<BuildSlotView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_plate").objectReferenceValue = plate;
            serialized.FindProperty("_art").objectReferenceValue = art;
            serialized.FindProperty("_title").objectReferenceValue = title;
            serialized.FindProperty("_price").objectReferenceValue = price;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }
    }
}
