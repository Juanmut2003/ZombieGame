#nullable enable
using ZombieGame.Economy;

namespace ZombieGame.Base
{
    /// <summary>
    /// Reads the catalogue and says what each slot of the build bar shows.
    /// </summary>
    /// <remarks>
    /// PROJECT.md 4.2.5. Plain C# for the same reason <see cref="BuildingMenu"/> is: what a slot
    /// says and whether it can be pressed is the whole of what the bar communicates, and a bar
    /// that dims a fence the colony can afford — or offers one it cannot — is worse than the
    /// number keys it replaces. Settled in tests rather than by opening the base and looking.
    /// A dimmed slot keeps its price. "8 SALV" beside an empty store says what to go and get,
    /// where a slot gone blank says only that something is broken.
    /// </remarks>
    public static class BuildBar
    {
        /// <summary>What to show in one slot.</summary>
        /// <param name="what">The catalogue entry, or null for a slot with nothing in it.</param>
        /// <param name="stores">
        /// What the colony has. Null for a scene with no economy, where everything is allowed.
        /// </param>
        public static BuildOffer Offer(BuildingDefinition? what, Stockpile? stores)
        {
            if (what == null)
            {
                return new BuildOffer(null, string.Empty, string.Empty, false, null);
            }

            return new BuildOffer(
                what,
                what.DisplayName.ToUpperInvariant(),
                BuildingMenu.Price(what.Cost),
                stores is null || stores.CanAfford(what.Cost),
                what.Sprite);
        }
    }
}
