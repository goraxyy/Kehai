# Codex's art on the full store: plan

> **30 November 2026. A plan only: nothing is built until you approve it.** Detail for agents:
> [`docs/agents/art/FULL_STORE_ART.md`](../../agents/art/FULL_STORE_ART.md).

**Goal:** play the original, full-size store with Codex's roadside art, in a Windows build (and
a Mac one). Quick-pass quality: you redesign the art before launch ([release plan](../RELEASE_PLAN.md)).

## What Codex made, and what fits the full store

Codex's art was made for the **mini store** (the whole store at half the distance, its furniture
full size). Checked in Codex's Blender files on 30 November:

| Codex's art | How it's made | On the full store |
|---|---|---|
| **57 product models** (of 80) | one model per product id | ✅ **as they are**: they replace the game's look anywhere |
| **Gondola shelves** (23 in the mini store) | **4 variants** of one 4 m × 1.08 m gondola: short (1.26 m) and tall (2.01 m), each with or without an overhead sign | ✅ **by type**, in code: one variant per matching shelf |
| **Fridges, freezers, produce crates, bakery, checkout** | in Codex's source file as parts (7 fridges and the checkout are game-ready) | 🟡 **export each type once** from a copy of the source file, then by type |
| **Building**: walls, floor, ceiling, storefront, canopy, rooms | baked in 52 chunks of the mini store's half-size shape, with its own lighting bake | ❌ **rebuilt at full size** in Blender from Codex's pieces, and re-baked |

The full store has **215 shelf bays** in 13 aisles: most are gondolas (soft drinks, snacks, tins,
cereal, noodles, health, household, pet, sweets). Fruit & veg (29), bakery (19), dairy (23) and
frozen (16) use other fixtures.

## The steps

Each milestone ends in a build you can play, on the Mac and the PC.

| | Milestone | Who | Size | What you get |
|---|---|---|---|---|
| **M0** | The Windows test build runs on the PC: `walk.txt` from the frame test | **You** | 5 min | The PC's frame rate, before any art |
| **M1** | **Products and gondolas** on the full store, in builds | Claude | about 4–6 hours | Codex's products on every shelf, Codex's gondolas in 9 aisles, the store's own walls |
| **M2** | **The other fixtures**: fridges, freezers, produce, bakery, checkout | Claude or Codex (Q1) | about 1–2 days | Every shelf in Codex's style |
| **M3** | **The building at full size**: walls, floor, ceiling, storefront, canopy, back rooms, lighting bake | Claude or Codex (Q1) | about 2–3 days | The whole store in Codex's look |

**Gates:**
- **After M1, frame rate.** The walking frame test runs with the art on and off, on the same build: art on, off, off, on. If the art costs more than your budget (Q4), it's trimmed before M2.
- **Before M2 and M3: copies only.** The Blender work runs on **copies** of Codex's files, never the files themselves.

## How it works (short)

- **The art stays private.** It lives in `Assets/KehaiRoadsideArt` (never in the public repo).
- **Only builds made with a flag carry it.** The flag copies the art in, on the build's own scratch copy, never in your project folder. Builds without it (and anything public) have none.
- **The game keeps everything that plays.** Codex's art only changes how things look: slots, items, doors, lamps, Karen's map and saves stay the game's own (as in the mini store).
- **The 23 products Codex didn't model** keep the game's look (Q3).
- **To the PC:** the art goes in a private `kehai-assets` release, with a Windows build.

## Questions for you

| # | Question | Options | My pick |
|---|---|---|---|
| Q1 | Who does the Blender work in M2 and M3? | **Claude**, scripted from copies of Codex's file / **Codex** | Claude: it's mostly placing Codex's pieces from the store's layout |
| Q2 | Which outdoor parts in M3? | backstreet / parking lot / both / neither | backstreet only (the mini store had it; the parking lot is outside play) |
| Q3 | The 23 products without a Codex model? | keep the game's look / model them in Codex's style (M2) | keep the game's look for now |
| Q4 | How much frame rate may the art cost on the Mac's High? | e.g. at most 10% (38 → 34 fps walking) | 10% |
| Q5 | **Builds may carry Codex's art** (this reverses 28 November's "no build carries it")? | yes, private builds only / no | yes, private builds only |
| Q6 | Where does M3's lighting bake run? | the PC (needs the Mac–PC link, [`PC_SETUP.md`](../../../tools/run/PC_SETUP.md), about 20 min of yours) / the Mac (slower, overnight) | the PC |
| Q7 | **Upload Codex's art (48 MB) privately to `kehai-assets` now**, for the PC? It's the first upload of Codex's files (your step Y7.1) | yes / later | yes, with M1's build |

## Progress

- [ ] **M0 [You]** the frame test on the PC, `walk.txt` back to Claude
- [ ] **M1** products and gondolas on the full store; art-on/off frame test; Mac and Windows builds; private release
- [ ] **M2** fridges, freezers, produce, bakery, checkout
- [ ] **M3** the building at full size, re-baked
