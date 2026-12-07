#nullable enable
using UnityEngine;

namespace ZombieGame.AI
{
    /// <summary>One living thing the horde may go after.</summary>
    /// <remarks>
    /// A zone has exactly one of these — the MC — and says so by walking the horde at a
    /// transform. A base at night has as many as there are people standing on the plot, and a
    /// horde that could only ever hunt one of them would walk past the farmhand to reach the
    /// player, which is the opposite of what a wave is for.
    /// It carries an owner id rather than the thing itself: the horde must be able to say who it
    /// bit without being handed a component it could then keep, follow or hurt out of turn.
    /// </remarks>
    public readonly struct Quarry
    {
        public Quarry(Vector2 position, float radius, int ownerId, float visibility = 1f)
        {
            Position = position;
            Radius = radius;
            OwnerId = ownerId;
            Visibility = Mathf.Clamp(visibility, 0.01f, 1f);
        }

        /// <summary>Where they are standing.</summary>
        public Vector2 Position { get; }

        /// <summary>How wide they are, for the edge-of-body sight and bite tests.</summary>
        public float Radius { get; }

        /// <summary>Who this is, as the caller numbers people. Never zero for a real quarry.</summary>
        public int OwnerId { get; }

        /// <summary>How easily they are seen at all. Crouching is well under one.</summary>
        public float Visibility { get; }
    }
}
