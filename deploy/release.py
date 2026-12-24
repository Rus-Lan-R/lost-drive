"""Prepare the static Unity player. The server runs a separately installed copy."""
import gzip
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
WEB = 'Unity/Build/Web'
MANIFEST = 'deploy/web-build.json'
PLAYER = {
    'LOADER': 'Web.loader.js',
    'FRAMEWORK': 'Web.framework.js',
    'DATA': 'Web.data',
    'WASM': 'Web.wasm',
}
EXTRAS = ('onepager.html', 'onepager.pdf', 'yard.png')
UPSTREAM = 'https://github.com/Rus-Lan-R/lost-drive.git'
SITE = 'https://lost-drive.warnify.org'


def require(ok, reason):
    if not ok:
        raise SystemExit(reason)


def digest(blob):
    return hashlib.sha256(blob).hexdigest()


def source_digest():
    # Track build inputs independently from the player template and onepager.
    h = hashlib.sha256()
    for folder in ('Assets', 'Packages', 'ProjectSettings'):
        base = ROOT / 'Unity' / folder
        for path in sorted(base.rglob('*')):
            if not path.is_file() or any(i.startswith('.') for i in path.relative_to(base).parts):
                continue
            h.update(path.relative_to(ROOT).as_posix().encode() + b'\0')
            h.update(hashlib.sha256(path.read_bytes()).digest())
    return h.hexdigest()


def local(path):
    return (ROOT / path).read_bytes()


def stamp():
    manifest = {
        'source': source_digest(),
        'files': {name: digest(local(f'{WEB}/Build/{name}')) for name in PLAYER.values()},
    }
    (ROOT / MANIFEST).write_text(json.dumps(manifest, indent=2) + '\n')


def prepare(read, target, revision=None, *, include_privacy=True):
    manifest = json.loads(read(MANIFEST))
    if revision is None:
        require(source_digest() == manifest['source'],
                'Unity sources changed. Run npm run build and commit the refreshed WebGL files and manifest.')
    (target / 'Build').mkdir(parents=True, exist_ok=True)
    html = read('scripts/player.html').decode('utf-8')
    for token, name in PLAYER.items():
        path = 'Build/' + name
        data = read(f'{WEB}/{path}')
        sha = digest(data)
        require(data and sha == manifest['files'][name], 'Invalid Unity build file: ' + name)
        require(token != 'WASM' or data.startswith(b'\x00asm\x01\x00\x00\x00'), 'Invalid WebAssembly header')
        marker = f'__{token}__'
        require(html.count(marker) == 1, 'Missing or duplicate URL marker: ' + marker)
        html = html.replace(marker, f'{path}?v={sha[:16]}')
        if revision is not None:
            (target / path).write_bytes(data)
            (target / (path + '.gz')).write_bytes(gzip.compress(data, compresslevel=6, mtime=0))
    (target / 'index.html').write_text(html, encoding='utf-8')
    for name in EXTRAS + (('privacy.html',) if include_privacy else ()):
        payload = read('public/' + name)
        require(payload, 'Empty public file: ' + name)
        (target / name).write_bytes(payload)
        # The VPS uses this same publisher for commits predating the video.
        if name == 'onepager.html' and b'gameplay.mp4' in payload:
            movie = read('public/gameplay.mp4')
            require(movie[4:8] == b'ftyp', 'Invalid gameplay MP4')
            (target / 'gameplay.mp4').write_bytes(movie)
    if revision is not None:
        (target / 'version.json').write_text(json.dumps({'commit': revision}) + '\n')
    print('Player ready:', manifest['files']['Web.wasm'][:16], flush=True)


def point_to(releases, name):
    swap = releases / '.next'
    swap.unlink(missing_ok=True)
    swap.symlink_to(name)
    os.replace(swap, releases / 'current')


def live(revision):
    headers = {'User-Agent': 'LostDrive-Deploy/1.0 (+https://github.com/Rus-Lan-R/lost-drive)'}
    for attempt in range(5):
        try:
            url = f'{SITE}/version.json?release={revision}&t={time.time_ns()}'
            with urllib.request.urlopen(urllib.request.Request(url, headers=headers), timeout=6) as response:
                live_version = json.loads(response.read(512)).get('commit')
            if live_version == revision:
                request = urllib.request.Request(f'{SITE}/?release={revision}', headers=headers)
                with urllib.request.urlopen(request, timeout=6) as response:
                    if b'Build/Web.wasm?v=' in response.read(65536):
                        return True
            print('Waiting for published version and player', flush=True)
        except (OSError, ValueError, AttributeError) as error:
            print('Release check:', type(error).__name__, getattr(error, 'code', ''), flush=True)
        time.sleep(2)
    return False


def publish():
    # SSH accepts only a commit hash. Never check out, import or execute repository code here.
    import fcntl
    revision = os.environ.get('SSH_ORIGINAL_COMMAND', '')
    require(re.fullmatch('[0-9a-f]{40}', revision), 'Expected one Git commit ID')
    app = Path(__file__).resolve().parent
    releases = app / 'releases'
    os.umask(0o022)
    with (app / '.publish.lock').open('w') as lock, tempfile.TemporaryDirectory(dir=app) as temp:
        fcntl.flock(lock, fcntl.LOCK_EX)
        repo = Path(temp) / 'repo.git'
        os.environ['GIT_TERMINAL_PROMPT'] = '0'
        subprocess.run(['git', 'clone', '--quiet', '--bare', '--depth=1', '--single-branch',
                        '--no-tags', '--branch', 'master', UPSTREAM, str(repo)], check=True, timeout=100)

        def git(*args):
            return subprocess.check_output(['git', '--git-dir', str(repo), *args], timeout=30)

        require(git('rev-parse', 'HEAD').decode().strip() == revision, 'Refusing outdated deployment')
        dest = releases / revision
        if not dest.exists():
            stage = Path(temp) / 'site'
            # The installed publisher also supports commits predating the Android policy.
            privacy = bool(git('ls-tree', '--name-only', revision, '--', 'public/privacy.html'))
            prepare(lambda path: git('cat-file', 'blob', revision + ':' + path), stage, revision, include_privacy=privacy)
            stage.rename(dest)
        previous = os.readlink(releases / 'current')
        point_to(releases, revision)
        if not live(revision):
            point_to(releases, previous)
            raise SystemExit('Public check failed. Restored ' + previous)
        print('Published', revision)
        older = sorted((p for p in releases.iterdir() if re.fullmatch('[0-9a-f]{40}', p.name)
                        and p.name not in (revision, previous)), key=lambda p: p.stat().st_mtime)
        for path in older[:-3]:
            shutil.rmtree(path)


if __name__ == '__main__':
    command, = sys.argv[1:]
    if command == 'publish':
        publish()
    elif command in ('stamp', 'prepare'):
        if command == 'stamp':
            stamp()
        prepare(local, ROOT / WEB)
    else:
        raise SystemExit('Expected stamp, prepare or publish')
