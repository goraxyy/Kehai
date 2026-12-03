# Training Karen with PPO: rung F, and the two Karens of 0.4.0

> **0.4.0 (November 2026).** Three behaviours are trained here now, in a league where one side
> learns while the others are frozen ([the plan, §10](../../docs/you/plans/0.4.0-build-plan.md)):
>
> | behaviour | who | config | league files |
> |---|---|---|---|
> | `Employee` | the simulated players' trained mind: one network for every persona | `employee_ppo.yaml` | `employee_r1.json`, `employee_r3.json` |
> | `KarenVital` | Vital: paid for catching, pacing off | `karen_vital.yaml` | `vital_r2.json`, `vital_r4.json` |
> | `KarenBasic` | Basic, the game's: paid for pacing your fear, pacing on | `karen_basic.yaml` | `basic_r2.json`, `basic_r4.json` |
>
> **Until the training player connects** (12 November: it floods TextMeshPro errors on the null graphics
> device and never reaches the trainer), use the editor scripts, one copy each:
> `tools/rl/record_demos_editor.sh employee|vital|basic 20000` and
> `tools/rl/train_editor.sh [--dry-run] <run-id> <config.yaml> <league.json> [game flags] [-- mlagents-learn flags]`.
> Since 0.5.2 (C1.4) it runs through `kehai-run train`: a safe clone, the lock, the trainer 20 s
> ahead of Unity, and whichever outlives the other is stopped. The league must be committed.
> **Restarts after a crash** (C5.2): put `python3 tools/rl/supervise.py --` in front of either
> training script. A failed run starts again with `--resume` from its last checkpoint, at most 3
> times. It never restarts after you stop it (Ctrl-C, or an exit of 130 or 75). Each attempt is a
> line in `tools/rl/results/<run-id>.supervise.log`.
> With a working player:
>
> ```bash
> tools/rl/record_demos.sh employee 20000                 # the warm starts: the scripted players' choices,
> tools/rl/record_demos.sh vital 20000                    # and the planner's (action, trick) picks
> tools/rl/record_demos.sh basic 20000
> tools/rl/train_league.sh employee_r1 2 tools/rl/employee_ppo.yaml tools/rl/leagues/employee_r1.json
> python3 tools/learn/export_brain.py tools/rl/results/employee_r1 --as EmployeeBrain --behavior Employee
> tools/rl/train_league.sh vital_r2_a 2 tools/rl/karen_vital.yaml tools/rl/leagues/vital_r2.json
> python3 tools/learn/export_brain.py tools/rl/results/vital_r2_a --as KarenBrainVital --behavior KarenVital \
>     --outputs "<persistent data>/kehai_eval/brain_spec_KarenVital.json"
> ```
>
> - The smoke configs (`*_smoke.yaml`, `leagues/*_smoke.json`) check the pipe in minutes.
> - Every long run waits for your go ("I will do the training later").
> - Exports are generated C# with a model card, never a model file in git. A brain for other inputs,
>   or naming tricks this build doesn't have, is refused with the reason (`BrainSeam.Accepts`).
> - The catch dial is `-karen-set catchDial=<w>` on Basic's runs, turned between rounds 2 and 4.
>
> The rest of this page is rung F's, from 0.3.0 and before: the same pipeline, one behaviour (`Karen`).


Rung F is rung E with one change: when Karen's planner needs a tactic, a small neural network
trained with reinforcement learning picks it instead of the bandit. Everything else stays hand-built:

- the belief grid
- the goal chosen by utility
- the candidates the Director allows
- the HTN plan
- the tells
- the fairness rules

It sits on the ablation ladder ([`KAREN_RESULTS.md`](../../docs/agents/results/KAREN_RESULTS.md)), so "does a
learned policy beat the bandit?" is answered the same way as every other rung: paired against E
on the same seeds.

**Where it stands:** the pipeline works end to end, but there is no trained result yet. Against
today's simulated players a policy has as little to learn as the bandit did: the bots ignore
Karen's tricks, so the Panic Index barely moves. Bots that react to her tells come before any
results.

| piece | where |
|---|---|
| the seam in the planner | `Assets/!_Project/_Game/AI/Scripts/Decision/Actions.cs` (`HtnPlanner.Plan`, `Shielded`) |
| what the policy sees, its mask and reward | `Decision/Policy/PolicyObservation.cs`, `Decision/Policy/TacticPolicy.cs` |
| the ML-Agents agent | `Decision/Policy/MlAgentsTacticPolicy.cs` (compiled only with `KAREN_MLAGENTS`) |
| setup and training builds | `Assets/!_Project/_Core/Editor/KehaiRl.cs` (Kehai → RL) |
| trainer config and scripts | this folder |

