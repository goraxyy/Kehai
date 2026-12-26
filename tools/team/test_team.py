"""Tests for the team's buttons (0.6 plan, 0.5.3 V3).

    python3 -m unittest tools.team.test_team

Each test makes GitHub's two repositories and three people's folders (owner, sound, art) in a
temporary folder, with real git and git-lfs. Only the reservations are pretend: a folder can't
serve git-lfs locks, so FakeLocks answers those commands for all three.
"""
import contextlib
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import team  # noqa: E402

kgit = team.kgit
SCENE = 'Assets/!_Project/_Core/Scenes/SampleScene.unity'
ART_SCENE = 'Assets/!_Project/_Core/Scenes/Store_Art.unity'
FRIDGE = 'Assets/!_Project/_Art/Fridge.png'
LAMP = 'Assets/!_Project/_Art/Lamp.png'
HUM = 'Assets/!_Project/_Game/Audio/SFX/Hum.wav'


def git(cwd, *args):
    return subprocess.run(['git', *args], cwd=cwd, capture_output=True, text=True, check=True).stdout.strip()


class FakeLocks:
    def __init__(self, real):
        self.real, self.held = real, {}

    def __call__(self, r, *args, **kw):
        if args[:1] != ('lfs',) or args[1] not in ('locks', 'lock', 'unlock'):
            return self.real(r, *args, **kw)
        who, out, code = Path(r).name, b'', 0
        if args[1] == 'locks':
            sides = {'ours': [], 'theirs': []}
            for path, owner in self.held.items():
                sides['ours' if owner == who else 'theirs'].append({'path': path, 'owner': {'name': owner}})
            out = json.dumps(sides).encode()
        elif args[1] == 'lock':
            code = 1 if args[-1] in self.held else 0
            self.held.setdefault(args[-1], who)
        elif self.held.get(args[-1]) == who or '--force' in args and args[-1] in self.held:
            del self.held[args[-1]]  # forced, git-lfs frees anyone's file
        else:
            code = 1
        return subprocess.CompletedProcess(args, code, out, b'')


