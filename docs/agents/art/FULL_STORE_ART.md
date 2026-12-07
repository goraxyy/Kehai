# Codex's roadside art on the full store: technical plan

The owner's page: [`docs/you/plans/full-store-art.md`](../../you/plans/full-store-art.md). Written
30 November 2026, from main `8b08d41`. The owner's answers (30 November): Codex does the Blender work
(M2, M3) from Claude's briefs; the 23 keep the game's look; at most 10% frame cost; private builds may
carry the art; the building includes the back alley and the car park; the bake runs on the PC; Codex's art
is in `kehai-assets` release `2026-11-30` (`Kehai-codex-roadside-art.zip`).

## What exists

- **The art** (private, never in git): `Assets/KehaiRoadsideArt` in the art-review clone
  `~/Developer/Kehai-art-review` (48 MB: `Prefabs/Art.prefab`, `Prefabs/Products/<id>.prefab` × 57,
  `Meshes` × 133, `Materials`, `Textures`). Not yet in the main folder.
- **Codex's Blender files** (main folder, untracked): `Builds/Design Review/Karen Mini Store/Night
  Market/Roadside Market/`:
  - `Kehai - Roadside Market.blend`: the **source**, about 10,000 parts and 7.1 M vertices. Gondolas are built from parts (uprights, decks, brackets, shelf-edge tickets), with products, the streetfront, canopy, glazing, lights and a greengrocer.
  - `Game Ready/Kehai - Roadside Market Game Ready.blend`: the **game-ready master**, 285 objects and 0.84 M vertices. It holds the baked `Shell_Cell` × 19 and `Dress_Cell` × 33, `Bay_x_z` × 23, `Checkout_Art`, fridges, and 57 product meshes of 16–64 vertices.
  - `Game Ready/Transfer Kit/export_market.py`: the exporter. Roles come from the `Kehai export role` property (Dressing, Shell, Shelf, Checkout, Product), and products carry `Kehai SKU`.
- **The game side** (`Assets/!_Project/_Game/Sandbox/`):
  - `MiniStoreRoadside` (editor-only) binds `Bay_x_z` to the mini store's `Tall shelf` / `Short shelf` by position and `Checkout_Art` to `Checkout_03`;
  - it hides the Shell's renderers, swaps product looks through `ProductLook.SetVisualLayer`, and feeds `_MarketPower` from the lamps;
  - `RoadsideArtImport` imports an Exchange.

**Bays, checked 30 November** (read-only, in the game-ready master): every `Bay_x_z` is 4.00 × 1.08 m, unrotated, and one of 4 variants:

| Variant | Height | Vertices | Bays |
|---|---|---|---|
| short | 1.26 m | 6,960 | 6 |
| tall | 2.01 m | 9,432 | 6 |
| short + overhead piece | 5.99 m | 7,392 | 5 |
| tall + overhead piece | 5.99 m | 9,864 | 6 |

Variants differ only by one material (likely the section sign). The mini store's furniture is the store's own `TallBay` / `LowBay` at full size, so a variant fits a full-store gondola of the same model.

## M1: products and gondolas on the full store

1. **The art in the main folder.** Copy `Assets/KehaiRoadsideArt` from the art-review clone into
   the main folder (untracked, already in `.gitignore`), so `kehai-run` clones carry it.
2. **A runtime binding, `StoreRoadside`** (Level, not Sandbox, not editor-only). At load, after `StoreLayout`
   stocks the shop, it:
   - binds the variant prefabs to each full-store gondola by model and height. The overhead piece goes only where an aisle sign hangs, if at all (it may clash with `AisleBanners`; check);
   - hides the gondola's own renderers (`forceRenderingOff`, as the mini store does);
   - sets `ProductLook.SetVisualLayer` for the 57 products.

   Fixtures it can't match keep their look, and each one is logged. The mini store keeps `MiniStoreRoadside`.
3. **Loading the art in a player.** `AssetDatabase` only works in the editor, so the build needs another route:
   - `KehaiBuild` takes `-kehai-art roadside`;
   - only then, inside the `kehai-run` clone (never the main folder), it moves the art's prefabs under a build-only `Resources/KehaiRoadsideArt`;
   - `StoreRoadside` loads them with `Resources.Load` in a player and `AssetDatabase` in the editor.

   Builds without the flag carry nothing, because a `Resources` folder ships in every edition, so it must exist only in a flagged clone. The `release check` stays clean, since the art is untracked.
4. **Frame cost:**
   - `-kehai-no-art` turns the binding off at runtime;
   - the walking bench runs on one build in ABBA order (art, none, none, art), comparing walk medians only;
   - the budget is the owner's Q4. Standing 6-second readings vary ±5 fps, so they aren't used for this.
5. **Builds:** Mac and Windows Gameplay `Kehai-verify-bench` builds with the flag, plus a private `kehai-assets` release. The art zip goes there only on the owner's Q7.
6. **Tests:**
   - binding by model (a stand-in prefab);
   - the flag's clone-only copy, and nothing in a build without the flag;
   - `ProductLook` falls back for the 23.

   Full suite before the merge.

## M2: the other fixtures

From a **copy** of the source file, never Codex's own:
- export one game-ready module per fixture type the full store uses: produce crate stands, bakery racks, dairy fridges, freezers, checkout;
- name them `Module_<type>`, with the role `Shelf`;
- export with `export_market.py` and import with `RoadsideArtImport` (extend it for `Module_*`);
- bind by type in `StoreRoadside`.

Optionally, the 23 missing products in Codex's style (owner's Q3). Then repeat M1's gate and builds.

## M3: the building at full size

1. **The store's shape out of the scene. Done 7 December:** `StoreShellExport.cs` (`Kehai → Art → Export store shell`,
   or `-executeMethod StoreShellExport.Run [-kehai-shell-out <folder>]`) writes [`store_shell.json`](store_shell.json) and
   [`STORE_SHELL.md`](STORE_SHELL.md), both generated. Codex's brief is [`M3_BRIEF.md`](M3_BRIEF.md).
   - **The layout** (rooms, wall lines, doorways) is `MiniStore.Rooms` and `MiniStore.Walls` in store metres: the one Codex's mini store already follows.
   - **Measured in the scene:**
     - each wall's two faces (the median of its pieces' sides at 1 m) and top, from the still, non-trigger colliders straddling its line;
     - its openings (nothing at 1 m), each with its head and its door;
     - the rooms' floors and ceilings, on the pieces' own triangles (not their boxes); the doors; the lamps (`Light` components, not the lamp models), with `intensity_in_play` (`PowerSystem.LampBoost`, 1.5); the outdoor ground;
     - pieces that draw nothing themselves (`hidden`), and wall pieces on none of the lines (`off_layout_walls`);
     - every building renderer, sorted by name (`KindOf`: walls, floors, ceilings, facade, glazing). A sign, a lamp, a door, a door frame or furniture anywhere above a piece keeps it the game's. This list is what step 4 hides.
   - **Found:**
     - the backstreet's west side is open below a wall band at 4 m (the mini store closes it);
     - the office–staff room door is 1.5 m at x 23.5 (the mini store moved it);
     - the `Original_Walls` pieces (202) have their renderers off: they only collide. `Original_Floor_01`'s is off too; the stockroom's and cold room's floors are the patches `RoomLighting` cuts from it at load;
     - the roof has a hole over the backstreet (its triangles, not its box), as `RoomLighting`'s "open service yard" says;
     - the front wall has no windows: its 113 pieces use only facade and wall materials (owner's Q8). `Wall_Beside_Open_Service_Access` is the west side's parapet, fascia and cladding above 4 m, either side of the backstreet's opening;
     - the room patches (`RoomLighting`) are built at load, so none are in the saved scene.
   - **Tests:** `StoreShellExportTests` (8, all pass), with `StoreRoadsideTests` and `MiniStoreTests`.
2. **A new Blender file** (`Roadside Market Full Store.blend`). A script builds it from copies of Codex's envelope, glazing, canopy, ceiling, lighting and finish pieces, laid out from `store_shell.json`:
   - at full metres;
   - the backstreet and the parking lot per the owner's Q2;
   - cells baked like the game-ready master's, at full-store extents.
3. **The lighting bake.**
   - **The frame, set in the brief:** `Illumination_Store.png`, 1024², over a 160 m square centred on (50, −120). The shader reads `_Irradiance` at `local.xz / 94 + 0.5`, so the game sets `_MarketWorldToLocal` = scale(94/160 in x and z) · translate(−(50, 0, −120)) for the full store.
   - **Reflections:** two captures, `ReflectionShop_Store.png` and `ReflectionRoad_Store.png`. The shader takes two (shop, road) by the reflected direction, not one per room; more would be a shader change.
   - **Separate names,** so the mini store's `Illumination.png` and reflections stay its own.
   - On the PC's RTX 4090 if the Mac–PC link exists (owner's Q6), else overnight on the Mac.
4. **Export, import, bind** (the game side, Claude's). **Built 7 December; not yet run on a real exchange or in Play** (no `Building` from Codex yet):
   - **Import:** `RoadsideArtImport` takes the `Building` role into `Prefabs/Building.prefab` at its pivots, never into the mini store's `Art.prefab`. When the exchange's `Textures` has the three `_Store` pictures it copies them (set up like their mini-store namesakes) and puts them on a `RoadsideStoreLight` on the prefab's root, so they travel into a `-kehai-art roadside` build with it. Without them it warns, and the building is lit with the mini store's light (M1's frame).
   - **The sort in game code:** `StoreShell` (Level/Scripts) holds `KindOf`, `Moving` and the building folders, so a player can run them; `StoreShellExport` uses the same code. `StoreShell.Renderers()` lists what the building replaces: the building's drawing pieces under `Supermarket` and `Exterior`, and the room patches.
   - **Bind:** `StoreRoadside` (only when `Prefabs/Building` exists) puts the building under its root at the world origin and sets `forceRenderingOff` on every renderer `StoreShell.Renderers()` lists (colliders stay).
   - **Light:** with a complete `RoadsideStoreLight`, the building's, gondolas', modules' and products' materials are swapped for runtime copies holding the `_Store` pictures (`StoreMaterials`, one copy per material; the assets and the mini store keep theirs). `_MarketWorldToLocal` is `StoreLightFrame` = scale(94/160 in x, z) · translate(−(50, 0, −120)).
   - **Power field:** 192² over the 160 m square (`LampField`). Each texel takes the nearest lamp of its own room. The rooms are `StoreShell.Rooms`, the rectangles on the walls, moved there from the editor-only `MiniStore`. They are not `StoreMap.AreaAt`'s lines, which sit half a metre off the west wall and the stockroom's, so a texel row along those walls would take the wrong room. Outside the rooms is one group; the backstreet is its own group, but counts as outdoors. A room with no lamp takes the nearest of all.
     - **Lamps:** the enabled, non-directional lights under `Supermarket` and `Exterior` at load, the set the bake uses. A store loaded in a blackout has none on, so the field is built again at the next power-on.
     - **Updates:** `LateUpdate` writes each lamp's own state into its texels when any changes (active, enabled, intensity > 0.001). The breakers turn the mains' lamps off, and a lamp off the mains keeps its patch lit.
     - **The texture** is RG16: red is power, green is "outdoors".
   - **Shader:** a global `_MarketFrame` (0 = the mini store, 1 = the full store). The mini store's "outside" was a box in its own frame, which in the full store's frame would call half the sales floor outside. At 1, outside comes from the field's green, and reflections are no longer turned by the frame's uneven scale. The mini store sets 0.
   - **Tests** (`StoreRoadsideTests`): the frame maps the brief's square, the field keeps each room's lamps, the copies leave the assets alone, and the shell is read from where its pieces hang.
5. **Gate and builds as in M1.**

## Risks

- **Pixel-bound frame rate** (38 fps walking on the Mac's High). Codex's shader samples an illumination map and reflection probes; its cost in the full store is unmeasured. M1's gate is there for this.
- **Fixtures the full store has but Codex didn't model** (pet, sweets display styles, cold room shelving) keep the game's look until M2.
- **Codex's master changes after the copy:** the new files start from a dated copy, and the date is noted.
- **Disk:** the Mac had 4.9 GB free on 30 November. A clone with the art, plus a build, needs about 7 GB.
