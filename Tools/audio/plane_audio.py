"""Cuts the Skylark's engine out of a real flight in a 1964 Cessna 172E (Freesound 322321 by JLWSound, CC0).
Usage: plane_audio.py <folder with 322321.mp3> <Unity Resources/PocketPet>
propeller: full power on the climb, 2,445 rpm. propidle: ticking over, 1,080 rpm. propstart: the starter and the first turns."""
import os, subprocess, sys, wave
import numpy as np
from scipy.signal import butter, sosfiltfilt

SRC, OUT = sys.argv[1], os.path.join(sys.argv[2], "CarAudio")
R = 32000

def load(a, b):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(a), "-to", str(b), "-i", f"{SRC}/322321.mp3", "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], stdin=subprocess.DEVNULL, capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)

def band(x, f, kind): return sosfiltfilt(butter(2, f / (R / 2), kind, output="sos"), x)

def clear(x, mid, top):
    """The microphone sat in the cabin floor's rumble. Less of what a phone can't play, more of the beat and rasp above it."""
    return band(x, 45, "high") * 0.55 + band(x, 170, "high") * mid + band(x, 900, "high") * top

def loop(x, period, f=1.0):
    """Goes round without a seam: the overlap is lined up on the best match within two beats."""
    n = int(f * R); tail = x[-n:]; best = max(range(0, int(period * R * 2)), key=lambda s: float(np.dot(x[s:s + n], tail)))
    y = x[best:-n].copy(); t = np.linspace(0, np.pi / 2, n); y[:n] = x[best:best + n] * np.sin(t) ** 2 + tail * np.cos(t) ** 2
    return y

def save(name, x, peak):
    x = np.tanh(x / np.sqrt((x * x).mean()) * 0.32); x = x * peak / np.abs(x).max()
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{name} {len(x) / R:.2f} s, rms {20 * np.log10(np.sqrt((x * x).mean())):.0f} dB")

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    save("propeller", loop(clear(load(900, 911), 2.6, 5), 1 / 81.5), 0.85)
    save("propidle", loop(clear(load(262, 272), 2.4, 4), 1 / 36.0), 0.8)
    s = clear(load(0, 7), 2.4, 4); s[:R // 50] *= np.linspace(0, 1, R // 50); n = 2 * R; s[-n:] *= np.linspace(1, 0, n); save("propstart", s, 0.85)
