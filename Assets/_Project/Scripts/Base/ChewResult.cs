#nullable enable

namespace ZombieGame.Base
{
    /// <summary>What a mouthful of chewing did to a structure.</summary>
    public enum ChewResult
    {
        /// <summary>Nothing worth reporting: a fraction of a hit point, or nothing to chew.</summary>
        Nothing = 0,

        /// <summary>It lost whole hit points and is still standing.</summary>
        Hurt = 1,

        /// <summary>That was the mouthful that went through it.</summary>
        Broken = 2,
    }
}
