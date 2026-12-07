#nullable enable
using UnityEngine;

namespace ZombieGame.Base
{
    /// <summary>Finds the body of a building in the scene from its number on the plot.</summary>
    /// <remarks>
    /// The plot is a grid of numbers and knows nothing about scenes, so everything that changes
    /// a building — improving it, tearing it down, the wave chewing it — has to find its way
    /// back to the drawing. Searching the children is cheap next to how rarely it is asked: a
    /// plot holds a dozen buildings, and this is called when one of them changes rather than
    /// every frame.
    /// One copy of it, because three callers with a private <c>Find</c> each is three places
    /// for the convention about where buildings live to drift apart.
    /// </remarks>
    public static class BuildingViews
    {
        /// <summary>The body with this number, or null when the scene has no such building.</summary>
        public static BuildingView? Find(Transform? parent, int id)
        {
            if (parent == null || id == 0)
            {
                return null;
            }

            foreach (BuildingView view in parent.GetComponentsInChildren<BuildingView>(true))
            {
                if (view.Id == id)
                {
                    return view;
                }
            }

            return null;
        }
    }
}
