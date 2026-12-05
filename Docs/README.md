# Docs

Concept sheets and reference art. Nothing here is imported by Unity: these are the drawings the
sprites in `Assets/_Project/Art/Sprites/` get cut from, kept beside the project so a look can be
checked against what it was meant to be.

Anything that ships with the game lives under `Assets/_Project/`. A sheet is only finished art once
it has been cut into single sprites there, named to the convention the importer and the builders
expect — see CLAUDE.md §4.

## Buildings

`Buildings/*_levels.webp` — one sheet per building kind, drawn level by level. Cut-away rooms seen
from above, roof strip along the top, steps or a door at the bottom centre. A sprite is exactly as
many cells as the building's footprint (64 px to the cell).

`Buildings/watchtower_sheet.webp` — eight towers on a 4×2 grid of 500 px cells, alpha already cut.
The top row is four front elevations; the bottom row is one view straight down onto the platform
and then three three-quarter views, whole, battered and collapsed.

**How it was cut**, since the next damaged building will be the same job: only the three
three-quarter views are taken, because they are the view the rest of the buildings are drawn in —
above and in front at once. One crop box is used for all three, the union of their bounding boxes,
so the three frames share a scale and a baseline and the tower does not jump when the wave gets
into it; it is scaled down bicubic (this is painted art, not pixel art at 1:1) into a 128×128
canvas — the watchtower stands on 2×2 cells, and a building's picture in this project is exactly
as big as the ground it claims, which a play-mode test enforces. The tower is taller than it is
wide, so it is fitted by height and comes out 108 px across, centred, with the grass at its feet
on the bottom edge: undistorted, with a little clear ground either side of its legs rather than a
squashed tower filling the square. They landed as `building_watchtower_1.png`,
`building_watchtower_1_hurt.png` and `building_watchtower_1_wrecked.png` — the `_hurt` and
`_wrecked` suffixes are what `BuildingCatalogueBuilder` looks for beside any building's drawing,
so giving the farm damaged art is two files and a rebuild, with no code at all.
The front elevations and the platform-from-above frame are not cut. Nothing in the game draws a
building from the front, and the platform view is what a tower would look like if the camera were
directly overhead, which it is not.

## Characters

| Sheet | What it is | Where it could go |
|-------|------------|-------------------|
| `Characters/survivor_knife_sheet.webp` | Dark shirt, rucksack. Idle 4, walk 8, run 8, shoot 6, reload 6, knife 6, hurt 4, death 6, plus the four idle views. | **Cut** as `ranger`: walk, run and the four views are sprites. Not a part — the proportions are not the layer format, so it stays out of the creator. The knife row is the one a melee swing would read from, and is not cut yet. |
| `Characters/survivor_punch_sheet.webp` | The same frame counts in a tan shirt, with a pistol and a punch instead of a knife. | **Cut** as `brawler`, the same way, and out of the creator for the same reason. The punch and pistol rows are not cut yet. |
| `Characters/scavenger_sheet.png` | Red jacket, big pack. Idle 4, the four idle views, walk 8 and run 8 each way. No combat rows. | **Cut.** This is the Colonist on the roster — the face every unnamed person in the colony wears. |
| `Characters/scavenger_idle.gif` | One idle frame of the same figure. | A face for a roster card or a menu. |

The labels are drawn into these sheets, so none of them can be sliced as a grid straight out of the
file — the frames have to be cut from the rows. Cut output belongs in
`Assets/_Project/Art/Sprites/Characters/` as `{who}_{pose}_{frame}.png`, matching what
`CharacterRosterBuilder` and `SurvivorArt` already look for.

