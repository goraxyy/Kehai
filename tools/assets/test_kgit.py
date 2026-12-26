"""Tests for kgit, the private project repo's wrapper (0.5.2, C7.1).

    python3 -m unittest tools.assets.test_kgit

Each test builds a small public repo in a temporary folder, with the same split as Kehai:
code tracked, art ignored. Needs git and git-lfs.
"""
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

KGIT = Path(__file__).resolve().parent / 'kgit.py'


def run(cwd, *args, env=None, check=True):
    return subprocess.run(args, cwd=cwd, env=env, capture_output=True, text=True, check=check)


@unittest.skipUnless(shutil.which('git-lfs'), 'git-lfs is not installed')
class KgitTests(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp())
        self.root = self.tmp / 'project'
        self.root.mkdir()
        self.env = {k: v for k, v in os.environ.items() if not k.startswith('GIT_')}
        self.env.update(KGIT_ROOT=str(self.root), GIT_AUTHOR_NAME='t', GIT_AUTHOR_EMAIL='t@example.com',
                        GIT_COMMITTER_NAME='t', GIT_COMMITTER_EMAIL='t@example.com')
        r = self.root
        run(r, 'git', 'init', '-q', '-b', 'main', env=self.env)
        self.write('.gitignore', '/Packages/\n*.png\n*.png.meta\n*.unity\n/.git-assets/\n/Assets/.gitattributes\n'
                                 '/Assets/KehaiGeneratedTraining/\n.DS_Store\n')
        self.write('Assets/Code/Karen.cs', 'class Karen {}\n')
        self.write('Assets/Code/Karen.cs.meta', 'guid: 1\n')
        run(r, 'git', 'add', '-A', env=self.env)
        run(r, 'git', 'commit', '-q', '-m', 'code', env=self.env)
        self.write('Assets/Art/Fridge.png', '\x89PNG fake image')
        self.write('Assets/Art/Fridge.png.meta', 'guid: 2\n')
        self.write('Assets/Scenes/Store.unity', '%YAML 1.1\n--- !u!1 &1\n')
        self.write('Packages/manifest.json', '{}\n')
        self.write('Assets/.DS_Store', 'junk')
        self.write('Assets/KehaiGeneratedTraining/Training.unity', '%YAML 1.1\n')

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def write(self, rel, text):
        p = self.root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text)

    def kgit(self, *args, check=True):
        return run(self.root, sys.executable, '-I', str(KGIT), *args, env=self.env, check=check)

    def priv(self, *args):
        return run(self.root, 'git', f'--git-dir={self.root / ".git-assets"}', f'--work-tree={self.root}',
                   *args, env=self.env).stdout

    def init_and_commit(self):
        self.kgit('init')
        self.kgit('sync')
        self.kgit('commit', '-q', '-m', 'first')

    def test_holds_exactly_what_the_public_repo_ignores(self):
        self.init_and_commit()
        tracked = set(self.priv('ls-files').split())
        self.assertEqual(tracked, {'Assets/.gitattributes', 'Assets/Art/Fridge.png', 'Assets/Art/Fridge.png.meta',
                                   'Assets/Scenes/Store.unity', 'Packages/manifest.json'})
        self.assertIn('kgit check: no file in both repos', self.kgit('check').stdout)

    def test_images_go_to_lfs_and_scenes_stay_text(self):
        self.init_and_commit()
        lfs = self.priv('lfs', 'ls-files', '--name-only').split()
        self.assertEqual(lfs, ['Assets/Art/Fridge.png'])
        self.assertIn('%YAML', self.priv('show', 'HEAD:Assets/Scenes/Store.unity'))

    def test_the_folder_is_never_rewritten(self):
        self.init_and_commit()
        for sub in ('checkout', 'reset', 'clean', 'stash', 'switch', 'restore'):
            result = self.kgit(sub, check=False)
            self.assertEqual(result.returncode, 2, sub)
            self.assertIn('refusing', result.stderr)
        self.assertEqual(self.kgit('rm', 'Packages/manifest.json', check=False).returncode, 2)
        self.assertTrue((self.root / 'Packages/manifest.json').exists())

    def test_a_public_file_cannot_be_committed_privately(self):
        self.init_and_commit()
        self.kgit('add', '-f', 'Assets/Code/Karen.cs')
        result = self.kgit('commit', '-q', '-m', 'oops', check=False)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('the public repo tracks it', result.stderr)

    def test_sync_sees_new_changed_and_deleted_files(self):
        self.init_and_commit()
        self.write('Assets/Art/Shelf.png', 'another')
        self.write('Assets/Scenes/Store.unity', '%YAML 1.1\n--- !u!1 &2\n')
        (self.root / 'Packages/manifest.json').unlink()
        self.kgit('sync')
        status = self.priv('status', '--short')
        self.assertIn('A  Assets/Art/Shelf.png', status)
        self.assertIn('M  Assets/Scenes/Store.unity', status)
        self.assertIn('D  Packages/manifest.json', status)

    def test_a_fresh_checkout_gets_the_same_files(self):
        (self.root / 'Assets/Art/Fridge.png').unlink()  # a local remote has no LFS server
        self.init_and_commit()
        remote = self.tmp / 'remote.git'
        run(self.tmp, 'git', 'init', '-q', '--bare', '-b', 'main', str(remote), env=self.env)
        self.kgit('remote', 'add', 'origin', str(remote))
        self.kgit('push', '-q', 'origin', 'main')
        fresh = self.tmp / 'fresh'
        run(self.tmp, 'git', 'clone', '-q', str(self.root), str(fresh), env=self.env)
        env = dict(self.env, KGIT_ROOT=str(fresh))
        run(fresh, sys.executable, '-I', str(KGIT), 'clone', str(remote), env=env)
        for rel in ('Assets/Scenes/Store.unity', 'Assets/Art/Fridge.png.meta', 'Packages/manifest.json',
                    'Assets/Code/Karen.cs'):
            self.assertEqual((fresh / rel).read_text(), (self.root / rel).read_text(), rel)
        self.assertEqual(run(fresh, 'git', 'status', '--porcelain', env=env).stdout, '')
        # A second clone into the same folder is refused, and nothing is overwritten.
        again = run(fresh, sys.executable, '-I', str(KGIT), 'clone', str(remote), env=env, check=False)
        self.assertEqual(again.returncode, 2)

    def second_copy(self):
        """Two people with the same project: this folder and `fresh`. Returns fresh's kgit."""
        (self.root / 'Assets/Art/Fridge.png').unlink()
        self.init_and_commit()
        remote, self.fresh = self.tmp / 'remote.git', self.tmp / 'fresh'
        run(self.tmp, 'git', 'init', '-q', '--bare', '-b', 'main', str(remote), env=self.env)
        self.kgit('remote', 'add', 'origin', str(remote))
        self.kgit('push', '-q', '-u', 'origin', 'main')
        run(self.tmp, 'git', 'clone', '-q', str(self.root), str(self.fresh), env=self.env)
        env = dict(self.env, KGIT_ROOT=str(self.fresh))

        def theirs(*args, check=True):
            return run(self.fresh, sys.executable, '-I', str(KGIT), *args, env=env, check=check)
        theirs('clone', str(remote))
        return theirs

    def test_a_pull_never_replaces_a_new_file_you_have_not_sent(self):
        theirs = self.second_copy()
        self.write('Assets/Art/Lamp.png.meta', 'the sent one')
        self.kgit('sync')
        self.kgit('commit', '-q', '-m', 'lamp')
        self.kgit('push', '-q')
        lamp = self.fresh / 'Assets/Art/Lamp.png.meta'
        lamp.write_text('my unsent work')
        for how in ((), ('--rebase',), ('origin', 'main')):
            result = theirs('pull', *how, check=False)
            self.assertEqual(result.returncode, 1, how)
            self.assertIn('Assets/Art/Lamp.png.meta', result.stderr)
            self.assertEqual(lamp.read_text(), 'my unsent work')
        lamp.write_text('the sent one')  # the same file is no clash
        theirs('pull', '-q')
        self.assertEqual(theirs('status', '--short').stdout, '')

    def test_a_pull_brings_new_files(self):
        theirs = self.second_copy()
        self.write('Assets/Art/Lamp.png.meta', 'lamp')
        self.kgit('sync')
        self.kgit('commit', '-q', '-m', 'lamp')
        self.kgit('push', '-q')
        theirs('pull', '-q')
        self.assertEqual((self.fresh / 'Assets/Art/Lamp.png.meta').read_text(), 'lamp')

    def test_the_public_repo_never_sees_the_private_files(self):
        self.init_and_commit()
        self.assertEqual(run(self.root, 'git', 'status', '--porcelain', env=self.env).stdout, '')


if __name__ == '__main__':
    unittest.main()
