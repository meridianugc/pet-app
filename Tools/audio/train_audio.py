"""Cuts the freight train out of two real recordings (credits in Resources/PocketPet/AirAudio/CREDITS.txt).
Usage: train_audio.py <folder with k5la.ogg and freight.ogg> <Unity Resources/PocketPet>"""
import os, subprocess, sys
import numpy as np

SRC, OUT = sys.argv[1], os.path.join(sys.argv[2], "AirAudio")
R = 32000


def load(name, a, b, extra="anull"):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(a), "-to", str(b), "-i", f"{SRC}/{name}", "-af", extra, "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def loop(x, f=1.5):
    n = int(f * R); y = x[:-n].copy(); t = np.linspace(0, np.pi / 2, n)
    y[:n] = x[:n] * np.sin(t) + x[-n:] * np.cos(t)
    return y


def save(name, x, peak):
    x = np.clip(x * peak / np.percentile(np.abs(x), 99.95), -1, 1)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(R), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", f"{OUT}/{name}.ogg"], input=(x * 32767).astype("<i2").tobytes(), check=True)
    print(f"  {name} {len(x) / R:.1f}s {os.path.getsize(f'{OUT}/{name}.ogg') // 1024} KB")


# Long, long, short, long: what a train has to blow at every crossing. And one short one on its own.
horn = load("k5la.ogg", 0.6, 20.6); horn[-R // 2:] *= np.linspace(1, 0, R // 2); save("train_horn", horn, 0.9)
toot = load("k5la.ogg", 12.7, 14.3); toot[:R // 50] *= np.linspace(0, 1, R // 50); toot[-R // 4:] *= np.linspace(1, 0, R // 4); save("train_toot", toot, 0.9)
# Going by close (engines and wheels), and the cars rolling a way off.
save("train_near", loop(load("freight.ogg", 302.5, 313.5, "highpass=f=30")), 0.8)
save("train_roll", loop(load("freight.ogg", 218, 236, "highpass=f=30"), 2), 0.8)
