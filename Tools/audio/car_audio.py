"""Cuts the game's car sounds and engine loops out of real recordings (Freesound, see CREDITS.txt in
Resources/PocketPet/CarAudio). Usage: car_audio.py <folder of mono 44.1k wavs named by Freesound id> <Unity Resources/PocketPet>

Engine banks: follow the firing note of a real dyno pull, straighten a short stretch around each rpm to a
steady pitch, trim it to whole engine cycles and crossfade the ends, so it loops without a seam."""
import json, os, sys
import numpy as np
from scipy.io import wavfile
from scipy.interpolate import PchipInterpolator
from scipy.signal import butter, sosfiltfilt, stft, firwin2, fftconvolve

SRC, OUT = sys.argv[1], sys.argv[2]
R = 44100

def load(i, a=0, b=None):
    r, x = wavfile.read(f"{SRC}/{i}.wav"); assert r == R
    return x[int(a * R):None if b is None else int(b * R)].astype(np.float64) / 32768

def save(name, x, peak=0.89, sub="CarAudio"):
    p = f"{OUT}/{sub}/{name}.wav"; os.makedirs(os.path.dirname(p), exist_ok=True)
    x = x * peak / max(1e-9, np.abs(x).max())
    wavfile.write(p, R, (np.clip(x, -1, 1) * 32767).astype(np.int16))

def hp(x, f, n=2): return sosfiltfilt(butter(n, f / (R / 2), "high", output="sos"), x)
def lp(x, f, n=2): return sosfiltfilt(butter(n, f / (R / 2), output="sos"), x)
def fade(x, i=0.002, o=0.03):
    x = x.copy(); a, b = int(i * R), int(o * R)
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return x
def rms(x): return np.sqrt((x * x).mean())

def seam(x, n, f):
    """Loop of n samples out of x (needs n+f), the tail blended equal-power into the head."""
    y = x[:n].copy(); t = np.linspace(0, np.pi / 2, f)
    a, b = x[:f], x[n:n + f]
    c = float(np.dot(a, b) / (np.linalg.norm(a) * np.linalg.norm(b) + 1e-12))
    g = 1 / np.sqrt(np.maximum(0.25, 1 + 2 * np.sin(t) * np.cos(t) * c))   # correlated ends would swell
    y[:f] = (a * np.sin(t) + b * np.cos(t)) * g
    return y, c

def best_loop(x, lo, hi, f):
    """The loop length whose ends match best."""
    head = x[:f]; best = (-9, 0)
    c = fftconvolve(x, head[::-1], "valid"); e = np.sqrt(fftconvolve(x * x, np.ones(f), "valid").clip(1e-9)) * np.linalg.norm(head)
    s = (c / e)[lo:hi]; n = lo + int(np.argmax(s)); return n, float(s.max())

def ltas(x):
    f, _, S = stft(x, R, nperseg=4096); p = (np.abs(S) ** 2).mean(1); return f, p
def match(x, ref, limit=9):
    """Tilts x gently towards ref's long-term tone, a third of an octave at a time."""
    f, a = ltas(x); _, b = ltas(ref); c = np.geomspace(50, 14000, 25); g = []
    for h in c:
        m = (f > h / 1.12) & (f < h * 1.12); m[np.argmin(abs(f - h))] = True
        g.append(10 * np.log10(b[m].mean() / a[m].mean()))
    g = np.array(g) - np.median(g); g = np.clip(np.convolve(np.pad(g, 1, "edge"), np.ones(3) / 3, "valid"), -limit, limit)
    k = firwin2(2047, np.r_[0, c, R / 2], 10 ** (np.r_[g[0], g, g[-1]] / 20), fs=R)
    return fftconvolve(x, k, "same")

# ---------------------------------------------------------------- engine banks

