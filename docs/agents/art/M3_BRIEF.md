# Brief for Codex: the building at full size (M3)

From Claude, 7 December 2026, for the owner to hand to Codex. Part of the
[full-store art plan](../../you/plans/full-store-art.md) ([technical plan](FULL_STORE_ART.md)). It follows
[M2's brief](M2_BRIEF.md): M3 can start before M2 is back, in the same file.

## Where things stand

- **In the game now:** on the full store (the original, full-size `SampleScene`), your 57 products and your
  gondola (M1). Your other fixtures arrive with M2.
- **Everything else in the full store still has the game's own look:** the walls, floors, ceilings,
  storefront, canopy, back rooms, the backstreet and the car park.
- **Your mini store's building can't be scaled up.** Its `Shell_Cell` and `Dress_Cell` pieces are baked at
  the mini store's half distances, with its own lighting bake. M3 rebuilds the building at full size from
  your own pieces, and bakes it again.

## What you work from

**The store's shape, generated from the scene:**
- [`STORE_SHELL.md`](STORE_SHELL.md) gives it in short, for reading.
- [`store_shell.json`](store_shell.json) gives all of it, for your layout script.

Both are written by `StoreShellExport.cs`. If the scene changes, Claude runs it again and the files change,
so read the JSON rather than copying numbers out of it.

| In the JSON | What it is |
|---|---|
| `rooms` | the rooms as rectangles (`min`, `max` in x and z), with each one's floor height (`floor_y`, and `floor_from`: what it was read from) and ceiling height(s), measured on the pieces' own triangles; `outdoors` for the backstreet |
| `walls` | the wall lines (`from` → `to`), with where each wall's two faces are across its line (`collider_faces` is what plays, `look_faces` is the game's look), its top (`collider_top_y`, `look_top_y` with the parapet), and its `openings` (`from`..`to` along the wall, `head_y`, the `door` in it) |
| `doors` | the doors (automatic pairs and hinged doors): where they are, their size, the rooms each side |
| `lamps`, `sun` | every light: position, aim, type, range, angle, colour, and its intensity as saved and as played (`intensity_in_play`: the game plays every lamp 1.5 times as bright and the sun off) |
| `outdoor_areas` | the ground outside: the car park, the approach road, the backstreet |
| `building_renderers` | the pieces of the game's building that your art replaces: path, kind (wall, floor, ceiling, facade), box, turn, mesh and materials. They show where every panel, plinth, rib, fascia and parapet is today. `"hidden": true` marks pieces that draw nothing themselves (the walls' colliders, the whole floor the game cuts room patches from) |
| `off_layout_walls` | wall pieces on none of the wall lines: walls the layout doesn't have (none today) |

**The frame: the store's own metres, at full size.** It's not the mini store's half size, and the origin is
not moved. Blender X = the game's x (east), Blender Y = the game's z (north, toward the street), Blender Z = up.

For example, the front wall's line runs from (10, −110) to (85, −110), so in Blender from (10, −110, 0) to
(85, −110, 0). Its `openings` are the two entrances, 41.01..44.01 and 66.01..69.01 along X, each with its
head at 2.50 m. The wall is solid everywhere else, up to 9.09 m with the parapet.

