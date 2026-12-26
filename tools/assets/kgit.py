#!/usr/bin/env python3
"""kgit: git for the private project repo, `kehai-project` (0.5.2, C7.1; Q17 option A).

The project folder holds two repositories over the same files:
  .git          the public code repo (code and docs), as always;
  .git-assets   the private `kehai-project` repo: scenes, art, prefabs, Packages/, ProjectSettings/.

A file belongs to the private repo exactly when the public repo ignores it, under Assets/,
Packages/ or ProjectSettings/. So no file can be in both, and a new art file is private the
moment it lands. kgit runs git with the private repo and refuses anything that rewrites the
folder (checkout, reset, clean, stash...): those would also touch the public repo's files.

    tools/assets/kgit init [--remote URL]   make .git-assets in a folder that has the files
    tools/assets/kgit clone URL             or fill a fresh checkout of the public repo with them
    tools/assets/kgit sync [--dry-run]      stage every private file: new, changed and deleted
    tools/assets/kgit check                 no file in both repos (exit 1 and a list if any)
    tools/assets/kgit status | commit | push | pull | log | diff | lfs lock <path> | ...

`pull` refuses when it would replace a file you made and haven't sent. Git alone doesn't: every
private file is one the public .gitignore ignores, and git overwrites ignored files silently.
For the everyday buttons (Get latest, Send mine, Reserve), see tools/team/README.md.

KGIT_ROOT overrides the project folder (the tests use it). By default it is the main checkout,
also when kgit runs from a worktree.
"""
from __future__ import annotations

import os
import shutil
import subprocess
import sys
from pathlib import Path

AREAS = ('Assets', 'Packages', 'ProjectSettings')
# Private by the public repo's rules, but not worth keeping: generated or junk.
SKIP_PREFIXES = ('Assets/KehaiGeneratedTraining/', 'Assets/KehaiGeneratedTraining.meta')
SKIP_NAMES = ('.DS_Store',)
SKIP_SUFFIXES = ('.blend1',)
# git commands kgit passes through. Anything else is refused: the work tree is shared.
ALLOWED = {
    'status', 'add', 'commit', 'push', 'fetch', 'pull', 'log', 'diff', 'show', 'branch', 'tag',
    'remote', 'ls-files', 'ls-remote', 'lfs', 'rev-parse', 'config', 'blame', 'shortlog', 'describe',
    'gc', 'count-objects', 'fsck', 'rm',
}
REFUSED_WHY = 'it would rewrite files in the shared project folder, where the public repo lives too'
ATTRIBUTES = """\
# kehai-project (the private repo) only: the public repo ignores this file.
# Big binary files go to Git LFS. Scenes and prefabs stay text, merged with Unity's merge tool.
# Scenes are lockable: `tools/assets/kgit lfs lock <scene>` before editing, unlock after.
*.png filter=lfs diff=lfs merge=lfs -text
*.jpg filter=lfs diff=lfs merge=lfs -text
*.jpeg filter=lfs diff=lfs merge=lfs -text
*.tga filter=lfs diff=lfs merge=lfs -text
*.psd filter=lfs diff=lfs merge=lfs -text
*.tif filter=lfs diff=lfs merge=lfs -text
*.tiff filter=lfs diff=lfs merge=lfs -text
*.exr filter=lfs diff=lfs merge=lfs -text
*.hdr filter=lfs diff=lfs merge=lfs -text
*.bmp filter=lfs diff=lfs merge=lfs -text
*.gif filter=lfs diff=lfs merge=lfs -text
*.fbx filter=lfs diff=lfs merge=lfs -text
*.obj filter=lfs diff=lfs merge=lfs -text
*.dae filter=lfs diff=lfs merge=lfs -text
*.blend filter=lfs diff=lfs merge=lfs -text
*.glb filter=lfs diff=lfs merge=lfs -text
*.wav filter=lfs diff=lfs merge=lfs -text
*.mp3 filter=lfs diff=lfs merge=lfs -text
*.ogg filter=lfs diff=lfs merge=lfs -text
*.aif filter=lfs diff=lfs merge=lfs -text
*.aiff filter=lfs diff=lfs merge=lfs -text
*.flac filter=lfs diff=lfs merge=lfs -text
*.mp4 filter=lfs diff=lfs merge=lfs -text
*.mov filter=lfs diff=lfs merge=lfs -text
*.ttf filter=lfs diff=lfs merge=lfs -text
*.otf filter=lfs diff=lfs merge=lfs -text
*.onnx filter=lfs diff=lfs merge=lfs -text
*.bytes filter=lfs diff=lfs merge=lfs -text
# Unity data saved as binary even with text serialization: navigation and light bakes.
**/*NavMesh*.asset filter=lfs diff=lfs merge=lfs -text
**/StoreNavigation*.asset filter=lfs diff=lfs merge=lfs -text
**/LightingData.asset filter=lfs diff=lfs merge=lfs -text
_Recovery/** filter=lfs diff=lfs merge=lfs -text
*.unity merge=unityyamlmerge eol=lf lockable
*.prefab merge=unityyamlmerge eol=lf
"""


