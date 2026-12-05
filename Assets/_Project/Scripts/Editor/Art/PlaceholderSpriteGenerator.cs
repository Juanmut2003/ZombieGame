#nullable enable
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZombieGame.Editor.Art
{
    /// <summary>
    /// Writes the project's placeholder sprites to disk. Run from the menu, or from a build script
    /// with <c>-executeMethod ZombieGame.Editor.Art.PlaceholderSpriteGenerator.GenerateAll</c>.
    /// </summary>
    /// <remarks>
    /// Existing files are never overwritten unless asked: once a real sprite replaces a
    /// placeholder, re-running this must not throw the art away.
    /// </remarks>
    public static class PlaceholderSpriteGenerator
    {
        private const string SpriteRoot = "Assets/_Project/Art/Sprites";

        // Muted, desaturated and plainly unfinished, in the spirit of the art direction without
        // pretending to be it.
        private static readonly Color32 SurvivorBody = new(118, 140, 160, 255);
        private static readonly Color32 SurvivorAccent = new(206, 214, 222, 255);
        private static readonly Color32 PlayerBody = new(140, 170, 128, 255);
        private static readonly Color32 PlayerAccent = new(226, 232, 214, 255);
        private static readonly Color32 ZombieBody = new(104, 122, 94, 255);
        private static readonly Color32 ZombieAccent = new(150, 68, 62, 255);
        private static readonly Color32 FloorBody = new(74, 72, 68, 255);
        private static readonly Color32 FloorAccent = new(92, 90, 84, 255);
        private static readonly Color32 WallBody = new(96, 92, 86, 255);
        private static readonly Color32 WallAccent = new(66, 63, 59, 255);
        // Pale and slightly warm, so a swing reads against both the floor and a zombie without
        // looking like a light source.
        private static readonly Color32 SwingBody = new(214, 208, 190, 150);
        private static readonly Color32 SwingAccent = new(246, 243, 232, 220);
        // A town needs its ground to read at a glance: grass, asphalt, pavement, trees.
        private static readonly Color32 GrassBody = new(62, 84, 54, 255);
        private static readonly Color32 GrassAccent = new(76, 100, 64, 255);
        private static readonly Color32 RoadBody = new(52, 52, 54, 255);
        private static readonly Color32 RoadAccent = new(64, 64, 66, 255);
        private static readonly Color32 PavementBody = new(96, 94, 90, 255);
        private static readonly Color32 PavementAccent = new(110, 108, 103, 255);
        private static readonly Color32 TreeBody = new(40, 60, 38, 255);
        private static readonly Color32 TreeAccent = new(58, 82, 52, 255);

        // Hot and bright: a round has to read against a dark floor at a glance.
        private static readonly Color32 BulletBody = new(232, 176, 72, 255);
        private static readonly Color32 BulletAccent = new(255, 240, 198, 255);
        // Washed-out green, the colour every game paints a way out in.
        private static readonly Color32 ExitBody = new(74, 104, 72, 170);
        private static readonly Color32 ExitAccent = new(132, 200, 128, 230);
        // Road paint is never white for long. Grey-white with a brighter core reads as a line
        // that has been driven over, which is what a street in this town would look like.
        private static readonly Color32 RoadLineBody = new(176, 172, 158, 235);
        private static readonly Color32 RoadLineAccent = new(214, 210, 196, 255);
        private static readonly Color32 CrateBody = new(126, 104, 74, 255);
        private static readonly Color32 CrateAccent = new(80, 64, 44, 255);

        // Every building had a stand-in box here until the concept sheets in Docs/Buildings
        // were cut into real sprites. None of them needs one now.

        // The building menu's ring. Drawn in code rather than painted because it is geometry:
        // four identical quarters that have to meet exactly, at whatever size the HUD wants.
        private static readonly Color32 WheelBody = new(34, 40, 38, 232);
        private static readonly Color32 WheelEdge = new(126, 142, 122, 255);
        private static readonly Color32 HubBody = new(22, 26, 25, 240);
        private static readonly Color32 HubEdge = new(158, 176, 150, 255);

        // The task card's furniture: tick boxes and the dotted rule between two lines. Drawn
        // white, because the row tints them with the colour the line is written in — a box that
        // carried its own colour would be the one thing on the card that did not fade when the
        // line was ticked off.
        private static readonly Color32 CardMark = new(255, 255, 255, 255);

        // The defence structures. Three readable materials rather than three shades of grey:
        // which fence a plot is ringed with has to be legible from across the ground, because
        // it is the difference between a wave that gets in and one that does not.
        private static readonly Color32 WoodBody = new(104, 78, 52, 255);
        private static readonly Color32 WoodAccent = new(138, 106, 70, 255);
        private static readonly Color32 IronBody = new(62, 68, 74, 255);
        private static readonly Color32 IronAccent = new(118, 128, 136, 255);
        /// <summary>Drawn white so the lot overlay can tint it.</summary>
        private static readonly Color32 LotMark = new(255, 255, 255, 255);

        // The hammer on the button that opens the build bar: a wooden shaft and a steel head,
        // which is the whole of why it is two colours rather than one silhouette.
        private static readonly Color32 ToolBody = new(126, 96, 62, 255);
        private static readonly Color32 ToolAccent = new(186, 192, 198, 255);

        private static readonly Color32 GateBody = new(92, 84, 60, 255);
        private static readonly Color32 GateAccent = new(176, 158, 104, 255);

        /// <summary>
        /// Every placeholder the project ships, with the folder each one belongs in.
        /// </summary>
        public static IReadOnlyList<(string Folder, PlaceholderSpriteSpec Spec)> Catalogue { get; } =
            new List<(string, PlaceholderSpriteSpec)>
            {
                ("Characters", new PlaceholderSpriteSpec(
                    "placeholder_mc", 48, 64, PlaceholderShape.Humanoid, PlayerBody, PlayerAccent)),
                ("Characters", new PlaceholderSpriteSpec(
                    "placeholder_survivor", 48, 64, PlaceholderShape.Humanoid,
                    SurvivorBody, SurvivorAccent)),
                ("Zombies", new PlaceholderSpriteSpec(
                    "placeholder_walker", 48, 64, PlaceholderShape.Humanoid, ZombieBody, ZombieAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_floor", 64, 64, PlaceholderShape.Tile, FloorBody, FloorAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_wall", 64, 64, PlaceholderShape.Tile, WallBody, WallAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_grass", 64, 64, PlaceholderShape.Tile, GrassBody, GrassAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_road", 64, 64, PlaceholderShape.Tile, RoadBody, RoadAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_pavement", 64, 64, PlaceholderShape.Tile, PavementBody, PavementAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "placeholder_tree", 64, 64, PlaceholderShape.Tile, TreeBody, TreeAccent)),
                ("Tiles", new PlaceholderSpriteSpec(
                    "road_dash", 64, 64, PlaceholderShape.RoadDash, RoadLineBody, RoadLineAccent)),
                ("FX", new PlaceholderSpriteSpec(
                    "swing_arc", 128, 128, PlaceholderShape.SwingArc, SwingBody, SwingAccent)),
                ("FX", new PlaceholderSpriteSpec(
                    "bullet", 24, 8, PlaceholderShape.Bullet, BulletBody, BulletAccent)),
                // The marks on an empty building lot. White, both of them: the overlay tints
                // them green, and a sprite that carried its own green could not also be the
                // brighter green of the lot under the cursor.
                ("FX", new PlaceholderSpriteSpec(
                    "lot_plus", 64, 64, PlaceholderShape.Plus, LotMark, LotMark)),
                ("FX", new PlaceholderSpriteSpec(
                    "lot_edge", 8, 8, PlaceholderShape.Solid, LotMark, LotMark)),
                ("FX", new PlaceholderSpriteSpec(
                    "extraction_pad", 192, 192, PlaceholderShape.ExtractionPad, ExitBody, ExitAccent)),
                ("Items", new PlaceholderSpriteSpec(
                    "placeholder_crate", 64, 64, PlaceholderShape.Box, CrateBody, CrateAccent)),
                // The defence structures of PROJECT.md 4.2.4. Named the way the building
                // catalogue looks its sprites up, so dropping a real drawing in beside them
                // under the same name is the whole of replacing these.
                ("Buildings", new PlaceholderSpriteSpec(
                    "building_wooden fence_1", 64, 64, PlaceholderShape.RailFence,
                    WoodBody, WoodAccent)),
                ("Buildings", new PlaceholderSpriteSpec(
                    "building_metal fence_1", 64, 64, PlaceholderShape.SpikedFence,
                    IronBody, IronAccent)),
                ("Buildings", new PlaceholderSpriteSpec(
                    "building_gate_1", 64, 64, PlaceholderShape.RailFence, GateBody, GateAccent)),
                ("Buildings", new PlaceholderSpriteSpec(
                    "building_watchtower_1", 128, 128, PlaceholderShape.Box, WoodBody, IronAccent)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_hammer", 64, 64, PlaceholderShape.Hammer, ToolBody, ToolAccent)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_wheel_wedge", 256, 256, PlaceholderShape.WheelWedge, WheelBody, WheelEdge)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_wheel_hub", 128, 128, PlaceholderShape.WheelHub, HubBody, HubEdge)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_task_box", 16, 16, PlaceholderShape.TickBox, CardMark, CardMark)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_task_box_ticked", 16, 16, PlaceholderShape.TickBoxTicked,
                    CardMark, CardMark)),
                ("UI", new PlaceholderSpriteSpec(
                    "ui_task_rule", 8, 2, PlaceholderShape.DottedRule, CardMark, CardMark)),
            };

        /// <summary>Writes any placeholder that is not on disk yet.</summary>
        [MenuItem("ZombieGame/Art/Generate Missing Placeholder Sprites")]
        public static void GenerateAll() => Generate(overwrite: false);

        /// <summary>Rewrites every placeholder, replacing whatever is there.</summary>
        [MenuItem("ZombieGame/Art/Regenerate All Placeholder Sprites")]
        public static void RegenerateAll() => Generate(overwrite: true);

        /// <summary>
        /// Writes the catalogue to disk and returns the asset paths that were actually written.
        /// </summary>
        public static IReadOnlyList<string> Generate(bool overwrite)
        {
            var written = new List<string>();

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach ((string folder, PlaceholderSpriteSpec spec) in Catalogue)
                {
                    string directory = Path.Combine(SpriteRoot, folder).Replace('\\', '/');
                    string assetPath = $"{directory}/{spec.Name}.png";

                    if (!overwrite && File.Exists(assetPath))
                    {
                        continue;
                    }

                    Directory.CreateDirectory(directory);
                    File.WriteAllBytes(assetPath, Encode(spec));
                    written.Add(assetPath);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            foreach (string path in written)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Placeholders] wrote {written.Count} of {Catalogue.Count} sprite(s).");
            return written;
        }

        private static byte[] Encode(PlaceholderSpriteSpec spec)
        {
            var texture = new Texture2D(spec.Width, spec.Height, TextureFormat.RGBA32, mipChain: false);
            try
            {
                texture.SetPixels32(PlaceholderSpriteFactory.CreatePixels(spec));
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
