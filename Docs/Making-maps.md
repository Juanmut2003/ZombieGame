# Making maps by hand

Zone maps are drawn as text, not painted in the editor. This is how to draw one.

A scene under `Assets/_Project/Scenes/` is **generated**: the builders start from an empty scene and
save over whatever was there, so tiles painted into `Mission_Town.unity` by hand are gone the next
time anybody runs the build. The one exception is described in [One layer you can
paint](#one-layer-you-can-paint) at the bottom.

---

## 1. The drawing

Maps live in `Assets/_Project/Scripts/Editor/Scenes/ZoneMaps.cs` as arrays of strings — one string
per row, the **top row first**. Every character is one cell, one cell is one world unit, and one
world unit is 64 pixels of art.

```csharp
public static string[] Town { get; } =
{
    "####################",
    "#gggggggggggggggggg#",
    "#ggg#########ggggXg#",
    ...
};
```

### The legend

Ground, one of these per cell:

| Char | Ground |
|------|--------|
| `#` | brick building — solid, the horde cannot cross it |
| `w` | timber building — the same thing in the other material |
| `.` | indoor floor |
| `g` | grass |
| `r` | road (painted with a centre line) |
| `p` | pavement |
| `c` | zebra crossing — road, painted |
| `s` | steps, for the foot of a door |
| `d` | a doorway through a wall, drawn as a step |
| (space) | nothing at all — a hole in the map |

A building draws itself: the cells of `#` or `w` are its roof, except along the side you are
looking at, which becomes its front — a window, and an upright post where the run of front ends.
The fronts vary by themselves, so a terrace is not one window twenty times. Two pieces of a
building are placed by hand rather than drawn for you:

| Char | Part of a building |
|------|--------------------|
| `A` | a garage door, in the front of a building |
| `O` | a roof the weather has been through — cracked, holed or taken by ivy |

Things standing on the ground. These paint their own ground underneath, so write them instead of a
ground character, not beside it:

| Char | What it is |
|------|------------|
| `t` | scrub — hides whoever walks into it, stops nobody |
| `v` | a wrecked car — stops people, is not a building |
| `f` | fencing — same, in a straight line |
| `G` | a gate in a fence — the one cell of a fence line people walk through |
| `b` | wheelie bins — block an alley as well as anything else |
| `l` | a street light, dead like everything else |

Markers. These are not art; they tell the builder where to put something. A marker takes its
ground from the cells around it — the four it shares an edge with first, the diagonals only if
those say nothing — so an `X` in the middle of a road stands on road, and one in a room stands on
the room's floor. There is nothing to write beside it:

| Char | Marker |
|------|--------|
| `P` | where the squad starts |
| `X` | the way out |
| `L` | a container worth going through |
| `Z` | somewhere zombies are standing about |

### Rules that matter

- **Ring the whole map in `#`.** The edge is what keeps the camera and the horde inside the
  drawing; without it, walking to the edge shows the clear colour past it.
- **Every row the same length.** Ragged rows make ragged ground.
- **Leave streets at least three cells wide.** Two is a corridor nobody can walk past anybody in.
- **A room needs a door**: cut a `.` or a `p` through its wall, one cell wide. A sealed room is a
  room the squad can see loot in and never reach.
- `P` at one end and `X` at the other makes the run a journey. Putting them beside each other makes
  it a formality.
- Count the `L`s against the mission's supply target, or the run cannot be finished.
- **A `G` belongs in a line of `f`.** On its own it is a gate standing in a field. It is the only
  thing in this list that looks solid and is not: the colony walks through it and so does the
  horde, which is exactly what a gate is for.
- **`A` and `O` go on a building, not beside one.** A garage door is a piece of the front wall, so
  write it where a `#` would be, along the side facing down the screen. A weathered roof is a
  piece of the roof, so write it anywhere else in the block. Put one on a house, not one in every
  house: scattered along a terrace they read as a fault in the drawing rather than as weather.

### What the builder works out for you

Two things have no character and never will, because they are not decisions — they follow from
the shape of what you drew. Draw the street and the building; these appear by themselves.

**Kerbs.** Every cell of `r` along the edge of the carriageway gets a kerb, turned to face the way
the street runs, with a verge behind it where the next cell is grass and a pavement with a white
edge line where it is `p`. Where the edge turns a corner, the kerb curves. Where two lanes one
cell wide cross, the crossing gets its four corners. A lane one cell wide across has a kerb on
both sides at once and no art that says so, so it stays plain: **streets want to be at least
three cells wide**, which the rules above ask for anyway.

**Roofs.** Each cell of `#` or `w` that is not the front is measured against the edge of its
building in all four directions. Where two of those distances are the shortest and equal, two
slopes meet: side by side along a **ridge**, at right angles along a **hip**, three at once at the
**hipped end** of a ridge. On the outside edge it is the **eave**, with its gutter facing
outdoors — never into a room. A wall one or two cells thick, which is what most buildings here
are, therefore comes out as eaves all the way round, and a solid block gets a real roof with a
ridge down it. Nothing to write, and nothing to keep in step.

The one piece of town art no rule places is `roof_ridge_corner`, the valley where two wings of a
roof cross. That is a shape a person means, not one the arithmetic can find, and it has no
character yet.

---

## 2. Making it a zone

For a **new** zone, four small additions:

1. **A scene name** — `Assets/_Project/Scripts/Core/SceneFlow/GameScenes.cs`:
   ```csharp
   public const string MissionFarm = "Mission_Farm";
   ```
2. **Its path** — `Assets/_Project/Scripts/Editor/Scenes/ProjectScenes.cs`:
   ```csharp
   public static readonly string MissionFarm = PathFor(GameScenes.MissionFarm);
   ```
3. **The map itself** in `ZoneMaps.cs`, as above.
4. **A build entry** in `Assets/_Project/Scripts/Editor/Scenes/MissionSceneBuilder.cs`, next to
   `BuildTown` and `BuildDepot`:
   ```csharp
   [MenuItem("ZombieGame/Scenes/Build Farm Mission")]
   public static void BuildFarm() =>
       BuildZone(
           ProjectScenes.MissionFarm,
           ZoneMaps.Farm,
           FarmMissionPath,
           "Farm Run",
           "Clear the barn and leave by the track",
           suppliesWanted: 8,
           zombies: 14);
   ```
   and a call to it from `Build()`, so a full rebuild includes it.

`BuildZone` creates the `MissionDefinition` asset itself if it is missing, with the name, objective,
supply target and zombie count given here. **Balance after that is the asset's business** — once it
exists, the numbers above are ignored and the asset is tuned in the inspector.

To make the zone reachable in the game, set `Zone Scene` on a node asset of the strategic map
(`NodeDefinition`) to the scene name. The base's `HIT THE ROAD` button has its own
`_zoneScene` field for the one zone a raid goes to.

---

## 3. Building and looking at it

From the editor: **ZombieGame → Scenes → Build Mission Zones**, or the single-zone entry.

From the command line, with the editor closed:

```
Unity.exe -batchmode -quit -projectPath <project> \
  -executeMethod ZombieGame.Editor.Scenes.MissionSceneBuilder.Build \
  -logFile build.log
```

A screenshot of a scene without playing it:

```
Unity.exe -batchmode -quit -projectPath <project> \
  -executeMethod ZombieGame.Editor.Scenes.SceneScreenshot.CaptureFromCommandLine \
  -scene Assets/_Project/Scenes/Mission_Farm.unity \
  -output shot.png -width 1920 -height 1080 -logFile shot.log
```

The camera starts where the squad does, which shows one corner of a map. To see the whole
drawing at once, add `-view x,y,size` — the point to look at and half the height in world units —
and `-hide "HUD Canvas"`. A 48×30 map is centred on `0,0` and fits in `-view 0,0,16`. This moves
the camera and switches the Pixel Perfect component off, so the picture is for reading a map, not
for judging what a player sees.

What a rebuild does to the scene: **everything in it is replaced.** Actors, lights, camera, HUD,
horde and all four generated tilemaps (`Tilemap_Floor`, `Tilemap_Markings`, `Tilemap_Walls`,
`Tilemap_Scrub`) come from the map and the builder every time.

---

## One layer you can paint

Every zone carries one tilemap called **`Tilemap_Handmade`**, and a rebuild lifts its tiles out of
the old scene and paints them back into the new one. That is the place for anything drawn by hand:
dressing, signage, a patch of detail the legend has no character for.

Two limits, both deliberate:

- **It carries no collision.** A wall painted there stops nobody — what is solid comes from the `#`
  cells, because that is what the horde's wall grid is baked from.
- **It sits above the generated ground and below the actors**, so it can cover the floor but never
  a person standing on it.

Anything that has to stop somebody, or that a mission depends on, belongs in the text map.
