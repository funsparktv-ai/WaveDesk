"""Makes the background music, one track per scene, from nothing but maths. Needs numpy, scipy and ffmpeg.
Usage: python music.py [name ...]   writes music/<name>.m4a"""
import os, subprocess, sys, tempfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, sosfilt

SR = 44100
rng = np.random.default_rng(7)
hz = lambda m: 440.0 * 2 ** ((np.asarray(m, float) - 69) / 12)
T = lambda d: np.arange(int(d * SR)) / SR


def filt(x, f, kind="low", order=2):
    return sosfilt(butter(order, np.asarray(f) / (SR / 2), kind, output="sos"), x, axis=0)


def env(n, a, r, curve=1.0):
    e = np.ones(n); a, r = min(int(a * SR), n), min(int(r * SR), n)
    if a: e[:a] = np.linspace(0, 1, a) ** curve
    if r: e[-r:] *= np.linspace(1, 0, r) ** 1.5
    return e


def keys(m, d, v=1.0, bright=1.0):            # electric piano
    t = T(d + 1.2); f = hz(m)
    x = np.sin(2 * np.pi * f * t + 1.1 * bright * v * np.exp(-t * 3.2) * np.sin(2 * np.pi * f * t) + 0.16 * bright * v * np.exp(-t * 14) * np.sin(2 * np.pi * f * 14 * t))
    return v * x * np.exp(-t * (0.9 + f / 900)) * env(len(t), 0.004, 0.9)


def piano(m, d, v=1.0):
    t = T(d + 1.6); f = hz(m); x = np.zeros(len(t))
    for k in range(1, 9):
        fk = f * k * np.sqrt(1 + 0.0004 * k * k)
        if fk < 15000: x += np.sin(2 * np.pi * fk * t + k) * np.exp(-t * (0.55 + 0.42 * k + f / 1100)) / k ** (1.35 + 0.7 * (1 - v))
    n = rng.standard_normal(len(t)) * np.exp(-t * 90) * 0.05
    return v * (x + filt(n, 2500)) * env(len(t), 0.002, 1.2) * 0.7


def bell(m, d, v=1.0):
    t = T(d + 2.2); f = hz(m)
    return v * (np.sin(2 * np.pi * f * t) + 0.4 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 3) + 0.2 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 7)) * np.exp(-t * 1.7) * env(len(t), 0.003, 1.0) * 0.5


def saw(f, t, ph=0.0):
    p = (f * t + ph) % 1.0; dt = f / SR; x = 2 * p - 1
    a = p < dt; x[a] -= 2 * (p[a] / dt) - (p[a] / dt) ** 2 - 1; b = p > 1 - dt; q = (p[b] - 1) / dt; x[b] -= q * q + 2 * q + 1
    return x


def pad(notes, d, cut=900, a=1.2, r=1.8):      # wide, soft strings (stereo)
    t = T(d + r); o = np.zeros((len(t), 2))
    for m in notes:
        for det, pan in ((-0.09, 0.15), (-0.03, 0.75), (0.04, 0.35), (0.10, 0.85)):
            x = saw(hz(m + det), t, rng.random()); o[:, 0] += x * (1 - pan); o[:, 1] += x * pan
    return filt(o, cut, order=3) * env(len(t), a, r)[:, None] / len(notes) * 0.30


def bass(m, d, v=1.0, drive=1.4):
    t = T(d + 0.06); f = hz(m); return v * np.tanh(drive * (np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t))) * env(len(t), 0.006, 0.07) * np.exp(-t * 0.7) * 0.6


def kick(v=1.0, low=48, d=0.32):
    t = T(d); return v * np.sin(2 * np.pi * (low * t + 26 * (1 - np.exp(-t * 34)) / 8)) * np.exp(-t * 11) * env(len(t), 0.001, 0.05)


def snare(v=1.0, tone=185, d=0.22, bright=5200):
    t = T(d); n = filt(rng.standard_normal(len(t)), [900, bright], "band"); return v * (0.75 * n * np.exp(-t * 20) + 0.35 * np.sin(2 * np.pi * tone * t) * np.exp(-t * 26)) * env(len(t), 0.001, 0.03)


