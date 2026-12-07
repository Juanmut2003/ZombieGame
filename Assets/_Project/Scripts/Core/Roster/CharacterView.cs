#nullable enable
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>Which of the four drawn views a figure is showing.</summary>
    public enum CharacterView
    {
        /// <summary>Facing the camera.</summary>
        Front = 0,

        /// <summary>Walking away from the camera.</summary>
        Back = 1,

        /// <summary>Walking left.</summary>
        Left = 2,

        /// <summary>Walking right.</summary>
        Right = 3,
    }

    /// <summary>
    /// Turning a direction into a view, and a view into the drawings for it.
    /// </summary>
    /// <remarks>
    /// Lives here rather than on the component that shows a sprite because a figure built out
    /// of parts has three sprites to show and all of them have to answer the same way. One
    /// reading of the direction, used by the body that moves and by every layer hung off it, is
    /// what keeps a head from looking left while the legs walk right.
    /// </remarks>
    public static class CharacterViews
    {
        /// <summary>
        /// Which way a figure moving in <paramref name="direction"/> should be drawn.
        /// </summary>
        /// <param name="direction">Where the figure is going. Need not be normalised.</param>
        /// <param name="sidewaysThreshold">
        /// How far sideways the movement has to lean before a side view is used.
        /// </param>
        public static CharacterView Facing(Vector2 direction, float sidewaysThreshold)
        {
            if (Mathf.Abs(direction.x) >= sidewaysThreshold)
            {
                return direction.x > 0f ? CharacterView.Right : CharacterView.Left;
            }

            // Walking up the screen is walking away, which is the one turn a top-down game can
            // show without an animation for it.
            return direction.y > 0f ? CharacterView.Back : CharacterView.Front;
        }

        /// <summary>
        /// The drawings for a view, falling back to the front when that view has none.
        /// </summary>
        /// <remarks>
        /// Art that is missing a back or a side keeps facing the camera rather than vanishing,
        /// which is how every character on the roster worked before any of them had a full set.
        /// </remarks>
        public static Sprite[] Pick(
            CharacterView view,
            Sprite[] front,
            Sprite[] back,
            Sprite[] left,
            Sprite[] right)
        {
            Sprite[] wanted = view switch
            {
                CharacterView.Back => back,
                CharacterView.Left => left,
                CharacterView.Right => right,
                _ => front,
            };

            return wanted.Length > 0 ? wanted : front;
        }
    }
}
