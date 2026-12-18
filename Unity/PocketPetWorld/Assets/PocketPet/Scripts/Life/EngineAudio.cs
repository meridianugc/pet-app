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
        AudioSource lo, hi, turbo, shots;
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

        public void Init(string kit)
        {
            var p = EngineProfile.For(kit ?? "");
            model = new EngineModel(p);
            lo = Loop(Clip("eng-lo-" + p.Name, () => EngineSynth.EngineLoop(p, model.LowRef, false, 11)));
            hi = Loop(Clip("eng-hi-" + p.Name, () => EngineSynth.EngineLoop(p, model.HighRef, true, 12)));
            if (p.Turbo > 0) turbo = Loop(Clip("turbo", () => EngineSynth.TurboWhistle(5)));
            shots = gameObject.AddComponent<AudioSource>();
            shots.playOnAwake = false; shots.spatialBlend = 0;
        }

        /// speed01: speed / top speed. gas 0..1. on: you're driving and the engine runs. loud: exhaust upgrade.
        public void Tick(float dt, float speed01, float gas, bool on, float loud)
        {
            if (model == null) return;
            var p = model.P;
            model.Tick(dt, speed01, gas, on);
            float master = on ? p.Volume * (0.5f + 0.5f * gas) * 0.42f * loud : 0;
            float x = Mathf.Clamp01((model.Rpm - model.LowRef) / (model.HighRef - model.LowRef));
            float k = Mathf.Min(1, dt * 12);
            lo.volume = Mathf.Lerp(lo.volume, master * Mathf.Cos(x * Mathf.PI / 2), k);
            hi.volume = Mathf.Lerp(hi.volume, master * Mathf.Sin(x * Mathf.PI / 2), k);
            lo.pitch = Mathf.Clamp(model.Rpm / model.LowRef, 0.3f, 3f);
            hi.pitch = Mathf.Clamp(model.Rpm / model.HighRef, 0.3f, 3f);
            if (turbo != null)
            {
                turbo.volume = on ? p.Turbo * model.Boost * model.Boost * 0.09f * loud : 0;
                turbo.pitch = 0.55f + model.Boost * 0.85f;
            }
            if (!on) return;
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
