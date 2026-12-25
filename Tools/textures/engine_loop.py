"""Makes "Engine Loop.wav", the engine sound of Kein Tempolimit and Vollgas, from "Engine Idle.wav".

An idling engine does not run evenly: its revs wander by 1 to 2 percent, and every tone gets louder and quieter on
its own. Played fast and repeated, that sounds as if the driver kept lifting the foot off the pedal. So the revs are
evened out here, then every tone and every range of the noise gets a constant level, and the loop ends after a whole
number of engine cycles.
"""
import array
import cmath
import math
import struct
import wave

from common import ROOT, output_folder

RATE = 48000
CYCLE = 8.91  # engine cycles per second in the recording
TONES = 26.4, 36, 62.4, 88.8, 98  # Hz in the recording, the third one is the loudest and has 7 periods per cycle
FIRST, LENGTH, FADE = .4, 24, 2  # in engine cycles: skipped at the start, length of the loop, blend at its end
SIZE = 2 ** 16  # samples of the loop, a power of two for the FFT
SECONDS = LENGTH / CYCLE  # length of the loop in the recording
SPEED = SECONDS * RATE / SIZE  # the loop is about twice as fast, because Unity limits the pitch of a clip to 3
BORDERS = (60, 1.3), (70, 1.4), (100, 1.5), (80, 1.6)  # Hz at the end of the first range, factor to the next one
STEP, WINDOW = 240, 4800  # samples between two measurements of the main tone and around each one

tau = 2 * math.pi
recording = wave.open(str(ROOT / 'Assets/Audio/Engine Idle.wav'))
samples = array.array('h', recording.readframes(recording.getnframes()))
channels = [samples[0::2], samples[1::2]]
count = len(channels[0])


def between(values, position):
    position = min(max(position, 0), len(values) - 1.001)
    i = int(position)
    return values[i] + (values[i + 1] - values[i]) * (position - i)


def fft(a, sign=-1):
    bits = len(a).bit_length() - 1
    a = [a[int(f'{i:0{bits}b}'[::-1], 2)] for i in range(len(a))]
    half = 1
    while half < len(a):
        turns = [cmath.exp(sign * 1j * math.pi * k / half) for k in range(half)]
        for i in range(0, len(a), 2 * half):
            even = a[i:i + half]
            odd = [p * q for p, q in zip(a[i + half:i + 2 * half], turns)]
            a[i:i + half] = [p + q for p, q in zip(even, odd)]
            a[i + half:i + 2 * half] = [p - q for p, q in zip(even, odd)]
        half *= 2
    return a


# 1. Even revs: measure the phase of the main tone, then read the recording a bit faster or slower,
# so that this phase grows evenly.
main = 7 * CYCLE
phases = []
for center in range(0, count, STEP):
    total = 0
    for i in range(max(0, center - WINDOW // 2), min(count, center + WINDOW // 2), 4):
        weight = .5 + .5 * math.cos(tau * (i - center) / WINDOW)
        total += weight * (channels[0][i] + channels[1][i]) * cmath.exp(-1j * tau * main * i / RATE)
    phase = cmath.phase(total)
    if phases:
        phase = phases[-1] + (phase - phases[-1] + math.pi) % tau - math.pi
    phases.append(phase)

steady = [[], []]
position = 0
while position < count - 2:
    wanted = tau * main * len(steady[0]) * SPEED / RATE + phases[0]
    for _ in range(3):
        position = (wanted - between(phases, position / STEP)) * RATE / (tau * main)
    for source, target in zip(channels, steady):
        target.append(between(source, position))

# 2. Close the loop after whole engine cycles.
cycle = SIZE / LENGTH
first, fade = round(FIRST * cycle), round(FADE * cycle)
if first + SIZE + fade > len(steady[0]):
    raise SystemExit('the recording is too short')
spectra = []
for x in steady:
    y = x[first:first + SIZE]
    for i in range(fade):
        g = .5 - .5 * math.cos(math.pi * i / fade)
        y[i] = y[i] * g + x[first + SIZE + i] * (1 - g)
    spectra.append(fft(y))

# 3. Constant tones: everything closer to a tone than half an engine cycle is only its wobble.
near = LENGTH // 2
result = [[0] * SIZE, [0] * SIZE]
for spectrum, target in zip(spectra, result):
    for tone in TONES:
        middle = round(tone * SECONDS)
        around = range(middle - near, middle + near + 1)
        level = math.sqrt(sum(abs(spectrum[k]) ** 2 for k in around))
        phase = cmath.phase(spectrum[middle])
        for k in around:
            spectrum[k] = 0
        for i in range(SIZE):
            target[i] += 2 * level / SIZE * math.cos(tau * (middle * i % SIZE) / SIZE + phase)

# 4. Constant noise: split the rest into ranges and even out the level of each one over an engine cycle.
# Neighboring ranges still add up unevenly, so this is repeated with other borders.
window = round(cycle)
for border, factor in BORDERS:
    noise = [[0] * SIZE, [0] * SIZE]
    low, high = 1, border
    while low < 12000:
        a, b = round(low * SECONDS), round(high * SECONDS)
        ranges = [[2 * v.real / SIZE for v in fft([0] * a + spectrum[a:b] + [0] * (SIZE - b), 1)] for spectrum in spectra]
        power = [p * p + q * q for p, q in zip(*ranges)]
        average = sum(power) / SIZE
        around = sum(power[i] for i in range(-(window // 2), window - window // 2))
        for i in range(SIZE):
            gain = math.sqrt(average * window / around)
            for part, target in zip(ranges, noise):
                target[i] += part[i] * gain
            around += power[(i + window - window // 2) % SIZE] - power[i - window // 2]
        low, high = high, high * factor
    spectra = [fft(x) for x in noise]
result = [[p + q for p, q in zip(x, y)] for x, y in zip(result, noise)]

# The encoder of the web build can damage the first 1024 samples, so the loop starts after one extra cycle
start = round(cycle)
loop = [y[-start:] + y for y in result]
if max(abs(v) for y in loop for v in y) > 32767:
    raise SystemExit('too loud')
data = array.array('h', (round(v) for pair in zip(*loop) for v in pair)).tobytes()
points = struct.pack('<15I', 0, 0, 10 ** 9 // RATE, 60, 0, 0, 0, 1, 0, 0, 0, start, start + SIZE - 1, 0, 0)
body = (b'WAVE' + b'fmt ' + struct.pack('<IHHIIHH', 16, 1, 2, RATE, RATE * 4, 4, 16)
        + b'smpl' + struct.pack('<I', len(points)) + points
        + b'data' + struct.pack('<I', len(data)) + data)
file = output_folder() / 'Engine Loop.wav'
file.write_bytes(b'RIFF' + struct.pack('<I', len(body)) + body)
project = ROOT / 'Assets/Audio/Engine Loop.wav'
same = project.exists() and project.read_bytes() == file.read_bytes()
print('Engine Loop.wav:', 'same as in the project' if same else 'differs from the project')
