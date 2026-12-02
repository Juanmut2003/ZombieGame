#nullable enable
using UnityEditor;
using UnityEngine;
using ZombieGame.Editor.Importing;

namespace ZombieGame.Editor.Art
{
    /// <summary>
    /// The drawn map of Europe and the overlays that light one region of it up.
    /// </summary>
    /// <remarks>
    /// The picture is 1200×828 and was painted three screen pixels to the art pixel, so it is
    /// shown at a third of that: one art pixel to one reference pixel, which is the same scale
    /// everything else in the game is drawn at. Any other size would resample a pixel-art map,
    /// and a resampled pixel-art map is a smear.
    /// Everything here is editor-side on purpose. The scene builder hangs the sprites on the
    /// map scene once; nothing at runtime looks art up by name.
    /// </remarks>
    public static class MapArt
    {
        /// <summary>How many screen pixels of the picture make up one art pixel.</summary>
        public const int DrawnScale = 3;

        /// <summary>The size the map is shown at, in reference pixels.</summary>
        public static readonly Vector2 Size = new(400f, 276f);

        /// <summary>The map itself, or null before the art has been imported.</summary>
        public static Sprite? Europe() => Load("europe_map");

        /// <summary>
        /// The overlay that lights one region up: a wash over the land and a line around it.
        /// </summary>
        /// <param name="regionId">
        /// The region's asset name, such as <c>Region_Central</c>. The part after the underscore
        /// names the file, so the map's five overlays and the five region assets stay in step by
        /// their names rather than by a table somebody has to update twice.
        /// </param>
        public static Sprite? Highlight(string? regionId)
        {
            if (string.IsNullOrEmpty(regionId))
            {
                return null;
            }

            int underscore = regionId!.IndexOf('_');
            string tail = underscore < 0 ? regionId : regionId.Substring(underscore + 1);
            return Load($"europe_highlight_{tail.ToLowerInvariant()}");
        }

        /// <summary>
        /// The region mask: one flat colour per region, never drawn, read to tell which part of
        /// Europe a point on the map falls in.
        /// </summary>
        public static Texture2D? Mask() =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{PixelArtRules.MapRoot}europe_mask.png");

        private static Sprite? Load(string file) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtRules.MapRoot}{file}.png");
    }
}