**How the scavenger sheet was cut**, since the next one will be the same job: the art is drawn at
four screen pixels to the art pixel, on a 144 px pitch with a 160 px band per animation — a label
strip above each band and the frame numbers below it. Every frame is taken as a whole cell of that
grid rather than as a tight crop, so a walk keeps its wobble instead of being snapped to its own
bounding box frame by frame; the box is the union of the whole row, so the feet stay on one line.
It comes out at 0.375 of the sheet's size — one and a half times the art's own pixels, by nearest
neighbour and never a blend — which puts the figure at 60 px in a 64×64 sprite, beside the 58 px
the rest of the cast stands at. The frames landed as `scavenger_front_walk_0..3`,
`scavenger_back_walk`, `scavenger_side_{left,right}_walk_0..7`,
`scavenger_side_{left,right}_run_0..7` and two standing side views. The run frames are cut and
waiting: nothing in the game runs yet.

**How the two survivor sheets were cut**, which was a different job again: they are `.webp`, which
GDI+ cannot open, so they were decoded to PNG through WIC first. They carry no alpha — the
checkerboard behind the figures is painted into the picture — so the backing is keyed out by
colour, a bright near-grey pixel being backing and everything else the figure. The six animation
bands are then found from the rows (a label strip is about thirty rows deep, the frame numbers
about twelve, so anything eighty deep is people) and the frames from the blank columns between
them, with slivers under 25 px thrown away as noise. Only the frames the game can use are taken:
idle, walk and run both ways, and the back and side views out of the direction row. The scale is
whatever makes the figure 58 px, so they stand with the rest of the cast; the shoot, reload,
knife, punch, hurt and death rows are cut past and are still there to take when something reads
from them. They landed as `ranger_*` (knife) and `brawler_*` (punch).

### Parts

`Characters/parts/` — the layered set: `legs_jeans`, `legs_cargo`, `body_flannel`, `body_tank`,
`head_short`, `head_redneck`, plus `preview_redneck` and `preview_scavenger`, which are two whole
figures showing what the layers look like put together, and `character_parts.json`, the grid the
set was drawn to.

**Cut.** Each sheet is 1024×800: eight columns by five rows of 128×160 cells, with no labels drawn
in, so the grid is exact. Row one is four idle frames, a spare front view, a back and the two
standing side views; rows two to five are walk right, walk left, run right and run left, eight
frames each. Every frame is taken as the **whole cell**, never cropped to its own content — the
cell is the alignment between layers, and a layer cropped to its own bounding box is a head
floating over a body. At 0.375 that is 48×60 inside a 64×64 sprite with the feet two pixels off
the bottom, the same stature as the rest of the cast. Output is
`Assets/_Project/Art/Sprites/Characters/Parts/{part}/{pose}.png`.

A figure drawn whole can be split into the same three layers, but it has to be cut to **this**
format rather than to its own proportions: head down to row 31, body 26 to 46, legs 41 down to the
feet at row 59, which is where the layer sheets stand and which leaves the same overlap at the
neck and the waist that the layers have. The figure is moved onto that ground line first, by one
shift for all of its frames so the walk does not bob. Those live in the same folder as
`{who}_{head,body,legs}`, and the three that fit are the drifter, the scavenger and the survivor.

The soldier, the archer and the two survivors off the knife and punch sheets are **deliberately
not** in the wardrobe: they are drawn to other proportions, so cutting them on these rows runs the
cut through the face. Their whole-figure sprites stay where they are and are used as characters;
they are simply not parts. See PROJECT.md §4.7.

## Tiles

`Tiles/ruins_set.webp` — floors, cracked concrete, walls with windows, chain-link fence, doors,
furniture, shelving, barrels, rubble and scrub, on a magenta key colour that has to be removed when
the set is cut. Enough to dress zone interiors and the ground around the plot; the fence row is the
obvious upgrade for the site's own perimeter, which currently borrows the town set's garden fencing.

### How the furniture was cut out of it

The furniture half of that sheet is now in the project as 72 sprites under
`Assets/_Project/Art/Sprites/Props/Ruins/`, and `ZombieGame.Editor.Art.RuinsArt` is the only place
their names are written down. The cut was done offline, so it is repeatable rather than a one-off:

