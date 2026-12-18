#!/usr/bin/env python3
"""Generate the original copper knock, clock and lullaby cues for The Sixth Chime."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
OUTPUT = Path(__file__).resolve().parents[2] / 'Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio'


def write(name, samples):
    path = OUTPUT / (name + '.wav')
    with wave.open(str(path), 'wb') as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(b''.join(struct.pack('<h', round(max(-1, min(1, sample)) * 32767)) for sample in samples))


def bell(t):
    partials = ((110, .35, 1.30), (165, .24, 1.55), (232, .18, 1.8), (346, .12, 2.4), (575, .09, 3.2), (913, .045, 4.8))
    return min(1, t * 65) * sum(amplitude * math.sin(math.tau * frequency * t) * math.exp(-t * decay) for frequency, amplitude, decay in partials)


def note(frequency, t, duration=.30):
    envelope = min(1, t * 55, max(0, (duration - t) * 10))
    return envelope * (.26 * math.sin(math.tau * frequency * t) + .07 * math.sin(math.tau * frequency * 2 * t))


def melody(notes):
    samples = []
    for pitch in notes:
        samples.extend(note(pitch, i / RATE) for i in range(round(.30 * RATE)))
        samples.extend([0] * round(.10 * RATE))
    return samples


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    write('chime_full', (bell(i / RATE) for i in range(round(3.5 * RATE))))
    write('chime_cut', (bell(i / RATE) * min(1, max(0, (.42 - i / RATE) * 45)) for i in range(round(.42 * RATE))))
    random.seed(71)
    write('copper_knock', ((.54 * math.sin(math.tau * 420 * i / RATE) + .24 * (random.random() * 2 - 1)) * math.exp(-30 * i / RATE) for i in range(round(.20 * RATE))))
    write('coin_drop', ((.25 * math.sin(math.tau * 1050 * i / RATE) + .20 * math.sin(math.tau * 1835 * i / RATE)) * math.exp(-12 * i / RATE) for i in range(round(.50 * RATE))))
    notes = [523.25, 587.33, 659.25, 783.99]
    write('lullaby_three', melody(notes[:3]))
    write('lullaby_fourth', melody(notes[3:]))
    write('lullaby_complete', melody(notes))
    write('lullaby_reverse', melody(list(reversed(notes))))


if __name__ == '__main__':
    main()
