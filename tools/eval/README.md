# Kehai as an agent eval

The store is a long-horizon, interruption-heavy environment with an adversary (`IDEAS.md` §1).
These tools drive it over a local socket; the environment itself lives in
`Assets/!_Project/_Game/Eval/`.

## Start the environment

- **Editor:** Kehai → Eval → Start Env Server (port 5555). Enters play mode if needed.
- **Headless build:** Kehai → Eval → Build Eval Player (macOS), then
  ```bash
  Builds/KehaiEval/Kehai.app/Contents/MacOS/Kehai -batchmode -nographics -kehai-env 5555
  ```
- **Headless editor:** `Unity -batchmode -nographics -projectPath . -executeMethod EvalBatch.Play -kehai-env 5555`

Resets reload the store with a fixed seed and a fixed time step (`1/fps` per frame), and headless
runs go faster than real time (a 150 s shift takes 5–15 s). The first shift after launch replays
identically for the same seed and actions; later shifts in one session drift a little (engine-side
threading in NavMesh carving and crowd updates), so compare configurations on paired seeds and
averages, or restart the game per episode when you need an exact replay.
Eval runs keep Karen's Ledger in `kehai_eval/eval_ledger.json` under the game's persistent data
folder — never the player's own.

## Clients

```bash
python3 run_baseline.py --episodes 3 --rung F        # scripted floor to beat
python3 llm_agent.py --episodes 1 --rung F           # Claude plays (pip install anthropic)
```

`kehai_env.py` is the client (standard library only): `reset`, `step(verb, target, …)`,
`observe`, `map`, `metrics`. Observations come as data (`obs`) and as prose (`text`).

