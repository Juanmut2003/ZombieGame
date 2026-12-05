#nullable enable

namespace ZombieGame.Base
{
    /// <summary>
    /// What kind of thing a building is to anything trying to walk through it.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.4. Most buildings are rooms seen from above with a doorway in the front
    /// wall, which is how a survivor at work is visible inside one. A fence is not: it is a slab
    /// of ground nothing crosses, and drawing it as a room would cut a door in the middle of
    /// every single segment and leave a ring of fences full of holes.
    /// Room is zero so that every building asset written before this existed stays a room.
    /// </remarks>
    public enum BuildingShape
    {
        /// <summary>Walls, a doorway in the front, floor inside. Everything habitable.</summary>
        Room = 0,

        /// <summary>A solid slab with no way through it at all. A fence, a wall.</summary>
        Barrier = 1,

        /// <summary>
        /// Solid to the wave, open to the colony: the one way in and out of a walled plot.
        /// </summary>
        Gate = 2,
    }
}