@unittest.skipUnless(shutil.which('git-lfs'), 'git-lfs is not installed')
class TeamTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        """Everybody's folders, made once: each test gets its own copy."""
        cls.base = Path(tempfile.mkdtemp()).resolve()
        cls.addClassCleanup(shutil.rmtree, cls.base, True)
        (cls.base / 'gitconfig').write_text(
            '[user]\nname = t\nemail = t@example.com\n[filter "lfs"]\nclean = git-lfs clean -- %f\n'
            'smudge = git-lfs smudge -- %f\nprocess = git-lfs filter-process\nrequired = true\n')
        owner = cls.base / 'owner'
        with mock.patch.dict(os.environ, cls.clean_env(cls.base), clear=True), \
                contextlib.redirect_stdout(io.StringIO()):
            for name in ('code.git', 'art.git'):
                git(cls.base, 'init', '-q', '--bare', '-b', 'main', name)
            git(cls.base, 'clone', '-q', 'code.git', 'owner')
            git(owner, 'checkout', '-q', '-b', 'main')
            # The real rules, so a new computer knows what is private from the repo alone.
            shutil.copy(HERE.parent.parent / '.gitignore', owner / '.gitignore')
            cls.write(owner, 'Assets/!_Project/Karen.cs', 'class Karen {}')
            git(owner, 'add', '-A')
            git(owner, 'commit', '-q', '-m', 'code')
            git(owner, 'push', '-q', '-u', 'origin', 'main')
            for path in (SCENE, ART_SCENE, FRIDGE, HUM):
                cls.write(owner, path, f'first {path}')
                cls.write(owner, path + '.meta', 'guid')
            cls.write(owner, 'ProjectSettings/ProjectVersion.txt', 'm_EditorVersion: 6000.5.10f1\n')
            kgit.cmd_init(owner, str(cls.base / 'art.git'))
            kgit.cmd_sync(owner, False)
            kgit.priv(owner, 'commit', '-q', '-m', 'first')
            kgit.priv(owner, 'push', '-q', '-u', 'origin', 'main')
            team.save_me(owner, {'role': 'owner', 'branch': None, 'reserved': []})
            for role in ('art', 'sound'):
                git(cls.base, 'clone', '-q', 'code.git', role)
                team.join(cls.base / role, role, str(cls.base / 'art.git'))
                # The guard's hooks aren't in this small copy of the code.
                git(cls.base / role, 'config', '--unset', 'core.hooksPath')

    @staticmethod
    def clean_env(folder):
        env = {k: v for k, v in os.environ.items() if not k.startswith(('GIT_', 'KGIT_'))}
        return dict(env, GIT_CONFIG_GLOBAL=str(folder / 'gitconfig'))

    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp()).resolve() / 'team'
        self.addCleanup(shutil.rmtree, self.tmp.parent, True)
        shutil.copytree(self.base, self.tmp, symlinks=True)
        for f in [*self.tmp.glob('*/.git*/config'), *self.tmp.glob('*/.git-assets/hooks/pre-commit')]:
            f.write_text(f.read_text().replace(str(self.base), str(self.tmp)))
        self.owner, self.art, self.sound = (self.tmp / name for name in ('owner', 'art', 'sound'))
        self.locks, self.said = FakeLocks(kgit.priv), []
        for patch in (mock.patch.dict(os.environ, self.clean_env(self.tmp), clear=True),
                      mock.patch.object(kgit, 'priv', self.locks),
                      mock.patch.object(team, 'say', lambda t='': self.said.append(t)),
                      mock.patch.object(team, 'unity_is_open', lambda r: False)):
            patch.start()
            self.addCleanup(patch.stop)

    @staticmethod
    def write(r, path, words):
        (r / path).parent.mkdir(parents=True, exist_ok=True)
        (r / path).write_text(words)

    def new(self, r, path, words):
        self.write(r, path, words)
        self.write(r, path + '.meta', 'guid ' + words)

    def send(self, r, message='a change', *answers):
        replies = iter(answers or ('y',))
        team.send(r, message, lambda q: next(replies))

    def approve(self, r, squash=False):
        """The owner's yes on GitHub: the request goes into main."""
        branch, review = team.load_me(r)['branch'], self.tmp / 'review'
        shutil.rmtree(review, True)
        git(self.tmp, 'clone', '-q', 'art.git', 'review')
        git(review, 'merge', '-q', *(['--squash'] if squash else ['--no-ff', '--no-edit']), f'origin/{branch}')
        if squash:
            git(review, 'commit', '-q', '-m', 'squashed')
        git(review, 'push', '-q', 'origin', 'main')

    def heard(self):
        return '\n'.join(self.said)

    def stops(self, words, call, *args, **kw):
        with self.assertRaises(team.Stop) as stopped:
            call(*args, **kw)
        self.assertIn(words, str(stopped.exception))

    def state(self, r):
        """Every file and both repositories' positions, to prove that nothing changed."""
        files = {p: (r / p).read_bytes() for p in kgit.private_set(r) | kgit.public_set(r) if (r / p).is_file()}
        return files, git(r, 'rev-parse', 'HEAD'), team.text(kgit.priv(r, 'rev-parse', 'HEAD'))

    # ---- the everyday round trip

    def test_a_new_computer_knows_which_files_are_private(self):
        self.assertEqual(kgit.private_set(self.art), kgit.private_set(self.owner))
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(kgit.cmd_check(self.art), 0)
        self.assertNotIn('Assets', git(self.art, 'status', '--porcelain', '--untracked-files=all'))

    def test_a_new_art_folder_goes_whole_and_a_code_folder_stays_public(self):
        level = 'Assets/!_Project/_Game/Level/'
        art = {level + p for p in ('Loft.meta', 'Loft/Bed.fbx', 'Loft/Bed.fbx.meta', 'Loft/Rugs.meta')}
        code = {level + p for p in ('Scripts.meta', 'Scripts/Loft.meta', 'Scripts/Loft/Bed.cs',
                                    'Scripts/Loft/Bed.cs.meta', 'Editor.meta')}
        for path in art | code:
            self.write(self.art, path, path)
        self.assertEqual(set(team.changed(self.art)), art)
        self.assertEqual(kgit.public_set(self.art) & art, set())

    def test_the_round_trip(self):
        team.reserve(self.art, ART_SCENE)
        self.stops('has reserved', team.reserve, self.owner, ART_SCENE)
        self.write(self.art, ART_SCENE, 'a warmer lamp')
        self.new(self.art, LAMP, 'lamp')
        self.send(self.art, 'Warmer lamps')
        self.assertTrue(team.load_me(self.art)['branch'].startswith('art/'))
        team.get(self.owner)
        self.assertEqual((self.owner / ART_SCENE).read_text(), f'first {ART_SCENE}')  # not approved yet
        self.approve(self.art)
        team.get(self.owner)
        self.assertEqual((self.owner / ART_SCENE).read_text(), 'a warmer lamp')
        self.assertEqual((self.owner / LAMP).read_text(), 'lamp')
        self.assertIn('Warmer lamps', self.heard())
        self.assertIn(ART_SCENE, self.locks.held)  # still the artist's until their folder has it
        team.get(self.art)
        self.assertIn('approved', self.heard())
        self.assertEqual(self.locks.held, {})
        self.assertIsNone(team.load_me(self.art)['branch'])

    def test_a_squashed_approval_counts_too(self):
        self.new(self.art, LAMP, 'lamp')
        self.send(self.art)
        self.approve(self.art, squash=True)
        team.get(self.art)
        self.assertIsNone(team.load_me(self.art)['branch'])
        self.said.clear()
        self.send(self.art)
        self.assertIn('Nothing of yours has changed', self.heard())

    def test_code_and_art_arrive_together(self):
        self.write(self.owner, 'Assets/!_Project/Karen.cs', 'class Karen { int eyes; }')
        git(self.owner, 'commit', '-qam', 'eyes')
        git(self.owner, 'push', '-q')
        self.write(self.owner, HUM, 'louder')
        self.send(self.owner)
        team.get(self.art)
        self.assertIn('eyes', (self.art / 'Assets/!_Project/Karen.cs').read_text())
        self.assertEqual((self.art / HUM).read_text(), 'louder')

    # ---- two people at once

    def test_different_files_go_through_with_no_hand_steps(self):
        self.new(self.art, LAMP, 'lamp')
        self.send(self.art)
        self.write(self.sound, HUM, 'hum 2')
        self.send(self.sound)
        self.approve(self.sound)
        self.write(self.art, FRIDGE, 'not sent yet')
        team.get(self.art)  # its own request is still waiting, and one file isn't sent
        self.assertEqual((self.art / HUM).read_text(), 'hum 2')
        self.assertEqual((self.art / LAMP).read_text(), 'lamp')
        self.assertEqual((self.art / FRIDGE).read_text(), 'not sent yet')
        self.assertIn('still waiting', self.heard())
        self.send(self.art)
        self.approve(self.art)
        team.get(self.sound)
        self.assertEqual((self.sound / LAMP).read_text(), 'lamp')
        self.assertEqual((self.sound / FRIDGE).read_text(), 'not sent yet')

    def test_the_owner_sends_while_others_have_too(self):
        self.write(self.sound, HUM, 'hum 2')
        self.send(self.sound)
        self.approve(self.sound)
        self.write(self.owner, FRIDGE, 'owner fridge')
        self.send(self.owner)
        team.get(self.art)
        self.assertEqual((self.art / HUM).read_text(), 'hum 2')
        self.assertEqual((self.art / FRIDGE).read_text(), 'owner fridge')

    def test_the_same_file_stops_and_nothing_is_lost(self):
        self.write(self.owner, FRIDGE, 'theirs')
        self.send(self.owner)
        self.write(self.art, FRIDGE, 'mine')
        before = self.state(self.art)
        self.stops(FRIDGE, team.get, self.art)
        self.stops(FRIDGE, self.send, self.art)
        self.assertEqual(self.state(self.art), before)

    def test_the_same_file_after_sending_stops_too(self):
        self.write(self.art, FRIDGE, 'mine')
        self.send(self.art)
        self.write(self.owner, FRIDGE, 'theirs')
        self.send(self.owner)
        before = self.state(self.art)
        self.stops(FRIDGE, team.get, self.art)
        self.assertEqual(self.state(self.art), before)

    def test_a_new_file_never_sent_is_not_replaced(self):
        self.new(self.owner, LAMP, 'theirs')
        self.send(self.owner)
        self.new(self.art, LAMP, 'MY UNSENT WORK')
        before = self.state(self.art)
        self.stops(LAMP, team.get, self.art)
        self.assertEqual(self.state(self.art), before)

    # ---- all or nothing

    def test_code_off_main_leaves_the_art_alone_too(self):
        self.write(self.owner, HUM, 'louder')
        self.send(self.owner)
        git(self.art, 'checkout', '-q', '-b', 'something')
        before = self.state(self.art)
        self.stops('not on main', team.get, self.art)
        self.assertEqual(self.state(self.art), before)

    def test_art_that_clashes_leaves_the_code_alone_too(self):
        self.write(self.owner, 'Assets/!_Project/Karen.cs', 'new code')
        git(self.owner, 'commit', '-qam', 'c')
        git(self.owner, 'push', '-q')
        self.write(self.owner, FRIDGE, 'theirs')
        self.send(self.owner)
        self.write(self.art, FRIDGE, 'mine')
        before = self.state(self.art)
        self.stops(FRIDGE, team.get, self.art)
        self.assertEqual(self.state(self.art), before)

    def test_new_code_never_lands_on_a_private_file(self):
        self.new(self.art, LAMP, 'MY UNSENT WORK')
        self.write(self.owner, LAMP, 'art in the code repo by mistake')
        git(self.owner, 'add', '-f', LAMP)
        git(self.owner, 'commit', '-qm', 'oops')
        git(self.owner, 'push', '-q')
        before = self.state(self.art)
        self.stops(LAMP, team.get, self.art)
        self.assertEqual(self.state(self.art), before)

    def test_an_open_unity_stops_a_get(self):
        with mock.patch.object(team, 'unity_is_open', lambda r: True):
            self.stops('close Unity', team.get, self.art)

    def test_no_internet(self):
        self.new(self.art, LAMP, 'lamp')
        remote = self.tmp / 'art.git'
        remote.rename(self.tmp / 'gone')
        before = self.state(self.art)
        self.stops('reach GitHub', team.get, self.art)
        self.stops('reach GitHub', self.send, self.art)
        self.assertEqual(self.state(self.art), before)
        (self.tmp / 'gone').rename(remote)
        self.send(self.art)
        self.assertIsNotNone(team.load_me(self.art)['branch'])

    def test_a_send_cut_off_halfway_finishes_next_time(self):
        self.new(self.art, LAMP, 'lamp')
        hook = self.tmp / 'art.git' / 'hooks' / 'pre-receive'
        hook.write_text('#!/bin/sh\nexit 1\n')
        hook.chmod(0o755)
        self.stops('saved on this computer', self.send, self.art)
        hook.unlink()
        self.send(self.art)
        self.approve(self.art)
        team.get(self.owner)
        self.assertEqual((self.owner / LAMP).read_text(), 'lamp')

    # ---- what a send may hold

    def test_only_your_own_area_is_sent(self):
        self.write(self.sound, HUM, 'hum 2')
        self.write(self.sound, FRIDGE, 'Unity touched this by itself')
        kgit.priv(self.sound, 'add', '-u')  # even when something staged it
        self.send(self.sound)
        self.assertIn('outside your area: 1 file', self.heard())
        self.approve(self.sound)
        team.get(self.owner)
        self.assertEqual((self.owner / HUM).read_text(), 'hum 2')
        self.assertEqual((self.owner / FRIDGE).read_text(), f'first {FRIDGE}')

    def test_saying_no_sends_nothing(self):
        self.new(self.art, LAMP, 'lamp')
        before = self.state(self.art)
        self.stops('Nothing was sent', self.send, self.art, 'x', 'n')
        self.assertEqual(self.state(self.art), before)

    def test_deleting_for_everyone_takes_the_word(self):
        (self.art / FRIDGE).unlink()
        (self.art / (FRIDGE + '.meta')).unlink()
        self.stops('Nothing was sent', self.send, self.art, 'x', 'y')
        self.send(self.art, 'No fridge', 'delete', 'y')
        self.approve(self.art)
        team.get(self.owner)
        self.assertFalse((self.owner / FRIDGE).exists())

    def test_a_scene_needs_reserving(self):
        self.write(self.art, ART_SCENE, 'moved')
        self.stops('without reserving', self.send, self.art)
        team.reserve(self.art, ART_SCENE)
        self.send(self.art)

    def test_a_file_someone_else_reserved_is_not_sent(self):
        team.reserve(self.owner, FRIDGE)
        self.write(self.art, FRIDGE, 'mine')
        self.stops('Someone else has reserved', self.send, self.art)

    def test_the_base_scene_is_the_owners(self):
        self.stops('isn\'t in your area', team.reserve, self.art, SCENE)
        self.stops('isn\'t in your area', team.reserve, self.sound, ART_SCENE)
        team.reserve(self.owner, SCENE)

    def test_an_old_copy_cannot_be_reserved(self):
        self.write(self.owner, FRIDGE, 'newer')
        self.send(self.owner)
        self.stops('newer version', team.reserve, self.art, FRIDGE)

    def test_a_file_changed_again_stays_reserved(self):
        team.reserve(self.art, ART_SCENE)
        self.write(self.art, ART_SCENE, 'one')
        self.send(self.art)
        self.approve(self.art)
        self.write(self.art, ART_SCENE, 'two')
        self.send(self.art)
        self.assertIn(ART_SCENE, self.locks.held)

    def test_a_file_unity_has_not_imported_waits(self):
        self.write(self.art, LAMP, 'no meta yet')
        self.stops('Unity hasn\'t seen', self.send, self.art)

    def test_giving_a_file_back(self):
        team.reserve(self.art, FRIDGE)
        self.write(self.art, FRIDGE, 'mine')
        self.stops('You changed', team.release, self.art, FRIDGE)
        self.write(self.art, FRIDGE, f'first {FRIDGE}')
        team.release(self.art, FRIDGE)
        self.assertEqual(self.locks.held, {})

    def test_an_approval_never_frees_someone_elses_file(self):
        team.reserve(self.art, FRIDGE)
        self.write(self.art, FRIDGE, 'mine')
        self.send(self.art)
        self.approve(self.art)
        self.locks.held[FRIDGE] = 'sound'
        team.get(self.art)
        self.assertEqual(self.locks.held, {FRIDGE: 'sound'})

    def test_a_dragged_path(self):
        full = str(self.art / FRIDGE)
        for given in (FRIDGE, full, f"'{full}'", full.replace('!', '\\!') + ' '):
            self.assertEqual(team.inside(self.art, given), FRIDGE)
        self.stops('isn\'t in the project', team.inside, self.art, '/etc/hosts')


class AreaTests(unittest.TestCase):
    def test_a_unity_that_might_have_it_open_counts(self):
        unity, here = '123 /Applications/Unity.app/Contents/MacOS/Unity', Path('/Users/a/Kehai')
        self.assertTrue(team.may_have_open(f'{unity} -projectPath /Users/a/Kehai -useHub', here))
        self.assertTrue(team.may_have_open(unity, here))  # opened without saying what
        self.assertFalse(team.may_have_open(f'{unity} -projectpath /Users/a/Other', here))

    def test_areas(self):
        self.assertTrue(team.in_area('sound', HUM))
        self.assertTrue(team.in_area('sound', 'Assets/!_Project/_Game/Audio.meta'))
        self.assertFalse(team.in_area('sound', FRIDGE))
        self.assertTrue(team.in_area('art', 'Assets/!_Project/_Core/Scenes/Store_Art/LightingData.asset'))
        for role in ('sound', 'art'):
            for path in (SCENE, 'Packages/manifest.json', 'ProjectSettings/ProjectSettings.asset'):
                self.assertFalse(team.in_area(role, path), (role, path))
        self.assertTrue(team.in_area('owner', 'ProjectSettings/ProjectSettings.asset'))


if __name__ == '__main__':
    unittest.main()
