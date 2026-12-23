"""Cuts the airport's sounds out of real recordings (Freesound, credits in Resources/PocketPet/AirAudio/CREDITS.txt).
Usage: air_audio.py <folder with <Freesound id>.mp3 files> <Unity Resources/PocketPet>"""
import os, subprocess, sys
import numpy as np
from scipy.signal import butter, sosfiltfilt

SRC, OUT = sys.argv[1], os.path.join(sys.argv[2], "AirAudio")
R = 32000

def load(i, a=0, b=None, extra=()):
    cut = ["-ss", str(a)] + (["-to", str(b)] if b else [])
    raw = subprocess.run(["ffmpeg", "-v", "error", *cut, "-i", f"{SRC}/{i}.mp3", *extra, "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)

def hp(x, f): return sosfiltfilt(butter(2, f / (R / 2), "high", output="sos"), x)
def lp(x, f): return sosfiltfilt(butter(2, f / (R / 2), output="sos"), x)

def fade(x, i, o):
    x = x.copy(); a, b = max(1, int(i * R)), max(1, int(o * R))
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b) ** 2
    return x

def loop(x, f=1.5):
    """The last f seconds blended into the first, so it goes round without a seam."""
    n = int(f * R); y = x[:-n].copy(); t = np.linspace(0, np.pi / 2, n)
    y[:n] = x[:n] * np.sin(t) + x[-n:] * np.cos(t)
    return y

def even(x, w=0.6):
    """Level out the loud and quiet stretches of a room, so a loop doesn't pump."""
    e = np.sqrt(np.convolve(x * x, np.ones(int(w * R)) / int(w * R), "same")); m = np.median(e)
    return x * (m / np.maximum(e, m * 0.4)) ** 0.7

def save(name, x, peak=0.9):
    os.makedirs(OUT, exist_ok=True); x = np.clip(x * peak / np.abs(x).max(), -1, 1)
    pcm = (x * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(R), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", f"{OUT}/{name}.ogg"], input=pcm, check=True)
    print(f"  {name} {len(x) / R:.1f}s")

# The room: an airport hall full of people, soft enough that no word stands out.
save("hall", loop(even(lp(hp(load("644516", 9, 55), 90), 1500))), 0.6)
# Announcements, off real airport loudspeakers (and one read by a voice actor).
save("pa_final", fade(hp(load("93645", 18.42, 23.4), 200), 0.02, 0.15))
save("pa_luggage", fade(hp(load("412005", 5.5, 10.62), 150), 0.02, 0.1))
save("pa_french", fade(np.concatenate([load("77022", 6.2, 8.2), np.zeros(R // 3), load("77022", 16.1, 19.1)]), 0.01, 0.1))
# Jets: a takeoff heard from the field, another further off, and the cabin at cruise.
save("takeoff", fade(load("433581", 4, 50), 1.5, 4))
save("takeoff_far", fade(lp(load("346570", 10, 41), 5000), 2, 5))
save("cabin", loop(load("334039", 330, 366), 2), 0.6)
save("cabin_takeoff", fade(load("334039", 262, 312), 2, 5), 0.8)
# The train: running, and the chime as it nears a stop.
save("train", loop(even(load("219233", 40, 74)), 2), 0.7)
save("chime", fade(load("773343"), 0.005, 0.3), 0.7)
save("roller", loop(load("423705", 0.7, 4.0), 0.4), 0.5)
