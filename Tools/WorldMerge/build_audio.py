"""Builds IRIS voice clips and synthesized sound effects for the World Merge sequences.

Run from the project root:  python Tools/WorldMerge/build_audio.py
Inputs:  Tools/WorldMerge/voice_raw/*.wav (offline Windows SAPI output, see synth_voice.ps1)
Outputs: Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/*.wav (44.1 kHz mono 16-bit PCM)
"""
import os
import wave
import numpy as np

SR = 44100
ROOT = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(ROOT, "voice_raw")
OUT = os.path.normpath(os.path.join(ROOT, "..", "..", "Assets", "CloudMemoryLibrary", "Resources", "WorldMerge", "Audio"))
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(20261217)


def read_wav(path):
    with wave.open(path, "rb") as w:
        assert w.getsampwidth() == 2
        frames = w.readframes(w.getnframes())
        data = np.frombuffer(frames, dtype="<i2").astype(np.float64) / 32768.0
        if w.getnchannels() > 1:
            data = data.reshape(-1, w.getnchannels()).mean(axis=1)
        if w.getframerate() != SR:
            # linear resample
            n = int(round(len(data) * SR / w.getframerate()))
            data = np.interp(np.linspace(0, len(data) - 1, n), np.arange(len(data)), data)
        return data


def write_wav(name, x, peak=0.86):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) if len(x) else 0.0
    if m > 1e-9:
        x = x * (peak / m)
    pcm = np.clip(x * 32767.0, -32768, 32767).astype("<i2")
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"{name:28s} {len(x) / SR:6.2f}s  peak={m:.2f}")


def band(x, lo=None, hi=None):
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    mask = np.ones_like(f)
    if lo is not None:
        mask *= 1.0 / (1.0 + np.exp(-(f - lo) / (lo * 0.10 + 1.0)))
    if hi is not None:
        mask *= 1.0 / (1.0 + np.exp((f - hi) / (hi * 0.08 + 1.0)))
    return np.fft.irfft(X * mask, n)


def trim_silence(x, floor=0.012, pad=0.06):
    env = np.abs(x)
    idx = np.flatnonzero(env > floor)
    if len(idx) == 0:
        return x
    a = max(0, idx[0] - int(pad * SR))
    b = min(len(x), idx[-1] + int(pad * SR))
    return x[a:b]


def fade(x, fin=0.008, fout=0.02):
    x = x.copy()
    n1, n2 = int(fin * SR), int(fout * SR)
    if n1 > 0:
        x[:n1] *= np.linspace(0, 1, n1)
    if n2 > 0:
        x[-n2:] *= np.linspace(1, 0, n2)
    return x


def mechanical_voice(x):
    """Restrained mechanical timbre: band-limited, light ring modulation, short metallic tail."""
    x = trim_silence(x)
    x = band(x, lo=190, hi=6200)
    t = np.arange(len(x)) / SR
    x = x * (0.93 + 0.07 * np.sin(2 * np.pi * 38 * t))
    # small metallic reflections
    d1, d2 = int(0.011 * SR), int(0.023 * SR)
    y = x.copy()
    y[d1:] += 0.20 * x[:-d1]
    y[d2:] += 0.10 * x[:-d2]
    # gentle soft-clip for a cool vocal presence
    y = np.tanh(y * 1.25) / 1.25
    return fade(y, 0.01, 0.03)


def pitch_shift(x, semitones):
    ratio = 2 ** (semitones / 12.0)
    n = int(len(x) / ratio)
    if n <= 1:
        return x[:1]
    return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)


