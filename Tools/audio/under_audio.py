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
# Level 3: tubes humming overhead, with a second one a hair off pitch so it beats. Level 4: a slow clock in a quiet, carpeted building.
buzz = even(load("Electric noise.wav", 3, 13, "highpass=f=90,lowpass=f=3200")); other = even(load("Electric noise.wav", 3, 13, "asetrate=43300,aresample=44100,highpass=f=90,lowpass=f=1500")); m = min(len(buzz), len(other))
save("hum", loop(buzz[:m] / buzz.std() + 0.6 * other[:m] / other.std(), 1.5), 0.42)
quiet, clock = loop(even(load("fan_reso_3.wav", 2, 27.6, "lowpass=f=220"))), load("Slow_Office_Clock_Tick_Sfx.wav", extra="lowpass=f=3500"); n = 24 * R
save("club", np.resize(quiet, n) / quiet.std() * 0.05 + np.resize(clock[:12 * R], n) / np.abs(clock).max() * 0.55, 0.5)
# The vent: tin sheet giving under your hands and knees, never the same two in a row. The stairs: running water.
tins = [load(f"metal_sheet_0{i}.ogg", extra="lowpass=f=2400") for i in (1, 2, 3, 4, 5, 6)]; crawl = np.zeros(13 * R); at, last = 0.1, -1
while at < 12:
    j = int(rnd.integers(6)); j = (j + 1) % 6 if j == last else j; last = j; d = tins[j] / np.abs(tins[j]).max() * rnd.uniform(0.35, 0.9); i = int(at * R); d = d[:len(crawl) - i]; crawl[i:i + len(d)] += d; at += rnd.uniform(0.5, 0.72)
