"""Draws "Fuel Flame": the burning tip of the fuel bar on the emergency lane (192 x 16 cells, 5 pixels per cell).

There are four frames of 48 x 16 cells next to each other. Every frame is a row of tongues, because the window of the bar is
slanted and only shows 18 cells of it, at every level different ones. The tongues have the orange of the bar and grow out of
it, with amber inside. The level of the bar is four cells above the lower edge, where the gaps between the tongues end.

The game stretches a cell to the 5.4 pixels of the cluster.
"""
from PIL import Image

from common import save

WIDTH, HEIGHT, FRAMES, CELL = 48, 16, 4, 5
LEVEL = 12  # rows above the level
RED, ORANGE, AMBER, YELLOW = (222, 48, 24), (255, 120, 20), (255, 176, 36), (255, 218, 110)
# the tongues: middle, half of the width, height above the level in every frame
TONGUES = [(3, 3.3, (11, 8, 5, 7)), (8.6, 2.6, (5, 9, 10.5, 7)), (14.2, 3.3, (8, 4.5, 7.5, 11)), (19.8, 2.6, (9.5, 10.5, 6, 4)),
           (25.4, 3.3, (4.5, 7, 11, 8.5)), (31, 2.6, (10.5, 7.5, 4, 6.5)), (36.8, 3.4, (6.5, 11, 8.5, 5)), (42.8, 3, (8, 5, 7, 10))]
SWAY = (0, 1, 0, -1)


def tongue(px, number, i, shape):
    share, wide, bottom, color = shape
    middle, half, heights = TONGUES[i]
    top = heights[number] * share
    for row in range(HEIGHT):
        y = LEVEL - row - .5  # above the level
        if not -bottom < y < top:
            continue
        # wide at the level, then bent inwards to a thin tip, and round below the level
        width = half * wide * ((1 - y / top) ** .95 if y > 0 else (1 - (y / bottom) ** 2) ** .5)
        # the tip swings and is always a bit behind the middle of the tongue
        lean = SWAY[(number + i) % 4] * (y / 4) - SWAY[(number + i + 1) % 4] * (y / 7) ** 2 if y > 0 else 0
        for x in range(-6, WIDTH + 6):
            if abs(x + .5 - middle - lean * .8) < max(width, .6):
                px[x % WIDTH, row] = color + (255,)


def frame(number):
    im = Image.new('RGBA', (WIDTH, HEIGHT))
    px = im.load()
    # share of the height and of the width, how deep it reaches into the bar, color
    for shape in (1, 1.25, 0, RED), (.8, 1.1, 0, ORANGE), (.62, .72, 3.6, AMBER), (.3, .4, 2, YELLOW):
        for i in range(len(TONGUES)):
            tongue(px, number, i, shape)
    for x in range(WIDTH):  # overlaps the bar, so there is never a gap between them
        if not px[x, LEVEL][3]:
            px[x, LEVEL] = ORANGE + (255,)
    return im


def fuel_flame():
    im = Image.new('RGBA', (WIDTH * FRAMES, HEIGHT))
    for i in range(FRAMES):
        im.paste(frame(i), (i * WIDTH, 0))
    return im.resize((im.width * CELL, im.height * CELL), Image.NEAREST)


if __name__ == '__main__':
    save(fuel_flame(), 'Fuel Flame')