| verb | target |
|---|---|
| `move_to` | a place name from the map, a landmark (`checkout_2`, `time_clock`, `coffee_machine`), or an id |
| `pick_up` | `mop`, `crate`, `flashlight`, `bag_n` |
| `restock` / `mop` / `serve` / `help` / `bag_trash` | `bay_n` / `spill_n` / `cust_n` / `cust_n` / `bin_n` |
| `dispose`, `drink_coffee`, `clock_in`, `clock_out`, `drop`, `toggle_flashlight` | — |
| `flip_breaker` | `breaker_n` (the observation gives each one's hum pitch rank) |
| `wait` | `seconds` |
| `sidestep` | `left` or `right` of where you face: off the line of a throw (`thrown_at_you` says which) |

## The agent's body

Actions run through the real player: `AgentDriver` steers `PlayerMotor` along NavMesh paths and
presses things through `PlayerInteract`, so walls, doors, stamina, noise and the time a mop takes
are the player's. Three small helps stand in for what a person does without thinking: a closed
door is opened on reaching it (pressing E), a shopper standing in the way is stepped round, and the
customer being escorted doesn't physically block the guide. An action that stays wedged fails with
a message rather than burning the shift.

Since Karen's touch kills (2026-10-16), the body also bends its path round her when she's just
ahead, the way a person who can see her would, and within 3 m takes no step toward her. It also
turns round before walking back the way it came, rather than stepping off backwards — which is
when a person would see her standing behind them. It only steers; choosing to run or hide is
still the agent's.

## What comes back

Per episode: completion, work done by kind, queue waits, customers lost, energy, Karen's
detections/catches/tactics, the Panic Index, and a **failure taxonomy** — starvation,
thrashing, interference blindness, clock blindness, resource mismanagement, spurious
completion — computed from the action trace.

**Belief accuracy** (`BeliefAccuracy.cs`): five times a second of sim time the harness looks up
the player's true cell on Karen's map and scores her belief on it — the log-probability of the
true cell (nats, floored at 1e-6), whether it is among her 1/5/10 likeliest cells, and metres from
her likeliest cell to it — split by whether her sight has the player that frame. Rungs A–B keep
no belief and are scored on a *last-seen* baseline (a Gaussian round her last sighting, or the
clock-in, widening at 1 m/s); that baseline is recorded on every rung as `last_seen_*`, so C–F
can be compared with it within the same shift. Only the harness reads the player for this;
Karen's code still can't.

## The ablation

`Kehai → Eval → Run Quick/Full Ablation` (then `Log Ablation Progress` to see how far it's got, and `Open Eval Folder` for its files; `Watch One Bot Shift` plays one rung F shift with the efficient bot), or headless:

```bash
Unity -batchmode -nographics -projectPath . -executeMethod EvalBatch.Play -kehai-ablation \
      -ablation-careers 2 -ablation-shifts 4 -ablation-seconds 150 -eval-timeout-min 120
```

runs the three simulated players (efficient, skittish, reckless) against Karen rungs A–E and
writes `ablation_<time>.jsonl` and a markdown table. `KAREN_RESULTS.md` holds the latest run.

**Two builds, or two settings, side by side:** `compare_builds.py first.jsonl second.jsonl` pairs
their shifts by rung, player, seed and shift and prints the second minus the first, ± one
standard error, with the held-out cautious player on its own. It's how 0.2.0 is compared with
`main`, and the combo learner with `-karen-combo off`. 0.2.0's own numbers are in the jsonl too
(`HuntMetrics.cs`): `gap_after_loss_m` (metres from her to you 5 s after she loses sight in a
hunt), `hunt_s`, `sprint_s`, `outside_s`, `far_sightings`, `blind_catches`, `throws`,
`throw_hits`, `catches_after_throw`, `cuts`, `cuts_right`, `karen_combo_learner` and
`karen_chains_found`.

**0.3.0's tricks:** `tricks030.py branch.jsonl [main.jsonl]` prints the build plan's §7 numbers:
- fairness violations and stuck shifts, per build;
- for each stuck shift:
  - what was still open (`open_at_end`) and when the doors closed (`closed_at_s`);
  - her tricks after closing (`tricks_after_close`);
  - the bot's failed actions (`verbs_failed`);
- per trick, for 0.3.0 alone:
  - its uses, `uses_<trick>`;
  - seconds to answer its chore, `answer_<kind>_s`;
- catches in fog and at a chore, and seconds her cameras saw you;
- what her places paid, early in a career against late.

### The simulated players

They play through the same actions and senses as any agent (`EnvWorld.Observe`, which they read
and nothing else; a test checks they never touch Karen):
- Karen in view, her footsteps close by.
- Her warnings as far as they carry (`heard`): the PA, the HUD and blackouts anywhere, the rest
  within 60 m.
- Her blink dash as a person would notice it: `dash:close_in`, `dash:vanish`, `appeared`.

What they sense frightens them (`BotFear.cs`):

| profile | most sensitive to | how fear shows |
|---|---|---|
| efficient | her close by, HUD lies | detours, hurries, rarely hides |
| skittish | everything, darkness and sound most | looks round, freezes, drops things, abandons jobs, hides |
| reckless | being followed or chased only | sprints, keeps working, never hides |
| cautious (held out) | seeing her, her dashes | checks behind, shuns where she was, hides early |

Her touch kills, so every reacting player also backs away when it sees her close (4 m for the
reckless one, up to 9 m for the cautious one) or, all but the reckless one, hears her footsteps
right behind. It runs to a nearby spot whose way leads away from her, never past her, and hides
the same way.

Her Hunt's tricks (0.2.0) get a person's answers too:
- **Her Cut:** seeing her ahead on its way, nearer than where it's going, it turns back (from 8 m
  for the reckless one to 22 m for the cautious one) and leaves that job for 10 s.
- **Her Throw:** seeing something thrown at it (`thrown_at_you`: in view and on a line that
  passes within 1.5 m), it sidesteps after a reaction time of 0.25–0.35 s, 50–80% of the time by
  profile. Thrown from behind, it never sees it.
- The jsonl counts them: `bot_turn_backs`, `bot_throws_seen`, `bot_dodges`.

How fear shows is exactly what the Panic Index reads. So now her tricks change the reward
(`karen_reward_mean_abs` in the jsonl, alongside `bot_mean_fear`, `bot_startles` and `bot_hides`).

- **Cautious is held out:** it's not in the default profiles and never used in RL training. Add it
  to test with `-ablation-profiles efficient,skittish,reckless,cautious`.
- **The old players:** `-ablation-static-bots` brings back the ones that don't react to her tricks
  (only the skittish one flees, on seeing or hearing her), as a control.

A career's shifts are played back to back: between them the bot walks to the time clock, and if
that walk fails it is put at the clock to punch in. A shift that still never starts is not
written (the rest of that career is skipped, with a warning in the log), and no (rung, player,
seed, shift) is written twice. `analyze_ablation.py` drops such repeated rows from runs made
before 2026-10-15, when a failed clock-in logged a copy of the previous shift.

Rung F (a trained tactic chooser) isn't in the default list, as it needs the ML-Agents package
and a model: add it with `-ablation-rungs EF` (`tools/rl/README.md`). `-ablation-interleave`
plays the profiles in turn, career by career, rather than one profile's careers at a time; RL
training uses it to keep the profiles mixed.

The other ablation switches (`AblationRunner.cs`), with their defaults:

| Flag | Default | What it sets |
|---|---|---|
| `-ablation-start` | 3 | the first shift of each career |
| `-ablation-seconds` | 150 | a shift's length in simulated seconds |
| `-ablation-fps` | 15 | frames a simulated second (the owner's call: keep 15) |
| `-ablation-seed` | 1000 | the base seed |
| `-ablation-out` | the eval folder | the folder the jsonl goes in |
| `-ablation-resume` | — | a jsonl to carry on from: rows already in it aren't played again |
| `-ablation-verbose` | off | more lines in the log |
