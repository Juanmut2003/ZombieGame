#nullable enable
using System.Text;

namespace ZombieGame.Editor.Scenes
{
    /// <summary>
    /// The hand-drawn layouts, as text.
    /// </summary>
    /// <remarks>
    /// A zone is drawn rather than generated. PROJECT.md §7 asks for handcrafted templates that
    /// are then dressed procedurally, and the handcrafted half has to live somewhere a person can
    /// change in ten seconds and a reviewer can read in a diff. A tilemap in a scene file is
    /// neither; twenty lines of text are both.
    /// Legend, ground first: <c>#</c> wall, <c>.</c> floor, <c>g</c> grass, <c>r</c> road,
    /// <c>p</c> pavement, space nothing. Then what stands on it: <c>t</c> scrub, which hides
    /// whoever walks into it and stops nobody, <c>v</c> a wrecked car and <c>f</c> fencing, which
    /// both stop people without being a building. And the markers: <c>P</c> where the squad
    /// starts, <c>X</c> the way out, <c>L</c> a container worth going through, <c>Z</c> somewhere
    /// zombies are standing about.
    /// The castle adds to it: <c>S</c> castle stone, <c>~</c> carpet, <c>W</c> a fountain,
    /// <c>K</c> the one body a zone's boss is, and
    /// <c>&lt;</c> and <c>&gt;</c> for the two ends of a staircase. A zone with several floors is a
    /// <see cref="ZoneLayout"/>, one map per floor, all the same size.
    /// </remarks>
    public static class ZoneMaps
    {
        /// <summary>
        /// The town: a crossroads with houses, a school, a park, a filling station and a market,
        /// drawn after the reference picture.
        /// </summary>
        /// <remarks>
        /// The tutorial zone, and laid out to teach rather than to test. The squad arrives at the
        /// bottom of the map and the way out is at the top, so the whole run is one journey across
        /// town: the buildings on the route hold what it was sent for, and the streets between
        /// them are open enough to see trouble coming and wide enough to walk round it.
        /// The park in the north is the one place the way out can be seen from a distance, which
        /// is what makes the last stretch a decision rather than a search.
        /// </remarks>
        public static string[] Town { get; } =
        {
            "############################################################################",
            "#ttttttttttttttttttttttttttttttttttttXXXttttttttttttttttttttttttttttttttttt#",
            "#ttttttttttttttttttttttttttttttttttttpppttttttttttttttttttttttttttttttttttt#",
            "#ttttttttttttttttttttttttttttttttttttpppttttttttttttttttttttttttttttttttttt#",
            "#ttttttttttttttttttttttttttttttttttttpppttttttttttttttttttttttttttttttttttt#",
            "#ttttttttttttttttttttttttttttttttttttpppttttttttttttttttttttttttttttttttttt#",
            "#gggprrrpgggggggggggprrrpggggggggggggpppgggggggggggprrrpgggggggggggggprrrpg#",
            "#gggprrrpgggggggggggprrrpgggffffffgggpppgggfffffgggprrrpgggggggggggggprrrpg#",
            "#gggprrrp#########ggprrrpggggggggggtgpppgggggggggggprrrpg##########ggprrrpg#",
            "#gggprrrp#.......#ggprrrpgggtggggggggpppggggtggggggprrrpg#........#ggprrrpg#",
            "#gggprrrp#.L.....#ggprrrpggggggggggggpppgggggZgggggprrrpg#.L......#ggprrrpg#",
            "#gggprrrp#.....L.#ggprrrpggggggggZgggpppgggggggggggprrrpg#......L.#ggprrrpg#",
            "#gggprrrp#.......#ggprrrpggggtgggggggpppgggggggtgggprrrpg#........#ggprrrpg#",
            "#gggprrrp####.####ggprrrpggggggtgggggpppgtgggggggggprrrpg####.#####ggprrrpg#",
            "#pppprrrppppppppppppprrrppgggggggggggpppggggggggggpprrrppppppppppppppprrrpp#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#rrrrrrrrrrrrrrvrrrrrrrrZrrrrrrrrrrrrrrrrrrrrrrrrrvrrrrrrrrrZrrrrrrrrrrrrrr#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#pppprrrppppppppppppprrrppp######################ppprrrppppppppppppppprrrpp#",
            "#gggprrrp####.####ggprrrpgg#....................#ggprrrpg####.#####ggprrrpg#",
            "#gggprrrp#.......#ggprrrpgg#..L.....L.......L...#ggprrrpg#........#ggprrrpg#",
            "#gggprrrp#.L.....#ggprrrpgg#.................Z..#ggprrrpg#.L......#ggprrrpg#",
            "#gggprrrp#.......#ggprrrpgg#....Z......L........#ggprrrpg#........#ggprrrpg#",
            "#gggprrrp#.....L.#ggprrrpgg#....................#ggprrrpg#......L.#ggprrrpg#",
            "#gggprrrp#.......#ggprrrpgg######.########.######ggprrrpg#........#ggprrrpg#",
            "#gggprrrp#########ggprrrpggppppppppppppppppppppppggprrrpg##########ggprrrpg#",
            "#gggprrrpgggggggggggprrrpggppppppppppppppppppppppggprrrpgggggggggggggprrrpg#",
            "#gggprrrpgggggggggggprrrpggppppppppppZpppppppppppggprrrpgggggggggggggprrrpg#",
            "#gggprrrpgggggggggggprrrpggppppppppppppppppppppppggprrrpgggggggggggggprrrpg#",
            "#pppprrrppppppppppppprrrpppppppppppppppppppppppppppprrrppppppppppppppprrrpp#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#rrrrrrrrrrrrZrrrrrrrrrrrrrrrrvrrrrrrrrrrrrrrrrZrrrrrrrrrrrrvrrrrrrrrrrrrrr#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#pppprrrpppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppprrrpp#",
            "#gggprrrpgggggpppZpppppppppgggggggggggggggggppppZpppppppppZppggggggggprrrpg#",
            "#gggprrrpggggg#####.#####ggggggggggggggggggg######.#######gggggggggggprrrpg#",
            "#gggprrrpggggg#.........#ggggggggggggggggggg#............#gggggggggggprrrpg#",
            "#gggprrrpggggg#.L.....L.#ggggggggggggggggggg#.L.....L...L#gggggggggggprrrpg#",
            "#gggprrrpggggg###########ggggggggggggggggggg##############gggggggggggprrrpg#",
            "#pppprrrppppppppppppprrrpppppppppppppppppppppppppppprrrppppppppppppppprrrpp#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#rrrrrrrrrrrrrrrrrrrvrrrrrrrZrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrZrrvrrrrrrrr#",
            "#rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr#",
            "#pppprrrppppppppppppprrrpppppppppppppPpppppppppppppprrrppppppppppppppprrrpp#",
            "#gggprrrp####.#####gprrrpggggg######.######ggggggggprrrpg#####.#####gprrrpg#",
            "#gggprrrp#........#gprrrpggggg#...........#gppppppgprrrpg#.........#gprrrpg#",
            "#gggprrrp#......L.#gprrrpggggg#.........L.#gpLppLpgprrrpg#.......L.#gprrrpg#",
            "#gggprrrp#.L......#gprrrpggggg#..L........#gppppppgprrrpg#.L.......#gprrrpg#",
            "#gggprrrp#........#gprrrpggggg#...........#gpppLppgprrrpg#.........#gprrrpg#",
            "#gggprrrp##########gprrrpggggg#############gppppppgprrrpg###########gprrrpg#",
            "############################################################################",
        };

