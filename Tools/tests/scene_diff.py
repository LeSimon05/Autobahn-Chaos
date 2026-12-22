"""Compares a scene with its committed version object by object, no matter how Unity ordered the file.

    python3 Tools/tests/scene_diff.py Assets/Scenes/GameScene.unity [COMMIT]
"""
import difflib
import re
import subprocess
import sys


def objects(text):
    parts = re.split(r'^--- ', text, flags=re.M)[1:]
    return {re.match(r'!u!\d+ &(-?\d+)', part)[1]: part for part in parts}


def names(scene, ids):
    return re.findall(r'm_Name: (\S.*)', ''.join(scene[i] for i in ids))


if len(sys.argv) not in (2, 3):
    sys.exit(__doc__)
path, commit = sys.argv[1], sys.argv[2] if len(sys.argv) == 3 else 'HEAD'
old = objects(subprocess.run(['git', 'show', f'{commit}:./{path}'], capture_output=True, text=True, check=True).stdout)
new = objects(open(path, encoding='utf-8').read())
removed, added = old.keys() - new.keys(), new.keys() - old.keys()

for i in old:
    if i in new and old[i] != new[i]:
        print('changed', i, *names(new, [i]))
        for line in difflib.unified_diff(old[i].split('\n'), new[i].split('\n'), lineterm='', n=0):
            if line[:2] not in ('--', '++', '@@'):
                print('   ', line)
print(f'{len(old)} objects before, {len(new)} after')
print(f'removed {len(removed)}:', *names(old, removed))
print(f'added {len(added)}:', *names(new, added))
