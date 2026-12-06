using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum Sound { Coo, Babble, Giggle, Cry, Whimper, Burp, Yawn, Suck, Pat, Chime, Pop, Snore }

    /// Makes every baby sound by synthesis, so no recordings are needed and the voice
    /// can grow up later: a tiny vocal model (a pitch with vowel formants) shaped into
    /// coos, babble, giggles and cries, plus a few soft effects.
    public class Babble : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource voice;
        AudioSource effects;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        float nextAllowed;

        /// Higher is a smaller, squeakier voice. It drops a little as the pet grows.
        public float Pitch = 1f;

        public static Babble Build(Transform parent)
        {
            var go = new GameObject("Babble");
            go.transform.SetParent(parent, false);
            var babble = go.AddComponent<Babble>();
            babble.voice = go.AddComponent<AudioSource>();
            babble.voice.playOnAwake = false;
            babble.effects = go.AddComponent<AudioSource>();
            babble.effects.playOnAwake = false;
            return babble;
        }

        public void Play(Sound sound, float volume = 0.8f)
        {
            bool isVoice = sound != Sound.Pat && sound != Sound.Chime && sound != Sound.Pop && sound != Sound.Suck;
            if (isVoice && voice.isPlaying && Time.time < nextAllowed) return;
            int variant = Random.Range(0, 4);
            var clip = Clip(sound, variant);
            var source = isVoice ? voice : effects;
            source.pitch = isVoice ? Pitch * Random.Range(0.96f, 1.05f) : Random.Range(0.95f, 1.05f);
            if (isVoice)
            {
                source.clip = clip;
                source.volume = volume;
                source.Play();
                nextAllowed = Time.time + clip.length * 0.8f;
            }
            else source.PlayOneShot(clip, volume);
        }

        AudioClip Clip(Sound sound, int variant)
        {
            string key = sound + "_" + variant;
            if (clips.TryGetValue(key, out var clip)) return clip;
            var rng = new System.Random(key.GetHashCode());
            float[] data;
            switch (sound)
            {
                case Sound.Coo: data = Voice(rng, new[] { Syl(V.Oo, 0.45f, 520, 600, 0.9f) }); break;
                case Sound.Babble: data = Voice(rng, RandomSyllables(rng, 2 + variant % 3)); break;
                case Sound.Giggle: data = Voice(rng, Giggles(rng)); break;
                case Sound.Cry: data = Voice(rng, new[] { Syl(V.Ah, 0.12f, 480, 620, 0.8f, 0.01f), Syl(V.Eh, 0.9f, 640, 520, 1f, 0.03f, true) }); break;
                case Sound.Whimper: data = Voice(rng, new[] { Syl(V.Uh, 0.35f, 560, 470, 0.5f), Syl(V.Uh, 0.3f, 520, 440, 0.4f) }); break;
                case Sound.Burp: data = Burp(rng); break;
                case Sound.Yawn: data = Voice(rng, new[] { Syl(V.Ah, 0.8f, 560, 340, 0.6f), Syl(V.Oo, 0.3f, 360, 320, 0.25f) }); break;
                case Sound.Snore: data = Voice(rng, new[] { Syl(V.Uh, 0.7f, 260, 240, 0.12f, 0, true) }); break;
                case Sound.Suck: data = Click(rng, 0.09f, 900); break;
                case Sound.Pat: data = Click(rng, 0.07f, 180); break;
                case Sound.Pop: data = Click(rng, 0.08f, 1400); break;
                default: data = Chime(); break;
            }
            clip = AudioClip.Create(key, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[key] = clip;
            return clip;
        }

        // A vowel is described by its first two formants (the resonances that make "ah" vs "oo").
        struct V
        {
            public float F1, F2;
            public V(float f1, float f2) { F1 = f1; F2 = f2; }
            public static readonly V Ah = new V(850, 1600);
            public static readonly V Eh = new V(600, 2100);
            public static readonly V Ee = new V(320, 2600);
            public static readonly V Oo = new V(350, 900);
            public static readonly V Uh = new V(650, 1250);
        }

        struct Syllable
        {
            public V Vowel;
            public float Seconds, StartHz, EndHz, Loud, Consonant;
            public bool Wobble;
        }

        static Syllable Syl(V vowel, float seconds, float startHz, float endHz, float loud, float consonant = 0, bool wobble = false)
            => new Syllable { Vowel = vowel, Seconds = seconds, StartHz = startHz, EndHz = endHz, Loud = loud, Consonant = consonant, Wobble = wobble };

        static Syllable[] RandomSyllables(System.Random rng, int count)
        {
            var vowels = new[] { V.Ah, V.Eh, V.Ee, V.Oo, V.Uh };
            var list = new Syllable[count];
            float baseHz = 470 + (float)rng.NextDouble() * 80;
            for (int i = 0; i < count; i++)
            {
                float start = baseHz * (1 + (float)(rng.NextDouble() - 0.4) * 0.3f);
                list[i] = Syl(vowels[rng.Next(vowels.Length)], 0.13f + (float)rng.NextDouble() * 0.12f, start, start * (0.9f + (float)rng.NextDouble() * 0.25f), 0.75f, 0.025f);
            }
            return list;
        }

        static Syllable[] Giggles(System.Random rng)
        {
            int count = 4 + rng.Next(3);
            var list = new Syllable[count];
            for (int i = 0; i < count; i++)
            {
                float hz = 700 - i * 25 + (float)rng.NextDouble() * 40;
                list[i] = Syl(V.Ee, 0.085f, hz, hz * 0.93f, 0.8f - i * 0.06f, 0.02f);
            }
            return list;
        }

        /// Glottal pulses filtered through two formant resonators, with a soft breathy noise.
        static float[] Voice(System.Random rng, Syllable[] syllables)
        {
            var output = new List<float>();
            float phase = 0;
            foreach (var s in syllables)
            {
                int n = (int)(s.Seconds * Rate);
                var r1 = new Resonator(s.Vowel.F1, 90);
                var r2 = new Resonator(s.Vowel.F2, 140);
                for (int i = 0; i < n; i++)
                {
                    float p = i / (float)n;
                    float hz = Mathf.Lerp(s.StartHz, s.EndHz, p);
                    if (s.Wobble) hz *= 1 + Mathf.Sin(i / (float)Rate * 2 * Mathf.PI * 6) * 0.04f;
                    hz *= 1 + Mathf.Sin(i / (float)Rate * 2 * Mathf.PI * 5.5f) * 0.008f;
                    phase += hz / Rate;
                    if (phase >= 1) phase -= 1;
                    // A soft sawtooth-like pulse is a good stand-in for vocal cords.
                    float source = (1 - 2 * phase) * 0.6f + ((float)rng.NextDouble() - 0.5f) * 0.08f;
                    float shaped = r1.Step(source) * 0.9f + r2.Step(source) * 0.45f;
                    float attack = Mathf.Clamp01(p / 0.12f);
                    float release = Mathf.Clamp01((1 - p) / 0.25f);
                    float env = attack * release * s.Loud;
                    float consonant = s.Consonant > 0 && i < s.Consonant * Rate ? ((float)rng.NextDouble() - 0.5f) * 0.3f : 0;
                    output.Add(Mathf.Clamp(shaped * env * 0.22f + consonant, -1, 1));
                }
                int gap = (int)(0.035f * Rate);
                for (int i = 0; i < gap; i++) output.Add(0);
            }
            return output.ToArray();
        }

        static float[] Burp(System.Random rng)
        {
            int n = (int)(0.35f * Rate);
            var data = new float[n];
            float phase = 0;
            var r = new Resonator(400, 120);
            for (int i = 0; i < n; i++)
            {
                float p = i / (float)n;
                float hz = 110 + 30 * Mathf.Sin(p * 20) + (float)rng.NextDouble() * 25;
                phase = (phase + hz / Rate) % 1f;
                float env = Mathf.Clamp01(p / 0.05f) * Mathf.Clamp01((1 - p) / 0.3f);
                data[i] = Mathf.Clamp(r.Step(1 - 2 * phase) * env * 0.35f, -1, 1);
            }
            return data;
        }

        static float[] Click(System.Random rng, float seconds, float hz)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            var r = new Resonator(hz, 300);
            for (int i = 0; i < n; i++)
            {
                float p = i / (float)n;
                float env = Mathf.Exp(-p * 8);
                data[i] = Mathf.Clamp(r.Step(((float)rng.NextDouble() - 0.5f) * 2) * env * 0.5f, -1, 1);
            }
            return data;
        }

        /// A bright three-note sparkle for special moments like a new "first".
        static float[] Chime()
        {
            float[] notes = { 1046.5f, 1318.5f, 1568f, 2093f };
            int each = (int)(0.16f * Rate);
            int n = each * notes.Length + Rate;
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                for (int i = 0; i < Rate; i++)
                {
                    int index = k * each + i;
                    if (index >= n) break;
                    float time = i / (float)Rate;
                    float env = Mathf.Exp(-time * 3.2f);
                    data[index] += (Mathf.Sin(2 * Mathf.PI * notes[k] * time) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[k] * time)) * env * 0.18f;
                }
            }
            return data;
        }

        /// A two-pole band-pass filter that rings at a chosen frequency.
        struct Resonator
        {
            float a1, a2, gain, y1, y2;
            public Resonator(float hz, float bandwidth)
            {
                float r = Mathf.Exp(-Mathf.PI * bandwidth / Rate);
                a1 = 2 * r * Mathf.Cos(2 * Mathf.PI * hz / Rate);
                a2 = -r * r;
                gain = 1 - r;
                y1 = y2 = 0;
            }
            public float Step(float x)
            {
                float y = gain * x + a1 * y1 + a2 * y2;
                y2 = y1;
                y1 = y;
                return y;
            }
        }
    }
}