        /// <summary>
        /// The depot: a loading bay to arrive in, three storerooms with shelves, and a yard gate
        /// to leave by.
        /// </summary>
        /// <remarks>
        /// Drawn around one question: is the shortest way back to the gate worth the room with
        /// the most shelves in it? The two store rooms on the right hold the loot and are the
        /// furthest from the way out, the corridor between them is a lane zombies will walk, and
        /// the side office is the quiet route that costs time. Walking it is a decision; running
        /// it is louder and therefore a different decision.
        /// </remarks>
        public static string[] Depot { get; } =
        {
            "#########################",
            "#....#........#....L...L#",
            "#.P..#...Z....#....#....#",
            "#....#........#....#..Z.#",
            "#....######.####....#...#",
            "#.......................#",
            "#....######.##.##########",
            "#....#....#.#...L...L...#",
            "#..Z.#.L..#.#...........#",
            "#....#....#.#......Z....#",
            "#....#....#.#...........#",
            "#.####....#.#....####...#",
            "#.#..#....#.#....#..#..L#",
            "#.#..#......#....#..#...#",
            "#.#..##############..####",
            "#.#..........L......#...#",
            "#.#...L...Z.......L.#.X.#",
            "#.#.............L...#...#",
            "#.########.##########...#",
            "#.......................#",
            "#########################",
        };


