"""Cuts the car wash loops out of real recordings (Freesound, all CC0, see CREDITS.txt in Resources/PocketPet/Wash).
Usage: wash.py <folder of mp3s named by Freesound id> <Resources/PocketPet/Wash>"""
import os, subprocess, sys, tempfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt
SRC, OUT = sys.argv[1], sys.argv[2]; R = 44100; os.makedirs(OUT, exist_ok=True)

def load(i, a, b):
    with tempfile.TemporaryDirectory() as d:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"{SRC}/{i}.mp3", "-ar", str(R), "-ac", "1", "-c:a", "pcm_f32le", d + "/x.wav"], check=True)
        return wavfile.read(d + "/x.wav")[1].astype(np.float64)[int(a * R):int(b * R)]
def loop(name, x, low, blend=2.0):
    x = sosfiltfilt(butter(2, low / (R / 2), "high", output="sos"), x)
    f = int(blend * R); t = np.linspace(0, np.pi / 2, f); y = x[:-f].copy(); y[:f] = x[:f] * np.sin(t) + x[-f:] * np.cos(t)
    y *= 10 ** (-18 / 20) / np.sqrt((y * y).mean()); y = np.where(np.abs(y) > 0.6, np.sign(y) * (0.6 + 0.35 * np.tanh((np.abs(y) - 0.6) / 0.35)), y)
    with tempfile.TemporaryDirectory() as d:
        wavfile.write(d + "/x.wav", R, y.astype(np.float32))
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", d + "/x.wav", "-c:a", "libvorbis", "-q:a", "4", f"{OUT}/{name}.ogg"], check=True)
    print(name, round(len(y) / R, 1), "s")

loop("spray", load(521226, 1, 25), 90)
loop("brush", load(716598, 2, 27), 60)
loop("dryer", load(579307, 11, 35), 60)
