"""Synthesize Nuclear Blast and restore missing, verified REAPER tracks."""
from pathlib import Path
import hashlib
import shutil
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parent
node = shutil.which('node')
if not node:
    sys.exit('Install Node.js 24 and ensure node is on PATH.')


def synthesize(work):
    (work / 'upload').mkdir()
    for stage in ('blast', 'revise', 'spatial', 'impact', 'onset', 'warm'):
        if stage == 'onset':
            name = 'Blast_Wide_impact.wav'
            shutil.copyfile(work / name, work / 'upload' / name)
        binary, ext = (node, '.cjs') if stage == 'impact' else (sys.executable, '.py')
        subprocess.run([binary, root / 'src' / (stage + ext)], cwd=work,
                       check=True, stdout=subprocess.DEVNULL)
    subprocess.run([sys.executable, root / 'layers.py', work], check=True)


def verify_and_restore(work):
    master = 'NuclearBlast.wav'
    if (work / master).read_bytes() != (root / master).read_bytes():
        sys.exit('Master differs from Nuclear Blast. No tracks were changed.')
    print('MATCH', master)
    expected = {}
    for line in (root / 'tracks.sha256').read_text(encoding='utf-8').splitlines():
        digest, name = line.split()
        expected[name] = digest.lower()
    files = sorted((work / 'tracks').glob('*.wav'))
    if len(files) != 4 or {p.name for p in files} != set(expected):
        sys.exit('Expected exactly four reference tracks.')
    for track in files:
        if hashlib.sha256(track.read_bytes()).hexdigest() != expected[track.name]:
            sys.exit(f'Unexpected track data: {track.name}')
        print('MATCH', track.name)

    targets = [(p, root / 'tracks' / p.name) for p in files]
    for source, dest in targets:
        if dest.exists() and source.read_bytes() != dest.read_bytes():
            sys.exit(f'Existing edited track preserved: {dest}')
    project = 'NuclearBlast.rpp'
    targets.append((work / project, root / project))
    (root / 'tracks').mkdir(exist_ok=True)
    for source, dest in targets:
        if not dest.exists():
            with dest.open('xb') as output:
                output.write(source.read_bytes())
    print('Ready:', root / project)


if __name__ == '__main__':
    with tempfile.TemporaryDirectory(prefix='NuclearBlast-', dir=sys.argv[1] if len(sys.argv) > 1 else None) as folder:
        synthesize(Path(folder))
        verify_and_restore(Path(folder))
