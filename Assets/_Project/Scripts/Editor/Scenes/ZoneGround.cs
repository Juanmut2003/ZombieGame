#nullable enable

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// Reads a drawn map and says what kind of ground each cell is.
    /// </summary>
    /// <remarks>
    /// The legend in <see cref="ZoneMaps"/> mixes two things that look alike in a text file and
    /// nothing alike on screen: four characters say what the ground is, and five more say what is
    /// standing on it. Treating the second group as ground is how a zombie nest in the middle of a
    /// street came out as a grey square in the tarmac — correct by the letter of the map, plainly
    /// wrong to look at.
    /// Kept apart from the scene builder because it is pure map arithmetic, which CLAUDE.md asks
    /// to be testable without opening the editor, and because it is the half that is easy to get
    /// subtly wrong.
    /// </remarks>
    public static class ZoneGround
    {
        /// <summary>Open grass or garden.</summary>
        public const char Grass = 'g';

        /// <summary>Roadway.</summary>
        public const char Road = 'r';

        /// <summary>Pavement along a road.</summary>
        public const char Pavement = 'p';

        /// <summary>A floor indoors.</summary>
        public const char Indoors = '.';

        /// <summary>The threshold of a door: floor, but worth being able to see from outside.</summary>
        public const char Doorway = 'd';

        /// <summary>Steps up to a door. Outdoor ground, walked over.</summary>
        public const char Steps = 's';

        /// <summary>A zebra crossing. Road, painted.</summary>
        public const char Crossing = 'c';

        /// <summary>A brick building.</summary>
        public const char Brick = '#';

        /// <summary>A timber-clad building. The same thing in the other material.</summary>
        public const char Timber = 'w';

        /// <summary>A garage door in the front of a building.</summary>
        public const char Garage = 'A';

        /// <summary>A roof the weather has been through.</summary>
        public const char Ruin = 'O';

        /// <summary>A castle wall: the same job as a brick building, in grey stone.</summary>
        public const char Stone = 'S';

        /// <summary>A carpet on an indoor floor. Walked over, never stood on by anything else.</summary>
        public const char Carpet = '~';

        /// <summary>A fountain or a well in a courtyard. It stops people.</summary>
        public const char Fountain = 'W';

        /// <summary>
        /// The ground a character counts as when something else is standing on it, or nul when
        /// it is not ground at all.
        /// </summary>
        /// <remarks>
        /// A crossing is road that has been painted and steps are pavement that has been laid in
        /// a step, so anything working out what it is standing beside should see road and
        /// pavement. Without this a crate at the kerb of a crossing came out standing on the
        /// floor of a room that is not there.
        /// </remarks>
        public static char GroundOf(char marker) => marker switch
        {
            Grass => Grass,
            Road => Road,
            Pavement => Pavement,
            Crossing => Road,
            Steps => Pavement,
            _ => '\0',
        };

        /// <summary>
        /// What the cell at <paramref name="column"/>, <paramref name="row"/> is standing on,
        /// looking past whatever the map put on top of it.
        /// </summary>
        public static char Under(string[] rows, int column, int row)
        {
            if (row < 0 || row >= rows.Length || column < 0 || column >= rows[row].Length)
            {
                // Off the map is not ground of any kind. Said once, here, so that no caller has
                // to guess what the eight cells around a corner cell were.
                return Indoors;
            }

            char ground = GroundOf(At(rows, column, row));
            if (ground != '\0')
            {
                return ground;
            }

            if (IsDoorway(rows, column, row))
            {
                return Doorway;
            }

            // A marker takes the ground of what it actually touches — the four cells sharing an
            // edge with it, and only those. The diagonals are consulted when the four say
            // nothing, and never otherwise: a pavement one cell wide has a road along one edge
            // and road on both of the diagonals past it, so counting all eight puts the squad's
            // own starting cell in the middle of the carriageway.
            char touching = Commonest(rows, column, row, diagonals: false);
            return touching != '\0' ? touching : Commonest(rows, column, row, diagonals: true);
        }

        /// <summary>The ground most of a cell's neighbours are, or nul when none of them is ground.</summary>
        private static char Commonest(string[] rows, int column, int row, bool diagonals)
        {
            int grass = 0, road = 0, pavement = 0, indoors = 0, carpet = 0;
            for (int downwards = -1; downwards <= 1; downwards++)
            {
                for (int across = -1; across <= 1; across++)
                {
                    bool diagonal = downwards != 0 && across != 0;
                    if ((downwards == 0 && across == 0) || diagonal != diagonals)
                    {
                        continue;
                    }

                    char neighbour = At(rows, column + across, row + downwards);
                    switch (GroundOf(neighbour) is var ground && ground != '\0' ? ground : neighbour)
                    {
                        case Grass: grass++; break;
                        case Road: road++; break;
                        case Pavement: pavement++; break;
                        case Indoors: indoors++; break;
                        case Carpet: carpet++; break;
                    }
                }
            }

            // A marker standing on a carpet keeps the carpet, the same way one standing on a
            // road keeps the road. Without this the King came out standing on a square of bare
            // floor cut out of the middle of his own carpet.
            if (carpet > indoors && carpet >= grass && carpet >= road && carpet >= pavement)
            {
                return Carpet;
            }

            if (grass == 0 && road == 0 && pavement == 0)
            {
                return indoors > 0 || diagonals ? Indoors : '\0';
            }

            // Indoors wins a tie, because a crate in a room is ringed by the room's own walls and
            // sees very little of anything else.
            if (indoors >= grass && indoors >= road && indoors >= pavement)
            {
                return Indoors;
            }

            if (grass >= road && grass >= pavement)
            {
                return Grass;
            }

            return road >= pavement ? Road : Pavement;
        }

        /// <summary>
        /// Whether this cell is a gap through a wall: floor, with wall on both sides of it.
        /// </summary>
        public static bool IsDoorway(string[] rows, int column, int row)
        {
            if (At(rows, column, row) != Indoors)
            {
                return false;
            }

            return (IsWall(rows, column - 1, row) && IsWall(rows, column + 1, row))
                   || (IsWall(rows, column, row - 1) && IsWall(rows, column, row + 1));
        }

        /// <summary>
        /// Whether this wall is the front of a building: the side facing down the screen.
        /// </summary>
        /// <remarks>
        /// True when the cell below is outside and the cell above is not. The second half matters
        /// as much as the first: a single-thickness garden wall is open on both sides and is not
        /// anybody's frontage, and painting a house front on it would leave a facade standing in
        /// a field with nothing behind it.
        /// </remarks>
        public static bool IsFrontWall(string[] rows, int column, int row)
        {
            char self = At(rows, column, row);
            if (self != Brick && self != Timber && self != Stone)
            {
                return false;
            }

            // Rows are written downwards, so the cell below on the screen is the next row.
            char below = At(rows, column, row + 1);
            char above = At(rows, column, row - 1);

            bool outsideBelow = GroundOf(below) != '\0';
            bool insideAbove = IsWall(rows, column, row - 1) || above == Indoors;
            return outsideBelow && insideAbove;
        }

        /// <summary>
        /// Whether a front wall is the end of its run, and which end.
        /// </summary>
        /// <remarks>
        /// The art has an upright post for the corner of a building, which is what a terrace
        /// needs where one house stops: without it a row of fronts runs off into nothing and the
        /// end house has no edge. The post is drawn facing right, so the left-hand end of a run
        /// is the same tile mirrored — <paramref name="mirrored"/> says which.
        /// </remarks>
        public static bool IsFrontEnd(string[] rows, int column, int row, out bool mirrored)
        {
            mirrored = false;
            if (!IsFrontWall(rows, column, row))
            {
                return false;
            }

            bool left = !IsFrontWall(rows, column - 1, row);
            bool right = !IsFrontWall(rows, column + 1, row);

            // A front one cell wide is both ends at once. Drawn as the right-hand post, because
            // a single post has to be one or the other and the unmirrored tile is the one the
            // artist drew.
            mirrored = left && !right;
            return left || right;
        }

        /// <summary>Which material a building is built of, for picking its front.</summary>
        public static char MaterialAt(string[] rows, int column, int row) =>
            At(rows, column, row) switch { Timber => Timber, Stone => Stone, _ => Brick };

        /// <summary>A piece of the edge of a road, as the art draws it.</summary>
        public enum RoadEdge
        {
            /// <summary>Open carriageway: nothing to draw but the road itself.</summary>
            None,

            /// <summary>A kerb with a verge behind it.</summary>
            KerbGrass,

            /// <summary>A kerb with a pavement behind it, and the white edge line on the road.</summary>
            KerbLine,

            /// <summary>A kerb turning a corner.</summary>
            Curve,

            /// <summary>A crossing with its four corners, for a lane one cell wide.</summary>
            Junction,
        }

        /// <summary>
        /// The piece of kerb a road cell needs, and how far to turn it.
        /// </summary>
        /// <remarks>
        /// This is the auto-tiler the legend has no character for: a kerb is not something a
        /// person draws, it is what the shape of the street implies, and asking for one
        /// character per rotation would be four characters that mean the same thing and three
        /// chances to pick the wrong one.
        /// <paramref name="turns"/> counts quarter turns anticlockwise from the art as drawn:
        /// the kerb has its verge to the east, the curve has its corner to the north-west.
        /// </remarks>
        public static RoadEdge EdgeOfRoad(string[] rows, int column, int row, out int turns)
        {
            turns = 0;

            // The zebra is a drawing of its own and a kerb painted over it would rub it out.
            if (At(rows, column, row) == Crossing || Under(rows, column, row) != Road)
            {
                return RoadEdge.None;
            }

            var open = new bool[4];
            int closed = 0;
            for (int side = 0; side < 4; side++)
            {
                open[side] = IsRoad(rows, column + Across(side), row + Down(side));
                if (!open[side])
                {
                    closed++;
                }
            }

            if (closed == 1)
            {
                for (int side = 0; side < 4; side++)
                {
                    if (open[side])
                    {
                        continue;
                    }

                    turns = side;
                    return Under(rows, column + Across(side), row + Down(side)) == Grass
                        ? RoadEdge.KerbGrass
                        : RoadEdge.KerbLine;
                }
            }

            if (closed == 2)
            {
                // Two closed sides that share a corner are a kerb turning; two opposite are a
                // lane one cell wide, which has a kerb on both sides and no tile that says so.
                for (int side = 0; side < 4; side++)
                {
                    if (!open[side] && !open[(side + 1) % 4])
                    {
                        turns = (side + 3) % 4;
                        return RoadEdge.Curve;
                    }
                }

                return RoadEdge.None;
            }

            if (closed == 0 && Corners(rows, column, row) == 4)
            {
                return RoadEdge.Junction;
            }

            return RoadEdge.None;
        }

        /// <summary>How many of a cell's four diagonal neighbours are not road.</summary>
        private static int Corners(string[] rows, int column, int row)
        {
            int kerbed = 0;
            for (int side = 0; side < 4; side++)
            {
                int across = Across(side) + Across((side + 1) % 4);
                int down = Down(side) + Down((side + 1) % 4);
                if (!IsRoad(rows, column + across, row + down))
                {
                    kerbed++;
                }
            }

            return kerbed;
        }

        /// <summary>A piece of a roof, as the art draws it.</summary>
        public enum RoofPiece
        {
            /// <summary>The slope between the edges: plain slate.</summary>
            Plain,

            /// <summary>The lower edge of a roof, with its gutter.</summary>
            Eave,

            /// <summary>The line along the top where two slopes meet.</summary>
            Ridge,

            /// <summary>The line running down from a corner to the ridge.</summary>
            Hip,

            /// <summary>The end of a ridge, where the roof comes to a point.</summary>
            Gable,
        }

        /// <summary>
        /// Which piece of roof a building cell is, and how far to turn it.
        /// </summary>
        /// <remarks>
        /// Worked out from how far the cell is from the edge of its building in each of the four
        /// directions — the same arithmetic a real roof is built with. Where two of those
        /// distances are the shortest and equal, two slopes meet: side by side they meet along a
        /// ridge, at right angles along a hip, and three at once is the hipped end of a ridge.
        /// A wall one or two cells thick, which is what most buildings here are, comes out as
        /// eaves all the way round, which is exactly right: that is a roof seen from above with
        /// nothing in between.
        /// <paramref name="turns"/> counts quarter turns anticlockwise from the art as drawn:
        /// the eave has its gutter to the south, the ridge runs north to south, the hip has its
        /// corner to the north-west and the gable points south.
        /// </remarks>
        public static RoofPiece ShapeOfRoof(string[] rows, int column, int row, out int turns)
        {
            turns = 0;
            if (!IsWall(rows, column, row))
            {
                return RoofPiece.Plain;
            }

            var depth = new int[4];
            int shortest = int.MaxValue;
            for (int side = 0; side < 4; side++)
            {
                depth[side] = Depth(rows, column, row, side);
                shortest = System.Math.Min(shortest, depth[side]);
            }

            if (shortest == 0)
            {
                turns = (Edge(rows, column, row, depth) + 1) % 4;
                return RoofPiece.Eave;
            }

            int meeting = 0;
            for (int side = 0; side < 4; side++)
            {
                if (depth[side] == shortest)
                {
                    meeting++;
                }
            }

            switch (meeting)
            {
                case 1:
                    return RoofPiece.Plain;

                case 2:
                    // East and west equally far means the fold runs north to south, which is the
                    // ridge as drawn; north and south equally far is the same line turned.
                    if (depth[0] == shortest && depth[2] == shortest)
                    {
                        return RoofPiece.Ridge;
                    }

                    if (depth[1] == shortest && depth[3] == shortest)
                    {
                        turns = 1;
                        return RoofPiece.Ridge;
                    }

                    for (int side = 0; side < 4; side++)
                    {
                        if (depth[side] == shortest && depth[(side + 1) % 4] == shortest)
                        {
                            turns = (side + 3) % 4;
                            return RoofPiece.Hip;
                        }
                    }

                    return RoofPiece.Plain;

                default:
                    // Three sides at once is the hipped end of a ridge: it points at the one of
                    // them whose opposite side is further away. Four is a pyramid, which has no
                    // ridge to end and is drawn as an end pointing south all the same.
                    for (int side = 0; side < 4; side++)
                    {
                        if (depth[side] == shortest && depth[(side + 2) % 4] != shortest)
                        {
                            turns = (side + 1) % 4;
                            return RoofPiece.Gable;
                        }
                    }

                    return RoofPiece.Gable;
            }
        }

        /// <summary>
        /// Which side of a building cell its eave belongs on: the one facing outdoors, and a
        /// side facing a room only when there is no other.
        /// </summary>
        /// <remarks>
        /// A wall one cell thick has nothing on either side of it, and a gutter hanging over the
        /// sitting room is the one way to get this plainly wrong.
        /// </remarks>
        private static int Edge(string[] rows, int column, int row, int[] depth)
        {
            // South first, then north, then the sides: the south edge is the one the player is
            // looking at, so where a corner has to choose, it chooses the one that shows.
            int[] order = { 3, 1, 0, 2 };
            int fallback = -1;

            foreach (int side in order)
            {
                if (depth[side] != 0)
                {
                    continue;
                }

                if (GroundOf(At(rows, column + Across(side), row + Down(side))) != '\0')
                {
                    return side;
                }

                if (fallback < 0)
                {
                    fallback = side;
                }
            }

            return fallback < 0 ? 3 : fallback;
        }

        /// <summary>How many cells of building stand between this one and the open air.</summary>
        private static int Depth(string[] rows, int column, int row, int side)
        {
            // Far enough to cross any building a zone is likely to hold, and short enough that
            // the ring of wall round the map does not walk the length of it four times a cell.
            const int Far = 24;

            for (int step = 1; step <= Far; step++)
            {
                if (!IsWall(rows, column + (Across(side) * step), row + (Down(side) * step)))
                {
                    return step - 1;
                }
            }

            return Far;
        }

        /// <summary>East, north, west, south, counted anticlockwise the way a turn is.</summary>
        private static int Across(int side) => side switch { 0 => 1, 2 => -1, _ => 0 };

        /// <summary>The same four, in rows — which are written downwards, so north is -1.</summary>
        private static int Down(int side) => side switch { 1 => -1, 3 => 1, _ => 0 };

        /// <summary>
        /// Whether this cell is the middle of a street running north to south, or east to west.
        /// </summary>
        /// <remarks>
        /// The centre of a three-wide street has road either side of it and something else beyond
        /// that. At a crossing both hold at once and neither is reported: a junction with lane
        /// markings painted straight through reads as two roads drawn over each other.
        /// </remarks>
        public static bool IsStreetCentre(string[] rows, int column, int row, out bool vertical)
        {
            bool northSouth = IsRoad(rows, column - 1, row) && IsRoad(rows, column + 1, row)
                              && !IsRoad(rows, column - 2, row) && !IsRoad(rows, column + 2, row);
            bool eastWest = IsRoad(rows, column, row - 1) && IsRoad(rows, column, row + 1)
                            && !IsRoad(rows, column, row - 2) && !IsRoad(rows, column, row + 2);

            vertical = northSouth;
            return northSouth != eastWest;
        }

        private static bool IsRoad(string[] rows, int column, int row) =>
            Under(rows, column, row) == Road;

        /// <summary>
        /// Whether this cell is part of a building: any of its materials, a garage door in its
        /// front, or a roof the weather has been through.
        /// </summary>
        public static bool IsWall(string[] rows, int column, int row) =>
            At(rows, column, row) is Brick or Timber or Garage or Ruin or Stone;

        /// <summary>
        /// Whether a map character stops people: a wall in any material, or one of the props that
        /// stand in the way — a wreck, a fence, bins, a lamp or torch, a fountain.
        /// </summary>
        /// <remarks>
        /// Scrub and a gate are not here on purpose: scrub is cover that can be walked through and
        /// a gate is the one cell of a fence people are meant to use.
        /// </remarks>
        public static bool IsSolid(char marker) =>
            marker is Brick or Timber or Garage or Ruin or Stone or 'v' or 'f' or 'b' or 'l' or Fountain;

        /// <summary>The character at a cell, or a wall for anything off the map.</summary>
        private static char At(string[] rows, int column, int row) =>
            row >= 0 && row < rows.Length && column >= 0 && column < rows[row].Length
                ? rows[row][column]
                : '#';
    }
}