def track(x, pts, harm=(0.5, 1, 1.5, 2, 3)):
    """Refines a hand-drawn line (seconds, Hz) onto the actual firing note."""
    t0, f0 = np.array(pts).T; guess = PchipInterpolator(t0, f0)
    F, T, S = stft(x, R, nperseg=8192, noverlap=8192 - 1024, nfft=32768); M = np.log(np.abs(S) + 1e-6)
    M -= np.apply_along_axis(lambda c: np.convolve(c, np.ones(61) / 61, "same"), 0, M)
    keep = (T >= t0[0]) & (T <= t0[-1]); T = T[keep]; M = M[:, keep]; out = []
    r = np.linspace(0.93, 1.07, 141)
    for k, t in enumerate(T):
        g = float(guess(t)) * r
        s = sum(np.interp(g * h, F, M[:, k]) for h in harm)
        out.append(s)
    out = np.array(out)                              # time x ratio; a smooth path through it
    n = len(T); cost = np.full_like(out, -1e9); back = np.zeros(out.shape, int); cost[0] = out[0]
    for k in range(1, n):
        for d in range(-4, 5):
            c = np.roll(cost[k - 1], d) - 0.15 * abs(d)
            if d > 0: c[:d] = -1e9
            if d < 0: c[d:] = -1e9
            m = c > cost[k]; cost[k][m] = c[m]; back[k][m] = np.nonzero(m)[0] - d
        cost[k] += out[k]
    j = int(np.argmax(cost[-1])); path = [j]
    for k in range(n - 1, 0, -1): j = back[k][j]; path.append(j)
    path = np.array(path[::-1]); f = guess(T) * r[path]
    w = np.hanning(9); w /= w.sum(); f = np.convolve(np.pad(f, 4, "edge"), w, "valid")
    return PchipInterpolator(T, f), T[0], T[-1]

