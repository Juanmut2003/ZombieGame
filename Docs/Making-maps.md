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
| `S` | castle stone — a wall, like `#`, in grey stone with its own windows |
| `~` | a carpet — indoor floor, walked over, in a chequerboard room it lies over the squares |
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
| `W` | a fountain or a well — stops people, stands on the ground around it |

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
| `K` | the zone's boss, one body, exactly where you put it |
| `<` | stairs up — the other half is a `>` on the floor above, in the same column and row |
| `>` | stairs down — the other half is a `<` on the floor below, in the same column and row |

A marker on a carpet keeps the carpet, the same way one on a road keeps the road — so a `K` or a
`Z` can stand in the middle of a runner without cutting a square of bare floor out of it.

`K` is the odd one out among the markers: it says *where*, and the zone says *who*. Pass
`boss: "King"` to the `ZoneLayout` and every `K` in its floors becomes one of that kind. The kind
is an ordinary `ZombieDefinition` asset with a boss's numbers in it, and the one thing it must
have is **`In The Crowd` unticked**: ticked, the horde draws it at random like any other kind and
the zone fills up with bosses. Nothing stops you writing several `K`s; one is usually the point.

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

### A zone with floors, and rooms with loot

Schloss Schwanstein (`ZoneMaps.Castle`) is the one zone drawn as several maps. It is a
`ZoneLayout`: a list of floors from the lowest up, all of **the same width and height**, plus a
room list.

- **Floors.** Every floor is its own `string[]`. The builder paints them side by side into the same
  four tilemaps, a long way apart, so a zombie on one floor can neither see nor hear another. That
  is also why zombies do not use stairs: they stay on the floor they were placed on. Only the squad
  takes them.
- **Stairs.** A staircase is a `<` on the floor it leaves from and a `>` on the floor above, **at
  the same column and row**. Walking onto one puts the squad on the first free cell beside the
  other half — south, east, west, then north — and the camera is held inside the floor it lands
  on. Draw a stair two or four cells wide so it is hard to miss, and leave a floor cell beside it:
  a stair with no free neighbour on the far floor is a test failure.
- **Rooms.** `ZoneMaps.CastleRooms` names each room, its floor, its edges (inclusive, column and row
  as read in the text) and the **loot table** its containers draw from. This list is the only
  place a room and its loot are tied together; to change what a room holds, change the id.
- **Loot tables** are assets under `Assets/_Project/Data/Loot/{id}.asset`. A missing one is made
  from the seed in `LootTables.cs` and **never overwritten afterwards**, so tune them in the
  inspector. A container in a room takes the room's table; one outside every room (the cars by the
  road) takes the mission's table as before.
- **Checks.** `CastleZoneTests` walks the drawing from `P` across the stairs and fails when a room,
  a container or the way out cannot be reached, a stair has no other half or no landing, a room has
  a table and no container, or the palas has no loop.

To add a floor-based zone, build a `ZoneLayout` and pass it to `BuildZone`; `BuildCastle` is the
model.

### Rooms in a one-floor zone, and what they are for

Every zone has a room list now, not only the castle: `ZoneLayout.Single(rows, rooms)` takes one,
and `ZoneMaps.TownRooms`, `DepotRooms` and `FarmRooms` name the buildings each of those zones
draws. A room does two things, and they are set separately:

- The **loot table** (`lootTable`) decides what its containers hold. Leave it `null` in an ordinary
  zone: those are balanced on the mission's table dealt round every container, and giving one shop
  a table of its own changes what a day out is worth. The filling stations are the exception — they
  carry `"Pumps"` because fuel has to come from somewhere specific.
- The **theme** (`theme`, which falls back to the table when it is not given) decides what the room
  is dressed with and what its containers are drawn as: `"Infirmary"` gets medicine cabinets and a
  hospital bed, `"Workshop"` a workbench and a tool chest. `RuinsArt` holds the lists. A room with
  neither is furnished out of the leftovers set, which is right for a corridor and wrong for
  anything a person lived in.

**Rounds are a column, not a store entry.** Ammunition never appears in a loot table's resource
list: a room table carries it as the first argument of `Roll(...)` in `LootTables.cs`, and an
ordinary zone carries it in `_ammoTable` on the mission asset, dealt round the containers exactly
like the loot. Rounds found this way go into the gun in the player's hands rather than into the
rucksack, so they do not count towards the objective. Most entries in an ammunition table should
be `0` — two or three boxes in a whole zone is the intended density, and `AmmunitionTests` fails
a mission that puts rounds in every container or none at all.

`ZoneFurnishing` then puts furniture down: a budget by the room's size, against a wall wherever
there is one, never beside a doorway or a stair, and the pieces that look ridiculous repeated — a
bed above all — once a room. It is drawn, not solid, so it can never shut a doorway or confuse the
horde's wall grid.

Containers get a **light-green ring** while they still hold something, and emptying one takes the
ring away. That is what makes a cupboard tell itself apart from the cupboard beside it.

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

---

## The companion, who is already in every zone

Every zone is built with a second figure beside the MC's start mark, and `CompanionPresence`
switches it off again at runtime when the player did not bring anybody along. That way round is
deliberate: the scenes are saved in the editor and who comes along is a runtime fact, so the
figure has to exist in the saved scene and be taken away rather than conjured into it.

Two things follow from that, and they matter when you are working on a zone:

- **Opening a zone straight from the editor keeps the companion.** There is no trip out of the
  base, so `CompanionPresence` leaves them standing there and names them after the object. That is
  how to look at them without driving out from the colony first.
- **They are the MC's own body.** `MakeCompanion` is `MakeWalkable` plus `MakeArmed` — the same two
  calls the MC gets — with `Steering.Code` instead of the keys, so `CompanionDriver` holds the
  input override that the keyboard would otherwise be writing. Nothing about walking, shooting,
  stamina or being hurt exists twice.

The one trap: the companion carries a `PlayerInputReader`, because that is the surface its AI
writes to. Anything that wants to know whether a figure is the player must therefore ask for a
`CompanionPresence` as well — `CharacterVitals`, `CharacterStamina` and `PlayerAptitude` all do,
and all three were wrong until they did. A new component that tests only for the reader will
quietly treat the companion as the player and drive the player's HUD from the wrong lungs.

Follow distances, engage range and the line-of-fire cone are on `BalanceConfig` under
**Companions**; the decisions themselves are in `CompanionPlan`, which is a plain class with no
`MonoBehaviour` in it and is where to add a behaviour rather than in the driver.