        /// <summary>
        /// The farmstead: a track between two fields, a farmhouse and a barn.
        /// </summary>
        /// <remarks>
        /// The second handcrafted zone, and deliberately the opposite of the town. The town is
        /// a grid of streets where every corner hides something; this is open ground with two
        /// buildings on it, so the trouble is visible from a long way off and the decision is
        /// whether to cross the field or take the track.
        /// The track runs the length of the map with the squad at one end and the way out at
        /// the other, which makes the whole run reversible: everything worth carrying is off to
        /// one side, so going in is a detour and coming out is the same road back.
        /// The fields are scrub. They hide whoever walks into them and stop nobody, which cuts
        /// both ways — it is the only cover on the map and the only place something can be
        /// standing that cannot be seen.
        /// </remarks>
        public static string[] Farm { get; } =
        {
﻿            "################################################",
            "#ggggggggggggggggggggprXrpggggggggggggggggggggg#",
            "#ggggggggggggggggggggprrrpggggggggggggggggggggg#",
            "#gtttttttttttttttttggprrrpgggtttttttttttttttttg#",
            "#gtttttttttttttttttggprrrpgggtttttttttttttttttg#",
            "#gtttttttttttttttttggprrrpgggtttttttttttttttttg#",
            "#gtttttttttttttttttggprZrpgggtttttttttttttttttg#",
            "#gtttttttttttttttttggprrrpgggtttttttttttttttttg#",
            "#gtttttttttttttttttggprrrpgggtttttttttttttttttg#",
            "#ggffffffGffffffgggggprrrpggggggggggggggggggggg#",
            "#ggpppppppppppppgggggprrrpggggggwwwwwwwwwwwwwgg#",
            "#ggp####OOO####pgggggprrrpggggggw...........wgg#",
            "#ggp#.........#pggggglrrrpppppppw..L........wgg#",
            "#ggp#.L.......#pgggggprrrppLppppw........L..wgg#",
            "#ggp#....Z....#pgggggprrrpppppppw...........wgg#",
            "#ggp#......L..#pgggggprrrpppppLpw.....Z.....wgg#",
            "#ggp#.........#pgggggprrrpppLpppw.Z.L.....L.wgg#",
            "#ggp#####.#####pgggggprrrpppppppw...........wgg#",
            "#ggppppppsppppppgggggprrrpppZpppwwwAA..wwwwwwgg#",
            "#ggggggggggggggggggggpcccpppppppgbggggggggggggg#",
            "#gttttttttttttttttggglrrrpggggggggggggggggggggg#",
            "#gttttttttttttttttgggprrrpgggggtttttttttttttttg#",
            "#gttttttttttttttttgggprrrpggLggtttttttttttttttg#",
            "#gttttttttttttttttgggprrrpgggggtttttttttttttttg#",
            "#gttttttttttttttttgggprZrpgggggtttttttttttttttg#",
            "#gttttttttttttttttgggprrrpgggggtttttttttttttttg#",
            "#gttttttttttttttttgggprrrpgggggtttttttttttttttg#",
            "#ggggggggggggggggggggprrrpggggggggggggggggggggg#",
            "#ggggggggggggggggggggprPrpggggggggggggggggggggg#",
            "################################################",
        };

        /// <summary>
        /// What each building of the town is, and what is in it.
        /// </summary>
        /// <remarks>
        /// The drawing says where the walls are and this says what the place was, which is the
        /// only thing that makes two rooms of the same size different to walk into: a chemist is
        /// cabinets and a hospital bed, a hardware shop is a workbench and a tool chest, and the
        /// supermarket is shelves the length of it. Before this the town's containers were all
        /// one crate holding one table's worth of whatever, and a street of them read as a
        /// warehouse rather than as a town.
        /// Every building on the map is named, because a building nobody named is furnished out
        /// of the leftovers set and reads as the one room the designer forgot.
        /// Fuel is the one store a colony cannot work for. Materials come out of the workshop,
        /// food and water off the fields, but a tank of diesel has to be found, and until it is
        /// found the world map is a picture rather than a place — a zone is reached by driving to
        /// it, so a colony out of fuel cannot go and get any. That is a dead end, not a hard
        /// spot, so every zone now has somewhere fuel comes from.
        /// Drawn as a forecourt rather than a building: a few drums where a tanker could once be
        /// pulled up, beside the road the squad arrives on, which is both what one looked like
        /// and what makes it worth the walk. The room is what carries the loot table, so the
        /// drums inside it hold fuel instead of whatever the rest of the zone holds, and the
        /// pumps standing about on it are dressing — there is nothing left in a pump.
        /// </remarks>
        public static ZoneRoom[] TownRooms { get; } =
        {
            new("Corner shop", 0, 10, 9, 16, 13, null, "Pantry"),
            new("Chemist", 0, 58, 9, 65, 13, "Infirmary"),
            new("Flats, west", 0, 10, 19, 16, 24, null, "Bedchamber"),
            new("Supermarket", 0, 28, 19, 47, 24, null, "Kitchen"),
            new("Hardware shop", 0, 58, 19, 65, 24, null, "Workshop"),
            new("Police station", 0, 15, 35, 23, 37, null, "Guardroom"),
            new("Library", 0, 45, 35, 56, 37, null, "Library"),
            new("Flats, south", 0, 10, 44, 17, 48, null, "Bedchamber"),
            new("Garage", 0, 31, 44, 41, 48, null, "Workshop"),
            new("Public house", 0, 58, 44, 66, 48, null, "Kitchen"),
            new("Filling station", 0, 44, 45, 49, 49, "Pumps"),
        };

