"""Cuts the sounds of the airport under the airport out of real recordings (credits in Resources/PocketPet/AirAudio/CREDITS.txt).
Usage: under_audio.py <folder with the recordings> <Unity Resources/PocketPet>"""
import os, subprocess, sys
import numpy as np

SRC, OUT = sys.argv[1], os.path.join(sys.argv[2], "AirAudio")
R = 32000

def load(name, a=0, b=None, extra="anull"):
    cut = ["-ss", str(a)] + (["-to", str(b)] if b else [])
    raw = subprocess.run(["ffmpeg", "-v", "error", *cut, "-i", f"{SRC}/{name}", "-af", extra, "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)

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
    """Level out the loud and quiet stretches, so a loop doesn't pump."""
    e = np.sqrt(np.convolve(x * x, np.ones(int(w * R)) / int(w * R), "same")); m = np.median(e)
    return x * (m / np.maximum(e, m * 0.4)) ** 0.7

def save(name, x, peak=0.9):
    os.makedirs(OUT, exist_ok=True); x = np.clip(x * peak / np.percentile(np.abs(x), 99.95), -1, 1)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(R), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", f"{OUT}/under_{name}.ogg"], input=(x * 32767).astype("<i2").tobytes(), check=True)
    print(f"  under_{name} {len(x) / R:.1f}s {os.path.getsize(f'{OUT}/under_{name}.ogg') // 1024} KB")

# Bag Works: a hall of rollers and motors, two machines of different lengths so the mix keeps shifting.
roll, hum = loop(even(load("clothesdryer.wav", 2.5, 14.5))), loop(even(load("ambient_machine1.wav", 3, 10.5)))
far = loop(even(load("ambient_machine2.wav", 2, 24, "lowpass=f=700"))); n = 24 * R
save("works", loop(sum(np.resize(x, n) * g / x.std() for x, g in ((roll, 1), (hum, 0.6), (far, 0.35))), 2), 0.6)
# The Lost Machine: water dripping in a cave, the same few drops never together twice, over the rumble of a big empty place.
drip, room = load("drip.wav"), even(load("fan_reso_3.wav", 2, 28, "lowpass=f=160"))
bed = 0.25 * loop(room) / room.std(); rnd = np.random.default_rng(4); at = 0.4
while at < len(bed) / R - 5:
    d = drip[::1] * rnd.uniform(0.35, 1); s = rnd.uniform(0.82, 1.2); d = np.interp(np.arange(0, len(d), s), np.arange(len(d)), d); i = int(at * R); bed[i:i + len(d)] += 1.6 * d / drip.std(); at += rnd.uniform(2.2, 5.5)
save("drip", bed, 0.7)
# What carries you.
save("ride_lift", loop(even(load("fan_1.wav", 4, 21, "lowpass=f=700")), 2), 0.7)
save("ride_belt", loop(even(load("dryer.wav", 3, 11.5)), 1.5), 0.7)
save("ride_tug", loop(even(load("motor_2.wav", 0.8, 9, "lowpass=f=2600")), 1), 0.6)
save("ride_cart", loop(even(load("subwayTrain_B-line.wav", 9, 26)), 1.5), 0.8)
# One at a time. The stone is rocks dragged over each other, slowed down to sound as heavy as it looks.
save("lift_doors", fade(load("olddoor.mp3", 0.3, 3.0), 0.05, 0.4), 0.7)
save("stone", fade(even(load("Assorted_gravel_rock_and_stones.ogg", 24.6, 26.8, "aresample=44100,asetrate=28000,lowpass=f=1500,bass=g=8")), 0.15, 0.7))
save("stone_tap", fade(load("wood_hit_01.ogg", extra="asetrate=33000,aresample=48000,lowpass=f=1800"), 0.002, 0.1))
save("flaps", fade(load("vinly_flex_1.wav", 0.2, 1.6, "highpass=f=60"), 0.02, 0.3))
save("bags", fade(load("wood_slam_02.ogg", extra="lowpass=f=700"), 0.002, 0.15))
save("latch", fade(load("lock_open_01.ogg"), 0.005, 0.1))
save("door", fade(np.concatenate([load("metal_open_01.ogg"), load("metal_slam_01.ogg") * 0.8]), 0.005, 0.2))
slam = load("metal_slam_01.ogg", extra="bass=g=6"); low = load("Electric noise.wav", 3, 6, "lowpass=f=300"); clunk = np.zeros(len(low)); clunk[:len(slam)] += slam / np.abs(slam).max(); save("breaker", fade(clunk + 0.3 * low / np.abs(low).max(), 0.002, 1.8))
