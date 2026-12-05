#nullable enable
using System;
using UnityEngine;

namespace ZombieGame.Editor.Art
{
    /// <summary>The silhouettes the placeholder generator can draw.</summary>
    public enum PlaceholderShape
    {
        /// <summary>A standing figure: feet at the bottom edge, head on top, a facing marker.</summary>
        Humanoid,

        /// <summary>A full-bleed floor or wall tile with a subtle pattern, so the grid is readable.</summary>
        Tile,

        /// <summary>A bordered box for props, crates and buildings.</summary>
        Box,

        /// <summary>
        /// The trail of a melee swing: a crescent opening to the right, apex in the middle of the
        /// texture, so it can be rotated around the character who swung it.
        /// </summary>
        SwingArc,

        /// <summary>A round in flight: a bright streak with a hot tip.</summary>
        Bullet,

        /// <summary>The way out: a hatched pad with a bright border.</summary>
        ExtractionPad,

        /// <summary>
        /// One dash of a road's centre line, running up the middle of an otherwise empty tile, so
        /// a row of them reads as a painted line and a tile rotated a quarter turn serves a street
        /// running the other way.
        /// </summary>
        RoadDash,

        /// <summary>
        /// One quarter of the ring the building menu is drawn as: a 90 degree slice of an
        /// annulus, pointing straight up, with a seam left on either side so four of them
        /// rotated into place read as four buttons rather than one disc.
        /// </summary>
        WheelWedge,

        /// <summary>The hole in the middle of that ring, where the building itself shows.</summary>
        WheelHub,

        /// <summary>
        /// An empty tick box for a line of the task card: a square outline, hollow, drawn white
        /// so the row can tint it with whatever colour the paper is written in.
        /// </summary>
        TickBox,

        /// <summary>The same box with a tick in it.</summary>
        TickBoxTicked,

        /// <summary>
        /// A plain filled rectangle in the body colour, edge to edge. For anything that is
        /// stretched into a shape by its transform rather than drawn at its own size: the bars
        /// of an outline, a bar of a meter, a block of colour.
        /// </summary>
        Solid,

        /// <summary>
        /// A thick plus sign, centred, in the body colour. The mark drawn in the middle of an
        /// empty building lot.
        /// </summary>
        Plus,

        /// <summary>
        /// A claw hammer, head up and to the right, for the button that opens the build bar.
        /// Drawn rather than taken from an icon pack so that it is the one shape in the HUD
        /// whose meaning the player has to guess from the picture alone.
        /// </summary>
        Hammer,

        /// <summary>
        /// Two pixels of a dotted rule — half of them solid, half of them nothing — so a row
        /// tiled with it reads as the dotted line between two lines of a paper list.
        /// </summary>
        DottedRule,

        /// <summary>
        /// One cell of a rail fence: a post on either edge and two rails between them, drawn so
        /// that a row of cells shares its posts and reads as one run rather than as a line of
        /// separate gates. Standing in the back half of the cell, because the front half is the
        /// ground somebody walks on right up to it.
        /// </summary>
        RailFence,

        /// <summary>
        /// The same cell in metal: closer uprights, each one pointed, and a rail across their
        /// middle. Taller than the rail fence, so which one a plot is ringed with is readable
        /// from across the ground rather than only from the price.
        /// </summary>
        SpikedFence,
    }