## Versions

These four must match: the trainer refuses a Unity package it doesn't speak to.

| Unity package | trainer (PyPI) | Python | PyTorch |
|---|---|---|---|
| `com.unity.ml-agents` 4.1.0 (brings `com.unity.ai.inference` 2.6.1) | `mlagents` 1.1.0 | 3.10.1–3.10.12 (3.10.12 recommended) | 2.1.1–2.8.0 |

## One-time setup

1. **Unity side.** With the project open: **Kehai → RL → Set Up ML-Agents**. It adds the package
   to `Packages/manifest.json` and, once the package is installed, the `KAREN_MLAGENTS` define.
   With the editor closed, run this instead:
   ```bash
   Unity -batchmode -nographics -projectPath . -executeMethod KehaiRl.SetUp
   ```
   Neither the package nor the define is in git, so each copy of the project needs this once.
   The same package also unlocks the blink CNN's in-engine path (`KAREN_SENTIS`).
2. **Python side.** Run `tools/rl/setup.sh` on macOS, or `tools\rl\setup.ps1` on Windows. Either
   one makes `tools/rl/.venv`. With [uv](https://docs.astral.sh/uv/) installed it fetches Python
   3.10.12 itself; otherwise it needs `python3.10` (macOS) or `py -3.10` (Windows). On an
   Apple Silicon Mac it also builds `grpcio` 1.48.2 from source, the only version both `mlagents`
   and TensorBoard accept, which takes a minute or two and needs the Xcode command line tools.
   The script handles the two quirks: it builds against macOS's own zlib, and pins a setuptools
   that still has `pkg_resources`.

## Build the training player

Training runs copies of the built game, not the editor. Use **Kehai → RL → Build Training
Player → macOS** (or **Windows**), or from the command line:

```bash
Unity -batchmode -nographics -projectPath . -executeMethod KehaiRl.BuildMacOS
Unity -batchmode -nographics -projectPath . -buildTarget Win64 -executeMethod KehaiRl.BuildWindows
```

The players go to `Builds/KehaiTrain/macOS/` and `Builds/KehaiTrain/Windows/`. The Windows one
is also zipped as `Builds/KehaiTrain/Windows.zip`.

## Record demonstrations

The editor recorder runs Employee, Vital, or Basic on a single `kehai-run` clone under the
shared heavy-work lock. It defaults to 20,000 decisions and lets the recorder stop Unity.

```bash
tools/rl/record_demos_editor.sh --dry-run employee 20000
tools/rl/record_demos_editor.sh vital 20000
```

Each mode writes its `.demo` files and live `record.log` under `tools/rl/demos/<mode>/` in the
calling checkout. The `demos` job collects ML-Agents demonstrations with shift records and
replays disabled. It preserves Unity's failure code and exits 1 if Unity succeeds with no
`.demo` files in the folder. `KEHAI_CLONE` selects the parent directory for the per-run clone.

Before PPO starts, the policy learns to copy rung E's bandit (`behavioral_cloning` in
`karen_ppo.yaml`), so it starts at E's level instead of picking at random. Record about five
minutes of the bandit's choices:

```bash
tools/rl/record_demos.sh 2000        # 2000 decisions → tools/rl/demos/Karen.demo
```

## Train

```bash
tools/rl/train.sh karen_g1           # 2 copies of the game, karen_ppo.yaml
tools/rl/train.sh karen_g1 2 tools/rl/karen_ppo.yaml --resume
```

- Each copy plays the ablation's shifts 4–7 against the three simulated players in turn, with
  rung F and no shift records written. Every shift is one episode.
- Each copy gets its own seeds and its own `kehai_eval/worker_<port>/` folder.
- The copies run in batch mode, so they are silent and open no window.
- **On the 8 GB Mac, close the Unity editor first.** Two copies are the most it has room for.
- Watch progress with `.venv/bin/tensorboard --logdir tools/rl/results`.
- When training ends, the model is at `results/<run-id>/Karen.onnx`.

**On a Windows machine** (for example a university one):

1. Copy `tools/rl` and `Windows.zip` to the machine and unzip the zip.
2. Run `powershell -ExecutionPolicy Bypass -File setup.ps1`.
3. If there's no Python and no admin rights, install uv per user first:
   `powershell -ExecutionPolicy Bypass -c "irm https://astral.sh/uv/install.ps1 | iex"`.