1. **Key out the magenta.** A pixel is background where `r - g > 45 && b - g > 45 && r > 90 &&
   b > 90`. A narrower key leaves a magenta fringe on every anti-aliased edge, which is the one
   mistake that shows up only once the sprites are in a scene.
2. **Label what is left.** Connected components of non-background pixels, four-connected, each
   component's bounding box cut out as its own PNG. The sheet yields 196 pieces; the ones worth
   keeping are listed by index and given a name.
3. **Draw the rings.** Every piece that can hold loot also gets a `*_outline.png` beside it: the
   same silhouette grown by a pixel or two in light green, drawn behind the piece so the green
   shows only where it sticks out. 28 of the 72 are containers, so there are 100 files in all.

The importer (`PixelArtRules`) gives everything under `Art/Sprites/` the project's settings — point
filtering, no compression, 64 PPU, full rect — and anything in a `Props` folder a bottom-centre
pivot, which is what lets a piece stand on the cell it was put on rather than hover over it.

Two rules hold the set together, and `RuinsFurnitureTests` fails if either breaks. Every name
`RuinsArt` mentions has a sprite behind it, because a missing one falls back to a crate silently.
And no piece is both a container and scenery: a shelf the player has learnt to search has to be
searchable every time they see one.

## Zombies

`Zombies/king_sheet.webp` — the Dead King of Schloss Schwanstein: eight poses on a 4×2 grid of
roughly 490 px figures, alpha already cut. Front, back and two side views, walking on the top row
and attacking on the bottom.

**Cut** as `king_*` into `Assets/_Project/Art/Sprites/Zombies/`. The job is the one every zombie
sheet is: the skin format has six poses and no back view, so the two back cells are cut past the
way they are on every other sheet. Of the four side cells only three are usable — the sheet draws
two right-facing walks and one lunge each way — so the left-hand walk is the right-hand one
mirrored. The figures are found by the columns and rows that carry any alpha, each one scaled by
the **same** factor (the front walk, 490 px, down to 100) so the lunges do not come out a
different size than the walks, and placed on a 128×128 canvas by the centre of its own feet, not
by the middle of its bounding box: centring the bounding box would swing the body sideways on the
poses where the sword sticks out. Scaled by averaging the source box behind each output pixel
rather than by nearest neighbour, which at a fifth of the size throws away four pixels in five.

He is 128 px where every other zombie is 64, which at 64 PPU makes him about one and three
quarter tiles tall against a Walker's one — that is the whole of "he looks like a boss", and it
needed no code. `ZombieGame/Content/Rebuild Zombie Skins` turns the six files into `king.asset`
and the scene builder attaches it to the kind whose display name is `King`.

## The map of Europe

The strategic map is one painted picture, not a tilemap. It arrived as a pack —
`Docs/europe_regions.json` is the pack's own data file, kept as the provenance of everything
below — and the art lives in `Assets/_Project/Art/Sprites/UI/Map/`:

- `europe_map.png` — the map, 1200×828, painted three screen pixels to the art pixel. It is shown
  at a third of that, so one art pixel is one reference pixel and the map is drawn at the same
  scale as everything else in the game. Any other size resamples pixel art into a smear.
- `europe_highlight_<region>.png` — one overlay per region: a faint wash over exactly that
  region's land and a hard line around its coast. The map scene hangs all five over the picture
  and switches on whichever region the chosen place belongs to.
- `europe_mask.png` — never drawn. One flat colour per region, black for the sea, read to answer
  "what is under this point". It is the only texture in the project imported readable, and it is
  read only by the EditMode test that checks no pin has ended up in the water or filed under the
  wrong region.

### Why a place is a longitude and a latitude

