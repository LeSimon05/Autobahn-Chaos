"""Draws "Skid Mark": rubber of one tire on the road (32 x 64 cells, 1 pixel per cell).

One cell is as large as one of "map". There are four marks next to each other, from weak to strong. Each is 5 cells
wide with 3 empty ones next to it, and repeats without a seam from bottom to top. SkidMarks.cs puts them together row
by row, so both have to use the same numbers.
"""
import random

from PIL import Image

from common import save

STRENGTHS, WIDTH, STRIDE, HEIGHT = 4, 5, 8, 64
RUBBER = 14, 14, 16
TREAD = 205, 165, 145, 165, 205  # opacity, the edges of a sliding tire leave the most rubber


def skid_mark():
    r = random.Random(5)
    im = Image.new('RGBA', (STRIDE * STRENGTHS, HEIGHT), RUBBER + (0,))
    px = im.load()
    for x in range(WIDTH):
        # short streaks along the driving direction, the same ones in every strength
        streaks = []
        while len(streaks) < HEIGHT:
            streaks += [r.random()] * r.randint(3, 9)
        for y in range(HEIGHT):
            grain = .65 * streaks[y] + .35 * r.random()
            for i in range(STRENGTHS):
                strength = (i + 1) / STRENGTHS
                # a weaker mark has less rubber and more gaps
                if grain > 1.05 * strength:
                    continue
                px[i * STRIDE + x, y] = RUBBER + (round(TREAD[x] * (.45 + .55 * strength) * (1.1 - .3 * grain)),)
    return im


if __name__ == '__main__':
    save(skid_mark(), 'Skid Mark')
