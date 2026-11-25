#nullable enable
using System;

namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The whole of a character the player made: who they are, not only what they look like.
    /// </summary>
    /// <remarks>
    /// The look is a <see cref="CharacterBuild"/> and stays one, because the figure on screen
    /// needs nothing else and asking it for a trait would tie the renderer to the rules. This
    /// wraps it with the rest of PROJECT.md §3.1 — a name, six numbers, a trait and a past.
    /// Trait and background are kept as the ids of their assets rather than as references: a
    /// save is text, and a sheet read back on a build where a trait has been renamed should
    /// give somebody without that trait, not somebody who cannot be loaded.
    /// </remarks>
    [Serializable]
    public struct CharacterSheet : IEquatable<CharacterSheet>
    {
        public string Name;
        public CharacterBuild Build;
        public AttributeSpread Attributes;
        public string Trait;
        public string Background;

        public CharacterSheet(
            string name,
            CharacterBuild build,
            AttributeSpread attributes,
            string? trait,
            string? background)
        {
            Name = name;
            Build = build;
            Attributes = attributes;
            Trait = trait ?? string.Empty;
            Background = background ?? string.Empty;
        }

        /// <summary>True while nobody has been made.</summary>
        public bool IsEmpty => Build.IsEmpty;

        /// <summary>What to call them when the player typed nothing.</summary>
        public string NameOr(string fallback) =>
            string.IsNullOrWhiteSpace(Name) ? fallback : Name.Trim();

        public bool Equals(CharacterSheet other) =>
            string.Equals(Name, other.Name, StringComparison.Ordinal)
            && Build.Equals(other.Build)
            && Attributes.Equals(other.Attributes)
            && string.Equals(Trait, other.Trait, StringComparison.Ordinal)
            && string.Equals(Background, other.Background, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is CharacterSheet other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(Name, Build, Attributes, Trait, Background);

        public override string ToString() =>
            $"{NameOr("nobody")} ({Background}, {Trait}) {Attributes}";
    }
}
