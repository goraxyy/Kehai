# Testing and training left

Updated 2026-11-21. Everything that still has to run for 0.4.0's two Karens and 0.5.0's plan, in
the order it should run, with time on the Mac and on the Windows PC.

**Your rule: build everything first, then test and train once, on the finished game.** From 0.6 on, each
version also gets a short benchmark run ([the 0.6 plan](0.6-plan.md)). Every long run waits for your go. The commands are in the [0.4.0 plan, §12](plans/0.4.0-build-plan.md#12-the-work-phase-by-phase)
and the [0.5.0 plan](https://github.com/goraxyy/Kehai/pull/82).

**14 November: merge 0.5.0 now, continue testing later.** The owner approved the source merge
using the correctness evidence already recorded. Remaining checks, setup and long runs stay
open in the [build status](../agents/archive/0.5.0/implementation-status.md); heavy work waits for Windows access.

## Recorded pass after the 0.5.2 merge

Use the merged revision for the outstanding played checks from 0.5.0, 0.5.1 and 0.5.2. Each Unity run needs your go. Keep each test shift's replay, shift record and run-register entry together under its run ID. Keep failures with the same evidence as passes.

| Order | Check | Additional evidence |
|---|---|---|
| 1 | Sight, lost-sight pursuit, tricks and interactions in their sandboxes | Expected and observed result for each case, replay and silent clip. Include witnessed and unseen hiding, leaving before arrival, torch on/off and hit stun. Since Phase 9, `MiniStoreCheck`'s interaction rows: the fridge check (you inside, you next door), the kneel check (within and past 1.5 m), the decoy throw (yours, nobody's, and thrown from your hand: more of her belief where it lands than where you threw it from) and the swinging door (traces on, off). |
| 2 | Store fixtures across layouts and the in-store trick checks | Layout and fixture reports, and each trick's start, effect and counter. Record the owner's walkthrough findings. |
| 3 | The Stage 1 baseline, bots on the layouts, the guided shift, flash sale and normal human shifts | Seed, player, layout, rung, edition and outcome beside the shift files. Keep held-out groups separate. |
| 4 | Stages 2–6 below | Training checkpoints for training jobs. For evaluations keep the frozen model versions, paired seeds, shifts and result tables. Real-player sessions require consent and the working upload pipeline. |

During implementation, `tools/run/kehai-run offline` checks the working tree. For an authorized native suite, `tools/run/kehai-run tests` checks the committed revision. [Run commands and output locations](../../tools/run/README.md)

## Testing is not training

| | Training | Testing |
|---|---|---|
| **What it is** | A model plays many shifts and changes its own numbers to do better | A finished model plays shifts it has never seen; nothing changes, you only measure |
| **How Kehai uses it** | The Employee bot, Vital and Basic learn by playing (millions of decisions); her senses and P1 are fitted to recordings | The belief tests, the two ladders (catch and fear), the exploit check, the trick check |
| **Real-world example** | A spam filter learning from emails people marked as spam | Checking that filter on a fresh week of email it never saw |

- **Training is slow** (days to weeks). **Testing is quick** (minutes to nights).
- **The held-out players and layouts are for testing only, once.** Testing on them twice, or
  tuning after seeing them, makes the result meaningless.
- **Fitting** is a small kind of training: a few numbers, hours, not days.

## Why it all waits

Each of these changes what she or the bots would learn:

| Build | What it changes |
|---|---|
| 0.4.1 | her sight, six cameras, two camera tricks, three new chores |
| 0.5.0 tricks (Phase 1) | the flash sale and four approved extras: her list of choices |
| 0.5.0 layouts (Phase 4) | six retained layouts: training draws a layout each career, two are held out |
| 0.5.0 agents (Phase 2) | who plays against her; see [the agents question](#the-agents-question) |
| 0.5.0 versions (Phase 7) | the Training version fixes the training player, so Windows can run 8 copies at once |
| 0.5.0 cheat training (Phase 3) | escape habits in the Ledger, and a refit aimed at the moments after she loses you |

## The times

- **The Mac** is measured where it says so, otherwise estimated.
- **Windows** is the owner's i9-13900KF, 32 GB RAM, RTX 4090 (24 GB). Throughput is not measured.
  Start with 8 copies, then measure memory and samples/second before trying 12; 8–12 is a trial
  range, not a speed promise. Heavy/long runs happen there.
- **Across the retained layouts, training will take longer** than on one store: how much isn't known.
  The training times below are for one store and are the low end.

---

## Part 1: checks that go with each build

These aren't the testing phase. They're how each PR shows it didn't break anything, and they're quick.

| What | When | Mac | Windows |
|---|---|---|---|
| The C# suite, the trick check, the default game against `main` | every PR that touches the game | 15 min (measured) | 15 min |
| The trick check on every layout (0.5.0 C4.6) | the layouts PR | ~1 h | ~30 min |
| The bots' stuck shifts on every layout (0.5.0 C4.8) | the layouts PR | ~3 h | ~1.5 h |
| Each style's frame time (0.5.0 C8.4) | the look PR | 1 h | 1 h |

---

## Part 2: testing and training, once everything is built

### Stage 1: baselines on the finished game (testing only)

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 1 | **The new baseline:** 0.3.0's ablation on the finished game | 66 min (measured) | ~30 min | **Yes** | Every later result is compared with this; the 12 November one predates 0.4.1's eyes |
| 2 | **The new tricks' check** (0.5.0 C1.5): fairness, stuck shifts, each new trick lands in 80% of its starts | 1.5 h | ~45 min | **Yes** | The tricks must work before she learns to use them |
| 3 | **You play:** 5–10 normal shifts (0.4.0 Y1.1), two with the flash sale forced (0.5.0 Y1.1), one guided first shift (0.5.0 Y6.2). I score them (0.4.0 C1.4) | 1–2 h for you | the same | **Yes** | The only human reference the bots are judged against |

### Stage 2: the bots (training). Choice settled: A+ adaptive ML bots

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 4 | **Train Employee-1** (0.4.0 C2.7): 20,000 demos, then 1 M decisions, across the training layouts | ~5 h + **~11 days** (measured speed) | ~1–2 days | **Yes**, unless the agents change it | Karen trains against these bots |
| 5 | **Escapes to learn from** (0.5.0 C3.5): recordings where the bots get away, at least 300 lost sightings | ~2 h | ~1 h | **Yes**, for cheat training | She almost never loses a bot today (5–13 of 144 shifts) |

### Stage 3: her belief (fitting, then testing)

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 6 | **Record her belief data** (0.4.0 C4.9) with Employee-1, on the training layouts | ~2–3 h (80 min on one store, measured) | ~1 h | **Yes** | The 13 November fits used the stand-in bot, the old eyes and one store |
| 7 | **Fit again** (0.4.0 C4.10): P1's speed range widened; first **find out why P2 and P3 lost**; the escape refit's first run (0.5.0 C3.4) | 7–8 h (7 h 41 min measured) | ~4 h | **Yes** | P1 was held back by its range; P2 and P3 lost even to today's step |
| 8 | **The belief tests** (0.4.0 C4.11) and the **escape-habits test** (0.5.0 C3.6), on the held-out players, then the models freeze | 4–7 h | ~2–4 h | **Yes**, once | The real test of "S1 and P1 win", and of whether she learns where you run |

### Stage 4: the two Karens (training)

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 9 | **Train Vital-1 and Basic-1** (0.4.0 C5.9), two runs each, across the training layouts | 37–111 h per run, 4 runs (worked out, not measured: [how](#06s-training-in-hours)) | ~1.5–3 days in all | **Yes** | The two trained Karens themselves |
| 10 | **Rounds 3 and 4** (0.4.0 C5.10): Employee-2, then Vital-2 and Basic-2 | ~1–2 weeks | ~2–4 days | Optional | Each side against the other's newer self. Without it the claim is weaker, not wrong |

### Stage 5: the final tests (testing only, once)

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 11 | **The two ladders** (0.4.0 C6.2) on the training layouts, and the **same ladders on the two held-out layouts** (0.5.0 C4.10) | 2 nights + ~1 night | ~1 night + ~half a night | **Yes**, once | The headline results, and whether she copes with a store she never trained in |
| 12 | **The exploit check** (0.4.0 C6.3): a fresh Survivor trained to beat each frozen Karen | ~3 days each (300,000 decisions at the measured bot speed) | ~10 h each | **Yes** for Vital, nice to have for Basic | One cheap trick that beats her (a spot she never looks) is a failure to fix |
| 13 | **Adaptive-bot comparison and benchmark** (0.5.0 C2.4, Phase 5): paired memory/no-memory runs, fixed four-shift careers; compare human realism against consented sessions | not yet measured | Windows | **Yes** | Check adaptation, fairness and realism separately; no language-model players or judges |
| 14 | **You play both Karens** (0.4.0 Y6.1) and **decide what ships** (Y6.2) | a few shifts each | the same | **Yes** | What it feels like to play against them |

### Stage 6: real players (after playtest v2 ships)

| # | What | Mac | Windows | Necessary? | Why |
|---|---|---|---|---|---|
| 15 | **A round with real players**, then the round routine (0.4.0 C7.1): fit the bots and the starting Ledger to people, refit her senses and predictions, a refresh round of training | your go each round; about a night | about a night | **Yes**, for release | People, not bots, are what she's for. Cheat training's central refit needs their sessions |

### Optional, any time before Stage 2

| What | Mac | Why |
|---|---|---|
| Find 0.3.0's batch slowdown in the Profiler (0.4.0 C0.2) | 1–2 h | It may multiply every run above by up to 3.6 |
| Two copies at once (0.4.0 C0.3) | 20 min | Done by 0.5.0's Training version (C7.3) |

---

## Totals

| | Mac | Windows (8 copies) |
|---|---|---|
| Part 1, inside the builds | about 5 h, spread over the PRs | about 3 h |
| Testing only (1–3, 8, 11, 13, 14) | about 1.5 days of machine time + 3 nights, plus your shifts | about 1 day + 1.5 nights |
| Fitting and recording (5–7) | about 12 h | about 6 h |
| Training (4, 9, 10, 12), one store | **about 5–7 weeks** | **about 1.5–2 weeks** |
| **All** | **about 6–8 weeks, more across layouts** | **about 2–3 weeks, more across layouts** |

**Suggested split:**
- **The Mac:** light, exact jobs (1–3, 5–8, Part 1, the panel).
- **Windows:** training (4, 9, 10, 12) and the ladders (11).

## 0.6's training, in hours

What [the 0.6 plan](0.6-plan.md) needs (0.6.11 and 0.6.13), added 22 December 2026. The Mac runs one job
at a time with your editor closed.

| Step | Mac hours | Where the number comes from |
|---|---|---|
| The test player: 20,000 examples, then 1 million decisions | about 260 | 1.1 decisions a second, measured 12 November |
| Escapes to learn from, new recordings, her senses fitted again | about 13 | the 13 November runs: 80 minutes and 7 h 41 min |
| The two Karens, two runs each, 0.8 million decisions a run | about 150–440 | worked out: 60–100 decisions a shift of 150 s, shifts at 5–9× real time, so 2–6 a second |
| **All** | **about 420–720** | 18–30 days without a break, or 53–90 nights of 8 hours |

- **On the PC:** about 3–5 days with 8 copies (an estimate; the PC has never been timed).
- **Not counted:** the short benchmark of each version (about 1 hour each), the final tests (about 24
  hours), the exploit check (about 150 hours), rounds 3 and 4, and the extra time several store layouts add.
- **PC only:** the small model (0.6.12) and the small hide-and-seek. Nothing has been timed yet.
- **First step:** time ten minutes of each (C11.0). The speeds are from before the slowdown fix and the
  faster Training player.

## The agents question

**Answered: A+ adaptive ML bots; no outside language-model player or judge.** The bots gain
within-shift recurrent memory and a fair record of Karen across shifts. Their fear reflexes
remain scripted. The [benchmark](../agents/archive/0.5.0/benchmark.md) fixes metrics and schedules before
runs; reports show paired standard errors and unavailable human references explicitly.

All careers now have four shifts. Gameplay has no Karen during shift 1; Testing may show her
from shift 1 for diagnostics. Shifts 3–4 supply the adaptation window after her introduction.
Train on today's map, Racetrack, Labyrinth, Fishbone and Brick bond. Rings, Split, the cautious
player and Karen's careful-corner personas remain excluded from training and tuning. Run the
hidden benchmark once per frozen candidate; preserve negative results.

Source compilation, pure-logic/Python tests, native EditMode tests and mechanical scene checks
have run; [verification](../agents/integration/0.5.0-verification.md) records the exact scope.
Per-layout maps are exported. Played trick/bot checks, style timing, platform builds, long
training and the final benchmark remain queued. Never read a queued test as a passing result.
