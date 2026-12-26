"""Makes the sounds of a hit that leaves some health: "Hit Pothole.wav", "Hit Branch.wav" and "Hit Cone.wav". Also makes
"Refuel.wav" for a collected fuel can.

The hit that ends the run has its own sound, Crash.wav from sign_and_crash.py.
"""
import array
import math
import random
import wave

from common import ROOT, output_folder

RATE = 48000
tau = 2 * math.pi


def lowpass(values, hz):
    a, v, result = 1 - math.exp(-tau * hz / RATE), 0, []
    for x in values:
        v += a * (x - v)
        result.append(v)
    return result


def cut_above(values, hz):
    """A steep lowpass, one octave higher only 1/250 is left"""
    for q in .541, 1.307, .541, 1.307:
        w = tau * hz / RATE
        alpha, c = math.sin(w) / 2 / q, math.cos(w)
        b, a1, a2 = (1 - c) / 2 / (1 + alpha), -2 * c / (1 + alpha), (1 - alpha) / (1 + alpha)
        x1 = x2 = y1 = y2 = 0
        result = []
        for x in values:
            y = b * (x + 2 * x1 + x2) - a1 * y1 - a2 * y2
            x1, x2, y1, y2 = x, x1, y, y1
            result.append(y)
        values = result
    return values


def noise(rnd, count, low, high):
    """Noise between two frequencies, with a level of about 1"""
    x = lowpass(lowpass([rnd.gauss(0, 1) for _ in range(count)], high), high)
    x = [p - q for p, q in zip(x, lowpass(x, low))]
    level = math.sqrt(sum(v * v for v in x) / count)
    return [v / level for v in x]


def add(target, start, values, gain=1):
    first = round(start * RATE)
    for i, v in enumerate(values[:len(target) - first]):
        target[first + i] += v * gain


def tone(hz, decay, drop=0, drop_time=.02):
    """A struck body: a tone that fades out and can start higher than it ends"""
    return [math.sin(tau * (hz * t + drop * drop_time * (1 - math.exp(-t / drop_time)))) * math.exp(-t / decay)
            for t in (i / RATE for i in range(round(decay * 7 * RATE)))]


def burst(rnd, decay, low, high):
    """A short piece of noise that fades out"""
    x = noise(rnd, round(decay * 7 * RATE), low, high)
    return [v * math.exp(-i / RATE / decay) for i, v in enumerate(x)]


def pothole(rnd, x):
    # one bump: a second one for the rear wheels was distracting
    add(x, 0, tone(48, .07, 60, .03), 1.2)
    add(x, 0, burst(rnd, .025, 150, 1500), 1.3)
    for hz, decay, level in (185, .05, .7), (330, .045, .7), (560, .035, .6), (910, .022, .4):
        add(x, .004, tone(hz, decay), level)


def car_around(rnd, x):
    """What the bump shakes: the chassis rumbles, loose parts of the interior rattle until they rest"""
    both = random.Random(4)  # the same moments on both sides, but not the same level
    rumble = burst(rnd, .1, 70, 420)
    add(x, .03, [v * min(1, i / RATE / .05) for i, v in enumerate(rumble)], .2)
    at = .045
    while at < .5:  # dashboard and trim
        level = math.exp(-at / .16) * both.uniform(.5, 1)
        add(x, at, burst(rnd, .0035, 900, 3200), .6 * level * rnd.uniform(.5, 1))
        at += both.uniform(.014, .034)
    for at, level in (.075, 1), (.17, .7), (.29, .4):  # belt buckle and glove box
        add(x, at, burst(rnd, .006, 1800, 5000), .28 * level * rnd.uniform(.4, 1))


