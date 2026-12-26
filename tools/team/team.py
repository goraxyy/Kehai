#!/usr/bin/env python3
"""The team's buttons: Get latest, Send mine, Reserve (0.6 plan, 0.5.3 V3).

For the people who make Kehai without wanting to know git: the sound designer, the 3D artist, the
owner. The files are in two repositories over one folder (tools/assets/kgit.py); these commands
handle both, and stop with a plain sentence before anything could be lost.

    python3 tools/team/team.py join owner|sound|art   once per computer
    python3 tools/team/team.py get                    everyone's approved work, into this folder
    python3 tools/team/team.py reserve <file>         only you may change this file until it's in
    python3 tools/team/team.py release <file>         give it back unchanged
    python3 tools/team/team.py send ["what changed"]  your work, for approval (the owner's goes straight in)

Rules it keeps:
  - Get latest looks at both repositories first and changes nothing unless both can go through.
  - A file you changed or made and haven't sent is never replaced.
  - Send mine shows its list and asks. It sends only files in your own area, never the code.
  - It never stashes, resets or checks anything out.
"""
from __future__ import annotations

import datetime
import json
import os
import re
import subprocess
import sys
import webbrowser
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'assets'))
import kgit  # noqa: E402

PRIVATE_URL = 'https://github.com/goraxyy/kehai-project.git'
MAIN = 'origin/main'
SCENES = 'Assets/!_Project/_Core/Scenes/'
# What each person sends. The owner sends everything. A layer's scene, its .meta and its folder of
# baked data all start with the layer's name (0.5.3 V2 makes the layers).
AREAS = {
    'owner': ('',),
    'sound': ('Assets/!_Project/_Game/Audio/', SCENES + 'Store_Sound'),
    'art': ('Assets/!_Project/_Art/', 'Assets/!_Project/_Game/Items/', 'Assets/!_Project/_Game/Level/',
            'Assets/!_Project/_Game/Characters/', 'Assets/KehaiRoadsideArt/', SCENES + 'Store_Art'),
}


class Stop(Exception):
    """Something the person has to know or do. Nothing was changed."""


def say(text: str = '') -> None:
    print(text, flush=True)


def ask(question: str) -> str:
    try:
        return input(question + ' ').strip()
    except EOFError:
        return ''


def listing(paths, limit: int = 12) -> str:
    paths = sorted(paths)
    lines = [f'  - {p}' for p in paths[:limit]]
    if len(paths) > limit:
        lines.append(f'  - and {len(paths) - limit} more')
    return '\n'.join(lines)


def count(n: int, thing: str) -> str:
    return f'{n} {thing}' + ('' if n == 1 else 's')


# ---- who is at this computer

def me_file(r: Path) -> Path:
    return kgit.private_dir(r) / 'kehai-team.json'  # beside git's own files, so it's never sent


def load_me(r: Path) -> dict:
    if not me_file(r).exists():
        raise Stop('This computer isn\'t set up yet. Run once:\n'
                   '  python3 tools/team/team.py join sound     (or: art, owner)')
    return json.loads(me_file(r).read_text())


def save_me(r: Path, me: dict) -> None:
    me_file(r).write_text(json.dumps(me, indent=1))


def in_area(role: str, path: str) -> bool:
    folder_meta = path[:-len('.meta')] + '/' if path.endswith('.meta') else path
    return path.startswith(AREAS[role]) or folder_meta.startswith(AREAS[role])


# ---- git, in words

def text(result) -> str:
    return result.stdout.decode(errors='replace').strip()


def pub(r: Path, *args: str):
    return subprocess.run(['git', '-C', str(r), *args], capture_output=True)


def online(result, what: str) -> None:
    if result.returncode:
        raise Stop(f'Couldn\'t reach GitHub to {what}. Check the internet and your GitHub sign-in, then '
                   f'try again. Nothing was changed.\n  (git said: {result.stderr.decode(errors="replace").strip()[-300:]})')


