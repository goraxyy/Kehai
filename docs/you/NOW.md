# Now

Updated 2026-12-07. One page: what's being built, what waits on you, what's next. Agents keep it
current. The rules for agents are in [`docs/agents/RULES.md`](../agents/RULES.md).

## Being built

| What | State | Where |
|---|---|---|
| **Codex's art on the full store** | plan approved 30 November, all seven questions answered. **M1 merged** ([PR #131](https://github.com/goraxyy/Kehai/pull/131)): Codex's products and gondolas on the full store, in private builds only, within your frame-rate budget ([measured](../agents/CHANGELOG.md)). **M2 prepared** ([PR #132](https://github.com/goraxyy/Kehai/pull/132)): Codex's brief for the other 15 fixture models is ready, and the game already takes Codex's modules. **M3 prepared** (7 December, [PR #134](https://github.com/goraxyy/Kehai/pull/134), draft): the store's shape exported from the scene, Codex's brief for the building, and the game side (the full store shows Codex's building with its own light; first real run on Codex's export). Next: M2 and M3 from Codex | [the plan](plans/full-store-art.md) |
| **Kehai 0.5.2** | merged up to [PR #132](https://github.com/goraxyy/Kehai/pull/132) (30 November); 786 of 786 tests pass there. Since 28 November: the frame rate measured in a built game and fixed where it lost most (camera feeds only in view, fewer freezes, the restock outline that made play run at 6 fps, a frame bench and a frame log, a Very High quality, High drawn at about 1440p with a plain stretch: PRs #120 and #122–#129), ad banners over the aisles (#121), and the full-store art's first steps (#130–#132). Before that: Codex's roadside art taken into the game (#118, #119), playtest v2's code and the draft builds of all three editions (#112–#117), the generated Training scene and dev layers (#111), the mini store, the placement fixes and faster batch runs (#92–#110). Every change players notice is in [the changelog](../agents/CHANGELOG.md). 54 of 91 done. The recorded game-wide test pass follows the completed build | [the plan](plans/0.5.2-plan.md), [the mini store](plans/0.5.2/mini-store.md) |
| **Karen 0.4.0:** two trained Karens, players that feel real | **merged into `main` 14 November as code (PR #83).** 430 of 430 tests pass, and the game plays as `main` with every switch off. The belief fits (C4.10) ran on 13 November: fitted senses (S1) and P1 beat today's; P2 and P3 lost, even to today's step ([results](../agents/results/KAREN_RESULTS.md#c410-the-belief-fits-13-november)). Nothing is trained: every training and test run comes after the building, once ([TESTING.md](TESTING.md)) | [the plan](plans/0.4.0-build-plan.md) |
| **Kehai 0.4.1:** your 17 items of 12 November: her eyes (eye to eye, twice as far and as quick), six cameras and two camera tricks, closing on the PA, 20 s fixes, fog rooms, doors, the F1 map, the soft look, the eyelids, the trick videos tab, the docs | merged as PR #85 on 14 November | [what players notice](../agents/CHANGELOG.md), [what changed in Karen](../agents/karen/Karen.md#19-kehai-041-her-eyes-the-stores-cameras-closing-time) |
| **Finish the test build / playtest v2** | 0.5.2 C13.1: the code is built (PRs #112–#117, 27 November): the upload service, the game side, the first-launch walkthrough, START HERE in each zip, the owner tools, the website pages, the Windows dataset download and the training import, all checked against a local stand-in for the cloud. Draft Testing builds for Mac and Windows exist. Left: deploying, which waits on your Cloudflare account, and trying a Testing build as a tester | [the build plan](plans/playtest-v2.md) |

## Waiting on you

| What | Why it waits |
|---|---|
| 0.5.1: turn webcam blinking on (Settings → Webcam blinking), consent, calibrate | the camera helper is built and found, but nobody has started your camera |
| **Walk the store** (Y12.1): the audit flags nothing now; what to look at is on the [placement page](plans/0.5.2/placement.md#4-where-it-stands-26-november); **try the mini store** (Y11.1): the whole store at half size, merged 25 November | the checks passed in batch runs; nobody has played them |
| **Try the Training scene and your dev layer** (Y8.1): `Kehai → Training Scene → Generate`, then `Kehai → Dev Layer → Open Mine` | built and checked in batch; nobody has played them |
| Play a shift: 0.5.1's hiding, pursuit, stun and light, 0.4.1's eyes, and now the sharper senses (S1), the moved cold-room islands, the door fit and Karen's props as real models | they're tested in code, not played |
| **Codex's art, M0, M2 and M3:** run the frame test on the PC and send back `walk.txt`; give Codex [the M2 brief](../agents/art/M2_BRIEF.md); answer Q8 (the storefront's windows) in [the plan](plans/full-store-art.md#questions-for-you), then give Codex [the M3 brief](../agents/art/M3_BRIEF.md); before M3's bake, the Mac–PC link ([`PC_SETUP.md`](../../tools/run/PC_SETUP.md)) | the PC's frame rate before any art; M2 is Codex's work; M3's lighting bake runs on the PC |
| **Try a Testing build as a tester** (Y13.2), on the Mac and on the PC | the drafts were built 27 November; nobody has opened them on their platforms |
| 0.5.0 scope is settled; later art review and external storage setup remain | adaptive ML bots are selected; long training remains after the build |
| Cloudflare account/R2 and browser authorization; optional Telegram setup | [account steps](plans/playtest-v2.md#13-setting-up-the-accounts); no real-player upload connection is configured on this Mac |

The playtest and tuning questions are answered: see the
[playtest answers](plans/playtest-v2.md#3-questions-for-you),
[tuning answers](plans/0.2.0-tuning-plan.md#3-your-decisions) and [decision log](DECISIONS.md).
No tester code is sent or typed. The game assigns an internal ID automatically; collection
runs independently of your computers and training starts later, manually, on Windows.

## Next, in order

Build everything first, then test and train once (your call, 14 November).

1. **Kehai 0.4.1:** merged as PR #85.
2. **Kehai 0.5.0 source delivery:** PR #82. The owner authorised merging before further tests.
   Remaining checks and setup stay open in the [build status](../agents/archive/0.5.0/implementation-status.md),
   with heavy work deferred until Windows access.
3. **Vertical slice:** a convincing playable shift ([release milestone 1](RELEASE_PLAN.md#milestone-1-vertical-slice)).
4. **Finish the test build:** [playtest v2](plans/playtest-v2.md): illustrated instructions,
   no-code first launch, automatic cloud collection, and a dataset you can download on Windows
   for training later. Uploads do not start training or require the Mac to process them.
5. **Testing and training, once, on the finished game:** in the order of [TESTING.md](TESTING.md).
6. **Real players:** run the first round with the finished test build, review, fix, repeat.
   The live model's download also depends on v2; publication still requires evaluation and
   compatibility checks, but no per-model approval from you.
7. **Hands-off videos:** [the marketing agents plan](plans/marketing-agents.md), phase 2 on.
8. **The release:** the Steam page, the demo, the redesign ([RELEASE_PLAN.md](RELEASE_PLAN.md)).

## Done lately

- **7 December:** M3 prepared: the store's shape exported from the scene, Codex's brief for the building, and M3's game side ([PR #134](https://github.com/goraxyy/Kehai/pull/134), draft).
- **30 November:** the full-store art plan (#130), its M1 (#131) and M2's brief (#132). High scales up with a plain stretch, your call (#129).
- **28–30 November:** the frame rate measured in a built game and raised (#120, #122–#129); ad banners over the aisles (#121).
- **27–28 November:** playtest v2's code and the draft builds (#112–#117); your look fixes and Codex's roadside art taken into the game (#118, #119).
- **21–27 November:** 0.5.2's first parts: the mini store, placement, tags and rebuilds, the batch slowdown fixed, the Training scene (#92–#111).
- **18 November:** Kehai 0.5.1 merged (PR #89).
- **14 November:** Kehai 0.5.0 merged (PR #82).
- **14 November:** Karen 0.4.0 merged as code (PR #83). Kehai 0.4.1 reconciled with it and merged (PR #85).
- **12–13 November:** Kehai 0.4.1 built.
- **11 November:** the docs split merged as PR #80.
- **11 November:** `main` passes all 360 EditMode tests and all 222 marketing tests.
- **10 November:** every open PR cleared. Merged: the 0.2.0 tuning plan (#75), playtest v2 and the
  learning plan (#76), the website draft (#77), Karen 0.3.0's tricks (#78), the 0.4.0 plan (#79).
  Closed: the old motion model (#68), redesigned inside 0.4.0.

## Known gaps

Kept in one place: [HANDOVER.md §5](../agents/HANDOVER.md#5-whats-next-in-order).
