using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Body movement layered on top of a person's idle or sitting clip, for club crowds:
    /// dancing to the beat (six styles, bouncing, hip sway, head nods), sipping a drink,
    /// talking with your hands, or working the decks. Works in world space around the
    /// person's own axes, so it fits any of the people models.
    public class Groove : MonoBehaviour
    {
        public enum Mode { Off, Dance, Sip, Chat, Dj, Hug, Kiss, Hand, Lean }
        /// Which side your partner is on (+1 right, -1 left), for holding hands and leaning in.
        public float Side = 1;
        float touchK; Mode touchWas;
        public Mode Now = Mode.Dance;
        public int Style;
        public float Energy = 1;
        /// Turns toward this point while dancing (a partner, the DJ).
        public Vector3? Face;
        /// Off for you: the game turns your body, the dance only moves your limbs.
        public bool TurnBody = true;

        /// The beat everyone moves to, and how hyped the room is (0 to 1).
        public static float Bpm = 124;
        public static float Hype;
        public static float Beat => Time.time * Bpm / 60f;

        Transform hips, torso, head, uaL, uaR, laL, laR;
        Avatar look;
        float seed, yawDrift, actClock, actT = -1, actLen = 1.4f;
        bool found;
        Quaternion baseRot;
        bool baseSet;

        void Awake()
        {
            seed = Random.value * 100f;
            actClock = Random.Range(2f, 9f);
            look = GetComponent<Avatar>();
        }

        void Find()
        {
            found = false;
            hips = torso = head = uaL = uaR = laL = laR = null;
            foreach (var b in GetComponentsInChildren<Transform>())
                switch (b.name)
                {
                    case "Hips": hips = b; break;
                    case "Torso": torso = b; break;
                    case "Head": head = b; break;
                    case "UpperArm.L": uaL = b; break;
                    case "UpperArm.R": uaR = b; break;
                    case "LowerArm.L": laL = b; break;
                    case "LowerArm.R": laR = b; break;
                }
            found = hips != null && uaL != null && uaR != null;
        }

        public void Restart() { found = false; baseSet = false; }

        static void Rot(Transform b, Vector3 axis, float deg) { if (b != null && deg != 0) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation; }

        void LateUpdate()
        {
            if (Now == Mode.Off) { baseSet = false; touchWas = Mode.Off; return; }
            if (!found || hips == null) { Find(); if (!found) return; }
            if (Now >= Mode.Hug) { Touch(); return; }
            if (look != null && look.Current != "idle" && look.Current != "sitdown") return;   // a cheer or a walk plays as is
            float t = Time.time;
            var up = transform.up; var fwd = transform.forward; var right = transform.right;
            float b = Beat + seed * 0.013f;
            float s = Mathf.Sin(b * Mathf.PI * 2);          // once a beat
            float half = Mathf.Sin(b * Mathf.PI);           // once every two beats
            float onBeat = Mathf.Pow(Mathf.Abs(Mathf.Cos(b * Mathf.PI)), 3);   // spikes on the beat
            float amp = Energy * (0.8f + 0.45f * Hype);
            actClock -= Time.deltaTime;

            switch (Now)
            {
                case Mode.Dance:
                {
                    // Drift a little to the left and right over time, or face a partner.
                    if (!baseSet) { baseRot = transform.rotation; baseSet = true; }
                    Quaternion want = baseRot * Quaternion.Euler(0, Mathf.Sin(t * 0.17f + seed) * 18, 0);
                    if (Face.HasValue)
                    {
                        var d = Face.Value - transform.position; d.y = 0;
                        if (d.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(d);
                    }
                    if (TurnBody) transform.rotation = Quaternion.Slerp(transform.rotation, want, 1 - Mathf.Exp(-Time.deltaTime * 2f));
                    // Bounce, hip sway and the upper body moving against it.
                    hips.position += up * (0.05f * amp * (1 - onBeat));
                    Rot(hips, up, 11 * amp * half);
                    Rot(hips, fwd, 4 * amp * half);
                    Rot(torso, up, -15 * amp * half);
                    Rot(torso, right, 6 * amp * onBeat);
                    Rot(head, right, 10 * amp * onBeat - 3);
                    Rot(head, fwd, 5 * amp * half);
                    Arms(amp, s, half, onBeat, up, fwd, right);
                    break;
                }
                case Mode.Sip:
                {
                    // Sway a touch to the music, and lift the glass now and then.
                    Rot(torso, up, 5 * half);
                    Rot(head, right, 4 * onBeat);
                    if (actT < 0 && actClock <= 0) { actT = 0; actLen = Random.Range(1.2f, 1.8f); actClock = Random.Range(6f, 14f); }
                    float lift = Envelope();
                    Rot(uaR, right, -55 * lift);
                    Rot(uaR, fwd, 14 * lift);
                    Rot(laR, right, -95 * lift);
                    Rot(head, right, -10 * lift);
                    break;
                }
                case Mode.Chat:
                {
                    Rot(head, right, 4 * Mathf.Sin(t * 1.7f + seed));
                    Rot(torso, up, 4 * Mathf.Sin(t * 0.6f + seed));
                    if (actT < 0 && actClock <= 0) { actT = 0; actLen = Random.Range(1.4f, 2.6f); actClock = Random.Range(3f, 8f); Style = Random.Range(0, 3); }
                    float g = Envelope();
                    float wave = Mathf.Sin(t * 5 + seed) * 8 * g;
                    if (Style != 1) { Rot(uaR, right, -40 * g); Rot(laR, right, -55 * g + wave); }
                    if (Style != 0) { Rot(uaL, right, -38 * g); Rot(laL, right, -52 * g - wave); }
                    if (Style == 2) Rot(head, right, -6 * g);
                    break;
                }
                case Mode.Dj:
                {
                    hips.position += up * (0.03f * (1 - onBeat));
                    Rot(head, right, 14 * onBeat - 2);
                    Rot(torso, right, 8 + 5 * onBeat);
                    // Left hand on the decks, right hand up on the drop.
                    Rot(uaL, right, -55); Rot(laL, right, -45 + 6 * s);
                    if (actT < 0 && actClock <= 0) { actT = 0; actLen = Random.Range(1.6f, 3f); actClock = Random.Range(4f, 9f); }
                    float r = Envelope();
                    Rot(uaR, right, -55 * (1 - r)); Rot(laR, right, -45 * (1 - r));
                    Rot(uaR, fwd, 150 * r + 14 * s * r);
                    break;
                }
            }
        }

        /// Two people together: a hug, a kiss on the cheek, holding hands, leaning in on the couch.
        void Touch()
        {
            if (Now != touchWas) { touchWas = Now; touchK = 0; }
            touchK = Mathf.Min(1, touchK + Time.deltaTime * 3.5f);
            float k = Mathf.SmoothStep(0, 1, touchK);
            var up = transform.up; var fwd = transform.forward; var right = transform.right;
            switch (Now)
            {
                case Mode.Hug:
                    Rot(torso, right, 7 * k);
                    Rot(uaR, right, -72 * k); Rot(uaL, right, -72 * k);
                    Rot(uaR, up, -32 * k); Rot(uaL, up, 32 * k);
                    Rot(laR, up, -62 * k); Rot(laL, up, 62 * k);
                    Rot(head, up, 24 * k);
                    break;
                case Mode.Kiss:
                    Rot(torso, right, 11 * k);
                    Rot(head, right, 8 * k); Rot(head, up, 22 * k * Side);
                    Rot(uaR, right, -32 * k); Rot(laR, right, -42 * k);
                    break;
                case Mode.Hand:
                    if (Side > 0) { Rot(uaR, fwd, 15 * k); Rot(uaR, right, -10 * k); }
                    else { Rot(uaL, fwd, -15 * k); Rot(uaL, right, -10 * k); }
                    break;
                case Mode.Lean:
                    Rot(torso, fwd, -11 * k * Side);
                    Rot(head, fwd, -15 * k * Side);
                    break;
            }
        }

        float Envelope()
        {
            if (actT < 0) return 0;
            actT += Time.deltaTime;
            if (actT > actLen) { actT = -1; return 0; }
            float k = actT / actLen;
            return Mathf.SmoothStep(0, 1, Mathf.Min(k * 4, (1 - k) * 4, 1));
        }

        void Arms(float amp, float s, float half, float onBeat, Vector3 up, Vector3 fwd, Vector3 right)
        {
            switch (Style % 6)
            {
                case 0:   // fist pump with the right hand
                    Rot(uaR, fwd, 125 + 25 * onBeat * amp);
                    Rot(uaR, right, -25);
                    Rot(laR, right, -30 - 25 * onBeat);
                    Rot(uaL, fwd, -18 - 10 * half); Rot(laL, right, -45);
                    break;
                case 1:   // both hands up, swaying
                    Rot(uaR, fwd, 150 + 12 * half * amp);
                    Rot(uaL, fwd, -150 + 12 * half * amp);
                    Rot(laR, fwd, 15 * s); Rot(laL, fwd, -15 * s);
                    break;
                case 2:   // elbows in, hands bobbing in front
                    Rot(uaR, right, -40 - 14 * half); Rot(uaL, right, -40 + 14 * half);
                    Rot(laR, right, -70 + 18 * s); Rot(laL, right, -70 - 18 * s);
                    break;
                case 3:   // arms out wide and floating
                    Rot(uaR, fwd, 65 + 20 * half); Rot(uaL, fwd, -65 + 20 * half);
                    Rot(uaR, right, -30); Rot(uaL, right, -30);
                    Rot(laR, right, -20 * onBeat); Rot(laL, right, -20 * onBeat);
                    break;
                case 4:   // pointing up on the beat
                    Rot(uaR, right, -120 - 30 * onBeat * amp);
                    Rot(uaR, fwd, 25);
                    Rot(uaL, fwd, -35); Rot(laL, right, -80);
                    break;
                default:  // clapping in front
                    Rot(uaR, right, -55); Rot(uaL, right, -55);
                    Rot(uaR, up, -18 * onBeat); Rot(uaL, up, 18 * onBeat);
                    Rot(laR, right, -60); Rot(laL, right, -60);
                    break;
            }
        }
    }

    /// A clubgoer who doesn't stay put: walks between the bar and the dance floor (or the
    /// tables), dances or sips for a while, then moves on.
    public class ClubWalker : MonoBehaviour
    {
        public List<Vector3> Spots = new List<Vector3>();
        public List<bool> DanceAt = new List<bool>();
        Avatar look;
        Groove groove;
        int at = -1;

        void Start()
        {
            look = GetComponent<Avatar>();
            groove = GetComponent<Groove>();
            StartCoroutine(Loop());
        }

        void OnEnable() { if (look != null) StartCoroutine(Loop()); }

        IEnumerator Loop()
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 6f));
            while (true)
            {
                int next = Random.Range(0, Spots.Count);
                if (next == at) next = (next + 1) % Spots.Count;
                at = next;
                var to = Spots[at] + new Vector3(Random.Range(-0.4f, 0.4f), 0, Random.Range(-0.4f, 0.4f));
                if (groove != null) groove.Now = Groove.Mode.Off;
                look.Play("walk");
                while (true)
                {
                    var d = to - transform.position; d.y = 0;
                    if (d.magnitude < 0.08f) break;
                    var dir = d.normalized;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-Time.deltaTime * 6));
                    float speed = 1.2f * Mathf.Clamp01(d.magnitude / 0.6f + 0.35f);
                    transform.position += dir * Mathf.Min(d.magnitude, speed * Time.deltaTime);
                    yield return null;
                }
                look.Play("idle");
                if (groove != null)
                {
                    groove.Restart();
                    groove.Now = DanceAt[at] ? Groove.Mode.Dance : Groove.Mode.Sip;
                    groove.Style = Random.Range(0, 6);
                }
                yield return new WaitForSeconds(Random.Range(14f, 38f));
            }
        }
    }

    /// The music: a four-on-the-floor house beat made on the fly (kick, clap, hats, an
    /// offbeat bass line and a pumping chord pad), so the club needs no audio files.
    /// Muffled when you hear it from the street.
    public class ClubBeat : MonoBehaviour
    {
        AudioSource src;
        const int Rate = 44100;
        volatile float volume, muffle;
        float targetVolume, targetMuffle;
        /// Beats per minute, and a smoother, slower groove for the lounge.
        public volatile float Tempo = 124;
        public volatile bool Smooth;
        long n;
        double kickPhase, bassPhase;
        double[] padPhase = new double[3];
        float lp, bassLp, hatHp, hatPrev, clapLp;
        uint noise = 22222;
        static readonly float[][] Chords =
        {
            new[] { 220f, 261.63f, 329.63f },   // A minor
            new[] { 174.61f, 220f, 261.63f },   // F
            new[] { 261.63f, 329.63f, 392f },   // C
            new[] { 196f, 246.94f, 293.66f },   // G
        };
        static readonly float[] Roots = { 55f, 43.65f, 65.41f, 49f };

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0;
            src.loop = true;
            src.playOnAwake = false;
            src.clip = AudioClip.Create("Club beat", Rate, 1, Rate, true, Fill);
            src.volume = 1;
        }

        /// How loud (0 off) and how muffled (0 clear, 1 through the walls).
        public void Set(float vol, float muf) { targetVolume = vol; targetMuffle = muf; }

        void Update()
        {
            volume = Mathf.MoveTowards(volume, targetVolume, Time.unscaledDeltaTime * 0.8f);
            muffle = Mathf.MoveTowards(muffle, targetMuffle, Time.unscaledDeltaTime * 2f);
            Groove.Bpm = Tempo;
            if (volume > 0.001f && !src.isPlaying) src.Play();
            else if (volume <= 0.001f && targetVolume <= 0 && src.isPlaying) src.Stop();
        }

        float Noise()
        {
            noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
            return (noise / 4294967295f) * 2 - 1;
        }

        void Fill(float[] data)
        {
            float vol = volume, muf = muffle;
            double beatLen = Rate * 60.0 / Tempo;
            bool smooth = Smooth;
            for (int i = 0; i < data.Length; i++, n++)
            {
                double beatPos = n / beatLen;
                int beat = (int)beatPos;
                float tb = (float)((beatPos - beat) * beatLen / Rate);           // seconds since the beat
                int bar = (beat / 4) % 4;
                // Kick.
                float kf = 48 + 120 * Mathf.Exp(-tb * 32);
                kickPhase += kf / Rate;
                float kick = Mathf.Sin((float)(kickPhase * 2 * Mathf.PI)) * Mathf.Exp(-tb * 8.5f) * (smooth ? (beat % 2 == 0 ? 0.75f : 0) : 0.9f);
                // Clap on 2 and 4.
                float clap = 0;
                if (beat % 2 == 1)
                {
                    float w = Noise();
                    clapLp += (w - clapLp) * 0.35f;
                    clap = (w - clapLp) * Mathf.Exp(-tb * 18) * 0.32f;
                }
                // Open hat on the offbeat, quiet closed hats on the sixteenths.
                float off = (float)((beatPos + 0.5) % 1.0) * (float)beatLen / Rate;
                float six = (float)((beatPos * 4) % 1.0) * (float)beatLen / 4 / Rate;
                float nz = Noise();
                hatHp = 0.92f * (hatHp + nz - hatPrev); hatPrev = nz;
                float hat = hatHp * (smooth ? Mathf.Exp(-six * 120) * 0.06f : Mathf.Exp(-off * 28) * 0.16f + Mathf.Exp(-six * 90) * 0.05f);
                // Offbeat bass, one note per bar.
                float root = Roots[bar];
                bassPhase += root / Rate;
                float saw = (float)(bassPhase % 1.0) * 2 - 1;
                bassLp += (saw - bassLp) * 0.08f;
                float bass = bassLp * Mathf.Exp(-off * 6) * (off < 0.24f ? 1 : 0) * 0.5f;
                // Pad, ducked by the kick.
                float pad = 0;
                var chord = Chords[bar];
                for (int k = 0; k < 3; k++)
                {
                    padPhase[k] += chord[k] * (1 + 0.003f * (k - 1)) / Rate;
                    float ph = (float)(padPhase[k] % 1.0);
                    pad += (ph < 0.5f ? ph * 4 - 1 : 3 - ph * 4);
                }
                pad *= smooth ? 0.07f : 0.05f * (1 - 0.8f * Mathf.Exp(-tb * 7));
                float mix = kick + clap + hat + bass + pad;
                // Through the walls only the low end comes through.
                float cut = Mathf.Lerp(0.9f, 0.04f, muf);
                lp += (mix - lp) * cut;
                data[i] = Mathf.Clamp(lp * vol, -1, 1);
            }
        }
    }
}
