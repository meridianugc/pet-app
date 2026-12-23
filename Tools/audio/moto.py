"""The dirt bike's engine, cut whole from one onboard recording of a real motocross bike:
Freesound 450020, kyles, CC0. Nothing made in code is mixed in.
Usage: moto.py <folder with 450020.wav, mono 44.1k> <Unity Resources/PocketPet>"""
import json
import numpy as np
import car_audio as A

A.CYL = 1
order = 1 / 120                      # a four-stroke single fires once every two turns
x = A.hp(A.load("450020"), 30)
coast = [(15.4, 58.5), (16.2, 48.5), (17.4, 42), (18.4, 34.8), (20, 33), (21.2, 30.5)]
pull = [(21.6, 33.5), (22, 40), (22.4, 46.2), (22.8, 57.5), (23.2, 66.5)]
high = [(24, 56), (24.4, 61), (24.8, 65.8)]
made = []
y, c = A.idle_loop("450020", 0.3, 11.6, 1.6, 2.6); made.append((2300, y / A.rms(y), c))
for rpm, pts in [(3900, coast), (5000, coast), (5900, coast), (6900, pull), (7500, high)]:
    line, a, b = A.track(x, pts, (2, 3, 4, 5, 6))
    tt = np.linspace(a, b, 4000); at = tt[np.argmin(abs(line(tt) - rpm * order))]
    y, c = A.steady(x, line, a, b, at, rpm, order)
    print(rpm, "at", round(at, 2), "true", round(float(line(at)) / order), "seam", round(c, 2), "len", round(len(y) / A.R, 2))
    made.append((rpm, y / A.rms(y), c))
whole = np.concatenate([np.tile(y, 2) for _, y, _ in made[1:]])
states = []
for n, (rpm, y, c) in enumerate(made):
    y = A.ring(lambda t: A.match(t, whole, 6), y)
    for ld in (0, 100):
        w = y if ld else A.ring(lambda t: t * 0.4 + A.lp(t, 700, 1) * 0.8, y)     # off the gas: the bark taken off
        w = w - w.mean(); w = np.tanh(w / A.rms(w) * 0.45); w = w / A.rms(w) * 0.36
        clip = f"rpm_{rpm:04d}/load_{ld:03d}"; A.save(f"moto/{clip}", w, min(0.97, np.abs(w).max()), "EngineBanks")
        states.append(dict(rpm=rpm, load=ld / 100, clip=clip + ".wav", measuredRpm=rpm, loopScore=round(max(0.61, c), 3)))
json.dump(dict(schemaVersion=1, moduleId="moto", sampleRate=A.R, minRpm=made[0][0], maxRpm=8300, globalGain=1, startClip="", states=states),
          open(f"{A.OUT}/EngineBanks/moto/bank.json", "w"), indent=1)