def hat(v=1.0, d=0.05):
    t = T(d); return v * filt(rng.standard_normal(len(t)), 7000, "high") * np.exp(-t * 75) * 0.34


class Song:
    def __init__(self, secs): self.n = int(secs * SR); self.x = np.zeros((self.n + SR * 8, 2)); self.wet = np.zeros_like(self.x)

    def add(self, y, at, g=1.0, pan=0.5, wet=0.2):
        i = max(0, int(at * SR)); y = np.column_stack((y * np.sqrt(1 - pan), y * np.sqrt(pan))) * 1.2 if y.ndim == 1 else y; y = y[: len(self.x) - i] * g
        self.x[i:i + len(y)] += y; self.wet[i:i + len(y)] += y * wet

    def done(self, name, size=2.2, dark=4200, lufs=-19, wow=0.0, fade=3.5):
        t = T(size); ir = filt(rng.standard_normal((len(t), 2)) * np.exp(-t * 6.0 / size)[:, None], dark); ir[: int(0.012 * SR)] = 0; ir /= np.sqrt((ir ** 2).sum(0))
        w = np.column_stack([fftconvolve(self.wet[:, c], ir[:, c])[: len(self.x)] for c in (0, 1)]); x = filt(self.x + w * 0.9, 28, "high")[: self.n]
        if wow:                                 # a slightly wobbly tape
            k = np.arange(self.n); d = wow * SR * (0.0016 * np.sin(2 * np.pi * 0.55 * k / SR) + 0.0003 * np.sin(2 * np.pi * 6.1 * k / SR)) + 100; x = np.column_stack([np.interp(k - d, k, x[:, c]) for c in (0, 1)])
        x *= env(self.n, 0.02, fade)[:, None]; x = np.tanh(x / np.abs(x).max() * 1.35); x *= 0.80 / np.abs(x).max()
        os.makedirs("music", exist_ok=True); tmp = os.path.join(tempfile.gettempdir(), f"wavedesk-{name}.wav"); wavfile.write(tmp, SR, (x * 32767).astype(np.int16)); out = f"music/{name}.m4a"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", tmp, "-af", f"loudnorm=I={lufs}:TP=-2:LRA=11", "-ar", str(SR), "-c:a", "aac", "-b:a", "112k", "-movflags", "+faststart", "-metadata", f"title=WaveDesk {name}", out], check=True); os.remove(tmp)
        print(name, round(self.n / SR), "s", os.path.getsize(out) // 1024, "KB", flush=True)


def lofi():
    bpm = 74; b = 60 / bpm; bars = 32; s = Song(bars * 4 * b)
    ch = [([50, 57, 60, 64, 65], 38), ([53, 57, 59, 64, 67], 43), ([52, 55, 59, 62, 64], 36), ([52, 55, 57, 60, 64], 33), ([50, 57, 60, 64, 65], 38), ([53, 56, 59, 62, 64], 43), ([52, 55, 59, 62, 67], 36), ([49, 55, 58, 61, 64], 33)]
    riff = [(0.0, 76), (0.75, 74), (1.5, 72), (2.5, 69)], [(0.5, 67), (1.5, 69), (2.0, 72)], [(0.0, 74), (1.0, 71), (1.75, 67), (3.0, 64)], [(0.5, 72), (1.25, 76), (2.0, 69)]
    sw = lambda q: q + (0.085 if abs(q * 2 % 2 - 1) < 0.01 else 0)
    for i in range(bars):
        t = i * 4 * b; n, root = ch[i % 8]; soft = i < 4 or i >= 28
        for hit, v in ((0, 0.55), (sw(1.5), 0.34), (2.75, 0.26)):
            for j, m in enumerate(n): s.add(keys(m, b * 1.4, v * rng.uniform(0.85, 1.05), 0.8), t + hit * b + j * 0.013 + rng.uniform(0, 0.008), 0.42, 0.35 + 0.07 * j, 0.28)
        if i >= 2:
            for hit, m, v in ((0, root, 0.95), (1.75, root, 0.6), (2.5, root + 7 if i % 2 else root + 12, 0.65)): s.add(bass(m, b * (0.9 if hit else 1.5), v), t + hit * b, 0.72, 0.5, 0.02)
        if not soft or 2 <= i < 4:
            for hit in (0, 2.5) + ((1.25,) if i % 4 == 3 else ()): s.add(kick(0.9 if hit == 0 else 0.7), t + hit * b + 0.012, 0.95, 0.5, 0.02)
        if not soft:
            for hit in (1, 3): s.add(snare(0.62, 178, 0.2, 3600), t + hit * b + 0.022, 0.62, 0.52, 0.16)
            for k in range(8): s.add(hat(rng.uniform(0.35, 0.75) * (1 if k % 2 else 0.7)), t + sw(k / 2) * b + rng.uniform(0, 0.012), 0.42, 0.66, 0.05)
        if i >= 8 and i % 8 < 6 and i < 30:
            for q, m in riff[i % 4]:
                if rng.random() < 0.88: s.add(bell(m, b, 0.55) if i >= 20 else keys(m + 0, b, 0.55, 1.3), t + q * b + rng.uniform(0, 0.015), 0.40, 0.42, 0.42)
    k = np.zeros(s.n)                          # dust on the record
    p = rng.integers(0, s.n - 60, int(s.n / SR * 9)); k[p] = rng.uniform(-1, 1, len(p)) ** 3; k = filt(k, [1200, 7000], "band") * 0.5 + filt(rng.standard_normal(s.n), [300, 5000], "band") * 0.0035
    s.x = filt(s.x, 6800); s.add(k, 0, 0.55, 0.5, 0); s.done("lofi", 1.5, 3000, wow=1.0)


def chill():
    bar = 6.0; ch = [[39, 55, 58, 62, 65], [36, 55, 58, 63, 67], [44, 56, 60, 63, 67], [46, 56, 60, 62, 65], [39, 58, 62, 65, 70], [43, 58, 62, 65, 67], [44, 60, 63, 67, 70], [46, 58, 63, 65, 68]] * 2; s = Song(len(ch) * bar)
    for i, c in enumerate(ch):
        t = i * bar; s.add(pad(c[1:], bar, 760 + 260 * np.sin(i * 0.8), 2.4, 3.2), t, 0.9, wet=0.5); q = T(bar + 1.5); s.add(np.sin(2 * np.pi * hz(c[0]) * q) * env(len(q), 1.2, 2.0), t, 0.24, 0.5, 0.1)
        for k in range(5):
            if i and rng.random() < 0.72: s.add(piano(c[1 + rng.integers(0, 4)] + 12 * rng.integers(1, 3), 2.5, rng.uniform(0.25, 0.5)), t + (k * 1.2 + rng.choice([0, 0.3])), 0.34, rng.uniform(0.25, 0.75), 0.9)
        if i % 2: s.add(bell(c[3] + 24, 3, 0.3), t + 3.0, 0.22, rng.uniform(0.2, 0.8), 1.0)
    n = filt(rng.standard_normal((s.n, 2)), [180, 1500], "band"); k = np.arange(s.n) / SR; s.x[: s.n] += n * (0.018 + 0.016 * np.sin(2 * np.pi * k / 11 + 1))[:, None]; s.done("chill", 4.5, 3400, fade=5)


def gaming():
    bpm = 102; b = 60 / bpm; bars = 40; s = Song(bars * 4 * b); ch = [([57, 60, 64, 69], 33), ([53, 57, 60, 65], 29), ([55, 60, 64, 67], 36), ([55, 59, 62, 67], 31)]
    lead = [(0, 76, 1.5), (1.5, 74, 0.5), (2, 72, 1), (3, 69, 1)], [(0, 72, 1.5), (1.5, 69, 0.5), (2, 65, 2)], [(0, 67, 1), (1, 72, 1), (2, 76, 1.5), (3.5, 77, 0.5)], [(0, 74, 2.5), (3, 71, 1)]
    duck = np.ones(len(s.x)); dn = int(0.26 * SR); shape = 0.35 + 0.65 * np.linspace(0, 1, dn) ** 0.8; body = Song(bars * 4 * b)
    for i in range(bars):
        t = i * 4 * b; n, r = ch[(i // 2) % 4] if i < 32 else ch[i % 4]; full = 8 <= i < 38
        body.add(pad(n, 4 * b, 700 + 45 * min(i, 30), 0.10, 0.5), t, 0.80, wet=0.35)
        if i >= 4:
            for k in range(16):
                if k % 4: q = T(b / 4 + 0.03); m = r + (12 if k % 4 == 2 else 0); body.add(filt(saw(hz(m), q) * env(len(q), 0.003, 0.05), 340 + 14 * i) * np.exp(-q * 5), t + k * b / 4, 0.62, 0.5, 0.02)
        for k in range(16):
            m = (n + [n[0] + 12, n[1] + 12])[[0, 2, 1, 3, 4, 3, 5, 2][k % 8]] + 12; q = T(0.34); g = 0.10 + 0.10 * min(1, i / 10); y = filt(saw(hz(m), q) + 0.5 * saw(hz(m + 0.08), q), 1500 + 900 * np.sin(i * 0.3 + k * 0.1) ** 2) * np.exp(-q * 9) * env(len(q), 0.002, 0.05)
            body.add(y, t + k * b / 4, g, 0.25 + 0.5 * (k % 2), 0.45); body.add(y, t + k * b / 4 + 0.75 * b, g * 0.35, 0.75 - 0.5 * (k % 2), 0.4)
        if full:
            for k in range(4):
                at = t + k * b; s.add(kick(1.0, 50, 0.3), at, 1.0, 0.5, 0.02); j = int(at * SR); duck[j:j + dn] = np.minimum(duck[j:j + dn], shape[: len(duck) - j]); s.add(hat(0.8, 0.06), at + b / 2, 0.45, 0.58, 0.05)
                if k % 2: s.add(snare(0.9, 196, 0.26, 7000), at, 0.72, 0.5, 0.42)
        if 16 <= i < 38 and i % 2 < 2:
            for q0, m, d in lead[(i // 2) % 4 if i < 32 else i % 4]:
                q = T(d * b + 0.25); vib = 0.10 * np.sin(2 * np.pi * 5.4 * q) * np.clip(q * 2.5 - 0.5, 0, 1); f = hz(m + vib); ph = np.cumsum(f) / SR; y = np.tanh(1.2 * (np.sin(2 * np.pi * ph) + 0.45 * np.sin(4 * np.pi * ph) + 0.25 * np.sin(6 * np.pi * ph))) * env(len(q), 0.02, 0.22); body.add(filt(y, 3200), t + q0 * b, 0.20, 0.5, 0.55); body.add(filt(y, 2200), t + (q0 + 0.75) * b, 0.06, 0.3, 0.5)
    s.x += body.x * duck[:, None]; s.wet += body.wet * duck[:, None]; s.done("gaming", 1.9, 5200)


def anime():
    bpm = 82; b = 60 / bpm; bars = 32; s = Song(bars * 4 * b); ch = [([53, 60, 64, 69], 41), ([55, 59, 62, 67], 43), ([52, 59, 62, 67], 40), ([57, 60, 64, 67], 45), ([53, 57, 60, 64], 41), ([55, 60, 62, 67], 43), ([48, 60, 64, 67], 36), ([52, 58, 60, 64], 36)]
    mel = [(0, 72, 1.5), (1.5, 74, 0.5), (2, 76, 1.5), (3.5, 79, 0.5)], [(0, 74, 2), (2.5, 71, 0.5), (3, 74, 1)], [(0, 71, 1), (1, 74, 1), (2, 79, 1.5), (3.5, 78, 0.5)], [(0, 76, 3), (3, 72, 1)], [(0, 69, 1), (1, 72, 1), (2, 77, 1.5), (3.5, 76, 0.5)], [(0, 74, 1.5), (1.5, 72, 0.5), (2, 74, 1), (3, 79, 1)], [(0, 76, 3.2)], [(1, 72, 0.5), (1.5, 74, 0.5), (2, 76, 1), (3, 77, 1)]
    for i in range(bars):
        t = i * 4 * b; n, r = ch[i % 8]; big = 16 <= i < 30; v = 0.42 + 0.10 * (i >= 8) + 0.10 * big; arp = [r, n[1], n[2], n[3], n[1] + 12, n[3], n[2], n[1]]
        for k, m in enumerate(arp): s.add(piano(m, b, v * rng.uniform(0.75, 0.95) * (1.1 if k == 0 else 0.8)), t + k * b / 2 + rng.uniform(0, 0.010), 0.50, 0.38 + 0.03 * k, 0.38)
        if i >= 6: s.add(pad([m + (12 if m < 55 else 0) for m in n], 4 * b, 1100 + 700 * big, 0.9, 1.3), t, 0.55 + 0.35 * big, wet=0.5)
        if i >= 8:
            for q0, m, d in mel[i % 8]: s.add(piano(m, d * b, 0.62 + 0.12 * big), t + q0 * b + 0.006, 0.52, 0.55, 0.5); (s.add(bell(m + 12, d * b, 0.30), t + q0 * b, 0.26, 0.62, 0.8) if big else None)
        if big:
            s.add(bass(r - 12 if r > 40 else r, b * 1.9, 0.8, 1.0), t, 0.52, 0.5, 0.04); s.add(bass(r - 12 if r > 40 else r, b * 1.4, 0.6, 1.0), t + 2.5 * b, 0.48, 0.5, 0.04)
            for q0 in (0, 2.5): s.add(kick(0.8, 50), t + q0 * b, 0.75, 0.5, 0.06)
            for q0 in (1, 3): s.add(snare(0.5, 200, 0.22, 5200), t + q0 * b, 0.55, 0.5, 0.45)
            for k in range(8): s.add(hat(0.5 if k % 2 else 0.35), t + k * b / 2, 0.30, 0.64, 0.12)
    s.done("anime", 2.8, 5200, fade=5)


def waves():
    bar = 8.0; ch = [[45, 57, 61, 64, 68], [42, 57, 61, 64, 66], [38, 57, 61, 62, 66], [40, 56, 59, 62, 66], [45, 59, 61, 64, 69], [42, 57, 61, 64, 69], [38, 54, 57, 61, 66], [40, 56, 59, 64, 69]] * 2; s = Song(12 * bar); k = np.arange(s.n) / SR
    for i, c in enumerate(ch[:12]):
        t = i * bar; s.add(pad(c[1:], bar, 620 + 180 * np.sin(i), 3.0, 4.0), t, 0.75, wet=0.6); q = T(bar + 2); s.add(np.sin(2 * np.pi * hz(c[0]) * q) * env(len(q), 2.0, 3.0), t, 0.16, 0.5, 0.1)
        for j in range(3):
            if rng.random() < 0.6: s.add(keys(c[1 + rng.integers(0, 4)] + 12, 3, 0.35, 0.5), t + 1 + j * 2.3 + rng.uniform(0, 0.6), 0.26, rng.uniform(0.25, 0.75), 1.0)
    for per, ph, g, pan in ((9.7, 0.0, 0.30, 0.35), (13.1, 4.0, 0.26, 0.68)):      # surf rolling in and out
        n = rng.standard_normal(s.n); a = ((k + ph) % per) / per; swell = np.where(a < 0.38, (a / 0.38) ** 2.2, np.exp(-(a - 0.38) * 5.5)); y = filt(n, [110, 700], "band") * swell + filt(n, [900, 5200], "band") * swell ** 2.2 * 0.40; s.add(y, 0, g, pan, 0.12)
    s.done("waves", 4.0, 3000, fade=6)


if __name__ == "__main__":
    for n in sys.argv[1:] or ("waves", "anime", "gaming", "chill", "lofi"): globals()[n]()
