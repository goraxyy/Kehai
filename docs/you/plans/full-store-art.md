# Codex's art on the full store: plan

> **30 November 2026. All seven questions answered the same day.** Detail for agents:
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
| **The other shelving**: end and corner pieces, chillers, freezers, wall shelves, till shelves (15 models, 138 fixtures, [listed](../../agents/art/FIXTURES.md)) | in Codex's source file as parts | 🟡 **one module per model**, from a copy of Codex's file ([brief](../../agents/art/M2_BRIEF.md)) |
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
| **M2** | **The other fixtures**: fridges, freezers, produce, bakery, checkout | Codex, from Claude's brief | about 1–2 days | Every shelf in Codex's style |
| **M3** | **The building at full size**: walls, floor, ceiling, storefront, canopy, back rooms, lighting bake | Codex, from Claude's brief | about 2–3 days | The whole store in Codex's look |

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
| Q1 | Who does the Blender work in M2 and M3? | **✅ Codex** (your answer, 30 November): Claude writes Codex's briefs | |
| Q2 | Which outdoor parts in M3? | **✅ both**: the back alley and the car park (30 November) | |
| Q3 | The 23 products without a Codex model? | **✅ keep the game's look** (30 November) | |
| Q4 | How much frame rate may the art cost on the Mac's High? | **✅ at most 10%** (38 → 34 fps walking; 30 November) | |
| Q5 | Builds may carry Codex's art? | **✅ yes, private builds only** (30 November; reverses 28 November's "no build carries it"). Public builds and the repo never do | |
| Q6 | Where does M3's lighting bake run? | **✅ the PC** (30 November): needs the Mac–PC link first, [`PC_SETUP.md`](../../../tools/run/PC_SETUP.md), about 20 minutes of yours | |
| Q7 | Upload Codex's art privately to `kehai-assets`, for the PC? | **✅ done 30 November** (your go): `Kehai-codex-roadside-art.zip`, 22 MB, in release `2026-11-30` | |
| Q8 | **New, 7 December.** The storefront's windows: Codex's mini store uses glass in its front dressing (most likely shop windows); the game's front wall is solid (no glass in it), and Karen can't see through it | **a)** opaque windows (blinds or frosted): look and play agree; **b)** clear windows you see through, Karen still can't, and a spot you think is in view isn't; **c)** clear windows and the game's wall gets glass Karen sees through (a change to her senses, tested like any) | **a** for now: c is a separate change to her senses |

## Progress

- [ ] **M0 [You]** the frame test on the PC, `walk.txt` back to Claude
- [ ] **Y-link [You]** the Mac–PC link ([`PC_SETUP.md`](../../../tools/run/PC_SETUP.md)), before M3's bake
- [x] **M1** products and gondolas on the full store (80 shelves); art costs about 5% (39 vs 41 fps walking on the Mac's High); Mac and Windows builds; private release
- [ ] **M2** the other 15 fixture models (138 fixtures: end pieces, chillers, freezers, wall shelves, till shelves): **[Codex's brief](../../agents/art/M2_BRIEF.md)** ready to hand over; the game side already knows Codex's modules
- [x] **M3 prep (7 December):** the store's shape exported from the scene ([summary](../../agents/art/STORE_SHELL.md)) and **[Codex's M3 brief](../../agents/art/M3_BRIEF.md)**, ready to hand over once you've answered Q8. Found: the backstreet's west side is open onto the alley; the front wall has no windows
- [x] **M3 game side (7 December)** (Claude, while Codex works): the importer takes Codex's building, and the full store shows it with its own light bake. Built and tested; it first runs for real on Codex's export
- [ ] **M3** the building at full size, re-baked (Codex)
