#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// Every part the game has, and the one place a build is turned back into drawings.
    /// </summary>
    /// <remarks>
    /// One asset, read by the creator that lets the player put themselves together and by the
    /// colony that gives its people faces. Two lists would drift, and the way that would show
    /// up is a survivor who looks like somebody else after a reload.
    /// </remarks>
    [CreateAssetMenu(
        fileName = "CharacterWardrobe",
        menuName = "ZombieGame/Character Wardrobe",
        order = 42)]
    public sealed class CharacterWardrobe : ScriptableObject
    {
        [Tooltip("Every part, of every kind. Order is the order the creator offers them in.")]
        [SerializeField]
        private CharacterPart[] _parts = Array.Empty<CharacterPart>();

        /// <summary>Every part, of every kind.</summary>
        public IReadOnlyList<CharacterPart> All => _parts;

        /// <summary>True when there is nothing to dress anybody in.</summary>
        public bool IsEmpty => Ids(CharacterPartKind.Body).Count == 0;

        /// <summary>The parts of one kind, in the order the creator offers them.</summary>
        public List<CharacterPart> Parts(CharacterPartKind kind)
        {
            var found = new List<CharacterPart>();
            foreach (CharacterPart part in _parts)
            {
                if (part != null && part.Kind == kind && part.CanBeDrawn)
                {
                    found.Add(part);
                }
            }

            return found;
        }

        /// <summary>The names of the parts of one kind, for the random builder.</summary>
        public List<string> Ids(CharacterPartKind kind)
        {
            List<CharacterPart> parts = Parts(kind);
            var ids = new List<string>(parts.Count);
            foreach (CharacterPart part in parts)
            {
                ids.Add(part.Id);
            }

            return ids;
        }

        /// <summary>
        /// The part a build names, or the first of that kind when the name is gone.
        /// </summary>
        /// <remarks>
        /// A save written before a part was renamed still has to produce a person. Somebody in
        /// the wrong trousers is a bug worth having; somebody with no legs is not.
        /// </remarks>
        public CharacterPart? Find(CharacterPartKind kind, string? id)
        {
            CharacterPart? first = null;
            foreach (CharacterPart part in _parts)
            {
                if (part == null || part.Kind != kind || !part.CanBeDrawn)
                {
                    continue;
                }

                if (part.Id == id)
                {
                    return part;
                }

                first ??= part;
            }

            return first;
        }

        /// <summary>Somebody picked out of this wardrobe for a seed. Same seed, same face.</summary>
        public CharacterBuild Random(int seed) =>
            CharacterBuilds.Random(
                Ids(CharacterPartKind.Legs),
                Ids(CharacterPartKind.Body),
                Ids(CharacterPartKind.Head),
                seed);

        /// <summary>The first of everything: what the creator opens on.</summary>
        public CharacterBuild Default() =>
            new(
                Find(CharacterPartKind.Legs, null)?.Id ?? string.Empty,
                Find(CharacterPartKind.Body, null)?.Id ?? string.Empty,
                Find(CharacterPartKind.Head, null)?.Id ?? string.Empty);
    }
}
