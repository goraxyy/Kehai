# Brief for Codex: the full store's other fixtures (M2)

From Claude, 30 November 2026, for the owner to hand to Codex. Part of the
[full-store art plan](../../you/plans/full-store-art.md) ([technical plan](FULL_STORE_ART.md)).

## Where things stand

- **Your roadside art** is in the game: the mini store shows all of it. On the **full store** (the
  original, full-size `SampleScene`), the game now uses two parts of it (M1, PR #131):
  - your **57 product models** on every shelf;
  - your **plain gondola** (the 4 m bay, tall and low) on all 80 double-sided gondolas.
- **The rest of the full store's shelving still has the game's own look:** 15 fixture models, 138 fixtures. This brief is for those.

## The task

Make **one module per fixture model** that the full store uses and your art doesn't cover yet, in
the roadside look, reusing your own kit (the gondola parts, uprights, decks, brackets, shelf-edge tickets, the game-ready fridges, your materials and atlases).

The list, with each model's count, size and centre, is generated from the scene:
[`FIXTURES.md`](FIXTURES.md). The 15 models without "✅":

| Model | Count | What it is |
|---|---|---|
| `Shelf_Pillar_I_Tall`, `_L_`, `_B_`, `_T_`, `_R_`, `_Endcap_Tall` | 85 | 1 m end and corner pieces of the gondola runs (I straight, L corner, B back-to-wall, T junction, R short, Endcap) |
| `Shelf_Pillar_Transition_T_Wide_Tall`, `_Transition_L_Tall`, `_Transition_T_Tall` | 5 | where one run turns into another |
| `Shelf_Pillar_B_Low`, `Shelf_Pillar_I_Low` | 9 | the same pieces for the low runs (Health & Beauty, Sweets) |
| `Retail_Chiller` | 17 | glass-door chillers, 1.8 × 2.6 m |
| `Retail_Freezer` | 9 | glass-door freezers, same size |
| `Shelf_Single_Sided_Tall` | 12 | a 4 m gondola against a wall (one face) |
| `Checkout_Impulse_Shelf` | 3 | the little shelves by the tills |

## How a module must be made (so the game picks it up with no extra code)

1. **A new file:** `Kehai - Roadside Market Full Store.blend`, a **copy** of
   `Game Ready/Kehai - Roadside Market Game Ready.blend`, next to it. Leave the game-ready master
   as it is: the mini store depends on it.
2. **One object per model**, named exactly `Module_<Model>`, e.g. `Module_Retail_Chiller`, with the custom
   property `Kehai export role` = `Module`.
3. **Modelled in the fixture's own frame:**
   - the object's origin is the fixture's pivot, its rotation is applied (0, 0, 0) and its scale is 1;
   - axes: Blender X = the game's x, Blender Y = the game's forward (z), Blender Z = up;
   - match the size and the "centre from pivot" in `FIXTURES.md` within 2 cm. The centre converts (x, y, z) → Blender (x, z, y). For example, `Shelf_Pillar_I_Tall` is 1.00 × 2.00 × 1.05 m centred at (2.50, 1.00, −2.00): in Blender, a box 1.00 wide (X), 1.05 deep (Y) and 2.00 tall (Z), centred at X 2.50, Y −2.00, Z 1.00 from the origin.
4. **The body only:**
   - **no products** (the game draws the stock);
   - **no doors on the chillers and freezers**: the game's own glass doors open, and Karen checks inside them, so they stay. Model the cabinet, its frame, the interior shelves and the lighting strip;
   - no price labels with real text (the game's labels stay); blank ticket strips are fine.
5. **Your materials and atlases only.** The exporter translates the image node labelled "Original printed colour" plus its `Finish_` map, not arbitrary shader graphs.
6. **Triangle budget** (the art may cost the owner's Mac at most 10% of its frame rate; M1 already uses about 5%):

   | Module | Triangles at most |
   |---|---|
   | each 1 m pillar or transition piece | 1,500 |
   | `Shelf_Single_Sided_Tall` | 4,000 |
   | `Retail_Chiller`, `Retail_Freezer` (body) | 8,000 |
   | `Checkout_Impulse_Shelf` | 2,000 |

7. **The exporter: one change.** Add `"Module"` to `roles` in your `Transfer Kit/export_market.py`. Then export the **whole new file** (it holds the game-ready content as well): the importer rebuilds the mini store's `Art.prefab` from the same exchange, so an export of the modules alone would empty the mini store.

   ```bash
   "$HOME/Library/Application Support/Steam/steamapps/common/Blender/Blender.app/Contents/MacOS/Blender" -b "../Kehai - Roadside Market Full Store.blend" --python-exit-code 8 --python export_market.py -- "./Exchange-full-store"
   ```

## Checking it (in your review copy of Kehai, as before)

1. **Import:** Kehai → Art → Import roadside exchange → `Exchange-full-store`. Modules land in `Assets/KehaiRoadsideArt/Prefabs/Modules/<Model>.prefab`. The game's importer already knows the `Module` role.
2. **Play the full store** (`SampleScene`, not the mini store sandbox). The Console prints `StoreRoadside: … Codex's modules on N fixtures`: **N should be 138.**
3. **Look:**
   - an aisle with its end pieces;
   - the chillers (Aisle 10) and freezers (Aisle 11);
   - a wall run (single-sided);
   - the tills.

   Open a chiller door (E): the game's door must swing and show your cabinet behind it.
4. **The mini store** (Kehai → Sandbox → Mini store) must look exactly as before.

## Handing it back

Tell the owner where the `Exchange-full-store` folder is, with:
- four screenshots (the four views above);
- each module's triangle count;
- anything that didn't fit.

Claude then takes the modules into the main project folder, measures the frame rate (art on and off), and makes the Mac and Windows builds.

Quick-pass quality is the goal: the owner redesigns the art before launch.