        /// <summary>
        /// What each part of the depot is. See <see cref="TownRooms"/>.
        /// </summary>
        /// <remarks>
        /// One building, so the rooms are the drawn bays rather than separate places: the yard to
        /// arrive in, the sorting floor, two stores, the office over the corridor, the tool crib
        /// behind the main store, and the fuel in the back hall. The yard and the sorting floor
        /// are deliberately nameless as far as loot goes — a depot that pays everywhere is a
        /// depot with no reason to walk to the back of it.
        /// </remarks>
        public static ZoneRoom[] DepotRooms { get; } =
        {
            new("Loading bay", 0, 1, 1, 4, 10, null),
            new("Sorting floor", 0, 6, 1, 13, 3, null),
            new("Store room", 0, 15, 1, 23, 4, null, "Pantry"),
            new("Office", 0, 6, 7, 9, 13, null, "Library"),
            new("Main store", 0, 13, 7, 23, 10, null, "Workshop"),
            new("Tool crib", 0, 21, 11, 23, 13, null, "Workshop"),
            new("Fuel store", 0, 12, 15, 19, 17, "Pumps"),
        };

        /// <summary>
        /// What each part of the farmstead is. See <see cref="TownRooms"/>.
        /// </summary>
        public static ZoneRoom[] FarmRooms { get; } =
        {
            new("Farmhouse", 0, 5, 12, 13, 17, null, "Kitchen"),
            new("Barn", 0, 33, 11, 43, 18, null, "Workshop"),
            new("Farm pumps", 0, 25, 12, 31, 17, "Pumps"),
        };

        /// <summary>The town: one floor, with the filling station off the east street.</summary>
        public static ZoneLayout TownZone { get; } = ZoneLayout.Single(Town, TownRooms);

        /// <summary>The depot: one floor, with the fuel store in the back hall.</summary>
        public static ZoneLayout DepotZone { get; } = ZoneLayout.Single(Depot, DepotRooms);

        /// <summary>The farmstead: one floor, with the pumps on the barn yard.</summary>
        public static ZoneLayout FarmZone { get; } = ZoneLayout.Single(Farm, FarmRooms);

