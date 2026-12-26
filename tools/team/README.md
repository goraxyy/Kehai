# Working on Kehai together

Three people, one project. You never type a git command. In the `tools/team` folder, double-click:

| Button | What it does | When |
|---|---|---|
| **Get latest** | Brings everyone's approved work into your folder | Before you start. Close Unity first |
| **Reserve a file** | Marks a file as yours, so nobody else sends a change to it | Before you change a scene, or a file someone else may be in |
| **Send mine** | Shows what you changed, asks, then sends it for the owner's yes | When a piece is done |

Mac: the `.command` files. Windows: the `.bat` files.

**An example.** The 3D artist wants a warmer lamp:

1. **Get latest.**
2. **Reserve a file:** drag `Lamp.mat` into the window. If the owner tries to reserve it now, they're told who has it.
3. Change the lamp in Unity, save, and look at it in the store.
4. **Send mine:** check the list, type "Warmer lamp", answer `y`. A page opens; press "Create pull request".
5. The owner looks and merges it. Everyone's next **Get latest** brings the new lamp, and the artist's gives the file back.

## Who changes what

Send mine only sends files from your own area. Anything else that changed stays on your computer.

| Who | Sends |
|---|---|
| **sound** | `_Game/Audio`, the sound layer |
| **art** | `_Art`, `_Game/Items`, `_Game/Level`, `_Game/Characters`, `KehaiRoadsideArt`, the art layer |
| **owner** | everything private, straight in. Code still goes by pull request |

The sound and art layers don't exist yet (0.5.3's V2). Until they do, only the owner changes the store scene.

## Once per computer

1. Install [git](https://git-scm.com/downloads), [git-lfs](https://git-lfs.com) (it carries the big files)
   and [Python](https://www.python.org/downloads/) 3.9 or newer. On Windows, tick "Add Python to PATH".
2. Accept the owner's invitation to `kehai-project` on GitHub.
3. In a terminal, with your own role at the end (`sound`, `art` or `owner`):

```sh
git clone https://github.com/goraxyy/Kehai.git Kehai
cd Kehai
python3 tools/team/team.py join art
```

On Windows, type `py` instead of `python3`. The first download is about 0.2 GB. At the end it names
the exact Unity version to install in Unity Hub. The owner's own folder already has the files, so
there `join owner` only saves the role.

## When it stops

It always stops before anything is lost, and says why.

| It says | Do this |
|---|---|
| Unity has this project open | Save, close Unity, try again |
| Someone else's version of these files is in, and you changed them too | Copy yours somewhere outside the project, then ask the owner which to keep |
| … has reserved … | Ask them when they'll be done |
| You changed a scene without reserving it | Reserve it, then send again |
| Unity hasn't seen these new files yet | Open the project in Unity once, then send |
| Files will be DELETED for everyone | Type `delete` only if you meant it |
| Couldn't reach GitHub | Check the internet. Your work is still on your computer |

## For whoever works on this tool

- `team.py` is the three buttons; [`tools/assets/kgit.py`](../assets/README.md) runs the private
  repository. Tests: `python3 -m unittest tools.team.test_team` (a few minutes: it runs
  real git).
- `python3 tools/team/team.py release <file>` gives back a reserved file you didn't change.
- Which files are private comes from the public `.gitignore`, the same on every computer.
- Get latest checks both repositories before it changes either. It never stashes, resets or checks out.
- A teammate's work goes to its own branch (`art/2026-12-27-warmer-lamp`), never to `main`. Nothing on
  GitHub enforces that yet: before anyone is invited, protect `main` of `kehai-project` (require a
  pull request; the owner may bypass it).
