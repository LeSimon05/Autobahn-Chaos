"""Draws "Exhaust Flame": the flames that shoot out of the exhaust after refueling (128 x 32 cells, 4 pixels per cell).

There are eight frames of 16 x 32 cells next to each other. The exhaust is in the middle of the upper edge of a frame. The
flame shoots out twice, the second time smaller, then it comes off the exhaust and burns out.
"""
import math
import random

from PIL import Image

from common import save

WIDTH, HEIGHT, CELL = 16, 32, 4
BLUE, LIGHT_BLUE = (58, 120, 240), (150, 205, 255)
# from the outside to the inside: color, share of the length, share of the width
LAYERS = [((206, 44, 22), 1, 1), ((246, 112, 24), .84, .78), ((255, 196, 48), .66, .54), ((255, 246, 206), .44, .3)]
# length, half of the width, how far the tip leans to the side, distance to the exhaust
FRAMES = [(13, 3.6, 0, 0), (27, 5.4, 1, 0), (22, 4.8, -1.4, 0), (12, 3.4, -.6, 0),
          (21, 4.6, 1.2, 0), (17, 4, -1, 0), (13, 3, .8, 5), (7, 1.9, -.5, 13)]


def shape(t):
    """Half of the width at t between 0 (exhaust) and 1 (tip)"""
    return min(.55 + 1.6 * t, 1) * (1 - max(0, t - .28) / .72) ** .8


def frame(number):
    length, width, lean, gap = FRAMES[number]
    r = random.Random(20 + number)
    im = Image.new('RGBA', (WIDTH, HEIGHT))
    px = im.load()
    # tongues of two or three rows, single ones look like a comb
    ragged = [], []
    for side in ragged:
        while len(side) < HEIGHT:
            side += [r.choice((-.8, 0, .7))] * r.randint(2, 3)
    for color, long, wide in LAYERS:
        reach = length * long
        for y in range(math.ceil(reach)):
            t = (y + .5) / reach
            if t >= 1:
                continue
            middle = WIDTH / 2 + lean * t * t * 2 + math.sin(y * .55 + number * 2) * t * .9
            half = width * wide * shape(t)
            for x in range(WIDTH):
                side = x + .5 - middle
                if abs(side) <= half + (ragged[side > 0][y] if t > .2 else 0) * wide:
                    px[x, y + gap] = color + (255,)
    if gap == 0:  # the gas burns blue right at the exhaust
        for y in range(3):
            row = [x for x in range(WIDTH) if px[x, y][3]]
            for x in row:
                edge = min(x - row[0], row[-1] - x)
                if edge < 3 - y:
                    px[x, y] = (LIGHT_BLUE if edge else BLUE) + (255,)
    # sparks that fly ahead of the tip
    for _ in range((0, 2, 3, 2, 2, 3, 3, 3)[number]):
        x, y = WIDTH // 2 + r.randint(-4, 4), min(HEIGHT - 2, gap + length + r.randint(0, 4))
        px[x, y] = LAYERS[r.randint(1, 2)][0] + (255,)
    return im


def exhaust_flame():
    im = Image.new('RGBA', (WIDTH * len(FRAMES), HEIGHT))
    for i in range(len(FRAMES)):
        im.paste(frame(i), (i * WIDTH, 0))
    return im.resize((im.width * CELL, im.height * CELL), Image.NEAREST)


if __name__ == '__main__':
    save(exhaust_flame(), 'Exhaust Flame')