def unity_is_open(r: Path) -> bool:
    lock = r / 'Temp' / 'UnityLockfile'
    if not lock.exists():
        return False
    if os.name == 'nt':  # Unity keeps the file open, and Windows then refuses to write to it
        try:
            with open(lock, 'r+b'):
                return False
        except OSError:
            return True
    # On a Mac the file outlives a crash, so look for the program itself.
    running = subprocess.run(['pgrep', '-fl', 'Unity.app/Contents/MacOS/Unity'], capture_output=True)
    return any(may_have_open(line, r) for line in running.stdout.decode(errors='replace').splitlines())


def may_have_open(command: str, r: Path) -> bool:
    """Could this running Unity have the project open? Yes, unless it names another one."""
    command = command.lower()
    return '-projectpath' not in command or str(r).lower() in command


def changed(r: Path) -> dict[str, str]:
    """Every private file that differs from the last version this folder got or sent:
    path -> 'new', 'changed' or 'deleted'."""
    out = {}
    parts = kgit.split(kgit.priv(r, 'diff', '--name-status', '--no-renames', '-z', 'HEAD').stdout)
    for kind, path in zip(parts[::2], parts[1::2]):
        out[path] = {'A': 'new', 'D': 'deleted'}.get(kind[0], 'changed')
    for path in kgit.private_set(r) - kgit.tracked_private(r):
        out[path] = 'new'
    return out


def counts(r: Path) -> tuple[int, int]:
    """How many commits this folder has that GitHub's main doesn't, and the other way round."""
    ahead, behind = text(kgit.priv(r, 'rev-list', '--left-right', '--count', f'HEAD...{MAIN}')).split()
    return int(ahead), int(behind)


def blob(r: Path, commit: str, path: str) -> str:
    return text(kgit.priv(r, 'rev-parse', '--verify', '--quiet', f'{commit}:{path}', check=False))


def not_in_yet(r: Path) -> set[str]:
    """Files this folder has sent (or tried to) whose version isn't on main. Compared by content, so
    it doesn't matter how the owner approved the request."""
    base = text(kgit.priv(r, 'merge-base', 'HEAD', MAIN))
    sent = kgit.split(kgit.priv(r, 'diff', '--name-only', '--no-renames', '-z', base, 'HEAD').stdout)
    return {p for p in sent if blob(r, 'HEAD', p) != blob(r, MAIN, p)}


def locks(r: Path) -> tuple[dict[str, str], dict[str, str]]:
    """Reserved files: mine and the others', path -> who."""
    result = kgit.priv(r, 'lfs', 'locks', '--verify', '--json', check=False)
    online(result, 'see who has reserved what')
    found = json.loads(result.stdout or b'{}')
    return tuple({x['path']: (x.get('owner') or {}).get('name', 'someone') for x in found.get(side) or []}
                 for side in ('ours', 'theirs'))


def give_back(r: Path, path: str) -> bool:
    # --force: git-lfs won't unlock a file that differs from the last commit; ours are only given
    # back once they're in, or when the person asks.
    return kgit.priv(r, 'lfs', 'unlock', '--force', path, check=False).returncode == 0


# ---- get

def check_art(r: Path) -> int:
    """Can the private files be brought up to date without touching unsent work? Returns how many
    commits are waiting."""
    online(kgit.priv(r, 'fetch', '-q', 'origin', check=False), 'look for new files')
    _, behind = counts(r)
    if not behind:
        return 0
    coming = kgit.incoming(r, MAIN, 'ACDMRT')
    clash = {p for p in changed(r) if p in coming and not kgit.same_as(r, p, MAIN)}
    head = not_in_yet(r) & coming
    if clash | head:
        raise Stop('Someone else\'s version of these files is in, and you changed them too:\n'
                   + listing(clash | head)
                   + '\nNothing was changed and your work is safe. Copy your versions somewhere outside the '
                     'project and ask the owner which one to keep.')
    return behind


