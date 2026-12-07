#nullable enable
namespace ZombieGame.Core.Roster
{
    /// <summary>
    /// The layers a figure is built from, in the order they are drawn.
    /// </summary>
    /// <remarks>
    /// The numbers are the draw order and the sorting offset both, so legs sit behind a coat
    /// and a hat sits over a face. Adding a layer means adding it here in the right place.
    /// </remarks>
    public enum CharacterPartKind
    {
        /// <summary>Trousers and boots. Drawn first.</summary>
        Legs = 0,

        /// <summary>Torso, arms and whatever is worn over them.</summary>
        Body = 1,

        /// <summary>Head, hair and hat. Drawn last.</summary>
        Head = 2,
    }
}