        /// <summary>
        /// The castle cellar: storerooms under the kitchen, a dungeon, and a vault behind a guardroom.
        /// </summary>
        /// <remarks>
        /// The deepest floor, and the one the best rooms hang off. Two stairs come down into it, one under the
        /// kitchen and one under the armoury, and a long passage ties them together, so the cellar can be
        /// walked as a ring from either end. The treasury sits at the far end of the passage behind a
        /// guardroom: the shortest way to it is past everything else.
        /// Legend additions: <c>S</c> castle stone, <c>~</c> carpet, <c>W</c> fountain, <c>&lt;</c> stairs up
        /// and <c>&gt;</c> stairs down; every stair has its other half at the same column and row on the next
        /// floor. All three castle floors are 80 by 64.
        /// </remarks>
        public static string[] CastleCellar { get; } =
        {
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "              SS.............S....S....S....S.....S.............SS              ",
            "              SS..<<.......L.S.LZ.S..Z.S.LZ.S..Z..S..L..........SS              ",
            "              SS.............S....S....S....S.....S.............SS              ",
            "              SS.............S....S....S....S.....S.............SS              ",
            "              SS......Z......S....................S.....Z.L.....SS              ",
            "              SS.............SSS.SSSSSSSSSSSSSS.SSS.............SS              ",
            "              SS.............S.l................l.S.........Z...SS              ",
            "              SS.........Z.........Z........Z...................SS              ",
            "              SS.L....L....L.S....................S...........L.SS              ",
            "              SS.............SSS.SSSSSSS.SSSSSS.SSS.............SS              ",
            "              SSSSSSSS.SSSSSSS.....S........S.....SSSSSSS.SSSSSSSS              ",
            "              SS.............S.....S.L.Z....S.....S.............SS              ",
            "              SS.L.........L.S.....S....Z.L.S.....S..........<<.SS              ",
            "              SS.............S.....S........S.....S.............SS              ",
            "              SS.............S..Z..SSSS.SSSSS..Z..S.......L.....SS              ",
            "              SS.....Z.............S........S...................SS              ",
            "              SS.............S.....S.L....L.S.....S....Z...Z....SS              ",
            "              SS.............S.....S...Z.Z..S.....S.............SS              ",
            "              SS.L.........L.S..l..S.L....L.S..l..S..L........L.SS              ",
            "              SS.............S.....S..Z.....S.....S.............SS              ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
        };

