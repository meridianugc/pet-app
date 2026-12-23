"""The one-shot sounds: cam idles, crackles, blow-offs, squeal, horns, doors, wrenches and taps (see car_audio.py)."""
import os, subprocess
import numpy as np

def run(k):
    R = k.R

    def tidy(x, dur, low=90, high=None, out=0.04, floor=0.006):
        """From the first sound to where it has died away."""
        x = k.hp(x, low)
        if high: x = k.lp(x, high)
        e = np.sqrt(np.convolve(x * x, np.ones(220) / 220, "same")); p = e.max()
        s = max(0, int(np.argmax(e > p * 0.12)) - int(0.004 * R)); x = x[s:s + int(dur * R)]; e = e[s:s + int(dur * R)]
        n = min(len(x), int(np.nonzero(e > p * floor)[0][-1] + 0.02 * R)); return k.fade(x[:n], 0.0015, min(out, n / R * 0.4))

    def hits(i, n, dur, gap=0.12, lead=0.004, **t):
        """The n loudest separate knocks in a recording."""
        x = k.load(i); y = k.hp(x, 150); w = 256; e = np.array([np.abs(y[a:a + w]).max() for a in range(0, len(y) - w, w)])
        found = []
        for j in np.argsort(-e):
            if len(found) == n: break
            if all(abs(j - f) * w > (dur + gap) * R for f in found): found.append(j)
        return [tidy(x[max(0, int(f * w - 0.02 * R)):int(f * w + (dur + 0.02) * R)], dur, **t) for f in sorted(found)]

    # --- cars
    def idle(name, i, a, b, lo, hi, tone=None):
        x = k.hp(k.load(i, a, b), 28); f = int(0.12 * R)
        if tone is not None: x = k.match(x, tone, 8)
        n, c = k.best_loop(x, int(lo * R), min(len(x) - f, int(hi * R)), f); y, _ = k.seam(x, n, f)
        y = np.tanh(y / k.rms(y) * 0.5); y = y / k.rms(y) * 0.33
        print(f"  {name} {n/R:.2f}s seam {c:.2f}"); k.save(name, y, min(0.97, np.abs(y).max())); return y
    street = k.load("712593", 5.2, 10.7)
    race = idle("camidle_3", "712593", 0, 5, 2.4, 4.8, street)
    idle("camidle_2", "712593", 5.2, 10.7, 2.4, 5.2)
    idle("camidle_1", "157142", 0.05, None, 1.4, 3.4)
    e = np.array([k.rms(race[int(j * R / 100):int(j * R / 100) + R // 40]) if j * R / 100 + R // 40 < len(race) else k.rms(race[-R // 40:]) for j in range(int(len(race) / R * 100))])
    e = np.convolve(np.r_[e[-2:], e, e[:2]], np.ones(5) / 5, "valid"); e = np.clip(e / e.mean(), 0.15, 2.2)
    e /= e.mean(); k.lope = e

    pops = [k.load("873008", t - 0.01, t + 0.22) for t in (4.15, 4.3, 4.45, 4.6, 5.2)] + hits("797835", 4, 0.16) + hits("105351", 1, 0.5) + hits("675723", 2, 0.4)
    for n, p in enumerate(pops): k.save(f"pop_{n}", tidy(p, 0.5, 60, out=0.1), 0.85)

    x = k.hp(k.load("71739", 4.5, 13), 350); n, c = k.best_loop(x, int(2.5 * R), int(7 * R), int(0.2 * R)); print(f"  skid {n/R:.1f}s {c:.2f}")
    e = np.sqrt(np.convolve(x * x, np.ones(8820) / 8820, "same")); y, _ = k.seam(x / np.maximum(e, e.max() * 0.2), n, int(0.2 * R)); k.save("skid", np.tanh(y * 0.5), 0.7)

    # Turbo whistle: the compressor's note pulled straight, with the air rushing past it.
    from scipy.signal import stft
    x = k.hp(k.load("496171", 12.3, 18.5), 2500, 4); F, T, S = stft(x, R, nperseg=2048, noverlap=1536, nfft=8192)
    m = (F > 5200) & (F < 8200); f = F[m][np.abs(S[m]).argmax(0)]; f = np.array([np.median(f[max(0, i - 8):i + 9]) for i in range(len(f))])
    f = np.convolve(np.pad(f, 6, "edge"), np.ones(13) / 13, "valid"); t = np.arange(len(x)) / R; want = 5200.0
    ph = np.cumsum(np.interp(t, T, f)) / want; g = np.arange(1, int(ph[-1])); y = np.interp(g, ph, x)
    y = y / np.maximum(np.sqrt(np.convolve(y * y, np.ones(4410) / 4410, "same")), 1e-4)
    y += 2.5 * k.lp(k.hp(y, 4950, 3), 5450, 3)                  # bring the whistle out of the dyno room
    n, c = k.best_loop(y, int(2 * R), int(4 * R), int(0.2 * R)); y, _ = k.seam(y, n, int(0.2 * R)); print(f"  spool {n/R:.1f}s, line {f.min():.0f}-{f.max():.0f} Hz, seam {c:.2f}")
    k.save("spool", np.tanh(y * 0.4), 0.7)

    x = k.hp(k.load("750729", 12, 24), 1200, 3); x = x + 1.5 * k.lp(k.hp(x, 1420, 3), 2060, 3); n, c = k.best_loop(x, int(2 * R), int(8 * R), int(0.2 * R)); y, _ = k.seam(x, n, int(0.2 * R)); print(f"  blower {n/R:.1f}s {c:.2f}")
    k.save("blower", np.tanh(y / k.rms(y) * 0.4), 0.75)

    for n, (i, a, b, h) in enumerate((("659544", 1.0, 1.9, 900), ("496171", 25.45, 26.6, 1500))): k.save(f"blowoff_{n}", k.fade(k.hp(k.load(i, a, b), h, 3), 0.004, 0.25), 0.85)

    # --- horns
    def longer(x, by, n=4096, hop=512):
        """Holds a short blast longer without changing its notes (phase vocoder)."""
        w = np.hanning(n); S = np.array([np.fft.rfft(w * x[a:a + n]) for a in range(0, len(x) - n, hop)]); om = 2 * np.pi * hop * np.arange(n // 2 + 1) / n
        ph = np.angle(S[0]); y = np.zeros(int(len(S) * by) * hop + n)
        for j, at in enumerate(np.arange(0, len(S) - 1.01, 1 / by)):
            i = int(at); f = at - i; d = np.angle(S[i + 1]) - np.angle(S[i]) - om
            y[j * hop:j * hop + n] += w * np.fft.irfft(((1 - f) * np.abs(S[i]) + f * np.abs(S[i + 1])) * np.exp(1j * ph)); ph = ph + om + d - 2 * np.pi * np.round(d / 2 / np.pi)
        return y
    def horn(name, i, a=0, dur=2.5): k.save(name, tidy(k.load(i, a), dur, 120, out=0.12, floor=0.02), 0.8); 
    horn("horn", "118807", 0, 0.9); horn("horn_1", "371853", 0, 1.2); horn("horn_2", "174819", 2.55, 1.8)
    k.save("horn_3", tidy(longer(k.load("662553", 0.27), 3), 2.2, 120, out=0.25, floor=0.02), 0.8); horn("horn_4", "388276", 0, 4.5); horn("horn_5", "480002", 0.45, 1.9)

    # --- taps and hands-on sounds (.ogg)
    def ogg(name, x, peak):
        w = f"/tmp/_{name}.wav"; from scipy.io import wavfile
        x = x / np.abs(x).max() * peak; wavfile.write(w, R, (x * 32767).astype(np.int16)); d = f"{k.OUT}/Audio"; os.makedirs(d, exist_ok=True)
        subprocess.run(["ffmpeg", "-nostdin", "-v", "error", "-y", "-i", w, "-c:a", "libvorbis", "-q:a", "6", f"{d}/{name}.ogg"], check=True); os.remove(w)
        e = np.sqrt(np.convolve(x * x, np.ones(882) / 882, "same")).max(); print(f"  {name} {len(x)/R:.2f}s loud {e:.2f}")
    def group(name, shots, peak=0.8, soft=True):
        for s, x in zip(("", "_b", "_c", "_d", "_e", "_f"), shots):
            if soft: x = k.lp(x, 9000)
            e = np.sqrt(np.convolve(x * x, np.ones(882) / 882, "same")).max() / np.abs(x).max()
            x = np.tanh(x / np.abs(x).max() * (2 if e < 0.18 else 1.2))          # needle-sharp ticks: round the point off so they're as loud as they look
            ogg(name + s, x, peak)
    one = lambda i, dur, **t: hits(i, 1, dur, **t)
    group("ui_click_002", one("870289", 0.12) + one("348225", 0.12) + one("788643", 0.12) + one("504171", 0.12), 0.6)
    group("ui_click_005", one("265188", 0.12) + one("504171", 0.12), 0.6)
    group("ui_select_003", one("323746", 0.12) + one("323744", 0.12) + one("841252", 0.12), 0.6)
    group("ui_open_002", one("397602", 0.35), 0.6)
    group("ui_close_002", one("142594", 0.4), 0.6)
    group("ui_confirmation_002", one("36838", 0.35), 0.75)
    group("ui_error_004", one("573159", 0.3, high=2500), 0.7)
    group("ui_pluck_001", one("622060", 0.25), 0.6)
    group("ui_maximize_003", one("237936", 0.35), 0.6)
    group("ui_drop_002", one("265188", 0.2), 0.7)
    group("jingle_money", one("209578", 1.6, floor=0.02) + one("211453", 1.4, floor=0.02), 0.75, False)
    group("jingle_skill", one("532751", 1.6, floor=0.02), 0.45, False)
    group("impactPlate_heavy_001", one("142594", 0.5, low=60), 0.8)
    group("shop_wrench", hits("349398", 2, 1.0) + hits("383887", 1, 1.0) + hits("458855", 1, 0.9), 0.75)
    group("car_door", one("778421", 0.9, low=40) + one("563934", 0.9, low=40) + one("424031", 0.9, low=40) + one("556690", 0.9, low=40), 0.85, False)

    cs = os.path.join(k.OUT, "../../PocketPet/Scripts/Life/CamLopeShape.cs")
    if os.path.exists(cs):
        with open(cs, "w") as f: f.write("namespace PocketPet\n{\n    /// Written by Tools/audio/car_audio.py: the idle of a big-cam C6 Corvette (Freesound 712593), loudness 100 times a second, 1 = average.\n    static class CamLopeShape\n    {\n        public static readonly float[] Table =\n        {\n" + "".join("            " + " ".join(f"{v:.2f}f," for v in k.lope[a:a + 20]) + "\n" for a in range(0, len(k.lope), 20)) + "        };\n    }\n}\n")