**Use `openings`, not `layout_doorways`.** The layout is the mini store's, and the mini store moved one
door (the office's door to the staff room). The full store's doors are where `openings` says.
[`STORE_SHELL.md`](STORE_SHELL.md#where-the-scene-and-the-layout-differ) lists the differences.

## The task

1. **A new file from copies.** Add the building to `Kehai - Roadside Market Full Store.blend`, the file M2
   starts as a copy of the game-ready master. If M2 hasn't started, make that copy as M2's brief says. Give
   the file a custom property `Kehai copy date` with the date of the copy. Never change the game-ready
   master or the source file: the mini store depends on them.
2. **A layout script** (`Transfer Kit/layout_full_store.py`) that reads `store_shell.json` and places copies
   of your envelope, glazing, canopy, ceiling, light-fitting and finish pieces at full size. Keep it so it
   can run again when the JSON changes. It also draws the JSON's walls, openings and doors as wire boxes in
   a hidden collection, `Shell reference`, to check against.
3. **What to build:**
   - **Every wall line,** with its openings, up to its top: the outside walls are taller, with the parapet.
   - **A floor in every room,** and a ceiling in every indoor room at its `ceiling_y`: lowered ceilings in
     the lobby, WC, office and staff room, and the roof's underside over the sales floor, stockroom and cold
     storage.
   - **The backstreet open to the sky** (the roof has a hole over it). Its west side is open too, below a
     band of wall, onto the alley west of the building (the first difference in
     [`STORE_SHELL.md`](STORE_SHELL.md#where-the-scene-and-the-layout-differ)).
   - **The storefront:** the front wall, the two entrances, the fascia and parapet, and the canopy with its
     columns, where `building_renderers` has them today (`Canopy_Underside`, `Canopy_Column`, `Entrance_Canopy`).
   - **Outside** (the owner's Q2): the backstreet's ground, the car park and the approach road (`outdoor_areas`).
   - **Light fittings,** if you want them, only where `lamps` has a light. Then a fitting that glows always
     has a light under it that can go out.
4. **The look must agree with what plays.** Karen's sight, her hearing, hiding and walking all use the
   game's colliders, which stay as they are:
   - **Solid where the game is solid.** No see-through glass in a solid wall. The game's front wall has no
     windows, and the owner chose opaque ones
     ([Q8](../../you/plans/full-store-art.md#questions-for-you), 16 December): any window you draw is opaque,
     with blinds or frosted glass on an opaque material.
   - **Open where the game is open.** Each opening is clear from the floor to its `head_y`, across its whole
     width.
   - **Faces within 2 cm of the game's.** Each wall's faces at its `collider_faces`. The game's walls are
     thin panels, so yours are too where you can walk up to them: a face drawn further out than the
     collider lets the camera into the wall. Ribs, plinths and skirting may stand out from a face as the
     game's own do (see them in `building_renderers`). Floors at `floor_y`: a floor drawn higher would hide
     your feet in it.
5. **What stays the game's (don't model it, and leave room for it):**
   - the doors: the automatic pairs, the hinged doors and their frames (`White_Jamb`, `White_Header`,
     `Portal_Header`, `Door_Lining_Header`);
   - the lights themselves, and the black lamp box the game hangs over every ceiling light;
   - the signs, the aisle banners, the cameras and screens, the light switches, the PA, the breaker box and
     fix boxes, the bins, the security gates and bollards by the entrances;
   - the shelves and fridges (M1 and M2).
6. **Cells.** Name each piece `Building_Cell_<n>` and give it the custom property `Kehai export role` =
   `Building`. Keep each cell within one room or one outdoor area, so the game can skip what you can't see.
7. **The budget.** The owner's Mac draws about 38 fps walking on High, and its limit is pixels, not
   triangles. So:
   - one opaque material per surface where you can;
   - no transparent (glass mode) surface bigger than a door;
   - no cutout on walls or floors;
   - at most about 250,000 triangles for the building and the outside together.

   The art may cost at most 10% of the frame rate, and M1 already uses about 5%.
8. **The light bake,** on copies only. It runs on the owner's PC once the Mac–PC link is set up (the owner's
   Q6), and otherwise overnight on the Mac.
   - **Indirect light:** `Illumination_Store.png`, 1024 × 1024, encoded like `Illumination.png`. It covers a
     160 m square centred on (x 50, z −120): the texel at (u, v) is x = 50 + (u − 0.5) × 160 and
     z = −120 + (v − 0.5) × 160. That holds the building, the backstreet and the car park.
   - **Reflections:** two captures as before, encoded like today's. `ReflectionShop_Store.png` is taken in
     the middle of the sales floor (55, 1.6, −147.5), and `ReflectionRoad_Store.png` in the car park
     (49, 1.6, −80).
   - **Lit by the game's lights, as played:** each lamp in `lamps` at its place, aim, colour and range, at
     its `intensity_in_play`, all on. No sun: the game turns it off (night).
   - **Don't overwrite** `Illumination.png`, `ReflectionShop.png` or `ReflectionRoad.png`: the mini store uses them.
9. **The export.** Add `"Building"` to `roles` in `export_market.py`. Export the whole file to
   `Exchange-full-store`, as in M2, with the three `_Store` pictures in its `Textures` folder.

## What the game does with it (Claude's part)

All built (7 December), but none of it has run on a real exchange yet: Claude tries it on yours first.
- The importer keeps `Building` cells out of the mini store. It saves them into `Prefabs/Building.prefab`,
  at the store's own positions, with the three `_Store` pictures when the `Textures` folder has them.
- In the full store, the game:
  - shows the building and hides the pieces listed in `building_renderers` (their colliders stay);
  - lights the building, the gondolas, the modules and the products with the `_Store` pictures, read in
    the frame above (copies of the materials, so the mini store keeps its own);
  - dims the light around each lamp when it goes out, room by room, as the mini store does.

If the `_Store` pictures are missing, the building is lit with the mini store's light, so send all three.
Check your work in Blender against `Shell reference`: every wall face, every opening, and each door's box
from `doors`.

## Handing it back

Tell the owner where the `Exchange-full-store` folder is, with:
- the file's copy date;
- screenshots: the front from the car park, the lobby, the sales floor, the backstreet looking west, the
  stockroom and the cold room;
- each cell's triangle count, and the total;
- the bake's settings and how long it took;
- anything that didn't fit, or anything in `store_shell.json` that looked wrong.

Claude then takes it into the main project folder, checks the building against the colliders, measures the
frame rate (art on and off), and makes the Mac and Windows builds.

Quick-pass quality is the goal: the owner redesigns the art before launch.

## Before you start

Nothing waits: [Q8](../../you/plans/full-store-art.md#questions-for-you), the storefront's windows, is answered
(opaque, 16 December). The light bake runs on the PC (Q6); while the PC is away, build and export the
building first and leave the bake for last.