def root() -> Path:
    env = os.environ.get('KGIT_ROOT')
    if env:
        return Path(env).resolve()
    common = subprocess.run(['git', 'rev-parse', '--path-format=absolute', '--git-common-dir'],
                            capture_output=True, text=True, check=True).stdout.strip()
    return Path(common).parent


def private_dir(r: Path) -> Path:
    return r / '.git-assets'


def pub(r: Path, *args: str) -> bytes:
    """git with the public repo. Inside a hook git sets GIT_DIR and friends to the private
    repo, so they're dropped here."""
    env = {k: v for k, v in os.environ.items() if not k.startswith('GIT_')}
    return subprocess.run(['git', '-C', str(r), *args], capture_output=True, check=True, env=env).stdout


def priv(r: Path, *args: str, check: bool = True, capture: bool = True, stdin: bytes | None = None):
    """git with the private repo."""
    cmd = ['git', f'--git-dir={private_dir(r)}', f'--work-tree={r}', *args]
    return subprocess.run(cmd, cwd=r, capture_output=capture, check=check, input=stdin)


def split(data: bytes) -> list[str]:
    return [os.fsdecode(p) for p in data.split(b'\0') if p]


def skipped(path: str) -> bool:
    name = path.rsplit('/', 1)[-1]
    return path.startswith(SKIP_PREFIXES) or name in SKIP_NAMES or path.endswith(SKIP_SUFFIXES)


def private_set(r: Path) -> set[str]:
    """Every file the private repo should hold: what the public repo ignores, in the three areas."""
    out = pub(r, 'ls-files', '-z', '--others', '--ignored', '--exclude-standard', '--', *AREAS)
    return {p for p in split(out) if not skipped(p)}


def public_set(r: Path) -> set[str]:
    return set(split(pub(r, 'ls-files', '-z')))


def tracked_private(r: Path) -> set[str]:
    return set(split(priv(r, 'ls-files', '-z').stdout))


def merge_tool(r: Path) -> str | None:
    version = ''
    pv = r / 'ProjectSettings' / 'ProjectVersion.txt'
    if pv.exists():
        for line in pv.read_text().splitlines():
            if line.startswith('m_EditorVersion:'):
                version = line.split(':', 1)[1].strip()
    for base in (f'/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents',
                 rf'C:\Program Files\Unity\Hub\Editor\{version}\Editor\Data\Tools'):
        for rel in ('Helpers/UnityYAMLMerge', 'Resources/UnityYAMLMerge', 'UnityYAMLMerge.exe'):
            p = Path(base) / rel
            if p.exists():
                return str(p)
    return None


HOOK = """#!/bin/sh
# kehai-project: refuse a commit that holds a file the public repo tracks or doesn't ignore.
k="{main}"
[ -f "$k" ] || k="{this}"
for py in "{py}" python3 python; do
  command -v "$py" >/dev/null 2>&1 && exec "$py" -I "$k" _check-staged
done
echo "kgit: Python wasn't found, so this commit can't be checked" >&2
exit 1
"""


