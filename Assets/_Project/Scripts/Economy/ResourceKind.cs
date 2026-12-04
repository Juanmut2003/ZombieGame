#nullable enable

namespace ZombieGame.Economy
{
    /// <summary>The things a colony keeps in its stores.</summary>
    /// <remarks>
    /// Six, and deliberately not more. PROJECT.md 4.3 runs the colony on food, water and power,
    /// and everything that gets built or made comes out of salvage; splitting salvage into wood,
    /// steel, cloth and wire is a second game about sorting, which is not the one being made.
    /// Power is not here because power is not stored in crates — it is a grid that balances
    /// every tick, and it arrives with the generators in its own right.
    /// </remarks>
    public enum ResourceKind
    {
        /// <summary>Salvage: what buildings are put up and repaired with.</summary>
        Materials = 0,

        /// <summary>What the colony eats. Spoils.</summary>
        Food = 1,

        /// <summary>Drunk, farmed with, treated with. Dirty water is its own problem later.</summary>
        Water = 2,

        /// <summary>Burnt by generators and vehicles. Loud and dangerous to store.</summary>
        Fuel = 3,

        /// <summary>
        /// Bandages, antiseptic, whatever is left in a chemist. Mends people and nothing else.
        /// </summary>
        /// <remarks>
        /// The one store the colony cannot make. A farm grows food and the workshop turns rubble
        /// into salvage, but every bandage in the base came out of somebody's cupboard, which is
        /// what makes it worth walking into an infirmary for. PROJECT.md 4.3.
        /// </remarks>
        Medicine = 4,

        /// <summary>Ammunition, by the round. Found, never made.</summary>
        /// <remarks>
        /// A store rather than a number on the gun because a gun that refilled itself between
        /// runs was free, and a free pistol is strictly better than a bat at everything. These
        /// are packed out of the stores before a run and what is left comes back after it, so
        /// every round spent is one the colony has to find again. PROJECT.md 4.3.
        /// Not haul: inside a zone they are in the pockets, not the rucksack, and they count
        /// towards no objective.
        /// </remarks>
        Rounds = 5,
    }
}
