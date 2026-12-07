#nullable enable
using System;
using System.Collections.Generic;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// Who somebody is, as three part names: what they wear on their legs, body and head.
    /// </summary>
    /// <remarks>
    /// Names rather than asset references, because this is what a save file holds. A colonist
    /// who comes back from a save three patches later has to come back looking like themselves,
    /// and a reference into the project would not survive that. A name that no longer exists in
    /// the wardrobe falls back to the first part of its kind rather than leaving a hole.
    /// </remarks>
    [Serializable]
    public struct CharacterBuild : IEquatable<CharacterBuild>
    {
        /// <summary>The part worn on the legs.</summary>
        public string Legs;

        /// <summary>The part worn on the body.</summary>
        public string Body;

        /// <summary>The part worn on the head.</summary>
        public string Head;

        /// <summary>Builds somebody out of three part names.</summary>
        public CharacterBuild(string legs, string body, string head)
        {
            Legs = legs;
            Body = body;
            Head = head;
        }

        /// <summary>True when nothing has been picked yet.</summary>
        public bool IsEmpty =>
            string.IsNullOrEmpty(Legs) && string.IsNullOrEmpty(Body) && string.IsNullOrEmpty(Head);

        /// <summary>The name worn on one layer.</summary>
        public readonly string Wearing(CharacterPartKind kind) => kind switch
        {
            CharacterPartKind.Legs => Legs ?? string.Empty,
            CharacterPartKind.Head => Head ?? string.Empty,
            _ => Body ?? string.Empty,
        };

        /// <summary>The same person with one layer swapped.</summary>
        public readonly CharacterBuild With(CharacterPartKind kind, string id) => kind switch
        {
            CharacterPartKind.Legs => new CharacterBuild(id, Body, Head),
            CharacterPartKind.Head => new CharacterBuild(Legs, Body, id),
            _ => new CharacterBuild(Legs, id, Head),
        };

        /// <inheritdoc />
        public readonly bool Equals(CharacterBuild other) =>
            Legs == other.Legs && Body == other.Body && Head == other.Head;

        /// <inheritdoc />
        public readonly override bool Equals(object? obj) =>
            obj is CharacterBuild other && Equals(other);

        /// <inheritdoc />
        public readonly override int GetHashCode() =>
            HashCode.Combine(Legs, Body, Head);

        /// <inheritdoc />
        public readonly override string ToString() => $"{Legs}/{Body}/{Head}";
    }

    /// <summary>
    /// Putting a person together out of what the wardrobe has.
    /// </summary>
    /// <remarks>
    /// Plain maths over lists of names, so the colony can draw a face for somebody without a
    /// scene, an asset or a frame having to exist. The seed is the point: a colonist keeps the
    /// one number and is drawn the same way every time the game is loaded, instead of the save
    /// having to carry a wardrobe's worth of strings per person.
    /// </remarks>
    public static class CharacterBuilds
    {
        /// <summary>
        /// Picks a person out of the wardrobe for a given seed. The same seed is the same face.
        /// </summary>
        /// <remarks>
        /// Each layer is drawn from its own stream of the seed rather than from one running
        /// random, so adding a hat to the game later does not quietly re-dress everybody who
        /// was already in the colony.
        /// </remarks>
        public static CharacterBuild Random(
            IReadOnlyList<string>? legs,
            IReadOnlyList<string>? bodies,
            IReadOnlyList<string>? heads,
            int seed) =>
            new(
                Pick(legs, seed, (int)CharacterPartKind.Legs),
                Pick(bodies, seed, (int)CharacterPartKind.Body),
                Pick(heads, seed, (int)CharacterPartKind.Head));

        private static string Pick(IReadOnlyList<string>? from, int seed, int layer)
        {
            if (from is null || from.Count == 0)
            {
                return string.Empty;
            }

            // A cheap scramble of the two numbers. Anything that mixes the layer into the seed
            // will do; what matters is that layers do not move together as the seed counts up,
            // which is what makes a row of colonists look like a row of clones.
            unchecked
            {
                uint mixed = (uint)seed * 2654435761u + (uint)(layer + 1) * 2246822519u;
                mixed ^= mixed >> 15;
                mixed *= 2654435761u;
                mixed ^= mixed >> 13;
                return from[(int)(mixed % (uint)from.Count)];
            }
        }
    }
}
