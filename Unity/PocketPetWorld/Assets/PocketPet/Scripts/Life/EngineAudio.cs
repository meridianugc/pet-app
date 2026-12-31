using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PocketPet
{
    /// Real recordings of cars, in Resources/PocketPet/CarAudio (sources in CREDITS.txt there).
    public static class CarSound
    {
        static readonly Dictionary<string, AudioClip> found = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioClip[]> sets = new Dictionary<string, AudioClip[]>();

        public static AudioClip Clip(string name)
        {
            if (!found.TryGetValue(name, out var c)) found[name] = c = Resources.Load<AudioClip>("PocketPet/CarAudio/" + name);
            return c;
        }

        /// One of name_0, name_1, ... at random, so the same thing never sounds identical twice.
        public static AudioClip Any(string name)
        {
            if (!sets.TryGetValue(name, out var l))
            {
                var got = new List<AudioClip>();
                for (int i = 0; i < 16; i++) { var c = Clip(name + "_" + i); if (c == null) break; got.Add(c); }
                sets[name] = l = got.ToArray();
            }
            return l.Length == 0 ? null : l[Random.Range(0, l.Length)];
        }
    }

    /// The engine you hear while driving: recorded loops crossfaded and pitched to the revs, run through
    /// the exhaust that's fitted, chopping at idle with a big cam, plus boost, blow-off and crackles.
    /// Each car's EngineProfile (from its kit) decides the character; EngineModel runs the gears.
    public class EngineAudio : MonoBehaviour
    {
        EngineModel model;
        AudioSource lo, hi, turbo, shots, starter, whine;
        float baseTurbo; bool baseFlutter, baseBlowOff, basePops; int turboKit, superKit;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        static AudioClip Clip(string key, System.Func<float[]> make)
        {
            if (clips.TryGetValue(key, out var c) && c != null) return c;
            var data = make();
            c = AudioClip.Create(key, data.Length, 1, EngineSynth.Rate, false);
            c.SetData(data, 0);
            clips[key] = c;
            return c;
        }

        AudioSource Loop(AudioClip clip)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.playOnAwake = false; a.volume = 0; a.spatialBlend = 0;
            a.Play();
            return a;
        }

        // ---- Recorded banks (Engine Simulator by AngeTheGreat, MIT, and real dyno pulls cut by Tools/audio/car_audio.py):
        // seamless loops at set rpm, off/on throttle.
        [System.Serializable] class BankState { public float rpm, load, measuredRpm, loopScore; public string clip; }
        [System.Serializable] class BankFile { public float minRpm, maxRpm, globalGain = 1; public string startClip; public BankState[] states; }
        class Point { public float rpm, offV, onV; public AudioSource off, on; public AudioClip rawOff, rawOn; }
        List<Point> bank;
        float bankMin, bankMax, gasS, startWait;
        AudioClip startClip;
        bool wasOn, bankPlaying;
        float loV, hiV;

        bool LoadBank(string id)
        {
            string root = "PocketPet/EngineBanks/" + id + "/";
            var txt = Resources.Load<TextAsset>(root + "bank");
            if (txt == null) return false;
            BankFile f;
            try { f = JsonUtility.FromJson<BankFile>(txt.text); } catch { return false; }
            if (f == null || f.states == null || f.states.Length < 4) return false;
            var by = new SortedDictionary<float, BankState[]>();
            foreach (var st in f.states)
            {
                if (!by.TryGetValue(st.rpm, out var pair)) by[st.rpm] = pair = new BankState[2];
                pair[st.load > 0.5f ? 1 : 0] = st;
            }
            bank = new List<Point>();
            foreach (var kv in by)
            {
                var offS = kv.Value[0]; var onS = kv.Value[1] ?? offS; if (offS == null || offS.loopScore < 0.6f) offS = onS;
                var cOff = Resources.Load<AudioClip>(root + offS.clip.Replace(".wav", ""));
                var cOn = Resources.Load<AudioClip>(root + onS.clip.Replace(".wav", ""));
                if (cOff == null || cOn == null) continue;
                bank.Add(new Point { rpm = kv.Key, off = Silent(cOff), on = Silent(cOn), rawOff = cOff, rawOn = cOn });
            }
            if (bank.Count < 2) { bank = null; return false; }
            bankMin = f.minRpm > 0 ? f.minRpm : bank[0].rpm;
            bankMax = f.maxRpm > bankMin ? f.maxRpm : bank[bank.Count - 1].rpm;
            if (!string.IsNullOrEmpty(f.startClip)) startClip = Resources.Load<AudioClip>(root + f.startClip.Replace(".wav", ""));
            return true;
        }

        AudioSource Silent(AudioClip clip)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.playOnAwake = false; a.volume = 0; a.spatialBlend = 0;
            return a;
        }

        void BankPlay(bool play)
        {
            if (bankPlaying == play) return;
            bankPlaying = play;
            foreach (var pt in bank) { if (play) { pt.off.Play(); pt.on.Play(); } else { pt.off.Stop(); pt.on.Stop(); } }
        }

        void TickBank(float dt, float gas, bool on, float loud)
        {
            var p = model.P;
            if (on && !wasOn && startClip != null) { if (starter == null) { starter = gameObject.AddComponent<AudioSource>(); starter.playOnAwake = false; starter.spatialBlend = 0; } starter.PlayOneShot(startClip, 0.5f * loud); startWait = 1.3f; }
            wasOn = on;
            startWait = Mathf.Max(0, startWait - dt);
            gasS = Mathf.Lerp(gasS, gas, Mathf.Min(1, dt * 9));
            // The car's own rev range mapped onto the recorded engine's range.
            float t = Mathf.Clamp01((model.Rpm - p.Idle) / (p.Redline - p.Idle));
            float r = bankMin + t * (bankMax - bankMin);
            int i = 0; while (i < bank.Count - 2 && r > bank[i + 1].rpm) i++;
            float x = Mathf.Clamp01((r - bank[i].rpm) / (bank[i + 1].rpm - bank[i].rpm));
            // Short crossfades: two different recordings playing together comb-filter ("phasey"), so each loop
            // plays alone for most of its range and only hands over in the middle.
            x = Mathf.Clamp01((x - 0.35f) / 0.3f);
            float load = Mathf.Clamp01((gasS - 0.2f) / 0.35f);
            float master = on ? 0.45f * loud * (0.8f + 0.2f * gasS) * (1 - startWait / 1.3f) : 0;
            if (on) BankPlay(true);
            float k = Mathf.Min(1, dt * 14), quiet = 0;
            float chop = Chop(dt, on, gas), real = CamIdle(on ? master : 0, chop, gas), bend = 1 + (lope - 1) * 0.07f * chop;
            float beat = Mathf.LerpUnclamped(1, lope, chop) * Mathf.Sqrt(1 - real);
            for (int j = 0; j < bank.Count; j++)
            {
                var pt = bank[j];
                float w = j == i ? Mathf.Cos(x * Mathf.PI / 2) : j == i + 1 ? Mathf.Sin(x * Mathf.PI / 2) : 0;
                float pitch = Mathf.Clamp(r / pt.rpm * p.Scream * bend, 0.5f, 2.4f);
                pt.off.pitch = pitch; pt.on.pitch = pitch;
                pt.offV = Mathf.Lerp(pt.offV, master * w * Mathf.Sqrt(1 - load) * 0.8f, k);
                pt.onV = Mathf.Lerp(pt.onV, master * w * Mathf.Sqrt(load), k);
                pt.off.volume = pt.offV * beat; pt.on.volume = pt.onV * beat;
                quiet += pt.offV + pt.onV;
            }
            if (!on && quiet < 0.002f) BankPlay(false);
        }

        public void Init(string kit)
        {
            var p = EngineProfile.For(kit ?? "").Clone();
            baseTurbo = p.Turbo; baseFlutter = p.Flutter; baseBlowOff = p.BlowOff; basePops = p.Pops;
            model = new EngineModel(p);
            shots = gameObject.AddComponent<AudioSource>();
            shots.playOnAwake = false; shots.spatialBlend = 0;
            if (p.Turbo > 0) turbo = Loop(CarSound.Clip("spool") ?? Clip("turbo", () => EngineSynth.TurboWhistle(5)));
            if (!string.IsNullOrEmpty(p.Bank) && LoadBank(p.Bank)) return;
            if (p.Electric)
            {
                lo = Loop(Clip("motor-lo", () => EngineSynth.MotorWhine(21, false))); hi = Loop(Clip("motor-hi", () => EngineSynth.MotorWhine(22, true)));
                rawLo = lo.clip; rawHi = hi.clip; return;
            }
            lo = Loop(Clip("eng-lo-" + p.Name, () => EngineSynth.EngineLoop(p, model.LowRef, false, 11)));
            hi = Loop(Clip("eng-hi-" + p.Name, () => EngineSynth.EngineLoop(p, model.HighRef, true, 12)));
            rawLo = lo.clip; rawHi = hi.clip;
        }

        // ---- The parts that are fitted ----

        EngineParts parts;
        ExhaustVoice voice = ExhaustVoice.For(default);
        string bakedKey;                              // the parts the loops were last run through
        Task<List<float[]>> baking;
        string bakingKey;
        List<AudioClip> raws;
        readonly List<AudioClip> made = new List<AudioClip>();
        AudioClip rawLo, rawHi;
        AudioSource camSrc;
        bool realWhine;
        float lope = 1, lopeAt;

        /// Everything the auto shop bolted on that you can hear. A turbo kit (1 single, 2 twin, 3 big twin)
        /// adds spool, flutter and blow-off; a supercharger (1..3) its whine; a cam makes the idle chop;
        /// an intake growls on throttle; and every exhaust has its own voice.
        public void SetParts(EngineParts fitted)
        {
            if (model == null) return;
            parts = fitted;
            voice = ExhaustVoice.For(fitted);
            model.P.Pops = basePops || voice.Pops >= 1.05f;
            model.PopScale = voice.Pops;
            SetMods(fitted.Turbo, fitted.Super);
        }

        /// Runs the recorded loops through the exhaust, off the main thread, and swaps them in when ready.
        void Bake()
        {
            if (baking != null)
            {
                if (!baking.IsCompleted) return;
                var done = baking.Status == TaskStatus.RanToCompletion ? baking.Result : null;
                baking = null;
                bakedKey = bakingKey;
                if (done != null) Fit(done);
                return;
            }
            string key = parts.BankKey;
            if (key == bakedKey || model.P.Scream > 1.2f || model.P.Electric) return;      // a formula car keeps its open pipes
            var load = new List<float>();
            raws = new List<AudioClip>();
            if (bank != null) foreach (var pt in bank) { raws.Add(pt.rawOff); load.Add(0); raws.Add(pt.rawOn); load.Add(1); }
            else { raws.Add(rawLo); load.Add(0.4f); raws.Add(rawHi); load.Add(1); }
            var cam = model.P.Cyl == 8 && parts.Cam > 0 ? CarSound.Clip("camidle_" + Mathf.Clamp(parts.Cam, 1, 3)) : null;
            if (cam != null) { raws.Add(cam); load.Add(0.3f); }
            var data = new List<float[]>(); var rates = new List<int>();
            foreach (var c in raws) { var d = new float[c.samples * c.channels]; c.GetData(d, 0); data.Add(d); rates.Add(c.frequency * c.channels); }
            var v = ExhaustVoice.For(parts); int intake = parts.Intake;
            bakingKey = key;
            baking = Task.Run(() =>
            {
                var l = new List<float[]>();
                for (int i = 0; i < data.Count; i++) l.Add(v.Apply(data[i], rates[i], load[i], intake));
                return l;
            });
        }

        void Fit(List<float[]> loops)
        {
            var old = new List<AudioClip>(made);
            made.Clear();
            AudioClip Make(int i) { var c = AudioClip.Create("pipe", loops[i].Length / raws[i].channels, raws[i].channels, raws[i].frequency, false); c.SetData(loops[i], 0); made.Add(c); return c; }
            void Swap(AudioSource a, AudioClip c, bool play) { int at = a.clip != null && a.isPlaying ? a.timeSamples : 0; a.clip = c; if (play) { a.Play(); a.timeSamples = Mathf.Min(at, c.samples - 1); } }
            int n = 0;
            if (bank != null) foreach (var pt in bank) { Swap(pt.off, Make(n++), bankPlaying); Swap(pt.on, Make(n++), bankPlaying); }
            else { Swap(lo, Make(n++), true); Swap(hi, Make(n++), true); }
            if (n < loops.Count) { if (camSrc == null) camSrc = Silent(null); Swap(camSrc, Make(n), true); }
            else if (camSrc != null) { camSrc.Stop(); camSrc.clip = null; }
            foreach (var c in old) Destroy(c);
        }

        void OnDestroy() { foreach (var c in made) if (c != null) Destroy(c); }

        /// How hard the idle is chopping right now, and moves the beat along.
        float Chop(float dt, bool on, float gas)
        {
            float a = on ? CamLope.Amount(parts.Cam, model.Rpm, model.P.Idle) * (1 - 0.7f * Mathf.Clamp01(gas * 1.5f)) : 0;
            lopeAt += dt * (0.8f + 0.2f * model.Rpm / model.P.Idle);
            lope = CamLope.At(lopeAt);
            return a;
        }

        /// A V8 with a cam idles on the real recording, handing over to the rev loops as you give it gas.
        /// Returns how much of the idle it has taken over.
        float CamIdle(float master, float chop, float gas)
        {
            if (camSrc == null || camSrc.clip == null) return 0;
            float x = Mathf.Clamp01((model.P.Idle * 1.7f - model.Rpm) / (model.P.Idle * 0.6f)) * (1 - Mathf.Clamp01(gas * 3));
            camSrc.volume = Mathf.Lerp(camSrc.volume, master * 1.15f * Mathf.Sqrt(x), 0.2f);
            camSrc.pitch = Mathf.Clamp(model.Rpm / model.P.Idle, 0.9f, 1.5f);
            return x;
        }

        /// Silent at rest; the whine climbs with speed, louder under power and when it brakes itself back into the battery.
        void TickMotor(float dt, float speed01, float gas, bool on)
        {
            float v = Mathf.Clamp01(speed01), k = Mathf.Min(1, dt * 8), pull = Mathf.Max(gas, v > 0.03f && gas < 0.05f ? 0.35f : 0);
            float master = on ? model.P.Volume * Mathf.Clamp01(v * 14 + gas * 0.25f) * (0.12f + 0.3f * pull) : 0, x = Mathf.Clamp01(v * 2.2f);
            loV = Mathf.Lerp(loV, master * Mathf.Cos(x * Mathf.PI / 2), k); hiV = Mathf.Lerp(hiV, master * 0.6f * Mathf.Sin(x * Mathf.PI / 2), k);
            lo.volume = loV; hi.volume = hiV;
            lo.pitch = 0.35f + v * 3.2f; hi.pitch = 0.4f + v * 1.7f;
        }

        void SetMods(int turboLevel, int superLevel)
        {
            var p = model.P;
            turboKit = Mathf.Clamp(turboLevel, 0, 3); superKit = Mathf.Clamp(superLevel, 0, 3);
            p.Turbo = turboKit > 0 ? Mathf.Max(baseTurbo, 0.55f + 0.2f * turboKit) : baseTurbo;
            p.Flutter = baseFlutter || turboKit >= 2;
            p.BlowOff = baseBlowOff || turboKit >= 1;
            if (p.Turbo > 0 && turbo == null) turbo = Loop(CarSound.Clip("spool") ?? Clip("turbo", () => EngineSynth.TurboWhistle(5)));
            if (superKit > 0 && whine == null)
            {
                realWhine = CarSound.Clip("blower") != null;
                whine = Loop(realWhine ? CarSound.Clip("blower") : Clip("whine", () => EngineSynth.Whine(8)));
            }
        }

        /// The gears the car itself is in (count 0: the engine picks its own), and how far the wheels are spinning.
        public void Gears(int count, int gear, float spin) { if (model != null) { model.Count = count; model.In = gear; model.Spin = spin; } }

        /// speed01: speed / top speed. gas 0..1. on: you're driving and the engine runs. loud: exhaust upgrade.
        public void Tick(float dt, float speed01, float gas, bool on, float loud)
        {
            if (model == null) return;
            var p = model.P;
            model.Tick(dt, speed01, gas, on);
            if (on) Bake();
            if (p.Electric) { TickMotor(dt, speed01, gas, on); return; }
            loud *= voice.Loud;
            if (bank != null) TickBank(dt, gas, on, loud);
            else
            {
            float master = on ? p.Volume * (0.5f + 0.5f * gas) * 0.42f * loud : 0;
            float x = Mathf.Clamp01((model.Rpm - model.LowRef) / (model.HighRef - model.LowRef));
            float k = Mathf.Min(1, dt * 12);
            float chop = Chop(dt, on, gas), real = CamIdle(on ? master : 0, chop, gas), bend = 1 + (lope - 1) * 0.07f * chop;
            float beat = Mathf.LerpUnclamped(1, lope, chop) * Mathf.Sqrt(1 - real);
            loV = Mathf.Lerp(loV, master * Mathf.Cos(x * Mathf.PI / 2), k);
            hiV = Mathf.Lerp(hiV, master * Mathf.Sin(x * Mathf.PI / 2), k);
            lo.volume = loV * beat; hi.volume = hiV * beat;
            lo.pitch = Mathf.Clamp(model.Rpm / model.LowRef * bend, 0.3f, 3f);
            hi.pitch = Mathf.Clamp(model.Rpm / model.HighRef * bend, 0.3f, 3f);
            }
            if (turbo != null)
            {
                turbo.volume = on ? p.Turbo * model.Boost * model.Boost * 0.09f * loud * (turboKit >= 2 ? 1.3f : 1f) : 0;
                turbo.pitch = (0.55f + model.Boost * 0.85f) * (turboKit >= 3 ? 0.85f : 1f);   // a bigger turbo spools lower
            }
            if (whine != null)
            {
                float rev = Mathf.Clamp01(model.Rpm / p.Redline);
                whine.volume = on && superKit > 0 ? (0.035f + 0.02f * superKit) * rev * (0.35f + 0.65f * gas) * loud : 0;
                whine.pitch = realWhine ? 0.7f + 1.15f * rev : 0.35f + 1.25f * rev;
            }
            if (!on) return;
            if (model.WantFlutter || model.WantBlowOff) shots.pitch = 1;
            if (model.WantFlutter) shots.PlayOneShot(CarSound.Any("flutter") ?? Clip("flutter", () => EngineSynth.Flutter(3)), 0.34f * p.Turbo * loud);
            if (model.WantBlowOff) shots.PlayOneShot(CarSound.Any("blowoff") ?? Clip("blowoff", () => EngineSynth.BlowOff(4)), 0.26f * Mathf.Max(0.5f, p.Turbo) * loud);
            if (model.PopNow())
            {
                shots.pitch = Random.Range(0.8f, 1.3f);
                shots.PlayOneShot(CarSound.Any("pop") ?? Clip("pop", () => EngineSynth.Pop(6)), Random.Range(0.25f, 0.45f) * loud * Mathf.Clamp(voice.Pops, 0.5f, 1.6f));
            }
        }
    }
}