The picture was painted through a projection: `x = (lon − 15°) × cos(lat)`, scaled into a frame
running from −25 to 28.6 across and from 71.6°N down to 34.6°N. `MapProjection` is that formula
as an asset, so a node stores only where it is, and both its pin and the drive to it fall out of
that. The consequence worth keeping: a range cannot disagree with the pin it belongs to, which is
the one error on a map that nobody catches by looking at it.

Cities that have a landmark painted on them use the coordinates the painting used, which are
nudged a degree or so off the real spot to give the sprite room. A pin belongs on the thing the
player can see, so the pin follows the painting rather than the atlas.

### Two steps, one picture

There are no per-region map images in the pack — only a `submap_<id>` field naming one. Rather
than wait for five more paintings, the region view is the same picture, magnified and slid so
that the region fills the window. The structure is what matters, and real regional art can
replace the crop later without changing any of it.

**Where the frame comes from.** The pack records a `bbox` per region, in the picture's own
pixels. `WorldLibrary` carries those boxes verbatim and turns them into the region's centre and
size in map units, so the region's view is the region. It was not always so: the frames used to
be typed in beside each region, and "the Iberian Peninsula" opened on the coast around Barcelona
with France along the top for as long as nobody clicked it. A frame chosen by hand looks right
in a table and wrong on the screen.

How it is put together in the scene:

- **Map Window** crops. Magnified three times the continent is far wider than the screen, and
  without something cutting it off Portugal would be drawn over the trip panel.
- **Europe** is the picture, and the five region washes are its children, because they are map
  art and have to move and magnify with the coastline they trace.
- **Markers** is a second layer over the window that nothing magnifies. Region names, place dots
  and place names live here and are *placed*, never scaled: a pin has to stay the size of a pin
  at every magnification. Both layers are driven from the same two numbers — where the view is
  centred and how far it is zoomed — so they cannot drift apart.
- **Map Pan Zoom** sits on the window and turns a wheel and a held button into
  `WorldMapPresenter.ZoomBy` and `DragBy`. Pointer events rather than a component reading the
  mouse, so the map is not dragged while the player is using the trip panel.

A region's view opens at the magnification where the whole region just fits the window, and that
is also as far back out as the wheel goes — today about 4.5× for the British Isles, 5× for
Iberia, 2.4× for Scandinavia and Central Europe, and 1.1× for the East, which is half the
continent. From there the player zooms and drags freely, up to eight times. One notch in over a
region on the map of Europe opens that region instead of magnifying the continent, and one notch
out of a region shown whole goes back to Europe — the two steps are a wheel apart.

## What a character sheet is worth

For a long time the creator was decorative: a player spent twenty points, picked a trait and chose
a past, and not one number in the game moved. The piece that closes that is small on purpose.

`Aptitude` turns a `CharacterSheet` into one multiplier per **knack** — melee damage, speed,
stamina pool, stamina recovery, searching. Systems never see an attribute or a trait; they
multiply their own balanced number by one float in `Awake` and are otherwise untouched:

| System | Reads |
|--------|-------|
| `CharacterStamina` | pool and regeneration, from Endurance |
| `CharacterMovement` | walk speed, from Agility |
| `PlayerMelee` | what a swing does, from Strength |
| `PlayerInteractor` | how fast a container gives up, from Perception |

Three rules hold it together. Everything is a multiplier **around one**, so an ordinary character
plays exactly as the game is tuned and no system needs rebalancing around this. What a point is
worth lives in the `AptitudeCurve` asset, never in C#. And a knack is only added once something
actually reads it — a list of fine-sounding aptitudes nothing asks about is the same empty promise
as an attribute nothing reads.

`PlayerAptitude.For(gameObject)` answers "is this the player's character?" in one place, the same
way the stamina bar already does it: the character with a `PlayerInputReader` on it. Survivors, a
zone opened straight from the editor and tests with no services all come back ordinary.

Intellect and Charisma drive nothing yet, and the creator **says so on the row**. An `EditMode`
test pins that down, so when crafting or trade arrives the test fails and the label comes off in
the same change.