def branch(rnd, x):
    # wood breaks in several cracks, then twigs and leaves scrape along the car
    add(x, 0, tone(130, .03, 60), .7)
    for start, gain in (0, 1), (.014, .6), (.034, .85), (.062, .45), (.1, .35), (.15, .2):
        add(x, start, burst(rnd, .004, 700, 4000), gain)
        for hz, level in (820, .5), (1350, .45), (2300, .3):
            add(x, start, tone(hz * rnd.uniform(.9, 1.1), .007), level * gain)
    add(x, .02, burst(rnd, .07, 2000, 7000), .16)


def cone(rnd, x):
    # hollow plastic: a pop with few overtones, then the cone hops twice
    for start, gain, higher in (0, 1, 1), (.135, .3, 1.12), (.225, .14, 1.2):
        add(x, start, burst(rnd, .003, 400, 4000), .5 * gain)
        for hz, decay, level in (215, .05, 1), (505, .032, .6), (860, .02, .4), (1390, .011, .22):
            add(x, start, tone(hz * higher, decay, hz * .35), level * gain)


def bubble(hz, decay, rise):
    """Air that comes up through the fuel: a soft tone that gets higher while it fades out"""
    values, phase = [], 0
    for i in range(round(decay * 7 * RATE)):
        t = i / RATE
        phase += tau * hz * (1 + rise * (1 - math.exp(-t / decay))) / RATE
        values.append(math.sin(phase) * min(1, t / .008) * math.exp(-t / decay))
    return values


def refuel(rnd, x):
    both = random.Random(8)  # the same bubbles on both sides
    # the fuel gurgles into the tank, and the air above it sounds higher the fuller it gets
    for i in range(5):
        start, hz = .015 + i * .085, 215 * 1.19 ** i
        add(x, start, bubble(hz, .034, .75), 1)
        add(x, start, bubble(hz * 2.3, .016, .5), .3)
        for _ in range(3):
            add(x, start + both.uniform(.01, .07), bubble(hz * both.uniform(3, 4.5), .008, .6), .13)
        splash = noise(rnd, round(.09 * RATE), 500 * 1.15 ** i, 1500 * 1.15 ** i)
        add(x, start, [v * math.sin(math.pi * j / len(splash)) ** 2 for j, v in enumerate(splash)], .07)
    # the two bursts of the flames, at the same time as in "Exhaust Flames.anim"
    for start, length, level in (.03, .17, .34), (.2, .22, .22):
        roar = noise(rnd, round(length * RATE), 60, 520)
        add(x, start, [v * min(1, j / RATE / .012) * (1 - j / len(roar)) ** 1.5 for j, v in enumerate(roar)], level)


def save(name, seconds, peak, drive, seed, make, highest=None, quieter=0, around=None):
    count = round(seconds * RATE)
    channels = []
    for side in range(2):
        x = [0] * count
        make(random.Random(seed + side), x)
        x = [math.tanh(v * drive) for v in x]
        if highest:  # after tanh, because that adds higher frequencies
            x = cut_above(x, highest)
        x = [v * 10 ** (-quieter / 20) for v in x]  # in dB, without the sounds around it
        if around:
            around(random.Random(seed + 10 + side), x)
        channels.append([v * min(1, i / 24) * min(1, (count - i) / 2400) for i, v in enumerate(x)])
    loudest = max(abs(v) for x in channels for v in x)
    file = output_folder() / f'{name}.wav'
    with wave.open(str(file), 'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(array.array('h', (int(v / loudest * peak * 32767) for pair in zip(*channels) for v in pair)).tobytes())
    project = ROOT / 'Assets/Audio' / file.name
    same = project.exists() and project.read_bytes() == file.read_bytes()
    print(f'{file.name}:', 'same as in the project' if same else 'differs from the project')


# always quieter than Crash.wav
save('Hit Pothole', .7, .543, 1.8, 1, pothole, highest=700, quieter=5, around=car_around)
save('Hit Branch', .45, .72, 1.1, 3, branch)
save('Hit Cone', .35, .45, 1.1, 5, cone)
save('Refuel', .62, .4, 1.1, 7, refuel)