        /// <summary>
        /// The castle at ground level: the approach road, the gatehouse, the courtyard and the palas.
        /// </summary>
        /// <remarks>
        /// The floor the squad starts and leaves on. The road comes up from the south to the gatehouse, the
        /// courtyard opens behind it with the chapel and the smithy either side, and the palas holds the
        /// kitchen, infirmary, hall, dining hall and armoury around a loop of doors. The way out is the east
        /// postern, on the far side of the courtyard from the gate: the run is a journey, not a visit.
        /// Legend additions: <c>S</c> castle stone, <c>~</c> carpet, <c>W</c> fountain, <c>&lt;</c> stairs up
        /// and <c>&gt;</c> stairs down; every stair has its other half at the same column and row on the next
        /// floor. All three castle floors are 80 by 64.
        /// </remarks>
        public static string[] CastleGround { get; } =
        {
            "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS",
            "SgttttgtttttgtttgtggttttttttgtggggtttggtttttttttggggtggtgtgttgttttttttggtgtgttgS",
            "StttttttttttttgtttgttttttttttttttttttttttttgtttttgttttgtttttttttgtttttgtgtttgttS",
            "SttttgggttttgtttttttttgtttttttttttgttgtgtttgtttttttttggtggtttttttttgtttgtttgtgtS",
            "StgtttSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSStgtgtS",
            "SttttgSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSgttggS",
            "StttttSS......SS.............S....................S.............SS......SSttgttS",
            "StttgtSS<<....SS..>>.......L.S....................S.L.........L.SS....<<SStttgtS",
            "SttttgSS...........................Z........Z...........................SSttgttS",
            "StttttSS...Z..SS.............S....................S.............SS..Z...SStggttS",
            "SgggttSS......SS......Z......S....................S......Z......SS......SSttttgS",
            "StttttSS......SS.............SSSSSS.SSSSSSSS.SSSSSS.............SS......SSgtttgS",
            "StttttSSSSSSSSSS.............S........<<<<........S.............SSSSSSSSSStpXptS",
            "StttgtSSSSSSSSSS.......Z.....S.l.......~~.......l.S.............SSSSSSSSSSgppptS",
            "SgtgttSSgtggggSS.L.........L.S.........~~.........S...........L.SSttggggSStpppgS",
            "StttgtSStgggggSS.............S.........~~.........S.............SStgggggSSgppptS",
            "SttgttSSgtggtgSSSSSSSS.SSSSSSS....Z....~~....Z....SSSSSSS.SSSSSSSSggtgggSStppptS",
            "SttgttSSgggtggSS.............S.l.......~~.......l.S.............SSgttgggSSgppptS",
            "SgttttSSggggtgSS.L.........L.S.........~~.........S.L..L.....>>.SSggggggSSgpppgS",
            "StggttSSgggtttSS.............S.......Z.~~.........S.............SSgtggggSStppptS",
            "StttttSSgtggggSS.............S.........~~.........S.........Z...SStgggtgSStpppgS",
            "SttttgSSggggggSS.....Z.................~~.......................SSgttgggSStppptS",
            "StttttSSggggggSS.............S....Z....~~....Z....S.....Z.......SSggtggtSSgppptS",
            "SgttggSStgggggSS.........Z...S.........~~.........S.............SSggggggSStppptS",
            "StgttgSSttggggSS.L...........S.l.......~~.......l.S.L.....L...L.SSggggggSStppptS",
            "StgtttSSggZtgtSS.............S.........~~.........S.............SStggZggSStppptS",
            "SgtgtgSSggggggSSSSSSSS.SSSSSSSSSSSSSSSS..SSSSSSSSSSSSSSSS.SSSSSSSStgggtgSStpppgS",
            "SttttgSStgggttSSSSSSSS.SSSSSSSSSSSSSSSS..SSSSSSSSSSSSSSSS.SSSSSSSSgggggtSStppptS",
            "StttttSSggggggpppppppppppppppppppppppppsspppppppppppppppppppppppppggggggSSgppptS",
            "SgttttSSggggggpptgppppppppppppppppppbpppppppbpppppppppppppppppgtpptgggggSSgppptS",
            "StttttSStgggttppggSSSSSSSSSSSSpppplppppppppppplpppSSSSSSSSSSSSggppgtggggSSpppptS",
            "StttttSSggggggppggSSSSSSSSSSSSpZppppppppppppppppZpSSSSSSSSSSSSggppggtggg..ppppgS",
            "SttgttSSgtgggtpptgSS........SSppppppZpppWpppZpppppSS........SSgtppggggggSSpppptS",
            "StttttSStgggggppggSS.L....L.SSppppppppppppppppppppSS.L....L.SSggpptgtgggSStpppgS",
            "SttgttSSgggtgtppggSS........SSpppplpbpppppppbplpppSS........SSggppggggtgSSttttgS",
            "SgttggSSggggggpptgSS....Z...SSppppppppppppppppppppSS...Z....SSgtppggggggSStgtttS",
            "SttggtSSgtggggppggSS........SSplSSSSSSppppSSSSSSlpSS........SSggppgttgggSSgttgtS",
            "StttttSSggggggppggSS........SSppSSSSSSppppSSSSSSppSS.....Z..SSggppggggggSSttggtS",
            "SttgttSSSSSSSSSStgSS...ZL...SSppS....SppppS....SppSS.L....L.SSgtSSSSSSSSSSttttgS",
            "StggtgSSSSSSSSSSggSS........SSppS.L..SppppS.L..SppSS........SSggSSSSSSSSSStttttS",
            "StttgtSS......SSggSSSSS.SSSSSSppS....SppppS....SppSSSSSS.SSSSSggSS......SStgtgtS",
            "SttggtSS.L....SStgSSSSS.SSSSSSppS..Z.SppppS.Z..SppSSSSSS.SSSSSgtSS......SStgggtS",
            "SgtttgSS........ggppppppppppppppS.....pppp.....Sppppppppppppppgg........SSttgtgS",
            "StgggtSS..Z...SSggppppZpppppppppS....SppppS....SpppppppppZppppggSS..Z...SSggtttS",
            "SgttttSS......SStgppppppppppppppS..L.SppppS....SppppppppppppppgtSS....L.SStttggS",
            "StttttSS......SSppppppppppppppppS....SppppS....SppppppppppppppppSS......SStggtgS",
            "StttggSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSppppSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSStttttS",
            "StttttSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSppppSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSgtgttS",
            "SSSSSSSggggggggggggggggggggggggppppppprrrrgggggggggggggggggggggggggggggggSSSSSSS",
            "StgtgttgggtttggttggggtgttggttggpppLppprrrrgfggggggggggggggggtggtggtgtggggggggtgS",
            "SttttgtgttgtgggttgtggggggggggggpppppLprrZrgfgggggttggtgtgtgtttgtgtgttttgggggtgtS",
            "StgtgtgggttttttggtggrrrrrrrrrrrrrrrrrrrrrrgfggggggggggttgtgtggtgtgggggttttgtttgS",
            "SgttggggtgtgttgtgtttrrLrrrrrrrrrvrrrrrrrrrgfggttttttggtggtttgtttgttggtggtttggtgS",
            "SggggggtggttggggggttrrrrvrrrrrrrrrrrrrvrrrgfggtttgttggtgggtggtttttgttggtgtggtttS",
            "SgtttttgttttgggtgtgtrrrrrrrrrrZrrrLrrrrrrrgGgggttgtgggtttgggtggttgggttttgtggtggS",
            "SgtggttgggtggttttgggrrrrrrrrrrrrrrrrrrrrZrgfgggtgggggtttggttggggttgggtgggtgtggtS",
            "SttgttggggtggttgtgttrrrrrrrrvrrrrrrrrrrrrrgfgggtttgggtttgttgtggttttggttttttgtgtS",
            "SggtggttgggttggtgtgtrrvrrrrrrrrrrrrrrrrrrrgfggttgtgtgttgttttgtgggttttggggggggtgS",
            "SgtggttgggttgggtgtgtrrrrrrrrrrrrrrrrrrrrrvgfggtggggtttttgttggttgtggggggtggttggtS",
            "StggggttgttgggttttgtggggggggggggggggggrrrrgfggggtgtgttgtgtgggtgggggttggtggggtgtS",
            "SttttgtggtggtgtggtgtttgttgttgtttggggggrrrrgfggggtgggggtgggggtgtgggtggtgttggtgggS",
            "SttgggggggtttggggtttgggggtgtgtttggggggrPrrggggtggtgtttgtggggtttgggttggtgttgttggS",
            "SttgtggtgttgtggtggttgggtgggttgttggggggrrrrggggggtggtgtgtttggtgtgttggttggtggggtgS",
            "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS",
        };

