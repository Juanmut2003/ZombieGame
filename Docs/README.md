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
