"""Cuts the crash, bump and scrape sounds out of real recordings (Freesound, see CREDITS.txt in
Resources/PocketPet/CarAudio). Usage: crash_audio.py <folder of mono 44.1k wavs named by Freesound id> <Resources/PocketPet>

  crash_0..2  a hard hit: metal, trim and glass      thud_0..3  a smaller knock, panels and bumpers
  scrape      sheet metal dragging, a seamless loop"""
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt

SRC, OUT = sys.argv[1], sys.argv[2]
R = 44100

def load(i, a=0, b=None):
    r, x = wavfile.read(f"{SRC}/{i}.wav"); assert r == R
    return x[int(a * R):None if b is None else int(b * R)].astype(np.float64) / 32768
def hp(x, f, n=2): return sosfiltfilt(butter(n, f / (R / 2), "high", output="sos"), x)
def lp(x, f, n=2): return sosfiltfilt(butter(n, f / (R / 2), output="sos"), x)
def fade(x, i=0.002, o=0.2):
    x = x.copy(); a, b = int(i * R), min(int(o * R), len(x) // 2)
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return x
def norm(x): return x / np.abs(x).max()
def mix(*parts):
    y = np.zeros(max(len(x) + int(t * R) for x, t, _ in parts))
    for x, t, g in parts: y[int(t * R):int(t * R) + len(x)] += norm(x) * g
    return y
def save(name, x, peak=0.9):
    p = f"{OUT}/CarAudio/{name}.wav"; os.makedirs(os.path.dirname(p), exist_ok=True)
    wavfile.write(p, R, (np.clip(np.tanh(norm(x) * 1.3) / np.tanh(1.3) * peak, -1, 1) * 32767).astype(np.int16))
    print(f"  {name} {len(x) / R:.2f} s")
def start(i, a, b, dur, out=0.25):
    """From just before the first hard knock in a..b."""
    x = hp(load(i, a, b + dur), 35); w = 128
    e = np.array([np.abs(x[k:k + w]).max() for k in range(0, int((b - a) * R), w)])
    s = max(0, int(np.argmax(e > e.max() * 0.5)) * w - int(0.004 * R)); return fade(x[s:s + int(dur * R)], 0.002, out)

# The weight of a car behind the clatter: the low end of a big metal crash.
low = lp(start("40158", 0.3, 0.8, 0.5), 160)
save("crash_0", mix((start("270298", 13.0, 13.5, 2.3, 0.6), 0, 1), (low, 0, 0.5)))
save("crash_1", mix((start("592388", 0, 0.2, 2.0, 0.6), 0, 0.9), (low, 0, 0.7)))
save("crash_2", mix((start("40158", 1.3, 1.7, 1.3, 0.5), 0, 0.9), (start("592388", 0.6, 0.9, 1.2, 0.5), 0.05, 0.45), (low, 0, 0.6)))
for n, (i, a, b) in enumerate((("587443", 4.6, 5.0), ("587443", 7.8, 8.1), ("40158", 2.8, 3.1), ("587443", 13.9, 14.2))):
    save(f"thud_{n}", mix((lp(start(i, a, b, 0.55, 0.35), 2600), 0, 0.8), (low, 0, 0.8)), 0.8)

# Dragging: every stroke of the scrape, evened out and laid over each other so it never stops.
x = hp(load("656207", 0, 26), 250); e = np.sqrt(np.convolve(x * x, np.ones(2205) / 2205, "same")); on = e > e.max() * 0.08
edges = np.flatnonzero(np.diff(np.r_[0, on.astype(int), 0])); strokes = [x[a:b] / np.maximum(e[a:b], e.max() * 0.08) for a, b in zip(edges[::2], edges[1::2]) if b - a > 0.35 * R]
n = int(3.2 * R); y = np.zeros(n); hop = n / len(strokes)
for lap in range(3):
    for k, s in enumerate(strokes):
        s = s * np.hanning(len(s)) ** 0.5; np.add.at(y, (int((k + lap / 3) * hop) + lap * 7919 + np.arange(len(s))) % n, s * (1 - 0.15 * lap))
print(f"  {len(strokes)} strokes"); save("scrape", y + 0.8 * lp(y, 900), 0.6)
