"""Engine loops for the motorcycles, cut whole from real recordings. Nothing made in code is mixed in.
  vtwin  the cruiser and the chopper: a Harley revving (Freesound 536730, egomassive, CC0) over a
         Shovelhead's idle (Freesound 185077, klankbeeld, CC BY 4.0)
  inline the sport bike: one pulling away hard from a red light (Freesound 7917, Anton, CC BY 4.0)
Usage: bikes.py <folder with 536730.wav, 185077.wav, 7917.wav, mono 44.1k> <Unity Resources/PocketPet>"""
import json
import numpy as np
import car_audio as A

def loops(name, src, order, harm, points, idle, top, soft, low=30):
    """points: (rpm, traced line, seconds). order: rpm to the line's Hz."""
    A.CYL = 1; x = A.hp(A.load(src), low); made = []
    for rpm, pts, sec in points:
        line, a, b = A.track(x, pts, harm)
        tt = np.linspace(a, b, 4000); at = tt[np.argmin(abs(line(tt) - rpm * order))]
        y, c = A.steady(x, line, a, b, at, rpm, order, sec)
        print(name, rpm, "at", round(at, 2), "true", round(float(line(at)) / order), "seam", round(c, 2), "len", round(len(y) / A.R, 2))
        made.append((rpm, y / A.rms(y), c))
    whole = np.concatenate([np.tile(y, 2) for _, y, _ in made])
    if idle:
        rpm, y, c = idle; print(name, "idle", rpm, "seam", round(c, 2), "len", round(len(y) / A.R, 2))
        made.insert(0, (rpm, y / A.rms(y), c))
    states = []
    for rpm, y, c in made:
        y = A.ring(lambda t: A.match(t, whole, 6), y)
        for ld in (0, 100):
            w = y if ld else A.ring(lambda t: t * 0.4 + A.lp(t, soft, 1) * 0.8, y)      # off the gas: the bark taken off
            w = w - w.mean(); w = np.tanh(w / A.rms(w) * 0.45); w = w / A.rms(w) * 0.36
            clip = f"rpm_{rpm:04d}/load_{ld:03d}"; A.save(f"{name}/{clip}", w, min(0.97, np.abs(w).max()), "EngineBanks")
            states.append(dict(rpm=rpm, load=ld / 100, clip=clip + ".wav", measuredRpm=rpm, loopScore=round(max(0.61, c), 3)))
    json.dump(dict(schemaVersion=1, moduleId=name, sampleRate=A.R, minRpm=made[0][0], maxRpm=top, globalGain=1, startClip="", states=states),
              open(f"{A.OUT}/EngineBanks/{name}/bank.json", "w"), indent=1)

# The V-twin's uneven beat repeats every two turns, so the line followed is half the crank speed.
rise = [(1.95, 21), (2.2, 22), (2.5, 24), (2.7, 32), (2.9, 45)]
fall = [(3.0, 45), (3.25, 39), (3.5, 34), (3.85, 27), (4.2, 21.5)]
y, c = A.idle_loop("185077", 11, 20, 2.4, 4.4)
loops("vtwin", "536730", 1 / 120, (2, 3, 4, 5, 6), [(2600, rise, 0.42), (3200, fall, 0.42), (3900, fall, 0.42), (4600, fall, 0.36), (5200, fall, 0.3)], (780, y, c), 5800, 420, 24)

pull = [(2.55, 66), (3.0, 88), (3.5, 116), (4.0, 146), (4.55, 184)]
hold = [(5.6, 131), (6.5, 133), (7.5, 138), (8.5, 145), (9.6, 149)]
loops("inline", "7917", 1 / 60, (0.5, 1, 1.5, 2, 3, 4), [(4400, pull, 0.36), (5400, pull, 0.36), (6500, pull, 0.36), (7900, hold, 0.85), (8800, hold, 0.85), (10400, pull, 0.32)], None, 12500, 900, 45)
