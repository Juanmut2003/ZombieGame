#nullable enable
using UnityEngine;

namespace ZombieGame.World
{
    /// <summary>
    /// What the road costs, PROJECT.md §7.
    /// </summary>
    /// <remarks>
    /// An asset, because these are the numbers that decide how big the map feels: a colony that
    /// can reach everything on its starting fuel has no map, only a menu of zones. Tuning them
    /// is a designer's job and belongs nowhere near C#.
    /// Food and vehicle condition are named in §7 and are not charged yet — there is no
    /// vehicle, and charging food here would double up with the day the trip already costs.
    /// A unit of fuel in the yard is a jerrycan, not a litre. That is why a van that drinks
    /// twenty litres per hundred km burns one of these over the same distance, and why a
    /// colony holding twenty of them is holding two or three trips, not a tankful.
    /// </remarks>
    [CreateAssetMenu(fileName = "TravelRules", menuName = "ZombieGame/Travel Rules", order = 52)]
    public sealed class TravelRules : ScriptableObject
    {
        [Tooltip("Cans of fuel burned for every hundred km of road, there and back.")]
        [SerializeField]
        [Min(1)]
        private int _fuelPerHundredKm = 1;

        [Tooltip("The least fuel any trip costs, however short.")]
        [SerializeField]
        [Min(0)]
        private int _leastFuel = 2;

        [Tooltip("How far the colony can get on a full tank, in km. What opens a region.")]
        [SerializeField]
        [Min(1)]
        private int _range = 600;

        /// <summary>Cans burned per hundred km.</summary>
        public int FuelPerHundredKm => _fuelPerHundredKm;

        /// <summary>The least fuel any trip costs.</summary>
        public int LeastFuel => _leastFuel;

        /// <summary>How far the colony can get at all, in km.</summary>
        public int Range => _range;

        /// <summary>
        /// What a trip to something <paramref name="range"/> km away costs in fuel.
        /// </summary>
        /// <remarks>
        /// The drive home is in the number: a trip the colony can reach but not return from is
        /// a trap, and one that reads as half the price on the map.
        /// </remarks>
        public int FuelFor(int range)
        {
            if (range <= 0)
            {
                return 0;
            }

            int both = range * 2;
            int burned = Mathf.CeilToInt(both * _fuelPerHundredKm / 100f);
            return Mathf.Max(_leastFuel, burned);
        }

        /// <summary>Whether anything that far away can be driven to at all.</summary>
        public bool InRange(int range) => range <= _range;
    }
}
