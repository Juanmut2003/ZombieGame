#nullable enable
using System;
using UnityEngine;
using ZombieGame.Economy;

namespace ZombieGame.Missions
{
    /// <summary>One container's worth: what is in it by store, and how many rounds.</summary>
    [Serializable]
    public struct LootRoll
    {
        [Tooltip("What is inside, by store.")]
        [SerializeField]
        private ResourceAmount[] _contents;

        [Tooltip("And in rounds of ammunition.")]
        [SerializeField]
        [Min(0)]
        private int _ammo;

        public LootRoll(ResourceAmount[] contents, int ammo)
        {
            _contents = contents;
            _ammo = Mathf.Max(0, ammo);
        }

        /// <summary>What is inside, by store.</summary>
        public readonly ResourceAmount[] Contents => _contents ?? Array.Empty<ResourceAmount>();

        /// <summary>How many rounds are inside.</summary>
        public readonly int Ammo => Mathf.Max(0, _ammo);
    }

    /// <summary>
    /// What the containers of one kind of room hold, as data.
    /// </summary>
    /// <remarks>
    /// A room names a table (<c>Armoury</c>, <c>Kitchen</c>) and its containers take the rolls in
    /// order, wrapping round — dealt rather than drawn, for the same reason a mission's table is:
    /// a zone plays the same way twice and a designer can read what they have made. Tuning a
    /// number is an edit to an asset in <c>Data/Loot</c>, never to code.
    /// </remarks>
    [CreateAssetMenu(menuName = "ZombieGame/Loot Table", fileName = "LootTable")]
    public sealed class LootTable : ScriptableObject
    {
        [Tooltip("What the table is called, for the room list.")]
        [SerializeField]
        private string _displayName = "Loot";

        [Tooltip("One entry per container, dealt round the room's containers in the order the map lists them.")]
        [SerializeField]
        private LootRoll[] _rolls =
        {
            new(new[] { new ResourceAmount(ResourceKind.Materials, 2) }, 0),
        };

        /// <summary>What the table is called.</summary>
        public string DisplayName => _displayName;

        /// <summary>How many different rolls there are before the table wraps.</summary>
        public int Count => _rolls.Length;

        /// <summary>
        /// The roll for the n-th container of a room, counting round the table.
        /// </summary>
        /// <returns>An empty roll when the table has none.</returns>
        public LootRoll RollFor(int container)
        {
            if (_rolls.Length == 0)
            {
                return new LootRoll(Array.Empty<ResourceAmount>(), 0);
            }

            int index = ((container % _rolls.Length) + _rolls.Length) % _rolls.Length;
            return _rolls[index];
        }
    }
}
