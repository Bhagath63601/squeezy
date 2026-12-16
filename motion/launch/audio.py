# Writes out/audio.wav: an airy pad and plucks with UI sounds timed to index.html. Needs numpy.
import numpy as np, wave, os
SR = 48000; DUR = 26.0; N = int(SR * DUR)
rng = np.random.default_rng(7)
L = np.zeros(N); R = np.zeros(N)

def add(sig, start, gain=1.0, pan=0.0):
    i = int(start * SR); j = min(N, i + len(sig))
    if i >= N or i < 0: return
    s = sig[: j - i] * gain
    L[i:j] += s * np.sqrt(0.5 * (1 - pan)); R[i:j] += s * np.sqrt(0.5 * (1 + pan))

def env(n, a, d):
    x = np.arange(n) / SR
    return np.minimum(1, x / a) * np.exp(-x / d)

def click(freq=2400, dur=0.05, bright=0.5):
    n = int(dur * SR); x = np.arange(n) / SR
    body = np.sin(2 * np.pi * freq * x) * env(n, 0.0005, 0.008)
    tick = rng.standard_normal(n) * env(n, 0.0002, 0.002) * bright
    low = np.sin(2 * np.pi * 180 * x) * env(n, 0.001, 0.012) * 0.6
    return body + tick + low

def thock():  # a key press
    n = int(0.12 * SR); x = np.arange(n) / SR
    f = 320 * np.exp(-x * 30) + 140
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(n, 0.001, 0.03) + rng.standard_normal(n) * env(n, 0.0003, 0.004) * 0.4

def pluck(freq, dur=0.9):
    n = int(dur * SR); x = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * freq * k * x) / k ** 1.6 for k in (1, 2, 3, 4))
    return s * env(n, 0.004, 0.22)

def whoosh(dur=0.35):
    n = int(dur * SR); noise = rng.standard_normal(n)
    sm = np.convolve(noise, np.ones(30) / 30, mode='same')
    return (noise - sm) * np.sin(np.pi * np.linspace(0, 1, n)) ** 2 * 0.35

def midi(m): return 440 * 2 ** ((m - 69) / 12)

# Airy pad, one chord every 2 s
chords = [[53, 60, 64, 67, 72], [57, 60, 64, 67, 71], [50, 57, 60, 64, 69], [46, 53, 57, 62, 65], [48, 55, 60, 64, 69],
          [53, 60, 64, 67, 72], [57, 60, 64, 67, 71], [46, 53, 57, 62, 65], [48, 55, 60, 64, 67], [53, 60, 64, 67, 72],
          [50, 57, 60, 64, 69], [46, 53, 57, 62, 65], [53, 60, 64, 67, 72], [53, 60, 64, 67, 72]]
pad = np.zeros(N)
for ci, ch in enumerate(chords):
    n = int(2.6 * SR); x = np.arange(n) / SR
    e = np.minimum(1, x / 0.5) * np.minimum(1, np.maximum(0, (2.6 - x) / 0.6))
    s = np.zeros(n)
    for m in ch:
        f = midi(m + 12)
        s += np.sin(2 * np.pi * f * x) + 0.6 * np.sin(2 * np.pi * f * 1.003 * x + 1) + 0.15 * np.sin(2 * np.pi * 2 * f * x)
    i = int(ci * 2.0 * SR); j = min(N, i + n)
    if i < N: pad[i:j] += (s * e)[: j - i]
pad *= 0.010
L += pad; R += np.roll(pad, 240)

