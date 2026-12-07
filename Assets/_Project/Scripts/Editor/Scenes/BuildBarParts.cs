#nullable enable
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Base;
using ZombieGame.UI;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The hammer at the edge of the screen and the shelf of buildings it opens.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Built here rather than by hand in the scene for the usual reason: it is
    /// a row of a dozen identical plates whose spacing has to come out even at any catalogue
    /// length, and a row like that laid out with a mouse is a row that drifts.
    /// </remarks>
    internal static class BuildBarParts
    {
        /// <summary>How big one slot is, in reference pixels.</summary>
        private static readonly Vector2 Slot = new(74f, 66f);

        /// <summary>How big the hammer button is.</summary>
        private static readonly Vector2 Hammer = new(48f, 48f);

        /// <summary>The gap between two slots.</summary>
        private const float Gutter = 5f;

        /// <summary>
        /// How far down the screen the row sits.
        /// </summary>
        /// <remarks>
        /// Above the two buttons at the bottom right and the two lines of help under them, not
        /// across them: the bottom of this HUD is already three rows deep, and a shelf dropped
        /// on top of it would cover END DAY.
        /// </remarks>
        private const float RowHeight = -118f;

        private static readonly Color Plate = new(0.09f, 0.1f, 0.1f, 0.82f);
        private static readonly Color Ink = new(0.74f, 0.75f, 0.71f, 1f);
        private static readonly Color Coin = new(0.78f, 0.72f, 0.46f, 1f);

        /// <summary>
        /// Puts the hammer and the shelf into a HUD layer and wires them to the placer.
        /// </summary>
        /// <param name="parent">The layer they belong to — the daytime HUD.</param>
        /// <param name="placer">Who holds the building that is in hand.</param>
        internal static BuildBarPresenter Create(Transform parent, BuildPlacer placer)
        {
            // Down the right edge, vertically centred: the one part of the screen the colony's
            // own panels do not use, and far enough from the plot that reaching for it is never
            // a click on the ground.
            var hammerObject = new GameObject("Build Hammer", typeof(RectTransform));
            hammerObject.transform.SetParent(parent, worldPositionStays: false);

            var hammerRect = (RectTransform)hammerObject.transform;
            hammerRect.anchorMin = new Vector2(1f, 0.5f);
            hammerRect.anchorMax = new Vector2(1f, 0.5f);
            hammerRect.pivot = new Vector2(1f, 0.5f);
            hammerRect.anchoredPosition = new Vector2(-18f, 0f);
            hammerRect.sizeDelta = Hammer;

            Image hammerPlate = hammerObject.AddComponent<Image>();
            hammerPlate.color = Plate;
            Button hammer = hammerObject.AddComponent<Button>();
            hammer.targetGraphic = hammerPlate;

            var toolObject = new GameObject("Tool", typeof(RectTransform));
            toolObject.transform.SetParent(hammerObject.transform, worldPositionStays: false);

            var toolRect = (RectTransform)toolObject.transform;
            toolRect.anchoredPosition = Vector2.zero;
            toolRect.sizeDelta = new Vector2(32f, 32f);

            Image tool = toolObject.AddComponent<Image>();
            tool.sprite = Art("ui_hammer");
            tool.raycastTarget = false;
            tool.preserveAspect = true;

            // The shelf itself, which is only a parent: switching it off is how the bar closes,
            // so nothing that matters may live outside it.
            var barObject = new GameObject("Build Bar", typeof(RectTransform));
            barObject.transform.SetParent(parent, worldPositionStays: false);

            var barRect = (RectTransform)barObject.transform;
            barRect.anchorMin = new Vector2(0.5f, 0.5f);
            barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = Vector2.zero;

            // Only what may go anywhere. The lot buildings are the side panel's, which
            // LotShelfParts builds. PROJECT.md 4.2.5.
            placer.SortTheShelves();
            int count = placer.Anywhere.Length;
            var slots = new BuildSlotView[count];
            for (int i = 0; i < count; i++)
            {
                slots[i] = CreateSlot(barObject.transform, i, count, placer.Anywhere[i]);
            }

            var presenterObject = new GameObject("Build Bar Presenter", typeof(RectTransform));
            presenterObject.transform.SetParent(parent, worldPositionStays: false);
            BuildBarPresenter presenter = presenterObject.AddComponent<BuildBarPresenter>();

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_placer").objectReferenceValue = placer;
            serialized.FindProperty("_hammer").objectReferenceValue = hammer;
            serialized.FindProperty("_hammerPlate").objectReferenceValue = hammerPlate;
            serialized.FindProperty("_bar").objectReferenceValue = barObject;

            SerializedProperty row = serialized.FindProperty("_slots");
            row.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                row.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            barObject.SetActive(false);
            return presenter;
        }

        /// <summary>One plate with a picture, a name and a price on it.</summary>
        /// <remarks>
        /// Filled in here as well as at runtime. The catalogue is known while the scene is being
        /// built, so the saved scene shows the shelf as the player will see it rather than as a
        /// row of blank plates that only becomes a menu once somebody presses play.
        /// </remarks>
        private static BuildSlotView CreateSlot(
            Transform parent, int index, int count, BuildingDefinition? what)
        {
            // Centred as a row: the middle of the row sits in the middle of the screen whatever
            // the catalogue length turns out to be, so adding a building shifts the row rather
            // than pushing the last slot off the edge.
            float x = (index - ((count - 1) / 2f)) * (Slot.x + Gutter);

            var slotObject = new GameObject($"Build Slot {index + 1}", typeof(RectTransform));
            slotObject.transform.SetParent(parent, worldPositionStays: false);

            var rect = (RectTransform)slotObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, RowHeight);
            rect.sizeDelta = Slot;

            Image plate = slotObject.AddComponent<Image>();
            plate.color = Plate;

            Button button = slotObject.AddComponent<Button>();
            button.targetGraphic = plate;

            var artObject = new GameObject("Art", typeof(RectTransform));
            artObject.transform.SetParent(slotObject.transform, worldPositionStays: false);

            var artRect = (RectTransform)artObject.transform;
            artRect.anchoredPosition = new Vector2(0f, 11f);
            artRect.sizeDelta = new Vector2(48f, 34f);

            BuildOffer offer = BuildBar.Offer(what, null);

            Image art = artObject.AddComponent<Image>();
            art.raycastTarget = false;
            art.preserveAspect = true;
            art.sprite = offer.Art;

            // An Image with no sprite draws as a white rectangle, which is what the shelf looked
            // like before: ten blank plates with a blank slip on each.
            art.enabled = offer.Art != null;

            Text title = UiSceneParts.CreateLabel(
                slotObject.transform,
                "Title",
                offer.Title,
                anchoredPosition: new Vector2(0f, -15f),
                size: new Vector2(Slot.x, 14f),
                fontSize: 9,
                colour: Ink);

            Text price = UiSceneParts.CreateLabel(
                slotObject.transform,
                "Price",
                offer.Price,
                anchoredPosition: new Vector2(0f, -26f),
                size: new Vector2(Slot.x, 14f),
                fontSize: 9,
                colour: Coin);

            title.raycastTarget = false;
            price.raycastTarget = false;

            BuildSlotView view = slotObject.AddComponent<BuildSlotView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_plate").objectReferenceValue = plate;
            serialized.FindProperty("_art").objectReferenceValue = art;
            serialized.FindProperty("_title").objectReferenceValue = title;
            serialized.FindProperty("_price").objectReferenceValue = price;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static Sprite? Art(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"Assets/_Project/Art/Sprites/UI/{name}.png");

            if (sprite == null)
            {
                Debug.LogWarning($"[Base] no '{name}' sprite; the build button will be blank.");
            }

            return sprite;
        }
    }
}
