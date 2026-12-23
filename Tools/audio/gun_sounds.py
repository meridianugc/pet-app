"""Cuts single gunshots out of the CC0 "Free Firearm Sound Library" and saves them for the game.
  python gun_sounds.py "LIBRARY FOLDER" RELOADS_FOLDER OUT
Every take is one real shot, recorded near the shooter, cut from just before the bang and faded out at the end."""
import sys, os, wave, subprocess, tempfile
import numpy as np
LIB, REL, OUT = sys.argv[1:4]
# kind: seconds kept, [(folder, file, [when each shot goes off])], playback speed (below 1 = bigger gun than was recorded)
SHOTS = {
    "pistol":   (1.2, [("Walther PPQ", "X_39P", [1.4, 6.44, 10.66])], 1),
    "p45":      (1.3, [("1911", "A_42P", [.94, 5.0])], 1),
    "p380":     (1.0, [("Bersa", "F_47P", [.32, 4.4])], 1),
    "magnum":   (1.6, [("Smith & Wesson 642", "V_27P", [.8, 6.2])], .84),
    "smg":      (0.9, [("Carl Gustav M45", "G_31P", [.3, 3.5, 6.72])], 1),
    "pdw":      (0.8, [("PPSh", "P_30P", [.96, 4.38, 8.24, 11.42, 15.08])], 1),
    "shotgun":  (1.7, [("Nova", "O_21P", [.42, 3.46]), ("Model 12", "K_22P", [.84, 7.44]), ("Mossberg", "N_30P", [1.68, 4.96])], 1),
    "rifle":    (1.3, [("AR-15", "D_32P", [.7, 5.64])], 1),
    "ak":       (1.3, [("AK-47", "C_28P", [.6, 3.24, 6.02, 9.14])], 1),
    "sks":      (1.4, [("SKS", "U_14P", [3.56, 6.74, 10.2, 13.28, 16.76])], 1),
    "lever":    (1.6, [("Model 1894", "L_23P", [.56, 4.12]), ("Marlin 336", "I_22P", [.74, 7.0])], 1),
    "bigrifle": (1.6, [("Tikka", "W_29P", [.56, 5.66]), ("Arisaka", "E_25P", [.52, 4.02])], 1),
    "russian":  (1.9, [("Mosin Nagant", "M_21P", [1.02, 5.0, 9.14, 14.12])], 1),
    "sniper":   (2.4, [("1917", "B_24P", [1.3, 6.72]), ("Tikka", "W_29P", [.56, 5.66])], 1),
    "fifty":    (2.8, [("1917", "B_24P", [1.3, 6.72])], .74),
}
SR = 44100
def load(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).copy()
def low(a, hz):
    f = np.fft.rfft(a); w = np.fft.rfftfreq(len(a), 1 / SR); return np.fft.irfft(f / np.sqrt(1 + (w / hz) ** 4), len(a))
def body(a, drive=5):
    """Takes out wind rumble and lifts the roar behind the first crack, which a phone speaker would otherwise lose."""
    f = np.fft.rfft(a); w = np.fft.rfftfreq(len(a), 1 / SR); a = np.fft.irfft(f * w ** 2 / (w ** 2 + 55 ** 2), len(a)); return np.tanh(drive * a / np.abs(a).max())
def cut(a, at, sec, speed=1):
    """From 3 ms before the bang, wherever it really starts within a tenth of a second of the noted time."""
    s = int((at - .1) * SR); s = max(0, s); win = np.abs(a[s:s + int(.24 * SR)]); hit = s + int(np.argmax(win > .35 * win.max()))
    out = a[max(0, hit - int(.003 * SR)):][:int(sec * SR)]
    if speed != 1: out = np.interp(np.arange(0, len(out) - 1, speed), np.arange(len(out)), out)
    n = len(out); fade = np.ones(n); k = int(n * .45); fade[-k:] = np.cos(np.linspace(0, np.pi / 2, k)) ** 2; return out * fade
def save(name, a, peak=.95):
    a = a / np.abs(a).max() * peak
    with tempfile.NamedTemporaryFile(suffix=".wav") as t:
        w = wave.open(t.name, "wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a * 32767).astype("<i2").tobytes()); w.close()
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", t.name, "-c:a", "libvorbis", "-q:a", "6", os.path.join(OUT, name + ".ogg")], check=True)
os.makedirs(OUT, exist_ok=True)
for kind, (sec, src, speed) in SHOTS.items():
    n = 0
    for folder, f, times in src:
        a = load(os.path.join(LIB, folder, f + ".wav"))
        for t in times:
            n += 1
            if n <= 6: save(f"{kind}_{n}", cut(body(a), t, sec, speed))
# Through a suppressor: the 9 mm shots with the crack taken off the top.
a = load(os.path.join(LIB, "Walther PPQ", "X_39P.wav"))
for n, t in enumerate([1.4, 6.44, 10.66], 1): save(f"suppressed_{n}", low(cut(body(a), t, .5), 900), .6)
mag, ar, rack = (load(os.path.join(REL, f)) for f in ("gunreload1.wav", "assaultriflereload1_0.wav", "shotguncock_0.wav"))
save("reload_1", mag); save("riflereload_1", ar); save("rack_1", rack)
save("empty_1", cut(mag, .97, .14), .6)
