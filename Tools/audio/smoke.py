"""Cuts the sounds of smoking the bong out of real recordings (Freesound, all CC0, see SMOKE-CREDITS.txt in
Resources/PocketPet/Audio). Usage: smoke.py <folder of mp3s named by Freesound id> <Resources/PocketPet/Audio>"""
import os, subprocess, sys, tempfile
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt
SRC, OUT = sys.argv[1], sys.argv[2]; R = 44100
def load(i, a, b):
    with tempfile.TemporaryDirectory() as d:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"{SRC}/{i}.mp3", "-ar", str(R), "-ac", "1", "-c:a", "pcm_f32le", d + "/x.wav"], check=True)
        x = wavfile.read(d + "/x.wav")[1].astype(np.float64)
    return x[int(a * R):int(b * R)]
def low(x, f): return sosfiltfilt(butter(2, f / (R / 2), "high", output="sos"), x)
def save(name, x, i, o, peak=0.9):
    x = x.copy(); a, b = int(i * R), int(o * R); x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b); x *= peak / np.abs(x).max()
    with tempfile.TemporaryDirectory() as d:
        wavfile.write(d + "/x.wav", R, x.astype(np.float32))
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", d + "/x.wav", "-c:a", "libvorbis", "-q:a", "5", f"{OUT}/{name}.ogg"], check=True)
    print(name, round(len(x) / R, 2), "s")
save("bong_light", low(load(411527, 15.45, 16.05), 120), 0.01, 0.08)        # the lighter, in the same recording
save("bong_rip", low(load(411527, 18.5, 21.95), 90), 0.15, 0.12)            # the water, then pulling it clear
save("smoke_out", low(load(594630, 5.0, 8.3), 120), 0.12, 0.9)              # breathing it out
save("smoke_cough", low(load(788869, 0.0, 1.5), 90), 0.01, 0.15)