def check_code(r: Path) -> int:
    online(pub(r, 'fetch', '-q', 'origin'), 'look for new code')
    branch = text(pub(r, 'rev-parse', '--abbrev-ref', 'HEAD'))
    if branch != 'main':
        raise Stop(f'The code here is on "{branch}", not on main. Ask the owner. Nothing was changed.')
    ahead, behind = map(int, text(pub(r, 'rev-list', '--left-right', '--count', f'HEAD...{MAIN}')).split())
    if not behind:
        return 0
    if ahead:
        raise Stop('The code here has commits GitHub doesn\'t. Ask the owner. Nothing was changed.')
    edited = set(kgit.split(pub(r, 'diff', '--name-only', '--no-renames', '-z', 'HEAD').stdout))
    coming = set(kgit.split(pub(r, 'diff', '--name-only', '--no-renames', '-z', 'HEAD', MAIN).stdout))
    # A file here that the code repo doesn't know yet, private ones included: git would replace an
    # ignored one without a word.
    edited |= {p for p in coming - kgit.public_set(r) if (r / p).exists()}
    if edited & coming:
        raise Stop('These code files changed here and online:\n' + listing(edited & coming)
                   + '\nNothing was changed. Ask the owner.')
    return behind


def news(r: Path, before: str) -> list[str]:
    log = kgit.priv(r, 'log', '--no-merges', '--format=%an: %s', f'{before}..{MAIN}')
    return text(log).splitlines()


def unity_version(r: Path) -> str:
    f = r / 'ProjectSettings' / 'ProjectVersion.txt'
    found = re.search(r'^m_EditorVersion:\s*(\S+)', f.read_text(), re.M) if f.exists() else None
    return found.group(1) if found else ''


def take_art(r: Path) -> None:
    """Bring in what check_art allowed. Fetching the big files first makes it quick, and a lost
    connection then stops it before a single file has changed."""
    online(kgit.priv(r, 'lfs', 'fetch', 'origin', MAIN, check=False), 'download the big files')
    kind = '--no-edit' if counts(r)[0] else '--ff-only'
    result = kgit.priv(r, '-c', 'merge.renames=false', 'merge', '-q', kind, MAIN, check=False)
    if result.returncode:
        raise Stop('The new files couldn\'t be put in place. Your own files are untouched; show this to the owner:\n  '
                   + (result.stderr or result.stdout).decode(errors='replace').strip()[-600:])


def get(r: Path) -> None:
    me = load_me(r)
    if unity_is_open(r):
        raise Stop('Unity has this project open. Save your scene, close Unity, then get the latest.')
    code, art = check_code(r), check_art(r)
    was, unity = text(kgit.priv(r, 'rev-parse', 'HEAD')), unity_version(r)
    if art:
        take_art(r)
    if code:
        result = pub(r, 'merge', '-q', '--ff-only', MAIN)
        if result.returncode:
            raise Stop('The art is up to date but the code isn\'t. Show this to the owner:\n  '
                       + result.stderr.decode(errors='replace').strip()[-600:])
    if not (code or art):
        say('You already have the latest.')
    else:
        say(f'You have the latest now: {count(art, "art or sound change")} and {count(code, "code change")}.')
        for line in news(r, was)[:10] if art else []:
            say(f'  - {line}')
    if unity_version(r) != unity:
        say(f'\nThe project moved to Unity {unity_version(r)}. Install that exact version in Unity Hub first.')
    settle(r, me)


def approved(r: Path, me: dict) -> bool:
    """Is the last send in? Then it's closed, and its reserved files are free again, except one
    that has been changed since."""
    if not me.get('branch') or not_in_yet(r):
        return False
    if me.get('reserved'):
        try:
            ours = locks(r)[0]  # a forced unlock would take away someone else's
        except Stop:
            return False  # next time
        for path in set(me['reserved']) & set(ours) - set(changed(r)):
            give_back(r, path)
    me.update(branch=None, reserved=[])
    save_me(r, me)
    return True


