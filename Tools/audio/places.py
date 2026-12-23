"""Cuts the sounds of places, weather and Mochi out of real recordings (Freesound, all CC0, see CREDITS.txt in
Resources/PocketPet/Places). Usage: places.py <folder of mp3s named by Freesound id> <Resources/PocketPet/Places>
Loops are stereo: the tail is blended into the head, so nothing clicks when they start over."""
import os, subprocess, sys, tempfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt
SRC, OUT = sys.argv[1], sys.argv[2]; R = 44100; os.makedirs(OUT, exist_ok=True)

def load(i, a=0, b=None):
    with tempfile.TemporaryDirectory() as d:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"{SRC}/{i}.mp3", "-ar", str(R), "-ac", "2", "-c:a", "pcm_f32le", d + "/x.wav"], check=True)
        x = wavfile.read(d + "/x.wav")[1].astype(np.float64)
    return x[int(a * R):None if b is None else int(b * R)]
def cut(x, f, kind): return sosfiltfilt(butter(2, f / (R / 2), kind, output="sos"), x, axis=0)
def save(name, x, level=None, peak=0.9):
    if level: x = x * 10 ** (level / 20) / np.sqrt((x * x).mean())
    top = np.abs(x).max()
    if level: x = np.where(np.abs(x) > 0.6, np.sign(x) * (0.6 + 0.35 * np.tanh((np.abs(x) - 0.6) / 0.35)), x)   # birds and drips that stick out
    else: x = x * peak / top
    with tempfile.TemporaryDirectory() as d:
        wavfile.write(d + "/x.wav", R, x.astype(np.float32))
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", d + "/x.wav", "-c:a", "libvorbis", "-q:a", "5", f"{OUT}/{name}.ogg"], check=True)
    print(name, round(len(x) / R, 1), "s")
def loop(x, blend=3.0):
    f = int(blend * R); t = np.linspace(0, np.pi / 2, f)[:, None]; y = x[:-f].copy()
    y[:f] = x[:f] * np.sin(t) + x[-f:] * np.cos(t); return y
def even(x, sec=4.0, much=0.6):
    """Evens out the slow swells of a quiet recording, so a loop doesn't pulse."""
    e = np.sqrt(np.maximum(1e-12, cut((x * x).mean(1), 1 / sec, "low"))); return x * ((np.median(e) / np.maximum(e, np.median(e) * 0.2)) ** much)[:, None]
def fade(x, i, o):
    x = x.copy(); a, b = int(i * R), int(o * R); x[:a] *= np.linspace(0, 1, a)[:, None]; x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b))[:, None] ** 2; return x

save("rain", loop(cut(load(723703, 0.5, 27.5), 90, "high")), -20)
save("waves", loop(cut(load(376795, 3, 63), 60, "high"), 4), -20)
save("harbor", loop(cut(load(254125, 2, 57), 90, "high")), -22)
save("street", loop(even(cut(load(564439, 6, 74), 55, "high")), 4), -22)
save("birds", loop(cut(load(798842, 1, 39), 350, "high")), -26)
save("meadow", loop(cut(load(456766, 1, 58), 300, "high")), -26)
save("pines", loop(cut(load(288899, 3, 72), 160, "high"), 4), -26)
save("suburb", loop(cut(load(481964, 1, 38), 60, "high")), -26)
save("crickets", loop(cut(load(320145, 4, 62), 200, "high")), -26)
save("thunder_near", fade(load(534023, 0.8, 13), 0.004, 5))
save("thunder_far", fade(cut(load(523400, 121, 135), 900, "low"), 0.6, 5))

# Mochi: single barks, trimmed to start at once.
x = load(191687); e = np.sqrt(np.maximum(0, cut((x * x).mean(1), 25, "low"))); on = e > 0.06 * e.max()
starts = [i for i in np.flatnonzero(on[1:] & ~on[:-1]) if not on[max(0, i - int(0.12 * R)):i].any()]
clips = []
for s in starts:
    y = x[max(0, s - 300):s + int(0.42 * R)]; m = y.mean(1); w = np.abs(np.fft.rfft(m * np.hanning(len(m)), 1 << 16)); fr = np.fft.rfftfreq(1 << 16, 1 / R)
    clips.append((float((w * fr)[(fr > 200) & (fr < 6000)].sum() / w[(fr > 200) & (fr < 6000)].sum()), np.abs(m).max(), s / R, y))
clips = sorted([c for c in clips if c[1] > 0.25], key=lambda c: -c[0])
print(len(starts), [(round(c[0]), round(c[2], 1)) for c in clips])
for n, c in zip("abcdef", clips[:6]): save("bark_" + n, fade(c[3], 0.002, 0.12))