def cmd_init(r: Path, remote: str | None) -> int:
    d = private_dir(r)
    if d.exists():
        print(f'kgit: {d} exists already')
    else:
        subprocess.run(['git', 'init', '-q', '--bare', '-b', 'main', str(d)], check=True)
    cfg = [('core.bare', 'false'), ('core.worktree', str(r)), ('status.showUntrackedFiles', 'no'),
           ('lfs.setlockablereadonly', 'false'), ('pull.ff', 'only'),
           ('merge.unityyamlmerge.name', 'Unity scene merge')]
    tool = merge_tool(r)
    if tool:
        cfg.append(('merge.unityyamlmerge.driver', f'"{tool}" merge -p %O %B %A %A'))
    for k, v in cfg:
        priv(r, 'config', k, v)
    # Git LFS's hooks (they upload big files on push), then ours before every commit.
    env = dict(os.environ, GIT_DIR=str(d), GIT_WORK_TREE=str(r))
    subprocess.run(['git', 'lfs', 'install', '--local', '--force'], cwd=r, env=env, check=True,
                   capture_output=True)
    hook = d / 'hooks' / 'pre-commit'
    hook.write_text(HOOK.format(main=(r / 'tools' / 'assets' / 'kgit.py').as_posix(),
                                this=Path(__file__).resolve().as_posix(),
                                py=Path(sys.executable).as_posix()))
    hook.chmod(0o755)
    attrs = r / 'Assets' / '.gitattributes'
    if not attrs.exists():
        attrs.write_text(ATTRIBUTES)
    if remote:
        have = priv(r, 'remote').stdout.decode().split()
        priv(r, 'remote', 'set-url' if 'origin' in have else 'add', 'origin', remote)
    print(f'kgit: private repo ready at {d}' + ('' if tool else ' (Unity merge tool not found)'))
    return 0


def cmd_clone(r: Path, url: str) -> int:
    """Fill a fresh checkout of the public repo with the private files (the PC, a teammate).
    Refuses if any private file is already there, so it never overwrites work."""
    d = private_dir(r)
    if d.exists():
        print(f'kgit: {d} exists already; use kgit pull', file=sys.stderr)
        return 2
    subprocess.run(['git', 'clone', '-q', '--bare', url, str(d)], check=True)
    try:
        files = split(subprocess.run(['git', f'--git-dir={d}', 'ls-tree', '-r', '-z', '--name-only', 'HEAD'],
                                     capture_output=True, check=True).stdout)
        there = [p for p in files if (r / p).exists()]
        if there:
            print(f'kgit: {len(there)} private file(s) already in {r}, e.g. {there[0]}; nothing changed',
                  file=sys.stderr)
            raise SystemExit(2)
        priv(r, 'config', 'remote.origin.fetch', '+refs/heads/*:refs/remotes/origin/*')
        cmd_init(r, None)
        priv(r, 'fetch', '-q', 'origin')
        branch = priv(r, 'symbolic-ref', '--short', 'HEAD').stdout.decode().strip()
        # The big files first, so a lost connection stops here, with nothing placed, and can be retried.
        priv(r, 'lfs', 'fetch', 'origin', branch)
        # The one checkout kgit allows: into a folder that holds none of these files yet.
        priv(r, 'reset', '-q', f'origin/{branch}')
        priv(r, 'checkout', '-q', '--', '.')
        priv(r, 'branch', '-q', f'--set-upstream-to=origin/{branch}')
    except BaseException:
        if not any((r / p).exists() for p in files if p != 'Assets/.gitattributes'):
            shutil.rmtree(d, ignore_errors=True)
        raise
    print(f'kgit: {len(files)} private files checked out into {r}')
    return 0


def cmd_sync(r: Path, dry: bool) -> int:
    want = private_set(r)
    have = tracked_private(r)
    new = sorted(want - have)
    gone = sorted(p for p in have if not (r / p).exists())
    if dry:
        print(f'kgit sync (dry run): {len(new)} new, {len(gone)} deleted; changed files show in status')
        for p in new[:50]:
            print(f'  + {p}')
        return 0
    if new:
        # -f: the folder's .gitignore is the public repo's, and it ignores exactly these files.
        priv(r, '--literal-pathspecs', 'add', '-f', '--pathspec-from-file=-', '--pathspec-file-nul',
             stdin=b'\0'.join(os.fsencode(p) for p in new))
    priv(r, 'add', '-u')  # changed and deleted tracked files; it tracks only private ones
    print(f'kgit sync: {len(new)} new, {len(gone)} deleted, changes staged; commit with: kgit commit -m "..."')
    return 0