        /// <summary>
        /// The castle's upper floor: the King's own, and the bedchambers and library either side of it.
        /// </summary>
        /// <remarks>
        /// Over the palas and the two north towers only; the rest of the map is nothing. The whole middle of
        /// this floor is one hall in two halves, and it is meant to be walked the length of. The stairs from
        /// the knights' hall arrive in the middle of the <b>banquet hall</b>, on a carpet that runs the length
        /// of it to a great door four cells wide; through the door the same carpet runs on down the <b>throne
        /// hall</b> to the throne at the far end, with the King standing in front of it. Nothing on this floor
        /// is a corridor: there is room to back away and nowhere to break line of sight, which is the fight.
        /// The tower stairs arrive in the tower rooms, each a way up that does not pass the hall at all.
        /// Legend additions: <c>S</c> castle stone, <c>~</c> carpet, <c>W</c> fountain, <c>&lt;</c> stairs up
        /// and <c>&gt;</c> stairs down; every stair has its other half at the same column and row on the next
        /// floor, and <c>K</c> the one body the zone's boss is. All three castle floors are 80 by 64.
        /// </remarks>
        public static string[] CastleUpper { get; } =
        {
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "      SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS      ",
            "      SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS      ",
            "      SS......SS.............S........~~~~........S.............SS......SS      ",
            "      SS>>....SS.L...........S.l......~~~~......l.S.L.........L.SS....>>SS      ",
            "      SS......SS.............S........~~~~........S.............SS......SS      ",
            "      SS...Z..SS.............S........~~~~........S.............SS..Z...SS      ",
            "      SS.....LSS......Z...............~~~~......................SS.L....SS      ",
            "      SS......SS.............S.l......~~~~......l.S......Z......SS......SS      ",
            "      SSSSSSSSSS.............S........>>>>........S.............SSSSSSSSSS      ",
            "      SSSSSSSSSS.............S........~~~~........S.............SSSSSSSSSS      ",
            "              SS.L.........L.S........~~~~........S.L.........L.SS              ",
            "              SS.............S........~~~~........S.............SS              ",
            "              SSSSSSSS.SSSSSSSSSSSSSSS~~~~SSSSSSSSSSSSSSS.SSSSSSSS              ",
            "              SS.............S........~~~~........S.............SS              ",
            "              SS.L...........S.L......~~~~......L.S.L.........L.SS              ",
            "              SS.............S..l..Z..~~~~..Z..l..S.............SS              ",
            "              SS.............S....Z...~~~~...Z....S.............SS              ",
            "              SS......Z...............~~~~......................SS              ",
            "              SS.............S........~~~~........S.............SS              ",
            "              SS.............S..l.Z...~~~~...Z.l..S.............SS              ",
            "              SS...........L.S.L....Z.~K~~.Z....L.S.L.........L.SS              ",
            "              SS...........L.S...L....~~~~....L...S.............SS              ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "              SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS              ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
            "                                                                                ",
        };

