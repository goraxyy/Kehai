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

1. **The store's shape out of the scene.** An editor export writes `store_shell.json`, read from `SampleScene`:
   - walls, doors, windows, rooms and ceiling heights;
   - the storefront and canopy line;
   - lamp positions.

   `STORE_MAP` covers the walkable cells, not the walls' faces.
2. **A new Blender file** (`Roadside Market Full Store.blend`). A script builds it from copies of Codex's envelope, glazing, canopy, ceiling, lighting and finish pieces, laid out from `store_shell.json`:
   - at full metres;
   - the backstreet and the parking lot per the owner's Q2;
   - cells baked like the game-ready master's, at full-store extents.
3. **The lighting bake.**
   - The illumination map (256² over the mini store) is redone at a full-store resolution.
   - The two RGBM reflection captures are re-baked for the larger rooms; probably more captures, one per room.
   - On the PC's RTX 4090 if the Mac–PC link exists (owner's Q6), else overnight on the Mac.
4. **Export, import, bind:**
   - `StoreRoadside` hides the full store's own wall, floor and ceiling renderers (colliders stay);
   - `_MarketPower` widens to the full store (the 96² field over 94 m becomes about 192² over 190 m, or one per room).
5. **Gate and builds as in M1.**

## Risks

- **Pixel-bound frame rate** (38 fps walking on the Mac's High). Codex's shader samples an illumination map and reflection probes; its cost in the full store is unmeasured. M1's gate is there for this.
- **Fixtures the full store has but Codex didn't model** (pet, sweets display styles, cold room shelving) keep the game's look until M2.
- **Codex's master changes after the copy:** the new files start from a dated copy, and the date is noted.
- **Disk:** the Mac had 4.9 GB free on 30 November. A clone with the art, plus a build, needs about 7 GB.