# Plucked arpeggio, 8th notes at 120 bpm; it rests under the end card's reveal
for k in range(int(DUR / 0.25)):
    tt = k * 0.25
    if tt > 25.2 or 22.9 < tt < 23.5: continue
    ch = chords[min(len(chords) - 1, int(tt // 2))]
    note = ch[[0, 2, 4, 3, 1, 4, 2, 3][k % 8]] + 24
    add(pluck(midi(note)), tt, 0.026 if k % 2 else 0.038, pan=0.35 if k % 2 else -0.35)

# Micro-beat every second, shaker on the off-beats
for k in range(26):
    n = int(0.25 * SR); x = np.arange(n) / SR
    f = 110 * np.exp(-x * 18) + 48
    add(np.sin(2 * np.pi * np.cumsum(f) / SR) * env(n, 0.002, 0.07), k, 0.26 if k < 23 else 0.16)
for k in range(52):
    n = int(0.06 * SR); sh = rng.standard_normal(n); sh = sh - np.convolve(sh, np.ones(6) / 6, mode='same')
    add(sh * env(n, 0.003, 0.015), k * 0.5 + 0.25, 0.045, pan=0.2)

# ---- UI sounds, timed to index.html ----
for t0, words in [(0.15, 3), (1.65, 2), (12.25, 3), (17.55, 4), (21.75, 4)]:       # headlines
    add(whoosh(0.4), t0 - 0.1, 0.12)
    for i in range(words): add(click(3800 - i * 200, 0.03, 0.3), t0 + i * 0.09, 0.07, pan=-0.2 + i * 0.12)
for tt in [2.75, 13.55]: add(whoosh(0.45), tt - 0.1, 0.13)                            # window in
for tt in [4.0, 7.85, 9.35, 10.0, 14.2, 17.25]: add(click(2600, 0.06, 0.6), tt, 0.5)   # taps
for tt in [4.2, 13.95, 14.1, 18.3, 18.45]: add(thock(), tt + 0.05, 0.35)              # keys
for t0, n, g in [(5.3, 6, 0.17), (15.1, 8, 0.17), (17.75, 6, 0.08), (17.95, 8, 0.08)]: # donut slices
    for i in range(n): add(click(1700 + i * 160, 0.04, 0.25), t0 + i * 0.045, g, pan=-0.4 + i * 0.8 / n)
for tt in [6.2, 7.1, 15.75, 16.3, 16.75]: add(click(4400, 0.025, 0.2), tt, 0.09)      # hover
for k in range(int((20.5 - 18.6) * 4.2)): add(click(5000, 0.02, 0.2), 18.6 + k / 4.2, 0.05, pan=(-0.3 if k % 2 else 0.3))
for tt in [3.4, 5.3, 8.15, 13.6, 15.05]: add(click(3400, 0.04, 0.3), tt, 0.12)       # caption pills
for i in range(8): add(click(2000 + i * 130, 0.035, 0.18), 8.35 + i * 0.06, 0.11)    # size chips
for i in range(12): add(click(2400 + i * 110, 0.03, 0.15), 10.05 + i * 0.05, 0.10)   # progress squares
for m in [84, 88, 91]: add(pluck(midi(m), 0.8), 10.85, 0.035, pan=0.3)               # result
for m in [79, 84]: add(pluck(midi(m), 0.7), 11.55, 0.03)                             # new file
for m in [81, 84, 88]: add(pluck(midi(m), 0.8), 17.0, 0.035, pan=-0.3)
add(whoosh(0.5), 20.5, 0.14)                                                          # grid
for i in range(9): add(click(1800 + i * 150, 0.03, 0.2), 20.6 + i * 0.04, 0.06)
add(whoosh(0.7), 22.85, 0.16)                                                         # end card
for i in range(4): add(click(3000, 0.03, 0.3), 23.15 + i * 0.05, 0.08)
for m in [65, 72, 76, 79, 84]: add(pluck(midi(m), 2.6), 23.45, 0.05)
for i in range(7): add(click(4200, 0.02, 0.25), 23.7 + i * 0.06, 0.05)

mix = np.stack([L, R], 1)
fade = np.ones(N); fo = int(1.2 * SR); fade[-fo:] = np.linspace(1, 0, fo); fade[:240] = np.linspace(0, 1, 240)
mix *= fade[:, None]
mix = np.tanh(mix * 1.4) / np.tanh(1.4)
mix *= 0.89 / np.max(np.abs(mix))
os.makedirs('out', exist_ok=True)
with wave.open('out/audio.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((mix * 32767).astype(np.int16).tobytes())
print('wrote out/audio.wav')
