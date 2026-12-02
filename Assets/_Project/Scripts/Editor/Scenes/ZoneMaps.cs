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
            "#gggprrrp#........#gprrrpggggg#...........#ggggggggprrrpg#.........#gprrrpg#",
            "#gggprrrp#......L.#gprrrpggggg#.........L.#ggggggggprrrpg#.......L.#gprrrpg#",
            "#gggprrrp#.L......#gprrrpggggg#..L........#ggggggggprrrpg#.L.......#gprrrpg#",
            "#gggprrrp#........#gprrrpggggg#...........#ggggggggprrrpg#.........#gprrrpg#",
            "#gggprrrp##########gprrrpggggg#############ggggggggprrrpg###########gprrrpg#",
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
            "#.#.................#...#",
            "#.#...L...Z.........#.X.#",
            "#.#.................#...#",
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
            "#ggp#.L.......#pgggggprrrpppppppw........L..wgg#",
            "#ggp#....Z....#pgggggprrrpppppppw...........wgg#",
            "#ggp#......L..#pgggggprrrpppppppw.....Z.....wgg#",
            "#ggp#.........#pgggggprrrpppppppw.Z.L.....L.wgg#",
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
