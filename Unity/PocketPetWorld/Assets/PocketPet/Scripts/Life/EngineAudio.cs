using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The engine you hear while driving: two engine loops (low and high revs) crossfaded and
    /// pitched to the revs, a turbo whistle, and one-shots for flutter, blow-off and crackles.
    /// Each car's EngineProfile (from its kit) decides the character; EngineModel runs the gears.
    public class EngineAudio : MonoBehaviour
    {
        EngineModel model;
        AudioSource lo, hi, turbo, shots, starter, whine;
        float baseTurbo; bool baseFlutter, baseBlowOff; int turboKit, superKit;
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

        // ---- Recorded banks (Engine Simulator by AngeTheGreat, MIT): seamless loops at set rpm, off/on throttle.
        [System.Serializable] class BankState { public float rpm, load, measuredRpm, loopScore; public string clip; }
        [System.Serializable] class BankFile { public float minRpm, maxRpm, globalGain = 1; public string startClip; public BankState[] states; }
        class Point { public float rpm; public AudioSource off, on; }
        List<Point> bank;
        float bankMin, bankMax, gasS, startWait;
        AudioClip startClip;
        bool wasOn, bankPlaying;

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
                bank.Add(new Point { rpm = kv.Key, off = Silent(cOff), on = Silent(cOn) });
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
            for (int j = 0; j < bank.Count; j++)
            {
                var pt = bank[j];
                float w = j == i ? Mathf.Cos(x * Mathf.PI / 2) : j == i + 1 ? Mathf.Sin(x * Mathf.PI / 2) : 0;
                float pitch = Mathf.Clamp(r / pt.rpm * p.Scream, 0.5f, 2.4f);
                pt.off.pitch = pitch; pt.on.pitch = pitch;
                pt.off.volume = Mathf.Lerp(pt.off.volume, master * w * Mathf.Sqrt(1 - load) * 0.8f, k);
                pt.on.volume = Mathf.Lerp(pt.on.volume, master * w * Mathf.Sqrt(load), k);
                quiet += pt.off.volume + pt.on.volume;
            }
            if (!on && quiet < 0.002f) BankPlay(false);
        }

        public void Init(string kit)
        {
            var p = EngineProfile.For(kit ?? "").Clone();
            baseTurbo = p.Turbo; baseFlutter = p.Flutter; baseBlowOff = p.BlowOff;
            model = new EngineModel(p);
            shots = gameObject.AddComponent<AudioSource>();
            shots.playOnAwake = false; shots.spatialBlend = 0;
            if (p.Turbo > 0) turbo = Loop(Clip("turbo", () => EngineSynth.TurboWhistle(5)));
            if (!string.IsNullOrEmpty(p.Bank) && LoadBank(p.Bank)) return;
            lo = Loop(Clip("eng-lo-" + p.Name, () => EngineSynth.EngineLoop(p, model.LowRef, false, 11)));
            hi = Loop(Clip("eng-hi-" + p.Name, () => EngineSynth.EngineLoop(p, model.HighRef, true, 12)));
        }

        /// Auto shop parts you can hear: a turbo kit (1 single, 2 twin, 3 big twin) adds spool, flutter and
        /// blow-off; a supercharger (1..3) adds its whine.
        public void SetMods(int turboLevel, int superLevel)
        {
            if (model == null) return;
            var p = model.P;
            turboKit = Mathf.Clamp(turboLevel, 0, 3); superKit = Mathf.Clamp(superLevel, 0, 3);
            p.Turbo = turboKit > 0 ? Mathf.Max(baseTurbo, 0.55f + 0.2f * turboKit) : baseTurbo;
            p.Flutter = baseFlutter || turboKit >= 2;
            p.BlowOff = baseBlowOff || turboKit >= 1;
            if (p.Turbo > 0 && turbo == null) turbo = Loop(Clip("turbo", () => EngineSynth.TurboWhistle(5)));
            if (superKit > 0 && whine == null) whine = Loop(Clip("whine", () => EngineSynth.Whine(8)));
        }

        /// speed01: speed / top speed. gas 0..1. on: you're driving and the engine runs. loud: exhaust upgrade.
        public void Tick(float dt, float speed01, float gas, bool on, float loud)
        {
            if (model == null) return;
            var p = model.P;
            model.Tick(dt, speed01, gas, on);
            if (bank != null) TickBank(dt, gas, on, loud);
            else
            {
            float master = on ? p.Volume * (0.5f + 0.5f * gas) * 0.42f * loud : 0;
            float x = Mathf.Clamp01((model.Rpm - model.LowRef) / (model.HighRef - model.LowRef));
            float k = Mathf.Min(1, dt * 12);
            lo.volume = Mathf.Lerp(lo.volume, master * Mathf.Cos(x * Mathf.PI / 2), k);
            hi.volume = Mathf.Lerp(hi.volume, master * Mathf.Sin(x * Mathf.PI / 2), k);
            lo.pitch = Mathf.Clamp(model.Rpm / model.LowRef, 0.3f, 3f);
            hi.pitch = Mathf.Clamp(model.Rpm / model.HighRef, 0.3f, 3f);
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
                whine.pitch = 0.35f + 1.25f * rev;
            }
            if (!on) return;
            if (model.WantFlutter || model.WantBlowOff) shots.pitch = 1;
            if (model.WantFlutter) shots.PlayOneShot(Clip("flutter", () => EngineSynth.Flutter(3)), 0.34f * p.Turbo * loud);
            if (model.WantBlowOff) shots.PlayOneShot(Clip("blowoff", () => EngineSynth.BlowOff(4)), 0.26f * Mathf.Max(0.5f, p.Turbo) * loud);
            if (model.PopNow())
            {
                shots.pitch = Random.Range(0.8f, 1.3f);
                shots.PlayOneShot(Clip("pop", () => EngineSynth.Pop(6)), Random.Range(0.25f, 0.45f) * loud);
            }
        }
    }
}