def glitch_voice(x):
    """Turns the last request line into a damaged, stuttering transmission."""
    x = mechanical_voice(x)
    frame = int(0.055 * SR)
    out = []
    head_frames = int(len(x) * 0.36) // frame
    out.append(x[: head_frames * frame])
    rest = x[head_frames * frame:]
    r = np.random.default_rng(77)
    i = 0
    step = 0
    while i + frame <= len(rest):
        seg = rest[i:i + frame]
        step += 1
        roll = r.random()
        if step % 7 == 3:
            # drop
            out.append(np.zeros(frame))
        elif step % 5 == 1:
            # repeat syllable with slight dropouts and band narrowing
            crushed = np.round(band(seg, lo=520, hi=2700) * 22) / 22
            out.append(crushed)
            out.append(seg * 0.85)
            if roll > 0.5:
                out.append(seg[: frame // 2] * 0.7)
                out.append(np.zeros(frame // 2))
        elif roll > 0.78:
            out.append(seg * 0.6 + (r.random(len(seg)) - 0.5) * 0.08)
        else:
            out.append(seg)
        i += frame
    body = np.concatenate(out)[: int(2.4 * SR)]
    # final dying repetition with falling pitch and increasing dropout
    tail_src = rest[-int(0.22 * SR):]
    tail = []
    for k, st in enumerate([0, -2.0, -4.5]):
        piece = pitch_shift(tail_src, st)
        gap = int(0.07 * SR)
        tail.append(piece * (0.85 - 0.14 * k))
        tail.append(np.zeros(gap))
    tail = np.concatenate(tail)
    tail = band(tail, lo=300, hi=3200)
    t = np.arange(len(tail)) / SR
    tail *= np.clip(1.05 - t / (len(tail) / SR) * 0.85, 0.15, 1.0)
    y = np.concatenate([body, tail])[: int(3.55 * SR)]
    return fade(y, 0.005, 0.10)


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def noise(dur, r=None):
    return (r or rng).standard_normal(int(dur * SR))


def env_ad(t, a, d, power=1.0):
    return np.minimum(1.0, t / max(a, 1e-4)) * np.exp(-np.maximum(0, t - a) / d) ** power


def save_sfx(name, x, peak=0.8):
    write_wav(name, x, peak)


# ---------------- voices ----------------
voice_ids = [f"{lang}_{i:02d}" for lang in ("zh", "en") for i in range(1, 9)]
for vid in voice_ids:
    v = mechanical_voice(read_wav(os.path.join(RAW, vid + ".wav")))
    write_wav(f"voice_{vid}", v, 0.84)
    if vid.endswith("_07"):
        g = glitch_voice(read_wav(os.path.join(RAW, vid + ".wav")))
        write_wav(f"voice_{vid}_glitch", g, 0.84)

# ---------------- sound effects ----------------

# 0-4s low-frequency startup hum
t = t_axis(4.2)
f0 = 46 + 10 * np.clip(t / 2.4, 0, 1) ** 1.4
phase = 2 * np.pi * np.cumsum(f0) / SR
hum = 0.55 * np.sin(phase) + 0.28 * np.sin(2 * phase + 0.4) + 0.12 * np.sin(3 * phase + 1.1)
rumble = band(noise(4.2), lo=35, hi=220) * 0.22 * (0.6 + 0.4 * np.sin(2 * np.pi * 0.35 * t))
swell = np.clip(t / 1.4, 0, 1) ** 1.5 * np.clip((4.2 - t) / 1.0, 0, 1)
save_sfx("sfx_boot_hum", (hum + rumble) * swell, 0.62)

# short electronic confirm beeps (two)
t = t_axis(0.42)
beep = np.sin(2 * np.pi * 1320 * t) * env_ad(t, 0.004, 0.05)
t2 = t_axis(0.3)
b2 = np.sin(2 * np.pi * 1760 * t2) * env_ad(t2, 0.004, 0.06)
confirm = np.concatenate([beep, np.zeros(int(0.05 * SR)), b2])
save_sfx("sfx_beep", band(confirm, hi=6000), 0.5)

# glass screen unfolding shimmer
dur = 2.2
t = t_axis(dur)
sweep_phase = 2 * np.pi * np.cumsum(np.linspace(700, 3200, len(t))) / SR
shimmer = np.sin(sweep_phase) * np.clip(t / 1.2, 0, 1) * np.exp(-np.maximum(0, t - 0.9) * 2.2) * 0.4
air = band(noise(dur), lo=1200, hi=7500) * np.clip(t / 0.5, 0, 1) * np.clip((dur - t) / 0.9, 0, 1) * 0.35
pings = np.zeros(len(t))
for k, (start, freq) in enumerate([(0.35, 2349), (0.72, 2960), (1.08, 3520), (1.42, 4186)]):
    s = int(start * SR)
    tt = np.arange(len(t) - s) / SR
    pings[s:] += np.sin(2 * np.pi * freq * tt) * env_ad(tt, 0.003, 0.22) * (0.28 - 0.04 * k)
save_sfx("sfx_screen_open", band(shimmer + air + pings, hi=8500), 0.55)

# crimson alarm: two-tone klaxon, loop-friendly
dur = 4.8
t = t_axis(dur)
period = 0.42
cycle = (t % (period * 2)) / period
freq = np.where(cycle < 1.0, 690.0, 520.0)
ph = 2 * np.pi * np.cumsum(freq) / SR
klax = np.zeros_like(t)
for h in range(1, 7):
    klax += np.sin(h * ph) / (h ** 1.25) * (1 if h % 2 else 0.55)
pulse = 0.72 + 0.28 * np.sin(2 * np.pi * (1 / (period * 2)) * t) ** 2
alarm = band(klax * pulse, lo=380, hi=3200) * np.clip(t / 0.08, 0, 1) * np.clip((dur - t) / 0.25, 0, 1)
save_sfx("sfx_alarm", alarm, 0.5)

# glitch burst
dur = 0.55
t = t_axis(dur)
g = band(noise(dur), lo=400, hi=6000)
gate = (np.sin(2 * np.pi * 31 * t) > -0.25).astype(np.float64)
g = np.round(g * 9) / 9 * gate
save_sfx("sfx_glitch_burst", g * np.clip((dur - t) / 0.12, 0, 1), 0.62)

# warm reformation pad with page flips
dur = 7.0
t = t_axis(dur)
chord = np.zeros_like(t)
for f, amp, det in [(146.83, 0.5, 0.0), (220.0, 0.42, 0.35), (293.66, 0.4, -0.3), (369.99, 0.3, 0.45), (440.0, 0.24, -0.25), (587.33, 0.16, 0.2)]:
    chord += amp * np.sin(2 * np.pi * (f + det) * t + 0.3 * np.sin(2 * np.pi * 0.17 * t))
pad = band(noise(dur), lo=300, hi=2400) * 0.05
swell = np.clip(t / 2.6, 0, 1) ** 1.3 * np.clip((dur - t) / 1.4, 0, 1)
warm = (chord * 0.32 + pad) * swell
flips = np.zeros(len(t))
for start in (1.6, 3.1, 4.5, 5.6):
    s = int(start * SR)
    fd = 0.32
    ft = np.arange(int(fd * SR)) / SR
    swish = band(noise(fd), lo=1100, hi=6000) * np.sin(np.pi * ft / fd) ** 2 * 0.22
    flips[s:s + len(swish)] += swish[: len(t) - s]
save_sfx("sfx_reform_pad", warm + flips, 0.62)

# single page flip
fd = 0.3
ft = t_axis(fd)
save_sfx("sfx_pageflip", band(noise(fd), lo=1200, hi=6500) * np.sin(np.pi * ft / fd) ** 2, 0.45)

# clear tone that gradually detunes into dissonance
dur = 7.6
t = t_axis(dur)
u = t / dur
detune = (u ** 1.7) * 165.0  # cents drift
phase_a = 2 * np.pi * np.cumsum(440 * 2 ** (detune / 1200.0)) / SR
phase_b = 2 * np.pi * np.cumsum(440 * 1.4983 * 2 ** ((detune + 42 * u) / 1200.0)) / SR
phase_c = 2 * np.pi * np.cumsum(659.25 * 2 ** ((-detune * 0.6) / 1200.0)) / SR
tone = np.sin(phase_a) * 0.45 + np.sin(phase_b) * 0.3 + np.sin(phase_c) * 0.21 + 0.12 * np.sin(2 * phase_a) * u
tone *= (0.82 + 0.18 * np.sin(2 * np.pi * (2 + 6 * u) * t)) * np.clip(t / 0.3, 0, 1)
save_sfx("sfx_twist_tone", band(tone * np.clip((dur - t) / 0.4, 0, 1), lo=180, hi=5200), 0.5)

# low-frequency tearing while cracks spread
dur = 4.8
t = t_axis(dur)
rumble = band(noise(dur), lo=28, hi=140) * (0.7 + 0.3 * np.sin(2 * np.pi * 1.7 * t))
tear = np.zeros_like(t)
r = np.random.default_rng(9)
for start in np.arange(0.15, dur - 0.2, 0.31):
    s = int(start * SR)
    ld = 0.16
    lt = np.arange(int(ld * SR)) / SR
    crack = band(r.standard_normal(len(lt)), lo=500, hi=2600) * np.exp(-lt * 26) * (0.35 + 0.3 * r.random())
    tear[s:s + len(crack)] += crack[: len(t) - s]
save_sfx("sfx_crack_low", (rumble * 0.8 + tear) * np.clip(t / 0.3, 0, 1) * np.clip((dur - t) / 0.5, 0, 1), 0.7)

# dark hall ambience (loopable)
dur = 8.0
t = t_axis(dur)
drone = (0.42 * np.sin(2 * np.pi * 55 * t) + 0.3 * np.sin(2 * np.pi * 58.2 * t + 0.7) +
         0.18 * np.sin(2 * np.pi * 82.4 * t + 1.9))
wind = band(noise(dur), lo=140, hi=900) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.125 * t + 0.6))
ash = band(noise(dur), lo=2500, hi=7000) * 0.045 * (0.6 + 0.4 * np.sin(2 * np.pi * 0.25 * t))
loop = drone * 0.42 + wind * 0.24 + ash
x = np.arange(len(t))
loop *= 1.0 - np.clip((t - (dur - 0.05)) / 0.05, 0, 1)
save_sfx("sfx_dark_ambience", loop, 0.55)

# rebirth: dark start rising into gold/bright swell
dur = 10.0
t = t_axis(dur)
u = t / dur
rise = 0.34 * np.sin(2 * np.pi * np.cumsum(np.linspace(55, 130.8, len(t))) / SR) * (1 - u) ** 0.6
shim = np.zeros_like(t)
for k, f in enumerate([523.25, 659.25, 783.99, 1046.5]):
    start = 1.2 + k * 1.15
    s = int(start * SR)
    tt = np.arange(len(t) - s) / SR
    shim[s:] += np.sin(2 * np.pi * f * tt + 0.2 * np.sin(2 * np.pi * 0.6 * tt)) * env_ad(tt, 0.5, 3.4) * (0.22 - k * 0.02)
warm = np.zeros_like(t)
for k, f in enumerate([146.83, 220.0, 293.66, 369.99, 440.0]):
    warm += np.sin(2 * np.pi * (f + 0.2 * k) * t) * 0.2
warm *= np.clip((t - 2.5) / 4.0, 0, 1) ** 1.4
chimes = np.zeros_like(t)
for start, f in [(6.0, 1174.7), (6.8, 1480.0), (7.5, 1760.0), (8.2, 2349.3)]:
    s = int(start * SR)
    tt = np.arange(len(t) - s) / SR
    chimes[s:] += np.sin(2 * np.pi * f * tt) * env_ad(tt, 0.004, 0.7) * 0.16
tail = np.clip((dur - t) / 1.6, 0, 1)
save_sfx("sfx_rebirth_sweep", (rise + shim + warm + chimes + band(noise(dur), lo=400, hi=5000) * np.clip((t - 3) / 5, 0, 1) * 0.05) * tail, 0.7)

# UI click
cd = 0.07
ct = t_axis(cd)
save_sfx("sfx_ui_click", np.sin(2 * np.pi * 990 * ct) * np.exp(-ct * 90), 0.4)

# looping IRIS static for the polluted hall (volume is scaled by pollution at runtime)
dur = 6.0
t = t_axis(dur)
hiss = band(noise(dur), lo=650, hi=5200) * 0.55
gate = (np.sin(2 * np.pi * (17.0 / dur) * t) > 0.86).astype(np.float64)
crackle = band(noise(dur), lo=1500, hi=7000) * gate * 0.6
hum = 0.22 * np.sin(2 * np.pi * 98 * t) * (0.6 + 0.4 * np.sin(2 * np.pi * t / dur * 3))
wob = 0.72 + 0.28 * np.sin(2 * np.pi * t / dur * 2 + 0.4)
sig = (hiss + crackle + hum) * wob
edge = int(0.15 * SR)
ramp = np.linspace(0.0, 1.0, edge)
sig[:edge] *= ramp
sig[-edge:] *= ramp[::-1]
save_sfx("sfx_iris_noise", sig, 0.5)
print("done")