        /// <summary>
        /// Every room of the castle, and which loot table its containers draw from.
        /// </summary>
        /// <remarks>
        /// This list is the only place a room is tied to its loot: the table is named by id, and what
        /// is in it is an asset under <c>Data/Loot</c> (see <see cref="LootTables"/>). Moving a wall in
        /// a map means changing the edges here; changing what a room holds means changing one name.
        /// Floors count from the cellar up, columns and rows the way the text is read, both edges
        /// inclusive. A room with no table has no containers, which a test checks.
        /// </remarks>
        public static ZoneRoom[] CastleRooms { get; } =
        {
            new("Wachstube", 1, 33, 38, 36, 45, "Guardroom"),
            new("Torwaechter-Kammer", 1, 43, 38, 46, 45, "Bedchamber"),
            new("Tankstelle", 1, 31, 48, 37, 50, "Pumps"),
            new("Kueche", 1, 16, 6, 28, 15, "Kitchen"),
            new("Krankenfluegel", 1, 16, 17, 28, 25, "Infirmary"),
            new("Nordgang", 1, 30, 6, 49, 10, null),
            new("Rittersaal", 1, 30, 12, 49, 25, null),
            new("Speisesaal", 1, 51, 6, 63, 15, "Kitchen"),
            new("Waffenkammer", 1, 51, 17, 63, 25, "Armoury"),
            new("Kapelle", 1, 20, 32, 27, 39, "Chapel"),
            new("Schmiede", 1, 52, 32, 59, 39, "Workshop"),
            new("Westturm", 1, 8, 6, 13, 11, null),
            new("Ostturm", 1, 66, 6, 71, 11, null),
            new("Suedwestturm", 1, 8, 40, 13, 45, "Guardroom"),
            new("Suedostturm", 1, 66, 40, 71, 45, "Guardroom"),
            new("Bankettsaal", 2, 30, 6, 49, 15, null, "Banquet"),
            new("Thronsaal", 2, 30, 17, 49, 25, "Throne"),
            new("Kemenate", 2, 16, 6, 28, 15, "Bedchamber"),
            new("Gemach", 2, 16, 17, 28, 25, "Bedchamber"),
            new("Bibliothek", 2, 51, 6, 63, 15, "Library"),
            new("Archiv", 2, 51, 17, 63, 25, "Library"),
            new("Turmzimmer West", 2, 8, 6, 13, 11, "Bedchamber"),
            new("Turmzimmer Ost", 2, 66, 6, 71, 11, "Bedchamber"),
            new("Vorratskeller", 0, 16, 6, 28, 15, "Pantry"),
            new("Weinkeller", 0, 16, 17, 28, 25, "Pantry"),
            new("Verlies", 0, 30, 6, 49, 10, "Dungeon"),
            new("Kellergang", 0, 30, 12, 49, 14, null),
            new("Westgang", 0, 30, 16, 34, 25, null),
            new("Ostgang", 0, 45, 16, 49, 25, null),
            new("Wachraum", 0, 36, 16, 43, 19, "Guardroom"),
            new("Schatzkammer", 0, 36, 21, 43, 25, "Treasury"),
            new("Lagerkeller", 0, 51, 6, 63, 15, "Workshop"),
            new("Waffenlager", 0, 51, 17, 63, 25, "Armoury"),
        };

        /// <summary>
        /// Schloss Schwanstein: a ruined castle on three floors, after Neuschwanstein but not a copy of
        /// it: a gatehouse, a courtyard, a palas, towers, a chapel, a cellar.
        /// </summary>
        /// <remarks>
        /// The first zone with floors. The floors are listed from the cellar up, the squad starts on
        /// the ground floor, and the director's ring is kept in the courtyard, where there is room
        /// for it. Ground and upper floors are laid as a chequerboard.
        /// </remarks>
        public static ZoneLayout Castle { get; } = new(
            "Schloss Schwanstein",
            new[] { CastleCellar, CastleGround, CastleUpper },
            new[] { "Cellar", "Ground floor", "Upper floor" },
            entryFloor: 1,
            rooms: CastleRooms,
            checkeredFloors: new[] { false, true, true },
            hordeColumn: 40,
            hordeRow: 33,
            hordeAcross: 6f,
            hordeDown: 2.2f,
            boss: "King");

        /// <summary>A plain walled room of the given size, for the sandbox.</summary>
        public static string[] EmptyRoom(int width, int height)
        {
            var rows = new string[height];
            for (int y = 0; y < height; y++)
            {
                var row = new StringBuilder(width);
                for (int x = 0; x < width; x++)
                {
                    bool border = x == 0 || x == width - 1 || y == 0 || y == height - 1;
                    row.Append(border ? '#' : '.');
                }

                rows[y] = row.ToString();
            }

            return rows;
        }
    }
}