def settle(r: Path, me: dict) -> None:
    """After a get: if your last send was approved, give its files back; say what's still open."""
    if approved(r, me):
        say('\nYour last send was approved and is in.')
    elif me.get('branch') and not_in_yet(r):
        say('\nYour last send is still waiting for the owner\'s yes.')
    try:
        ours, theirs = locks(r)
    except Stop:
        return
    if theirs:
        say('\nReserved by others, so leave these alone:')
        say('\n'.join(f'  - {p} ({who})' for p, who in sorted(theirs.items())))
    if ours:
        say('\nReserved by you:\n' + listing(ours))


# ---- reserve

def inside(r: Path, given: str) -> str:
    """A path as typed, or dragged into the window (quoted, or with escaped spaces)."""
    given = given.strip().strip('"\'')
    p = Path(given)
    if os.name != 'nt' and not (r / p).exists():
        p = Path(re.sub(r'\\(.)', r'\1', given))
    p = p if p.is_absolute() else r / p
    try:
        path = p.resolve().relative_to(r.resolve()).as_posix()
    except ValueError:
        raise Stop(f'That file isn\'t in the project: {given}')
    if path not in kgit.tracked_private(r):
        raise Stop(f'{path} isn\'t a shared art, sound or scene file. A file only you have needs no reserving.')
    return path


def reserve(r: Path, given: str) -> None:
    me = load_me(r)
    path = inside(r, given)
    if not in_area(me['role'], path):
        raise Stop(f'{path} isn\'t in your area. Ask the owner if you need to change it.')
    online(kgit.priv(r, 'fetch', '-q', 'origin', check=False), 'check the file')
    if counts(r)[1] and path in kgit.incoming(r, MAIN, 'ACDMRT'):
        raise Stop(f'There\'s a newer version of {path}. Get the latest first, then reserve it.')
    ours, theirs = locks(r)
    if path in theirs:
        raise Stop(f'{theirs[path]} has reserved {path}. Ask them when they\'ll be done.')
    if path in ours:
        say(f'You already have {path}.')
        return
    result = kgit.priv(r, 'lfs', 'lock', path, check=False)
    if result.returncode:
        raise Stop(f'{path} couldn\'t be reserved:\n  '
                   + (result.stderr or result.stdout).decode(errors='replace').strip()[-300:])
    say(f'{path} is yours. Nobody else can change it until your work is in.')


def release(r: Path, given: str) -> None:
    load_me(r)
    path = inside(r, given)
    if path in changed(r):
        raise Stop(f'You changed {path}. Send it first, or it would be open to others while yours differs.')
    if path not in locks(r)[0]:
        raise Stop(f'You haven\'t reserved {path}.')
    if not give_back(r, path):
        raise Stop(f'{path} couldn\'t be given back. Check the internet and try again.')
    say(f'{path} is free again.')


# ---- send

def lockable(r: Path, paths) -> set[str]:
    if not paths:
        return set()
    out = kgit.priv(r, 'check-attr', '-z', '--stdin', 'lockable',
                    stdin=b'\0'.join(os.fsencode(p) for p in sorted(paths))).stdout
    parts = kgit.split(out)
    return {path for path, value in zip(parts[::3], parts[2::3]) if value == 'set'}