    /// <summary>What one placeholder sprite should look like.</summary>
    public readonly struct PlaceholderSpriteSpec
    {
        public PlaceholderSpriteSpec(
            string name,
            int width,
            int height,
            PlaceholderShape shape,
            Color32 body,
            Color32 accent)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A placeholder needs a name.", nameof(name));
            }

            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(width), $"{width}x{height}", "A sprite needs a positive size.");
            }

            Name = name;
            Width = width;
            Height = height;
            Shape = shape;
            Body = body;
            Accent = accent;
        }

        public string Name { get; }

        public int Width { get; }

        public int Height { get; }

        public PlaceholderShape Shape { get; }

        /// <summary>The main fill colour.</summary>
        public Color32 Body { get; }

        /// <summary>Used for the facing marker, borders and pattern — whatever reads the shape.</summary>
        public Color32 Accent { get; }
    }

    /// <summary>
    /// Draws stand-in sprites in code so the game has something visible long before there is art.
    /// </summary>
    /// <remarks>
    /// Pure pixel pushing, no files and no Unity asset types, so the output can be asserted in a
    /// test. Placeholders are deliberately ugly and obviously placeholder — nobody should ever
    /// mistake one for finished art, and real art replaces them file by file.
    /// TODO: colours are local constants until the palette in Art/Palettes exists.
    /// </remarks>
    public static class PlaceholderSpriteFactory
    {
        private static readonly Color32 Transparent = new(0, 0, 0, 0);

        /// <summary>
        /// Builds the pixels of a placeholder, bottom row first, exactly as Unity's
        /// <c>SetPixels32</c> expects them.
        /// </summary>
        public static Color32[] CreatePixels(PlaceholderSpriteSpec spec)
        {
            var pixels = new Color32[spec.Width * spec.Height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Transparent;
            }

            switch (spec.Shape)
            {
                case PlaceholderShape.Humanoid:
                    DrawHumanoid(pixels, spec);
                    break;
                case PlaceholderShape.Tile:
                    DrawTile(pixels, spec);
                    break;
                case PlaceholderShape.Box:
                    DrawBox(pixels, spec);
                    break;
                case PlaceholderShape.SwingArc:
                    DrawSwingArc(pixels, spec);
                    break;
                case PlaceholderShape.Bullet:
                    DrawBullet(pixels, spec);
                    break;
                case PlaceholderShape.ExtractionPad:
                    DrawExtractionPad(pixels, spec);
                    break;
                case PlaceholderShape.RoadDash:
                    DrawRoadDash(pixels, spec);
                    break;
                case PlaceholderShape.WheelWedge:
                    DrawWheelWedge(pixels, spec);
                    break;
                case PlaceholderShape.WheelHub:
                    DrawWheelHub(pixels, spec);
                    break;
                case PlaceholderShape.TickBox:
                    DrawTickBox(pixels, spec, ticked: false);
                    break;
                case PlaceholderShape.TickBoxTicked:
                    DrawTickBox(pixels, spec, ticked: true);
                    break;
                case PlaceholderShape.Solid:
                    Fill(pixels, spec, 0, 0, spec.Width, spec.Height, spec.Body);
                    break;
                case PlaceholderShape.Plus:
                    DrawPlus(pixels, spec);
                    break;
                case PlaceholderShape.Hammer:
                    DrawHammer(pixels, spec);
                    break;
                case PlaceholderShape.DottedRule:
                    DrawDottedRule(pixels, spec);
                    break;
                case PlaceholderShape.RailFence:
                    DrawFence(pixels, spec, spiked: false);
                    break;
                case PlaceholderShape.SpikedFence:
                    DrawFence(pixels, spec, spiked: true);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(spec), spec.Shape, "Unknown placeholder shape.");
            }

            return pixels;
        }

        private static void DrawHumanoid(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int bodyWidth = Math.Max(2, spec.Width / 2);
            int bodyHeight = Math.Max(1, spec.Height * 55 / 100);
            int bodyLeft = (spec.Width - bodyWidth) / 2;
            Fill(pixels, spec, bodyLeft, 0, bodyWidth, bodyHeight, spec.Body);

            int headSize = Math.Max(2, spec.Width * 45 / 100);
            int headLeft = (spec.Width - headSize) / 2;
            int headBottom = bodyHeight;
            int headHeight = Math.Min(headSize, spec.Height - headBottom);
            if (headHeight > 0)
            {
                Fill(pixels, spec, headLeft, headBottom, headSize, headHeight, spec.Body);

                // A band across the lower half of the head marks the front, so facing is readable
                // at a glance even on a featureless blob.
                int faceHeight = Math.Max(1, headHeight / 3);
                Fill(pixels, spec, headLeft, headBottom, headSize, faceHeight, spec.Accent);
            }
        }

        /// <summary>
        /// A worn stripe up the middle of a transparent tile, with a gap at either end so that
        /// laying one on every other cell gives a broken line rather than a continuous one.
        /// </summary>
        /// <summary>
        /// One cell of fence, drawn to tile with the cell beside it.
        /// </summary>
        /// <remarks>
        /// The posts sit hard against the left and right edges and are half a post wide each,
        /// so two cells side by side make one whole post on the seam and a run of them reads as
        /// a fence rather than as a row of separate pieces. Nothing is drawn in the front
        /// quarter of the cell: a fence occupies the back of the ground it claims, which is what
        /// lets somebody stand against it without standing inside it.
        /// </remarks>
        private static void DrawFence(Color32[] pixels, PlaceholderSpriteSpec spec, bool spiked)
        {
            int ground = Math.Max(1, spec.Height / 8);
            int top = spec.Height - Math.Max(2, spec.Height / 10);
            int postWidth = Math.Max(2, spec.Width / 10);
            int half = Math.Max(1, postWidth / 2);

            // Half a post on each edge. Together with the neighbour's half they make one.
            Fill(pixels, spec, 0, ground, half, top - ground, spec.Body);
            Fill(pixels, spec, spec.Width - half, ground, half, top - ground, spec.Body);

            if (spiked)
            {
                // Uprights across the cell, each one tapering to a point. Close enough together
                // that the gaps read as a railing and not as a gap somebody could walk through.
                int uprights = Math.Max(3, spec.Width / 12);
                int spacing = spec.Width / uprights;
                for (int i = 0; i < uprights; i++)
                {
                    int x = (i * spacing) + ((spacing - half) / 2);
                    Fill(pixels, spec, x, ground, half, top - ground, spec.Body);

                    for (int tip = 0; tip < half + 1; tip++)
                    {
                        Fill(pixels, spec, x + (half / 2), top + tip, 1, 1, spec.Accent);
                    }
                }

                int rail = Math.Max(1, spec.Height / 20);
                Fill(pixels, spec, 0, ground + ((top - ground) / 2), spec.Width, rail, spec.Accent);
                return;
            }

            // Two rails, a third and two thirds of the way up, in the brighter colour so the
            // posts read as behind them.
            int thickness = Math.Max(2, spec.Height / 16);
            int span = top - ground;
            Fill(pixels, spec, 0, ground + (span / 3), spec.Width, thickness, spec.Accent);
            Fill(pixels, spec, 0, ground + (span * 2 / 3), spec.Width, thickness, spec.Accent);
        }

        private static void DrawRoadDash(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int thickness = Math.Max(2, spec.Width / 10);
            int left = (spec.Width - thickness) / 2;
            int gap = spec.Height / 8;

            Fill(pixels, spec, left, gap, thickness, spec.Height - (gap * 2), spec.Body);

            // A thinner core in the brighter colour: fresh paint in the middle of a stripe the
            // traffic has worn, which keeps it from reading as a flat white bar.
            int core = Math.Max(1, thickness / 2);
            Fill(
                pixels,
                spec,
                left + ((thickness - core) / 2),
                gap + 1,
                core,
                spec.Height - (gap * 2) - 2,
                spec.Accent);
        }

        private static void DrawTile(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            Fill(pixels, spec, 0, 0, spec.Width, spec.Height, spec.Body);

            // One accent pixel every few steps: enough to see the grid and any tiling seam,
            // not enough to look like a texture.
            const int step = 16;
            for (int y = 0; y < spec.Height; y += step)
            {
                for (int x = 0; x < spec.Width; x += step)
                {
                    Set(pixels, spec, x, y, spec.Accent);
                }
            }
        }

        private static void DrawBox(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            Fill(pixels, spec, 0, 0, spec.Width, spec.Height, spec.Body);

            for (int x = 0; x < spec.Width; x++)
            {
                Set(pixels, spec, x, 0, spec.Accent);
                Set(pixels, spec, x, spec.Height - 1, spec.Accent);
            }

            for (int y = 0; y < spec.Height; y++)
            {
                Set(pixels, spec, 0, y, spec.Accent);
                Set(pixels, spec, spec.Width - 1, y, spec.Accent);
            }
        }

        /// <summary>
        /// Draws the crescent a swing leaves behind: a band near the far end of the reach,
        /// spanning the width of the wedge, with its apex at the centre of the texture.
        /// </summary>
        /// <remarks>
        /// Only the outer part of the wedge is drawn. A filled pie slice reads as a shield or a
        /// torch beam; what a swing looks like is the far edge of it moving. The spec's half-angle
        /// and inner radius are fixed here rather than taken from the weapon, because this is one
        /// sprite rotated and scaled to whatever weapon swung it.
        /// </remarks>
        /// <summary>
        /// The way out: a hatched square with a bright border, drawn to be seen from across a room.
        /// </summary>
        /// <remarks>
        /// A player who cannot find the exit is not making the decision the mission is about. The
        /// border carries the reading at a distance and the hatching keeps it from looking like
        /// a piece of floor once you are standing on it.
        /// </remarks>
        private static void DrawExtractionPad(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int border = Math.Max(2, spec.Width / 16);

            for (int y = 0; y < spec.Height; y++)
            {
                for (int x = 0; x < spec.Width; x++)
                {
                    bool edge = x < border || y < border
                                || x >= spec.Width - border || y >= spec.Height - border;

                    // Diagonal hatching, the way a loading bay is painted.
                    bool hatch = ((x + y) / Math.Max(3, spec.Width / 12)) % 2 == 0;

                    if (edge)
                    {
                        pixels[(y * spec.Width) + x] = spec.Accent;
                    }
                    else if (hatch)
                    {
                        pixels[(y * spec.Width) + x] = spec.Body;
                    }
                }
            }
        }

        /// <summary>
        /// A round: a streak along the x axis with a brighter head, drawn pointing right.
        /// </summary>
        /// <remarks>
        /// Pointing right because the view rotates it to the direction of travel, and right is
        /// zero degrees. A dot would be honest but unreadable at this size and speed; the streak
        /// is what lets a player see where a shot went.
        /// </remarks>
        private static void DrawBullet(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int middle = spec.Height / 2;
            int thickness = Math.Max(1, spec.Height / 3);
            int head = Math.Max(1, spec.Width / 4);

            for (int y = middle - thickness; y <= middle + thickness; y++)
            {
                if (y < 0 || y >= spec.Height)
                {
                    continue;
                }

                for (int x = 0; x < spec.Width; x++)
                {
                    bool edge = Math.Abs(y - middle) == thickness;
                    pixels[(y * spec.Width) + x] =
                        x >= spec.Width - head || !edge ? spec.Accent : spec.Body;
                }
            }
        }

        private static void DrawSwingArc(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            const float halfAngleDegrees = 55f;
            const float innerFraction = 0.62f;

            float centreX = (spec.Width - 1) * 0.5f;
            float centreY = (spec.Height - 1) * 0.5f;
            float outerRadius = Math.Min(centreX, centreY);
            float innerRadius = outerRadius * innerFraction;
            float cosLimit = (float)Math.Cos(halfAngleDegrees * Math.PI / 180.0);

            for (int y = 0; y < spec.Height; y++)
            {
                for (int x = 0; x < spec.Width; x++)
                {
                    float dx = x - centreX;
                    float dy = y - centreY;
                    float distance = (float)Math.Sqrt((dx * dx) + (dy * dy));

                    if (distance < innerRadius || distance > outerRadius || distance <= 0.001f)
                    {
                        continue;
                    }

                    // The wedge opens towards +x, so the cosine of the angle to that axis is
                    // simply the normalised x — no trigonometry per pixel needed.
                    if (dx / distance < cosLimit)
                    {
                        continue;
                    }

                    // Brightest at the leading edge and fading inwards, which is what sells it as
                    // a trail rather than a painted shape.
                    float depth = (distance - innerRadius) / (outerRadius - innerRadius);
                    Color32 colour = depth > 0.72f ? spec.Accent : spec.Body;
                    Set(pixels, spec, x, y, colour);
                }
            }
        }

        /// <summary>
        /// A quarter of a ring, opening straight up.
        /// </summary>
        /// <remarks>
        /// Drawn once and rotated four times rather than drawn four times, so the four buttons
        /// of the building menu cannot drift apart by a pixel. The half-angle is a little under
        /// 45 degrees on purpose: the gap it leaves is what makes the ring read as separate
        /// slices you can click rather than a single dial.
        /// </remarks>
        private static void DrawWheelWedge(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            const float halfAngleDegrees = 42f;
            const float innerFraction = 0.4f;
            const float rimFraction = 0.9f;

            float centreX = (spec.Width - 1) * 0.5f;
            float centreY = (spec.Height - 1) * 0.5f;
            float outerRadius = Math.Min(centreX, centreY);
            float innerRadius = outerRadius * innerFraction;
            float rimRadius = outerRadius * rimFraction;
            double radians = halfAngleDegrees * Math.PI / 180.0;
            float cosLimit = (float)Math.Cos(radians);
            float sinLimit = (float)Math.Sin(radians);
            // Scaled with the texture, so the outline reads the same whatever size the wheel is
            // drawn at, and never thinner than the two pixels a line needs to exist at all.
            float edgeWidth = Math.Max(2f, outerRadius * 0.05f);

            for (int y = 0; y < spec.Height; y++)
            {
                for (int x = 0; x < spec.Width; x++)
                {
                    float dx = x - centreX;
                    float dy = y - centreY;
                    float distance = (float)Math.Sqrt((dx * dx) + (dy * dy));

                    if (distance < innerRadius || distance > outerRadius || distance <= 0.001f)
                    {
                        continue;
                    }

                    // The slice opens towards +y, so the cosine of the angle to that axis is
                    // the normalised y and no trigonometry is needed per pixel.
                    if (dy / distance < cosLimit)
                    {
                        continue;
                    }

                    // An edge all the way round: the two arcs, and a line down each straight
                    // side. The straight ones are measured as the distance to the boundary
                    // itself rather than as an angle, or the line would thin out to nothing
                    // towards the middle, where the two sides are closest together.
                    float toRight = Math.Abs((dx * cosLimit) - (dy * sinLimit));
                    float toLeft = Math.Abs((dx * cosLimit) + (dy * sinLimit));
                    bool edge = distance > rimRadius
                        || distance < innerRadius + edgeWidth
                        || toRight < edgeWidth
                        || toLeft < edgeWidth;
                    Set(pixels, spec, x, y, edge ? spec.Accent : spec.Body);
                }
            }
        }

        /// <summary>The disc in the middle of the wheel, with a ring around it.</summary>
        private static void DrawWheelHub(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            float centreX = (spec.Width - 1) * 0.5f;
            float centreY = (spec.Height - 1) * 0.5f;
            float outerRadius = Math.Min(centreX, centreY);
            float ringRadius = outerRadius - Math.Max(2f, outerRadius * 0.08f);

            for (int y = 0; y < spec.Height; y++)
            {
                for (int x = 0; x < spec.Width; x++)
                {
                    float dx = x - centreX;
                    float dy = y - centreY;
                    float distance = (float)Math.Sqrt((dx * dx) + (dy * dy));
                    if (distance > outerRadius)
                    {
                        continue;
                    }

                    Set(pixels, spec, x, y, distance > ringRadius ? spec.Accent : spec.Body);
                }
            }
        }

        private static void Fill(
            Color32[] pixels,
            PlaceholderSpriteSpec spec,
            int left,
            int bottom,
            int width,
            int height,
            Color32 colour)
        {
            for (int y = bottom; y < bottom + height; y++)
            {
                for (int x = left; x < left + width; x++)
                {
                    Set(pixels, spec, x, y, colour);
                }
            }
        }

        /// <summary>
        /// A tick box, hollow or ticked.
        /// </summary>
        /// <remarks>
        /// Drawn rather than written. The HUD is set in a pixel face whose symbol coverage is
        /// the font pack's business, and a tick that comes out as a hollow rectangle on somebody
        /// else's machine is worse than no tick at all. Both states are the same square so the
        /// text beside them does not shift when a line is ticked off.
        /// </remarks>
        private static void DrawTickBox(
            Color32[] pixels, PlaceholderSpriteSpec spec, bool ticked)
        {
            int border = Math.Max(1, spec.Width / 8);

            for (int y = 0; y < spec.Height; y++)
            {
                for (int x = 0; x < spec.Width; x++)
                {
                    bool edge = x < border || y < border
                                || x >= spec.Width - border || y >= spec.Height - border;
                    if (edge)
                    {
                        Set(pixels, spec, x, y, spec.Accent);
                    }
                }
            }

            if (!ticked)
            {
                return;
            }

            // Two strokes of a hand-drawn tick, measured off the box rather than fixed, so the
            // same shape comes out of a sixteen pixel box and a thirty-two pixel one.
            int thickness = Math.Max(1, spec.Height / 8);
            int shortLeg = Math.Max(2, spec.Width / 5);
            int longLeg = Math.Max(3, spec.Width / 3);
            int startX = spec.Width / 4;
            int startY = spec.Height / 2;

            for (int i = 0; i < shortLeg; i++)
            {
                for (int t = 0; t < thickness; t++)
                {
                    Set(pixels, spec, startX + i, startY - i - t, spec.Body);
                }
            }

            int turnX = startX + shortLeg - 1;
            int turnY = startY - shortLeg + 1;
            for (int i = 0; i < longLeg; i++)
            {
                for (int t = 0; t < thickness; t++)
                {
                    Set(pixels, spec, turnX + i, turnY + i - t, spec.Body);
                }
            }
        }

        /// <summary>A plus: two bars crossing in the middle, a third of the sprite wide.</summary>
        private static void DrawPlus(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int thick = Math.Max(2, Math.Min(spec.Width, spec.Height) / 4);
            int arm = Math.Max(thick + 2, Math.Min(spec.Width, spec.Height) * 3 / 4);

            Fill(
                pixels,
                spec,
                (spec.Width - arm) / 2,
                (spec.Height - thick) / 2,
                arm,
                thick,
                spec.Body);

            Fill(
                pixels,
                spec,
                (spec.Width - thick) / 2,
                (spec.Height - arm) / 2,
                thick,
                arm,
                spec.Body);
        }

        /// <summary>
        /// A hammer: a shaft running up the middle and a head across the top of it.
        /// </summary>
        /// <remarks>
        /// Measured off the sprite rather than fixed, so the same hammer comes out at any size
        /// the HUD asks for. Upright and symmetrical on purpose — a tilted one reads as a
        /// thrown axe at sixteen pixels, which is roughly the size this is seen at.
        /// </remarks>
        private static void DrawHammer(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int unit = Math.Max(1, Math.Min(spec.Width, spec.Height) / 16);

            // The shaft, from the bottom to just under the head.
            int shaftWide = Math.Max(2, unit * 3);
            int shaftX = (spec.Width - shaftWide) / 2;
            int shaftTall = (spec.Height * 11) / 16;
            Fill(pixels, spec, shaftX, unit * 2, shaftWide, shaftTall, spec.Body);

            // The head: a bar across the top, with the claw as a notch taken out of its left
            // end rather than drawn on — at this size a drawn claw is one grey pixel.
            int headTall = Math.Max(3, unit * 4);
            int headWide = (spec.Width * 11) / 16;
            int headX = (spec.Width - headWide) / 2;
            int headY = unit * 2 + shaftTall - unit;
            Fill(pixels, spec, headX, headY, headWide, headTall, spec.Accent);
            Fill(
                pixels,
                spec,
                headX,
                headY + (headTall / 3),
                Math.Max(1, unit * 2),
                Math.Max(1, headTall / 3),
                Transparent);
        }

        /// <summary>One cycle of a dotted rule: solid for half its width, then nothing.</summary>
        private static void DrawDottedRule(Color32[] pixels, PlaceholderSpriteSpec spec)
        {
            int dot = Math.Max(1, spec.Width / 2);
            Fill(pixels, spec, 0, 0, dot, spec.Height, spec.Accent);
        }

        private static void Set(
            Color32[] pixels, PlaceholderSpriteSpec spec, int x, int y, Color32 colour)
        {
            if (x < 0 || y < 0 || x >= spec.Width || y >= spec.Height)
            {
                return;
            }

            pixels[(y * spec.Width) + x] = colour;
        }
    }
}
