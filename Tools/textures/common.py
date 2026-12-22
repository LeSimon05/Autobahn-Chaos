"""Shared helpers of the texture scripts.

Run a script with the folder that should receive the result:

    python3 Tools/textures/road.py /tmp/textures

Nothing is written into the project. Every script reports whether its result is the same as the file
in the project, so a changed texture can be looked at first and copied by hand. Copy only the image and
keep its .meta file.

Most scripts redraw an older version of the texture, which they read from the git history. They need
Python 3, Pillow and a full clone of the repository (not a shallow one).
"""
import io
import subprocess
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SPRITES = ROOT / 'Assets' / 'Sprites'


def output_folder():
    if len(sys.argv) != 2:
        sys.exit(f'usage: python3 {sys.argv[0]} OUTPUT_FOLDER')
    folder = Path(sys.argv[1]).resolve()
    if ROOT / 'Assets' in (folder, *folder.parents):
        sys.exit('Choose a folder outside of Assets.')
    folder.mkdir(parents=True, exist_ok=True)
    return folder


def original(name, commit):
    """The texture as it was in the given commit."""
    path = f'{commit}:Assets/Sprites/{name}.png'
    data = subprocess.run(['git', '-C', str(ROOT), 'show', path], capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(data)).convert('RGBA')


def save(image, name):
    """Writes the texture and compares it with the one in the project."""
    image.save(output_folder() / f'{name}.png')
    new, old = image.convert('RGBA'), Image.open(SPRITES / f'{name}.png').convert('RGBA')
    if new.size != old.size:
        print(f'{name}: size {new.size}, in the project {old.size}')
    elif new.tobytes() == old.tobytes():
        print(f'{name}: same as in the project')
    else:
        outline = 'same' if new.getchannel('A').tobytes() == old.getchannel('A').tobytes() else 'different'
        print(f'{name}: differs from the project, outline {outline}')
