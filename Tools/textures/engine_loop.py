"""Makes "Engine Loop.wav", the engine sound of Vollgas, from the recording "Engine Idle.wav".

An idling engine does not run evenly: its revs wander by 1 to 2 percent. Played fast, that sounds as if the driver
kept lifting the foot off the pedal. Fading between two copies also cancels the main tone for a moment.
So the revs are evened out here, and the loop ends after a whole number of engine cycles.
"""
import array
import cmath
import math
import struct
import wave

from common import ROOT, output_folder

RATE = 48000
CYCLE = 8.91  # engine cycles per second in the recording, its main tones are multiples of this
TONE = 7 * CYCLE  # the loudest one
SPEED = 2  # the loop is twice as fast as the recording, because Unity limits the pitch of a clip to 3
FIRST, LENGTH, FADE = 1, 22, 2  # in engine cycles: skipped at the start, length of the loop, blend at its end
STEP, WINDOW = 240, 4800  # samples between two measurements of the tone and around each one

tau = 2 * math.pi
recording = wave.open(str(ROOT / 'Assets/Audio/Engine Idle.wav'))
samples = array.array('h', recording.readframes(recording.getnframes()))
channels = [samples[0::2], samples[1::2]]
count = len(channels[0])

# phase and level of the main tone
phases, levels = [], []
for center in range(0, count, STEP):
    total = weights = 0
    for i in range(max(0, center - WINDOW // 2), min(count, center + WINDOW // 2), 4):
        weight = .5 + .5 * math.cos(tau * (i - center) / WINDOW)
        total += weight * (channels[0][i] + channels[1][i]) * cmath.exp(-1j * tau * TONE * i / RATE)
        weights += weight
    phase = cmath.phase(total)
    if phases:
        phase = phases[-1] + (phase - phases[-1] + math.pi) % tau - math.pi
    phases.append(phase)
    levels.append(abs(total) / weights)
level = sorted(levels)[len(levels) // 2]


def between(values, position):
    position = min(max(position, 0), len(values) - 1.001)
    i = int(position)
    return values[i] + (values[i + 1] - values[i]) * (position - i)


# read the recording a bit faster or slower, so that the phase grows evenly
steady = [[], []]
position = 0
while position < count - 2:
    wanted = tau * TONE * len(steady[0]) * SPEED / RATE + phases[0]
    for _ in range(3):
        position = (wanted - between(phases, position / STEP)) * RATE / (tau * TONE)
    gain = (level / between(levels, position / STEP)) ** .7
    for source, target in zip(channels, steady):
        target.append(between(source, position) * gain)

cycle = RATE / CYCLE / SPEED
first, length, fade = (round(cycles * cycle) for cycles in (FIRST, LENGTH, FADE))
loop = []
for x in steady:
    y = x[first:first + length]
    for i in range(fade):
        g = .5 - .5 * math.cos(math.pi * i / fade)
        y[i] = y[i] * g + x[first + length + i] * (1 - g)
    # The encoder of the web build can damage the first 1024 samples, so the loop starts after one extra cycle
    loop.append(y[-round(cycle):] + y)

peak = max(abs(v) for x in loop for v in x)
if peak > 32767:
    raise SystemExit('too loud')
data = array.array('h', (round(v) for pair in zip(*loop) for v in pair)).tobytes()
start = round(cycle)
points = struct.pack('<15I', 0, 0, 10 ** 9 // RATE, 60, 0, 0, 0, 1, 0, 0, 0, start, start + length - 1, 0, 0)
body = (b'WAVE' + b'fmt ' + struct.pack('<IHHIIHH', 16, 1, 2, RATE, RATE * 4, 4, 16)
        + b'smpl' + struct.pack('<I', len(points)) + points
        + b'data' + struct.pack('<I', len(data)) + data)
file = output_folder() / 'Engine Loop.wav'
file.write_bytes(b'RIFF' + struct.pack('<I', len(body)) + body)
project = ROOT / 'Assets/Audio/Engine Loop.wav'
same = project.exists() and project.read_bytes() == file.read_bytes()
print('Engine Loop.wav:', 'same as in the project' if same else 'differs from the project')