save("ride_crawl", loop(crawl, 0.8), 0.6)
save("ride_flood", loop(even(load("bg_water_running.wav", 0.3, 16.2)), 1.5), 0.7)
save("vent", fade(np.concatenate([load("metal_sheet_04.ogg"), load("metal_open_01.ogg") * 0.7]), 0.005, 0.3))
save("splash", fade(load("ws.mp3", 2.6, 3.0), 0.01, 0.12))
one = load("Electric noise.wav", 5, 7.2, "highpass=f=400"); on = np.zeros(len(one)); tick = load("tools_02.ogg", extra="highpass=f=1200")
for a, b in ((0.05, 0.13), (0.32, 0.38), (0.6, 2.2)): on[int(a * R):int(b * R)] = 1
tubes = one / np.abs(one).max() * on * 0.5
for a in (0.05, 0.32, 0.6): i = int(a * R); d = tick[:len(tubes) - i]; tubes[i:i + len(d)] += d / np.abs(d).max() * 0.7
save("tubes", fade(tubes, 0.002, 1.1))
save("cloth", fade(load("cloth_sounds.ogg", 1.05, 1.65), 0.02, 0.12))
g = load("wood_hit_03.ogg"); g2 = np.zeros(int(0.45 * R) + len(g)); g2[:len(g)] += g; g2[int(0.45 * R):] += g; save("gavel", fade(g2, 0.002, 0.15))
# An old telephone's bell, twice, the way they rang; the receiver up and down; and a radio opening its channel.
bell = fade(load("doorbell-old-tring.ogg", 0.08, 1.35), 0.01, 0.12); ring = np.zeros(int(4.6 * R))
for a in (0.0, 2.4): i = int(a * R); ring[i:i + len(bell)] += bell
save("phone_ring", fade(ring, 0.005, 0.5), 0.8)
save("phone_up", fade(load("tools_05.ogg"), 0.003, 0.1)); save("phone_down", fade(load("tools_08.ogg"), 0.003, 0.1))
hiss = load("Electric noise.wav", 6, 6.55, "highpass=f=1100,lowpass=f=3800"); save("radio", fade(np.concatenate([tick[:int(0.05 * R)] / np.abs(tick).max(), hiss / np.abs(hiss).max() * 0.7, tick[:int(0.07 * R)] / np.abs(tick).max() * 0.8]), 0.002, 0.05), 0.7)
t = load("Slow_Office_Clock_Tick_Sfx.wav", 0.6, 0.85); k = int(np.argmax(np.abs(t))); save("safe_tick", fade(t[max(0, k - 200):k + int(0.05 * R)], 0.001, 0.03))
save("safe_clunk", fade(load("lock_open_01.ogg", extra="asetrate=33000,aresample=48000,bass=g=7"), 0.002, 0.12))
# The Deep Line: a real subway heard from inside something much heavier. The stairs down to it: the same train, a long way under your feet.
save("ride_deep", loop(even(load("subwayTrain_B-line.wav", 9, 27, "lowpass=f=900,bass=g=5")), 1.5), 0.75)
save("ride_metro", loop(even(load("subwayTrain_B-line.wav", 12, 26, "lowpass=f=170"), 1.5), 1.5), 0.4)
# Thirty tons of door: a steel slam slowed right down, a motor and grinding stone while it rolls. The lockdown bell is an old doorbell, slowed to a fire bell.
hit = load("metal_slam_01.ogg", extra="asetrate=20000,aresample=44100,lowpass=f=1400,bass=g=8"); roll = even(load("loudmotor3.wav", 1.0, 5.8, "lowpass=f=500")); grit = even(load("Assorted_gravel_rock_and_stones.ogg", 24.6, 26.8, "aresample=44100,asetrate=20000,lowpass=f=700")); n = int(4.7 * R); door = np.zeros(n + len(hit))
door[:n] += fade(np.resize(roll, n), 0.5, 0.5) / np.abs(roll).max() * 0.45 + fade(np.resize(loop(grit, 0.4), n), 0.5, 0.5) / np.abs(grit).max() * 0.35; door[:len(hit)] += hit / np.abs(hit).max() * 0.8; door[n:] += hit / np.abs(hit).max(); save("blastdoor", fade(door, 0.005, 0.3))
one = load("doorbell-old-tring.ogg", 0.08, 1.2, "asetrate=26000,aresample=44100,highpass=f=200"); one = fade(one, 0.004, 0.06); gap = np.zeros(int(0.28 * R)); save("alarm", fade(np.concatenate([one, gap] * 5), 0.004, 0.2), 0.75)
# Level 7: big fans a long way up. The jet lift: a heavy motor slowed down, with a steel clunk when it takes the weight; the leaves of lawn are the same motor over grinding stone.
save("hangar", loop(even(load("ambient_machine2.wav", 1, 26, "lowpass=f=700,bass=g=3")), 1.5), 0.5)
save("ride_jetlift", loop(even(load("loudmotor3.wav", 0.8, 6.6, "asetrate=30000,aresample=44100,lowpass=f=900,bass=g=5")), 1.2), 0.7)
big = load("metal_slam_01.ogg", extra="asetrate=26000,aresample=44100,lowpass=f=1800,bass=g=7"); save("jetlift", fade(big, 0.002, 0.4))
m = even(load("motor_2.wav", 1.5, 6.5, "asetrate=36000,aresample=44100,lowpass=f=1600")); g = even(load("Assorted_gravel_rock_and_stones.ogg", 24.6, 26.8, "aresample=44100,asetrate=30000,lowpass=f=1200")); n = int(3.2 * R); h = fade(np.resize(m, n) / np.abs(m).max() * 0.7 + np.resize(loop(g, 0.4), n) / np.abs(g).max() * 0.4, 0.25, 0.7); h[-min(n, len(big)):] += 0.5 * (big / np.abs(big).max())[:min(n, len(big))] * np.linspace(1, 0, min(n, len(big))); save("jethatch", fade(h, 0.02, 0.1), 0.8)
s = even(load("motor_1.wav", 2, 4.2, "highpass=f=90,lowpass=f=3000")); t = np.zeros(int(1.9 * R)); t[:min(len(t), len(s))] += s[:len(t)] / np.abs(s).max() * 0.6
for i in range(13): j = int((0.08 + i * 0.125) * R); d = load(f"metal_hit_0{i % 5 + 1}.ogg"); d = d[:int(0.16 * R)] / np.abs(d).max() * 0.5; d = d[:len(t) - j]; t[j:j + len(d)] += d * np.linspace(1, 0, len(d))
save("shutter", fade(t, 0.02, 0.25))
# The saucer: a fan in a pipe, slowed until it sings, and the same thing waking up.
sing = even(load("fan_reso_1.wav", 0.5, 10.5, "asetrate=26000,aresample=44100,lowpass=f=1500")); save("ride_saucer", loop(sing, 1.5), 0.6)
up = load("wind_up_long_1.wav", 0.2, 7, "asetrate=28000,aresample=44100,lowpass=f=1400"); save("saucer", fade(up[:int(6 * R)], 0.6, 2.2), 0.6)
# Level 8: a pan of cocoa on the boil, slowed down until it's a hot pool, with the drips of level 2 falling a long way off. The slide: running water, close and fast.
boil = loop(even(load("boiling_cocoa.wav", 20, 48, "asetrate=26000,aresample=48000,lowpass=f=1100,bass=g=4")), 2); n = len(boil); bed = boil / boil.std() * 0.5 + 0.25 * np.resize(loop(room), n) / room.std(); rnd = np.random.default_rng(8); at = 1.0
while at < n / R - 5:
    d = drip * rnd.uniform(0.2, 0.7); s = rnd.uniform(0.7, 1.0); d = np.interp(np.arange(0, len(d), s), np.arange(len(d)), d); i = int(at * R); d = d[:n - i]; bed[i:i + len(d)] += 1.4 * d / drip.std(); at += rnd.uniform(3, 7)
save("nest", loop(bed, 1.5), 0.55)
rush = even(load("bg_water_running.wav", 0.3, 16.2, "asetrate=56000,aresample=44100")); low = even(load("bg_water_running.wav", 0.3, 16.2, "asetrate=22000,aresample=44100,lowpass=f=300")); m = min(len(rush), len(low)); save("ride_slide", loop(rush[:m] / rush.std() + 0.8 * low[:m] / low.std(), 1.5), 0.75)
save("hiss", fade(load("steam_hiss_2.wav", extra="highpass=f=1500,lowpass=f=7500"), 0.05, 0.4), 0.7)
shell = np.zeros(int(2.4 * R))
for a, i, g in ((0.0, 3, 0.5), (0.55, 4, 0.6), (0.95, 5, 0.75), (1.25, 1, 1.0)): d = load(f"crunch.{i}.ogg", extra="highpass=f=500,asetrate=52000,aresample=44100"); d = d[:int(0.42 * R)]; d = fade(d / np.abs(d).max() * g, 0.002, 0.12); j = int(a * R); shell[j:j + len(d)] += d
save("hatch", fade(shell[:int(1.9 * R)], 0.002, 0.1), 0.8)
save("shutter_click", fade(load("photo.ogg"), 0.002, 0.08), 0.7)