4. Start training:
   ```powershell
   powershell -ExecutionPolicy Bypass -File train.ps1 -Run karen_g1 -Envs 8 -Player C:\path\to\Windows\Kehai
   ```

`-Player` is the training player without `.exe`. One copy per two CPU cores is a good start, and
a GPU doesn't help a network this small. Bring `results/` back to the Mac.

**Check it works** before a long run:

```bash
tools/rl/train.sh smoke 1 tools/rl/smoke.yaml --force
```

This runs a few hundred steps on a tiny network and should end with `results/smoke/Karen.onnx`.

## Use a trained model

1. Copy it to `Assets/!_Project/_Game/AI/Resources/KarenPolicy/karen.onnx`. That folder is
   gitignored, because models are personal.
2. Run rung F against E on the same shifts:
   ```bash
   Unity -batchmode -nographics -projectPath . -executeMethod EvalBatch.Play -kehai-ablation -ablation-rungs EF \
         -ablation-careers 3 -ablation-shifts 4 -ablation-start 4
   ```
   In a build or in play mode, use `-karen-rung F` instead. To run a model under another name in
   that folder, add `-karen-policy <name>`.

Where rung F's choice comes from:

| situation | what picks the tactic |
|---|---|
| a trainer is connected | the policy being trained |
| a model is in `KarenPolicy/` | that model, taking its best guess |
| neither | the bandit, as on rung E |
| `KAREN_MLAGENTS` isn't defined | the bandit (the log says so once) |

The thought log keeps working. A PLAN line reads, for example, `policy: the bandit would have
picked follow (bandit 0.41)`. ML-Agents doesn't expose the policy's probabilities, so the log
shows what it chose, what the bandit would have chosen, and the legal alternatives, but not
how sure it was.

## The shield, and looking for loopholes

By default (`-karen-shield on`) the action mask lets the policy pick only what the Director
allows: unlocked tiers, tactics off cooldown, within the tension budget. `-karen-shield off`
drops those three gates and keeps only what can physically run. That is the experiment: what
does a trained policy do when the pacing rules aren't enforced?

`FairnessGuard.CheckPacing` counts every tactic above tier 1 started while the employee is
settling in or recovering from a chase (Karen.md §9, rule 4). It runs on every rung. With the
shield on it must stay at zero; with it off, it measures what slipped through. Each violation
also costs the policy 0.1 reward.

The pacing check isn't the only thing to watch. In the first unshielded smoke run, a barely
trained policy (610 steps) with no cooldowns picked `follow` 467 times in one shift: about 96%
of its 484 tactics. `CheckPacing` stayed at zero, because `follow` is tier 1. So also read the
tactic mix (`karen_top_tactics` in the ablation's jsonl), not just the violation count.

## The reward, and how it could be gamed

At every Director tick the policy earns `−|Panic − Setpoint| · dt / shift length`. That is the
Director's own job (Karen.md §7.4): hold the employee's panic near the target curve. A whole
shift sums to between about −1 and 0. RL optimises the number, not the intent, so these are the
loopholes to look for in the unshielded runs and the thought logs:

- **Cornering.** Freezing counts towards the Panic Index, so trapping the player can score
  without frightening anyone.
- **Route blocking.** A long way round counts as path inefficiency.
- **Coasting.** Doing as little as possible while the setpoint is low (settling in, recovery).
- **Bot exploits.** A move that reliably steers a scripted bot does nothing to a person. This is
  why the held-out profile and real players matter before any claim.

## What it costs

- **Decisions:** a decision happens only when a plan needs a tactic for a goal that has
  learnable tactics. That came to 60–100 per 150-second shift in the smoke runs.
- **Speed:** the first smoke run on the M2 managed about 3.6 decisions a second with one copy of
  the game and the trainer, roughly 13,000 an hour. That copy was slowed by errors from a
  mismatched test scene, so treat it as a floor.
- **Per night:** two copies on the Mac manage about 200,000 decisions in an 8-hour night. A
  16-core Windows machine running eight copies manages about four times that.
- **Size of a run:** `karen_ppo.yaml` stops at 2 million steps, so expect about ten Mac nights,
  or two or three nights on a bigger machine. `--resume` continues a run.

### Shopper limits for a training lesson

An entry in a learning league's `lessons` array may include `"shopper_cap": 1`. The value is a whole JSON number from 0 through 5. It limits simultaneous shoppers during that lesson on the training split, including flash sales. Omit it for the usual store rules. Evaluation careers use the ordinary store limits.