def check_send(r: Path, me: dict, mine: dict[str, str]) -> None:
    known = kgit.tracked_private(r) | set(mine)
    bare = [p for p, kind in mine.items() if kind == 'new' and p.startswith('Assets/')
            and not p.endswith('.meta') and '/.' not in p and p + '.meta' not in known
            and p + '.meta' not in kgit.public_set(r)]
    if bare:
        raise Stop('Unity hasn\'t seen these new files yet:\n' + listing(bare)
                   + '\nOpen the project in Unity once, wait until it finishes importing, then send.')
    ours, theirs = locks(r)
    taken = {p: theirs[p] for p in mine if p in theirs}
    if taken:
        raise Stop('Someone else has reserved files you changed:\n'
                   + '\n'.join(f'  - {p} ({who})' for p, who in sorted(taken.items()))
                   + '\nNothing was sent and your work is safe. Talk to them first.')
    old = {p for p, kind in mine.items() if kind != 'new'}
    loose = lockable(r, old) - set(ours)
    if loose:
        raise Stop('You changed a scene without reserving it, so someone else may be changing it too:\n'
                   + listing(loose) + '\nReserve it now, then send again. Nothing was sent.')


def slug(message: str) -> str:
    return re.sub(r'[^a-z0-9]+', '-', message.lower()).strip('-')[:40].strip('-') or 'work'


def send(r: Path, message: str | None, answer=ask) -> None:
    me = load_me(r)
    everything = changed(r)
    mine = {p: k for p, k in everything.items() if in_area(me['role'], p)}
    others = len(everything) - len(mine)
    if unity_is_open(r):
        say('Unity is open: only what you\'ve saved gets sent.\n')
    check_art(r)  # stops here if someone else's version of one of these files is already in
    approved(r, me)
    behind = counts(r)[1]
    waiting = text(kgit.priv(r, 'rev-parse', '--verify', '--quiet', f'origin/{me["branch"]}', check=False)) \
        if me.get('branch') else ''
    unsent = not_in_yet(r) and text(kgit.priv(r, 'rev-parse', 'HEAD')) != waiting
    if not mine and not unsent:
        say('Nothing of yours has changed since your last send.')
        if others:
            say(f'({count(others, "changed file")} outside your area stay{"s" if others == 1 else ""} on this computer.)')
        return
    check_send(r, me, mine)
    if mine:
        for kind in ('new', 'changed', 'deleted'):
            some = [p for p, k in mine.items() if k == kind]
            if some:
                say(f'{kind.capitalize()} ({len(some)}):\n{listing(some)}')
        if others:
            say(f'\nNot sent, because they\'re outside your area: {count(others, "file")}.')
        gone = [p for p, k in mine.items() if k == 'deleted']
        if gone and answer(f'\n{count(len(gone), "file")} will be DELETED for everyone. Type delete to agree:').lower() != 'delete':
            raise Stop('Nothing was sent. If you didn\'t mean to delete them, ask the owner to bring them back.')
        if not message:
            message = answer('\nIn a few words, what did you change?')
        if not message:
            raise Stop('Nothing was sent: it needs a few words, so the others know what changed.')
        if answer(f'\nSend {"these " + str(len(mine)) + " files" if len(mine) > 1 else "this file"}? (y/n)').lower() not in ('y', 'yes'):
            raise Stop('Nothing was sent.')
        commit(r, mine, message)
    if behind:
        take_art(r)
    push(r, me, message or text(kgit.priv(r, 'log', '-1', '--no-merges', '--format=%s')), set(mine))


def commit(r: Path, mine: dict[str, str], message: str) -> None:
    def names(paths) -> bytes:
        return b'\0'.join(os.fsencode(p) for p in sorted(paths))
    new = [p for p, kind in mine.items() if kind == 'new']
    from_list = ('--pathspec-from-file=-', '--pathspec-file-nul')
    if new:  # -f: the public repo's rules ignore exactly the private files
        kgit.priv(r, '--literal-pathspecs', 'add', '-f', *from_list, stdin=names(new))
    # Only these files, whatever else is staged or changed.
    result = kgit.priv(r, '--literal-pathspecs', 'commit', '-q', '--only', '-m', message, *from_list,
                       check=False, stdin=names(mine))
    if result.returncode:
        raise Stop('Nothing was sent:\n  ' + (result.stderr or result.stdout).decode(errors='replace').strip()[-600:])