def incoming(r: Path, upstream: str, kinds: str = 'ACMRT') -> set[str]:
    """The files `upstream` brings or changes since this folder last had it."""
    base = priv(r, 'merge-base', 'HEAD', upstream).stdout.decode().strip()
    return set(split(priv(r, 'diff', '--name-only', '--no-renames', f'--diff-filter={kinds}', '-z',
                          base, upstream).stdout))


def same_as(r: Path, path: str, commit: str) -> bool:
    """Is the file on disk already what `commit` holds? (Hashed as git would, LFS filter on.)"""
    if not (r / path).is_file():
        return False
    there = priv(r, 'rev-parse', '--verify', '--quiet', f'{commit}:{path}', check=False).stdout.strip()
    here = priv(r, 'hash-object', f'--path={path}', '--stdin', stdin=(r / path).read_bytes()).stdout.strip()
    return bool(there) and here == there


def unsent_clashes(r: Path, upstream: str) -> list[str]:
    """New files on disk that were never sent, which taking `upstream` would silently replace."""
    untracked = incoming(r, upstream) - tracked_private(r)
    return sorted(p for p in untracked if (r / p).exists() and not same_as(r, p, upstream))


def problems(r: Path, paths: set[str]) -> list[str]:
    public = public_set(r)
    private = private_set(r)
    out = []
    for p in sorted(paths):
        if p in public:
            out.append(f'{p}: the public repo tracks it')
        elif p not in private and (r / p).exists():
            out.append(f'{p}: the public repo does not ignore it, so it is code or docs, not private')
    return out


def cmd_check(r: Path) -> int:
    found = problems(r, tracked_private(r))
    for line in found:
        print(f'kgit check: {line}')
    print('kgit check: ' + ('no file in both repos' if not found else f'{len(found)} problem(s)'))
    return 1 if found else 0


def cmd_check_staged(r: Path) -> int:
    staged = split(priv(r, 'diff', '--cached', '--name-only', '--diff-filter=ACMR', '-z').stdout)
    found = problems(r, set(staged))
    for line in found:
        print(f'kehai-project refuses {line}', file=sys.stderr)
    return 1 if found else 0


def main(argv: list[str]) -> int:
    if not argv or argv[0] in ('-h', '--help', 'help'):
        print(__doc__)
        return 0
    r = root()
    sub, rest = argv[0], argv[1:]
    if sub == 'init':
        remote = rest[rest.index('--remote') + 1] if '--remote' in rest else None
        return cmd_init(r, remote)
    if sub == 'clone':
        if not rest:
            print('kgit: clone needs the private repo\'s URL', file=sys.stderr)
            return 2
        return cmd_clone(r, rest[0])
    if not private_dir(r).exists():
        print(f'kgit: no private repo at {private_dir(r)}; run: tools/assets/kgit init', file=sys.stderr)
        return 2
    if sub == 'sync':
        return cmd_sync(r, '--dry-run' in rest)
    if sub == 'check':
        return cmd_check(r)
    if sub == '_check-staged':
        return cmd_check_staged(r)
    if sub not in ALLOWED:
        print(f'kgit: refusing "{sub}": {REFUSED_WHY}', file=sys.stderr)
        return 2
    if sub == 'rm' and '--cached' not in rest:
        print('kgit: only "rm --cached" (stop tracking, keep the file); plain rm deletes files', file=sys.stderr)
        return 2
    if sub == 'pull' and not any(a in rest for a in ('--ff-only', '--rebase', '-r')):
        rest = ['--ff-only', *rest]
    if sub == 'pull':
        where = [a for a in rest if not a.startswith('-')]
        if priv(r, 'fetch', '-q', *where, check=False, capture=False).returncode:
            return 1
        clashes = unsent_clashes(r, 'FETCH_HEAD')
        if clashes:
            print('kgit: nothing pulled. These files are new here and never sent, and the pull would '
                  'replace them:', file=sys.stderr)
            for p in clashes:
                print(f'  {p}', file=sys.stderr)
            print('Rename or move yours, then pull again.', file=sys.stderr)
            return 1
    return priv(r, sub, *rest, check=False, capture=False).returncode


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
