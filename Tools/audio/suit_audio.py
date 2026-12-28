"""The Saltfire's sounds, out of three real recordings from Freesound, all CC0.
Usage: suit_audio.py <folder with 182794.mp3 67541.mp3 256519.mp3> <Unity Resources/PocketPet>
suit_burn: a rocket held at full thrust, going round without a seam. suit_light: the same rocket catching.
suit_launch: a TOW missile leaving its tube. suit_breath: breathing in a heavy mask, cut where it's quiet."""
import os, subprocess, sys
import numpy as np

SRC, OUT, R = sys.argv[1], os.path.join(sys.argv[2], "AirAudio"), 32000

def load(name, a, b):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(a), "-to", str(b), "-i", f"{SRC}/{name}.mp3", "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)

def loop(x, f):
    n = int(f * R); y = x[:-n].copy(); t = np.linspace(0, np.pi / 2, n); y[:n] = x[:n] * np.sin(t) + x[-n:] * np.cos(t); return y

def fade(x, a, b):
    x = x.copy(); n, m = int(a * R), int(b * R); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m); return x

def even(x):
    """Takes the slow swells out, so a loop doesn't pump."""
    w = int(0.4 * R); e = np.sqrt(np.convolve(np.pad(x * x, w, mode="reflect"), np.ones(w) / w, "same")[w:-w]); return x / (e + 1e-4) * e.mean()

def save(name, x, peak):
    x = np.clip(x / np.percentile(np.abs(x), 99.9), -1, 1) * peak
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(R), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", f"{OUT}/{name}.ogg"], input=x.astype("<f4").tobytes(), check=True)
    print(name, round(len(x) / R, 2), "s")

os.makedirs(OUT, exist_ok=True)
save("suit_burn", loop(even(load("182794", 7.6, 13.0)), 1.0), 0.8)
save("suit_light", fade(load("182794", 0.45, 2.6), 0.01, 1.4), 0.85)
save("suit_launch", fade(load("67541", 0, 3), 0.005, 1.2), 0.9)
save("suit_breath", loop(load("256519", 2.7, 13.05), 0.12), 0.7)
