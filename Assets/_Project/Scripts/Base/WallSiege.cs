#nullable enable
using System.Collections.Generic;

namespace ZombieGame.Base
{
    /// <summary>
    /// Keeps the running total of what the wave has chewed out of each structure.
    /// </summary>
    /// <remarks>
    /// A building's damage is whole hit points, because it is saved, shown as a fraction and
    /// compared against a number a designer typed. Chewing is not: it arrives as five hit points
    /// a second from each of however many zombies are pressed against a fence, which at a sixtieth
    /// of a second is a twelfth of a hit point at a time. Rounding each of those to the nearest
    /// whole number would either make a fence immortal or let one zombie eat sixty hit points a
    /// second, so the fractions are carried here and handed over as whole points when they add up
    /// to one.
    /// Plain C# with the site handed in, so a fence's life expectancy can be worked out in a test
    /// rather than by standing in front of one.
    /// </remarks>
    public sealed class WallSiege
    {
        private readonly Dictionary<int, float> _carried = new();
        private readonly BuildSite _site;

        /// <param name="site">The plot whose structures are being chewed.</param>
        public WallSiege(BuildSite site) => _site = site;

        /// <summary>How many structures have been chewed through since the last reckoning.</summary>
        public int Broken { get; private set; }

        /// <summary>
        /// Puts some chewing into one structure.
        /// </summary>
        /// <param name="id">Which structure, by its number on the plot.</param>
        /// <param name="hitPoints">
        /// How much chewing, which may be a fraction of a hit point.
        /// </param>
        /// <returns>What it did: nothing, whole hit points, or the end of it.</returns>
        public ChewResult Chew(int id, float hitPoints)
        {
            if (id == 0 || hitPoints <= 0f)
            {
                return ChewResult.Nothing;
            }

            PlacedBuilding? standing = _site.Find(id);
            if (standing is null || !standing.Value.TakesDamage || standing.Value.IsRubble)
            {
                // Nothing there, nothing the wave can hurt, or already rubble. A crowd keeps
                // shoving at the gap where a fence used to be for as long as the gap is the way
                // in, and none of that is damage.
                _carried.Remove(id);
                return ChewResult.Nothing;
            }

            _carried.TryGetValue(id, out float carried);
            carried += hitPoints;

            int whole = (int)carried;
            if (whole <= 0)
            {
                _carried[id] = carried;
                return ChewResult.Nothing;
            }

            _carried[id] = carried - whole;
            if (!_site.Hurt(id, whole))
            {
                return ChewResult.Hurt;
            }

            _carried.Remove(id);
            Broken++;
            return ChewResult.Broken;
        }

        /// <summary>Forgets what was carried for one structure, after it is mended or gone.</summary>
        public void Forget(int id) => _carried.Remove(id);

        /// <summary>Starts the count of broken structures again. For the morning.</summary>
        public void Reckoned() => Broken = 0;

        /// <summary>Forgets everything. For tearing the plot down.</summary>
        public void Clear()
        {
            _carried.Clear();
            Broken = 0;
        }
    }
}
