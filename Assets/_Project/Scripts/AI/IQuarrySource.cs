#nullable enable
using System.Collections.Generic;
using ZombieGame.Combat;

namespace ZombieGame.AI
{
    /// <summary>
    /// Whoever can tell the horde which people are standing about, and take the bite back.
    /// </summary>
    /// <remarks>
    /// A zone needs none of this: there is one person in it and the director walks the horde at
    /// a transform. A base at night has a shifting handful — people die, people are sent
    /// indoors — and the horde has to be told afresh every step rather than holding references
    /// to bodies that may already be gone.
    /// The horde never holds the thing it bites. It is given positions and numbers, and it hands
    /// damage back by number, so nothing in <c>AI</c> has to know what a colonist is.
    /// </remarks>
    public interface IQuarrySource
    {
        /// <summary>Fills the list with everybody who can be hunted right now.</summary>
        /// <remarks>The list is cleared first; an empty one leaves the horde with nobody.</remarks>
        void Collect(List<Quarry> into);

        /// <summary>Passes a bite on to whoever that number belongs to.</summary>
        void Hurt(int ownerId, DamageInfo damage);
    }
}
