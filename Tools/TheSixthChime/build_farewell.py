"""Render a quiet piano variation of the library's C-D-E-G motif. Requires numpy."""
from pathlib import Path
import wave
import numpy as np

rate = 32000
rng = np.random.default_rng(601)
mix = np.zeros((rate*49, 2))
target = Path(__file__).resolve().parents[2] / "Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio"


def place(at, signal, pan):
    start = round(at * rate)
    room = mix[start:start+len(signal)]
    room += signal[:len(room), None] * np.sqrt([1-pan, 1+pan])


def key(at, midi, level):
    freq = 440 * 2**((midi-69)/12)
    t = np.arange(7*rate) / rate
    wavelet = np.zeros_like(t)
    for n, amp in enumerate([1,.49,.28,.112,.08,.06,.034,.017,.01], 1):
        bend = np.sqrt(1+.00013*n*n)
        p = t*(np.pi*2*freq*n*bend)
        wavelet += amp * np.exp(-t*(.45+.00066*freq+.24*(n-1))) * (
            np.sin(p) + .54*np.sin(p*1.00092) + .39*np.sin(p*.99912))
    wavelet *= (1-np.exp(-t*188)) * np.minimum(1, (7-t)*3)
    place(at, wavelet*level, (midi-62)*.013)


def phrase(start, score):
    for offset, note, strength in score:
        key(start+offset, note, strength)


def render():
    phrase(.05, [(0,48,.32),(.14,55,.18),(.31,72,.52),(1.03,74,.43),(1.82,76,.43),
                 (2.71,79,.46),(2.8,52,.27),(3.3,59,.14),(4.2,64,.17),(5,67,.12)])
    for at, hz in [(7,1350),(8,1020),(9,1350)]:
        t = np.arange(rate//8)/rate
        tick = (.45*np.sin(t*hz*6.283)+rng.normal(0,.38,len(t)))*np.exp(-t*195)
        place(at, tick*.42, .03)
        place(at+.023, tick*.17, -.06)
    phrase(10, [(0,45,.24),(.12,52,.16),(.32,76,.33),(1.48,74,.29),(2.45,72,.35),
                (3,41,.28),(3.2,48,.13),(4.4,69,.22),(5.56,67,.2),(6.6,43,.2),
                (7,62,.17),(7.82,71,.21),(8.58,72,.24)])
    phrase(20, [(0,48,.22),(.32,55,.17),(.85,64,.23),(2.35,67,.17),(4,47,.23),
                (4.35,55,.11),(5.15,74,.3),(6.94,71,.18),(7.73,45,.22),(8.35,52,.17),
                (8.98,72,.33),(10.4,76,.25),(11.68,41,.21),(12.3,60,.16),(13.06,67,.15)])
    phrase(37, [(0,72,.18),(3.44,48,.23),(3.62,55,.15),(3.82,64,.22),(4.59,67,.16),
                (5.38,72,.23),(6.23,74,.18),(6.87,76,.17),(7.8,79,.23),(7.9,60,.14)])
    dry = mix.copy()
    for lag, amplitude in [(.047,.12),(.091,.09),(.159,.082),(.281,.057),(.41,.04),(.617,.024)]:
        delay = round(rate*lag)
        mix[delay:] += dry[:-delay, ::-1]*amplitude
    mix[round(34*rate):37*rate] *= np.clip(np.linspace(1,-2,rate*3),0,1)[:,None]
    mix[-2*rate:] *= np.linspace(1,0,rate*2)[:,None]
    with wave.open(str(target/"tomorrow.wav"),"wb") as out:
        out.setparams((2,2,rate,0,"NONE","not compressed"))
        out.writeframes((mix*(19600/np.max(np.abs(mix)))).astype("<i2").tobytes())


if __name__=="__main__":
    render()
