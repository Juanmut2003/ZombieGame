#nullable enable
using UnityEngine;

namespace ZombieGame.Base
{
    /// <summary>One slot of the build bar: what it is, what it costs, whether it can be had.</summary>
    public readonly struct BuildOffer
    {
        public BuildOffer(
            BuildingDefinition? what, string title, string price, bool affordable, Sprite? art)
        {
            What = what;
            Title = title;
            Price = price;
            Affordable = affordable;
            Art = art;
        }

        /// <summary>What the slot would put in the player's hand. Null for an empty slot.</summary>
        public BuildingDefinition? What { get; }

        /// <summary>Its name, as the bar writes it.</summary>
        public string Title { get; }

        /// <summary>What it costs, as one short line. Empty for an empty slot.</summary>
        public string Price { get; }

        /// <summary>True when the colony has the materials for it right now.</summary>
        public bool Affordable { get; }

        /// <summary>The picture of it, for the slot to show.</summary>
        public Sprite? Art { get; }

        /// <summary>True when there is anything in this slot at all.</summary>
        public bool Exists => What != null;
    }
}