def push(r: Path, me: dict, message: str, paths: set[str]) -> None:
    straight = me['role'] == 'owner'
    branch = 'main' if straight else me.get('branch') or \
        f'{me["role"]}/{datetime.date.today():%Y-%m-%d}-{slug(message)}'
    result = kgit.priv(r, 'push', '-q', 'origin', f'HEAD:refs/heads/{branch}', check=False)
    if result.returncode:
        raise Stop('Your work is saved on this computer but hasn\'t reached GitHub. Check the internet and press '
                   'Send mine again.\n  (git said: ' + result.stderr.decode(errors='replace').strip()[-300:] + ')')
    ours = set(locks(r)[0])
    if straight:
        for path in ours & paths:
            give_back(r, path)
        say('\nSent. Everyone gets it the next time they press Get latest.')
        return
    me['branch'] = branch
    me['reserved'] = sorted(set(me.get('reserved', [])) | (ours & paths))
    save_me(r, me)
    url = text(kgit.priv(r, 'remote', 'get-url', 'origin', check=False))
    say('\nSent for the owner\'s yes. You can keep working; what you send next joins the same request.')
    if url.startswith('https://github.com/'):
        page = f'{url[:-4] if url.endswith(".git") else url}/compare/main...{branch}?expand=1'
        say(f'Press "Create pull request" on this page if it isn\'t there yet:\n  {page}')
        if sys.stdin.isatty():
            webbrowser.open(page)


# ---- join

def join(r: Path, role: str, url: str = PRIVATE_URL) -> None:
    if role not in AREAS:
        raise Stop('Say who works on this computer: join owner, join sound or join art.')
    for program in (('git', '--version'), ('git', 'lfs', 'version')):
        try:
            missing = subprocess.run(program, capture_output=True).returncode
        except FileNotFoundError:
            missing = True
        if missing:
            raise Stop(f'"{" ".join(program[:-1]) if len(program) > 2 else "git"}" isn\'t installed yet. '
                       'See "Once" in tools/team/README.md.')
    if not text(pub(r, 'config', 'user.name')) or not text(pub(r, 'config', 'user.email')):
        raise Stop('Git doesn\'t know your name yet. Run these two, with yours, then join again:\n'
                   '  git config --global user.name "Your Name"\n  git config --global user.email you@example.com')
    # The public repo refuses art on this computer too.
    subprocess.run(['git', '-C', str(r), 'config', 'core.hooksPath', 'tools/git/hooks'], check=True)
    if not kgit.private_dir(r).exists():
        say('Downloading the scenes, art and sounds. This takes a few minutes the first time.')
        if kgit.cmd_clone(r, url):
            raise Stop('The private files couldn\'t be put in this folder; see above.')
    old = json.loads(me_file(r).read_text()) if me_file(r).exists() else {}
    save_me(r, {'branch': None, 'reserved': [], **old, 'role': role})
    say(f'This computer is set up for: {role}.')
    if unity_version(r):
        say(f'Open the project with Unity {unity_version(r)}, exactly that version.')


def main(argv: list[str]) -> int:
    command, rest = (argv[0] if argv else ''), argv[1:]
    if command not in ('join', 'get', 'reserve', 'release', 'send'):
        print(__doc__)
        return 0 if command in ('', '-h', '--help', 'help') else 2
    r = kgit.root()
    try:
        if command == 'join':
            join(r, rest[0] if rest else '')
        elif command == 'get':
            get(r)
        elif command == 'send':
            send(r, ' '.join(rest) or None)
        else:
            given = ' '.join(rest) or ask('Drag the file into this window and press Return:')
            if not given:
                raise Stop('No file given.')
            (reserve if command == 'reserve' else release)(r, given)
    except Stop as stop:
        say(f'\n{stop}')
        return 1
    except subprocess.CalledProcessError as error:
        say('\nSomething went wrong. Show this to the owner:\n  '
            f'{" ".join(map(str, error.cmd))[:300]}\n  {(error.stderr or b"").decode(errors="replace").strip()[-600:]}')
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
