# Public and private project files

**Just want everyone's latest work, or to send yours?** Use the buttons in
[`tools/team`](../team/README.md). This page is what's underneath.

The public Kehai repository holds the code and docs. The private project repository,
[`goraxyy/kehai-project`](https://github.com/goraxyy/kehai-project) (made 16 December 2026),
holds the scenes, art, prefabs, `Packages/` and `ProjectSettings/`.

## The private repo: `kgit`

Both repositories use the same project folder. The public one is `.git` as always; the private
one is `.git-assets`, and `tools/assets/kgit` runs git with it.

- **What it holds:** every file the public repo ignores under `Assets/`, `Packages/` and
  `ProjectSettings/`, except generated ones (`Assets/KehaiGeneratedTraining/`) and `.DS_Store`.
  So a file is never in both, and a new art file is private as soon as it's saved.
- **Big files** (images, models, audio, fonts, navigation and light bakes) go to Git LFS. Scenes
  and prefabs stay text, merged with Unity's merge tool. The rules are in `Assets/.gitattributes`,
  which only the private repo keeps.
- **Never rewrites the folder:** kgit refuses `checkout`, `reset`, `clean`, `stash`, `switch`,
  `restore` and plain `rm`, because they'd touch the public repo's files too. `pull` is
  fast-forward only unless you ask for `--rebase`.
- **A pull never replaces a new file you haven't sent.** It stops and names the file. Git alone
  overwrites ignored files silently, and here every private file is an ignored one.
- **The public `.gitignore` decides what is private,** the same on every computer (until 0.5.3 the
  list was only on the owner's Mac).

**Day to day** (from anywhere in the project):

```sh
tools/assets/kgit sync                 # stage every new, changed and deleted private file
tools/assets/kgit commit -m "Staff room: new lights"
tools/assets/kgit push
tools/assets/kgit check                # no file in both repos
```

**Locks, when more than one person edits scenes:** `tools/assets/kgit lfs lock <scene>` before
editing, `tools/assets/kgit lfs unlock <scene>` after, `tools/assets/kgit lfs locks` to see who
holds what. It works on scenes too, though they aren't stored as big files (tried 27 December 2026). On this Mac scenes stay writable without a lock (`lfs.setlockablereadonly` is off).

**A new computer** (the PC, a teammate): clone the public repo, then fill it with the private files:

```sh
git clone https://github.com/goraxyy/Kehai.git Kehai && cd Kehai
tools/assets/kgit clone https://github.com/goraxyy/kehai-project.git
```

`kgit clone` refuses if any private file is already in the folder, so it never overwrites work.
`kgit init --remote <url>` sets up `.git-assets` in a folder that already has the files (how this
Mac was set up).

## The public repo's guards

`tools/git/install-hooks.sh` makes every public commit run `tools/git/guard.py`, which refuses
art, Unity data, `Packages/`, `ProjectSettings/` and keys (on since 16 December on this Mac;
undo with `git config --unset core.hooksPath`). The older check below does the same from the
index:

```sh
python3 tools/assets/check_public_index.py
```

To run it before every public commit, check `git config --get core.hooksPath`. If the repository
already uses a hook directory, add the script call to its existing pre-commit hook. Otherwise:

```sh
git config --local core.hooksPath .githooks
```

For example, a staged `Assets/Store/Fridge.png` stops the commit. Unstage it in the public
repository and add it to the private one. A staged `Assets/Store/Fridge.cs` and its `.meta` can
go in the public repository.

## Transfer game data before the PC link is ready

Use Python 3.9+ and GitHub CLI signed in to the same private repository on both machines.
On the Mac, name the data files or folders to include. Use a fresh release tag each time.

```sh
python3 -m tools.assets.data_transfer upload --repo YOUR-OWNER/YOUR-PRIVATE-REPO \
  --tag game-data-20261122 --include "ledger=/path/to/karen_ledger.json" \
  --include "records=/path/to/shift_records"
```

On Windows, use the same release tag and a new output folder.

```powershell
python -m tools.assets.data_transfer download --repo YOUR-OWNER/YOUR-PRIVATE-REPO --tag game-data-20261122 --destination C:\KehaiData\game-data-20261122
```

The upload packs each source under its label. The download verifies each file against the
archive manifest, then places the complete set in the new folder for use on the PC.