def steady(x, line, a, b, at, target, order, seconds=0.85):
    """The stretch around the moment the engine passes `target` rpm, straightened to exactly that rpm."""
    want = target * order                              # firing Hz (order = firings per rev / 60)
    span = seconds + 0.45
    s, e = max(a, at - span * 0.7), min(b, at + span * 0.7)
    t = np.arange(int(s * R), int(e * R)) / R; f = line(t); phase = np.cumsum(f) / want     # new time axis, in samples
    grid = np.arange(int(phase[0]) + 1, int(phase[-1]))
    y = np.interp(grid, phase, np.interp(t, np.arange(len(x)) / R, x))
    lvl = np.sqrt(np.convolve(y * y, np.ones(4410) / 4410, "same")); y = y / np.maximum(lvl, lvl.max() * 0.1)   # hold the level while it pulls
    cyc = R / want * CYL                               # one full engine cycle in samples
    fl = int(0.16 * R); k = max(1, int(round(min(seconds * R, len(y) - fl - cyc) / cyc)))
    c = int(k * cyc); mid = max(0, (len(y) - c - fl) // 2); y = y[mid:]
    n, _ = best_loop(y, max(fl, int(c - cyc / CYL * 1.2)), min(len(y) - fl, int(c + cyc / CYL * 1.2)), fl)
    return seam(y, n, fl)

def simulated(sim, firing, n):
    """n samples (whole cycles) of an Engine Simulator loop pitched to the same firing note, as a clean core."""
    root = f"{OUT}/EngineBanks/{sim}"; per = {"i6": 20, "v8": 15}[sim]      # rpm = firing Hz * per
    st = [q for q in json.load(open(f"{root}/bank.json"))["states"] if q["load"] == 1]
    q = min(st, key=lambda q: abs(np.log(q["rpm"] / (firing * per))))
    r, x = wavfile.read(f"{root}/{q['clip']}"); x = x.astype(float) / 32768; x = x if x.ndim < 2 else x.mean(1)
    f = int(0.05 * R); step = r / R * firing * per / q["measuredRpm"]
    x = np.interp((np.arange(n + f) * step) % len(x), np.arange(len(x) + 1), np.r_[x, x[0]])
    return seam(x, n, f)[0]

def ring(fn, y):
    """Runs a filter over a loop as if it had always been going round."""
    return fn(np.tile(y, 3))[len(y):2 * len(y)]

def bank(name, cyl, order, sim, points, idle, core=0.75, air=1.0):
    """points: (rpm, source id, traced line). The dyno recording gives the tone and the roar; the simulated
    engine underneath keeps the firing note solid where the room drowns it. core = how much of it.
    air: how much hiss above 2.5 kHz to keep (dyno fans, induction rush)."""
    global CYL; CYL = cyl; states = []; lines = {}; made = []
    for rpm, i, pts in points:
        key = (i, tuple(pts))
        if key not in lines: x = hp(load(i), 45); lines[key] = (x,) + track(x, pts)
        x, line, a, b = lines[key]
        tt = np.linspace(a, b, 4000); at = tt[np.argmin(abs(line(tt) - rpm * order))]
        y, c = steady(x, line, a, b, at, rpm, order)
        made.append((rpm, y / rms(y), c)); print(f"  {name} {rpm} at {at:.1f}s (true {float(line(at))/order:.0f} rpm) seam {c:.2f} {len(y)/R:.2f}s")
    made.insert(0, (idle[0], idle[1] / rms(idle[1]), idle[2]))
    # Even out how the microphone heard each stretch, so the car keeps one voice through the revs.
    whole = np.concatenate([np.tile(y, 2) for _, y, _ in made[1:]])
    for n, (rpm, y, c) in enumerate(made):
        y = ring(lambda t: match(t, whole, 6), y)
        if air < 1: y = ring(lambda t: t * air + lp(t, 2500, 1) * (1 - air), y)
        y /= rms(y)
        z = simulated(sim, rpm * order, len(y)); z = ring(lambda t: match(t, whole, 8), z); z /= rms(z)
        mix = y + z * (core if n else core * 0.5)
        for ld in (0, 100):
            w = mix
            if ld == 0: w = ring(lambda t: t * 0.35 + lp(t, 520, 1) * 0.9, w)      # lifted: the bark taken off
            w = w - w.mean(); w = np.tanh(w / rms(w) * 0.45) ; w = w / rms(w) * 0.36
            clip = f"rpm_{rpm:04d}/load_{ld:03d}"; save(f"{name}/{clip}", w, min(0.97, np.abs(w).max()), "EngineBanks")
            states.append(dict(rpm=rpm, load=ld / 100, clip=clip + ".wav", measuredRpm=rpm, loopScore=round(max(0.61, c), 3)))
    json.dump(dict(schemaVersion=1, moduleId=name, sampleRate=R, minRpm=made[0][0], maxRpm=made[-1][0], globalGain=1, startClip="", states=states),
              open(f"{OUT}/EngineBanks/{name}/bank.json", "w"), indent=1)

def idle_loop(i, a, b, lo, hi):
    x = hp(load(i, a, b), 28); f = int(0.12 * R)
    n, c = best_loop(x, int(lo * R), min(len(x) - f, int(hi * R)), f); y, _ = seam(x, n, f); return y, c

def banks():
    v8 = "213665"; p1 = [(1.6, 215), (2.5, 260), (3.44, 285), (6.88, 355), (10.3, 420), (13.6, 488)]; p2 = [(55.6, 165), (57.5, 195), (60, 245)]
    y, c = idle_loop("535038", 0.05, None, 1.2, 1.95)
    bank("v8real", 8, 1 / 15, "v8", [(2600, v8, p2), (3400, v8, p2), (4300, v8, p1), (5200, v8, p1), (6100, v8, p1), (7000, v8, p1)], (850, y, c))
    idle, c = idle_loop("113205", 36, 41, 1.2, 1.95)
    s = "496171"; q = [(11.6, 160), (18, 178), (19.5, 195), (21, 235), (22.5, 285), (24, 365), (25.2, 412)]
    bank("i6real", 6, 1 / 20, "i6", [(1750, s, [(28.6, 98), (29.3, 90), (31, 84)]), (3900, s, q), (4700, s, q), (5700, s, q), (6800, s, q), (7900, s, q)], (900, idle, c), 0.9, 0.3)
    s = "183654"; q = [(6, 80), (12.5, 143), (18, 205), (22.8, 250)]
    bank("fourreal", 4, 1 / 30, "i6", [(2600, s, q), (3300, s, q), (4100, s, q), (5000, s, q), (5900, s, q), (6700, s, q), (7400, s, q)], (900, idle, c), 1.0)

if __name__ == "__main__":
    if len(sys.argv) < 4 or "banks" in sys.argv[3]: banks()
    if len(sys.argv) < 4 or "fx" in sys.argv[3]:
        import car_fx; car_fx.run(sys.modules[__name__])
