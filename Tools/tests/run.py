"""Runs the play mode tests in throwaway copies of the project (macOS).

    python3 Tools/tests/run.py          all parts
    python3 Tools/tests/run.py D H      only these parts

    A  pedals, window resize, music, engine sound      D  death screen, restart, menu
    B  steering, fuel, damage, spawning, score         H  hover and click on its buttons
    C  health, speed and fuel bar of the cluster       X  nothing stays marked on the next death screen
    S  settings menu and volumes                       T  modes Kein Tempolimit and Vollgas
    M  menu layout, mode sign, keyboard start

The project itself is only read, so its Editor can stay open. Three copies run at the same time. Each one
has its own product name, because the tests delete all PlayerPrefs. Logs and screenshots stay in the
folder that is printed at the end, the copies are deleted.
"""
import os
import re
import shutil
import signal
import subprocess
import sys
import tempfile
import time
from pathlib import Path
from threading import Lock, Thread

ROOT = Path(__file__).resolve().parents[2]
TESTS = Path(__file__).resolve().parent
PARTS = 'CASTMDBHX'  # the longest ones first
COPIES = 3
VERSION = re.search(r'm_EditorVersion: (\S+)', (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text())[1]
UNITY = os.environ.get('UNITY', f'/Applications/Unity/Hub/Editor/{VERSION}/Unity.app/Contents/MacOS/Unity')
# without the Library folder Unity has to import everything first
TIMEOUT = 240 if (ROOT / 'Library').exists() else 1800


def make_copy(folder, product):
    folder.mkdir()
    for name in ('Assets', 'Packages', 'ProjectSettings', 'Library'):
        if (ROOT / name).exists():
            subprocess.run(['cp', '-Rc', str(ROOT / name), str(folder / name)], check=True)
    # otherwise the copy kills the compile helper of the Unity Editor that has the real project open
    (folder / 'Library/ilpp.pid').unlink(missing_ok=True)

    settings = folder / 'ProjectSettings/ProjectSettings.asset'
    text, count = re.subn(r'(?m)^  productName: .*$', f'  productName: {product}', settings.read_text())
    if count != 1:
        sys.exit('productName not found, stopped to protect the real PlayerPrefs')
    settings.write_text(text)

    (folder / 'Assets/Probe').mkdir()
    (folder / 'Assets/Editor').mkdir(exist_ok=True)
    for script in TESTS.glob('*.cs'):
        shutil.copy(script, folder / ('Assets/Editor' if script.name == 'ProbeStart.cs' else 'Assets/Probe'))


def run_part(part, project, results):
    """Returns the lines to print and whether everything was ok."""
    log = results / f'{part}.log'
    command = [UNITY, '-batchmode', '--burst-disable-compilation', '-projectPath', str(project),
               '-executeMethod', 'ProbeStart.Run', '-logFile', str(log)]
    started = time.time()
    process = subprocess.Popen(command, env=dict(os.environ, PROBE_PART=part, PROBE_OUT=str(results)),
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    try:
        ending = f'exit {process.wait(TIMEOUT)}'
    except subprocess.TimeoutExpired:
        os.killpg(process.pid, signal.SIGKILL)
        process.wait()
        ending = f'stopped after {TIMEOUT} s'

    text = log.read_text(errors='replace') if log.exists() else ''
    lines = list(dict.fromkeys(re.findall(r'(?m)^PROBE.*|^.*error CS.*', text)))
    passed = sum(line.startswith('PROBE ok') for line in lines)
    done = any(line.startswith('PROBE done') for line in lines)
    bad = [line for line in lines if re.match(r'PROBE (BUG|LOGGED)|.*error CS', line)]
    ok = done and passed > 0 and not bad
    head = f'part {part}: {"ok" if ok else "FAILED"}, {passed} checks passed, {ending}, {time.time() - started:.0f} s'
    if not done:
        bad.append('the test did not reach its end, see the log')
    return [head] + [f'    {line[:300]}' for line in bad], ok


def main():
    parts = [part.upper() for part in sys.argv[1:]] or list(PARTS)
    if any(len(part) != 1 or part not in PARTS for part in parts):
        sys.exit(__doc__)
    if not Path(UNITY).exists():
        sys.exit(f'Unity {VERSION} not found, set UNITY to the path of the Editor')

    work = Path(tempfile.mkdtemp(prefix='autobahn-tests-')).resolve()
    results = work / 'results'
    results.mkdir()
    company = re.search(r'(?m)^  companyName: (.*)$', (ROOT / 'ProjectSettings/ProjectSettings.asset').read_text())[1]
    queue, lock, outcomes = list(parts), Lock(), []

    def lane(number):
        product, project = f'Autobahn Chaos CloneTest {work.name[-8:]} {number}', work / f'copy{number}'
        try:
            make_copy(project, product)
            while True:
                with lock:
                    if not queue:
                        break
                    part = queue.pop(0)
                lines, ok = run_part(part, project, results)
                with lock:
                    outcomes.append(ok)
                    print('\n'.join(lines), flush=True)
        finally:
            # helper processes of this Unity, recognized by the path of the copy
            subprocess.run(['pkill', '-f', str(project)], check=False)
            subprocess.run(['defaults', 'delete', f'unity.{company}.{product}'], capture_output=True, check=False)
            (Path.home() / f'Library/Preferences/unity.{company}.{product}.plist').unlink(missing_ok=True)
            shutil.rmtree(project, ignore_errors=True)

    lanes = [Thread(target=lane, args=(number,)) for number in range(1, min(COPIES, len(parts)) + 1)]
    for thread in lanes:
        thread.start()
    for thread in lanes:
        thread.join()

    print('logs and screenshots:', results)
    sys.exit(0 if len(outcomes) == len(parts) and all(outcomes) else 1)


if __name__ == '__main__':
    main()
