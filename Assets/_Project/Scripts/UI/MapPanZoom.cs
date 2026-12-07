#nullable enable
using UnityEngine;
using UnityEngine.EventSystems;

namespace ZombieGame.UI
{
    /// <summary>
    /// The hand on the map: the wheel zooms, a held button drags.
    /// </summary>
    /// <remarks>
    /// Sits on the window the map is seen through and does nothing itself — it turns pointer
    /// events into <see cref="WorldMapPresenter.ZoomBy"/> and
    /// <see cref="WorldMapPresenter.DragBy"/>, which own the view. Written as event handlers
    /// rather than as a component reading the mouse because the event system already knows
    /// which window the cursor is over, which panel is in front of it and where the pointer
    /// went down; a component polling the mouse would drag the map while the player is using
    /// the trip panel.
    /// A pin is a button and buttons do not handle dragging, so a drag that starts on one still
    /// reaches this. It does also pick that place, which is the price of pins the map can be
    /// dragged by.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MapPanZoom : MonoBehaviour, IScrollHandler, IDragHandler
    {
        [Tooltip("The map this moves.")]
        [SerializeField]
        private WorldMapPresenter? _map;

        /// <summary>Leans the map in or out about the cursor.</summary>
        public void OnScroll(PointerEventData eventData)
        {
            if (_map == null || eventData == null)
            {
                return;
            }

            // Platforms disagree about what a notch is worth: a mouse reports whole steps and a
            // trackpad a stream of small ones. Capped at a notch so one flick of a wheel is one
            // step whatever it says, and a fraction stays a fraction.
            float notches = Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f);
            _map.ZoomBy(notches, Cursor(eventData));
        }

        /// <summary>Drags the map under the cursor.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (_map == null || eventData == null
                || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _map.DragBy(eventData.delta);
        }

        /// <summary>Where the cursor is in the window, measured from its middle.</summary>
        private Vector2 Cursor(PointerEventData eventData)
        {
            var rect = (RectTransform)transform;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 local)
                ? local - rect.rect.center
                : Vector2.zero;
        }
    }
}
