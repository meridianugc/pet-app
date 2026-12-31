using System;

namespace PocketPet
{
    /// One engine's character: cylinders, rev range, gearbox and extras (turbo, pops).
    /// Pure C# (no Unity types), so the sounds can also be rendered and checked outside the game.
    public class EngineProfile
    {
        public string Name;
        public int Cyl = 4;
        public float Idle = 800, Redline = 6500;
        public int Gears = 5;
        public float H1 = 1f, H2 = 2f, H2Mix = 0.5f;   // resonances of each firing pulse, in firing periods
        public float Decay = 3.2f;                       // how fast each pulse dies (bigger = tighter, smoother)
        public float Drive = 1.6f;                       // saturation: grit and rasp
        public float Noise = 0.25f;                      // combustion roar riding the pulses
        public float Uneven = 0f;                        // firing-order unevenness (V8 burble, twins)
        public float Bright = 1f;                        // extra top end in the high-rev layer
        public float Turbo = 0f;                         // whistle and spool, 0..1
        public bool Flutter;                             // compressor flutter on lift / shift (stu-tu-tu)
        public bool BlowOff;                             // blow-off valve pssh on lift
        public bool Pops;                                // crackles on overrun
        public float Volume = 1f;
        public float Scream = 1f;                        // pitches a recorded bank up (an F1 engine revs far past the recording)
        public bool Electric;                            // motors: whine, no idle, no gears
        public string Bank;                              // recorded bank in Resources/PocketPet/EngineBanks, Engine Simulator or a real dyno pull (*real) (null = synth)

        public EngineProfile Clone() => (EngineProfile)MemberwiseClone();

        public static EngineProfile For(string kit)
        {
            switch (kit)
            {
                case "bl-tuner-r": return I6Turbo;
                case "bl-mustang": return Coyote;
                case "bl-sti": return Boxer;
                case "bl-370z": return VQ;
                case "bl-720s": return TwinV8;
                case "bl-f1": return Formula;
                case "race": case "bl-phantom": return V12;
                case "bl-v8": case "bl-v8gt": case "police": case "bl-police": return V8;
                case "bl-hauler": case "bl-trail": case "truck": return V8Truck;
                case "bl-comet": return Flat6;
                case "bl-sprint": case "bl-spyder": case "bl-luxe": case "bl-suv": return V6;
                case "van": case "bl-van": case "delivery": case "bl-delivery": case "bl-tractor": return Diesel;
                case "built": return Twin;
                // Engines named by the car (Legends showroom) or picked as a swap in the shop.
                case "i6": return I6Dyno;
                case "rotary": return Rotary;
                case "v6": return V6;
                case "vq": return VQ;
                case "sr20": case "4g63": return Turbo4;
                case "ej25": return Boxer;
                case "f20": case "4age": return Vtec;
                case "v8": return V8;
                case "hellcat": return Hellcat;
                case "coyote": return Coyote;
                case "flatv8": case "twinv8": return TwinV8;
                case "flat6": return Flat6;
                case "v10": return V10;
                case "v12": return V12;
                case "w16": return W16;
                case "classic6": return Classic6;
                case "i5": return Inline5;
                // The trucks at Auto World.
                case "turbov6": return TurboV6;
                case "turbofour": return TurboFour;
                case "turbosix": return TurboSix;
                case "truckv8": return V8Truck;
                case "powerstroke": return BigDiesel;
                case "fourold": return OldFour;
                case "electric": return Motor;
                case "moto": return Single;
                case "motard": return BigSingle;
                case "vtwin": return VTwin;
                case "chopper": return LongTwin;
                case "inline": return Superbike;
                default: return I4;
            }
        }

        public static readonly EngineProfile I4 = new EngineProfile { Name = "i4", Cyl = 4, Idle = 850, Redline = 6500, Gears = 5, H1 = 1.0f, H2 = 2.6f, H2Mix = 0.35f, Decay = 3.0f, Drive = 1.5f, Noise = 0.3f, Uneven = 0.02f, Bright = 0.8f, Volume = 0.85f, Bank = "fourreal" };
        public static readonly EngineProfile V6 = new EngineProfile { Name = "v6", Cyl = 6, Idle = 800, Redline = 7200, Gears = 6, H1 = 1.0f, H2 = 2.2f, H2Mix = 0.45f, Decay = 3.0f, Drive = 1.9f, Noise = 0.25f, Uneven = 0.04f, Bright = 1.0f, Volume = 0.95f, Pops = true, Bank = "vq" };
        public static readonly EngineProfile I6Turbo = new EngineProfile { Name = "i6 turbo", Cyl = 6, Idle = 900, Redline = 8000, Gears = 6, H1 = 1.0f, H2 = 3.0f, H2Mix = 0.55f, Decay = 3.6f, Drive = 2.2f, Noise = 0.22f, Uneven = 0.01f, Bright = 1.25f, Turbo = 1f, Flutter = true, BlowOff = true, Pops = true, Volume = 1.0f, Bank = "i6" };
        public static readonly EngineProfile V12 = new EngineProfile { Name = "v12", Cyl = 12, Idle = 1000, Redline = 9200, Gears = 7, H1 = 1.0f, H2 = 2.0f, H2Mix = 0.7f, Decay = 2.4f, Drive = 2.8f, Noise = 0.14f, Uneven = 0.0f, Bright = 1.6f, Pops = true, Volume = 1.0f, Bank = "v10" };
        public static readonly EngineProfile Formula = new EngineProfile { Name = "f1", Cyl = 10, Idle = 4000, Redline = 15000, Gears = 8, H1 = 1.0f, H2 = 2.0f, H2Mix = 0.75f, Decay = 2.4f, Drive = 2.8f, Noise = 0.12f, Bright = 1.7f, Pops = true, Volume = 1.0f, Scream = 1.42f, Bank = "v10" };
        public static readonly EngineProfile V8 = new EngineProfile { Name = "v8", Cyl = 8, Idle = 750, Redline = 6900, Gears = 5, H1 = 0.9f, H2 = 1.9f, H2Mix = 0.5f, Decay = 2.6f, Drive = 2.4f, Noise = 0.3f, Uneven = 0.16f, Bright = 0.9f, Pops = true, Volume = 1.05f, Bank = "v8real" };
        public static readonly EngineProfile V8Truck = new EngineProfile { Name = "v8 truck", Cyl = 8, Idle = 700, Redline = 5600, Gears = 5, H1 = 0.85f, H2 = 1.7f, H2Mix = 0.4f, Decay = 2.4f, Drive = 2.0f, Noise = 0.32f, Uneven = 0.14f, Bright = 0.7f, Volume = 0.95f, Bank = "v8" };
        public static readonly EngineProfile Flat6 = new EngineProfile { Name = "flat6", Cyl = 6, Idle = 900, Redline = 8800, Gears = 6, H1 = 1.0f, H2 = 2.5f, H2Mix = 0.6f, Decay = 3.0f, Drive = 2.4f, Noise = 0.2f, Uneven = 0.07f, Bright = 1.35f, Turbo = 0.35f, BlowOff = true, Pops = true, Volume = 1.0f, Bank = "f136" };
        public static readonly EngineProfile Coyote = new EngineProfile { Name = "coyote v8", Cyl = 8, Idle = 750, Redline = 7500, Gears = 6, H1 = 0.9f, H2 = 1.9f, H2Mix = 0.5f, Decay = 2.6f, Drive = 2.4f, Noise = 0.3f, Uneven = 0.16f, Bright = 1.0f, Pops = true, Volume = 1.05f, Bank = "coyote" };
        public static readonly EngineProfile Boxer = new EngineProfile { Name = "boxer turbo", Cyl = 4, Idle = 800, Redline = 6700, Gears = 6, H1 = 1.0f, H2 = 2.4f, H2Mix = 0.5f, Decay = 3.0f, Drive = 2.0f, Noise = 0.3f, Uneven = 0.2f, Bright = 1.0f, Turbo = 0.9f, Flutter = true, BlowOff = true, Pops = true, Volume = 1.0f, Bank = "ej25" };
        public static readonly EngineProfile VQ = new EngineProfile { Name = "vq v6", Cyl = 6, Idle = 700, Redline = 7400, Gears = 6, H1 = 1.0f, H2 = 2.2f, H2Mix = 0.45f, Decay = 3.0f, Drive = 1.9f, Noise = 0.25f, Uneven = 0.04f, Bright = 1.1f, Pops = true, Volume = 1.0f, Bank = "vq" };
        public static readonly EngineProfile TwinV8 = new EngineProfile { Name = "twin turbo v8", Cyl = 8, Idle = 1000, Redline = 8500, Gears = 7, H1 = 1.0f, H2 = 2.5f, H2Mix = 0.6f, Decay = 3.0f, Drive = 2.4f, Noise = 0.2f, Uneven = 0.0f, Bright = 1.35f, Turbo = 0.55f, BlowOff = true, Pops = true, Volume = 1.0f, Bank = "f136" };
        public static readonly EngineProfile Diesel = new EngineProfile { Name = "diesel", Cyl = 4, Idle = 700, Redline = 4300, Gears = 5, H1 = 1.3f, H2 = 4.5f, H2Mix = 0.5f, Decay = 4.5f, Drive = 1.6f, Noise = 0.5f, Uneven = 0.05f, Bright = 0.6f, Turbo = 0.4f, Volume = 0.85f };
        static EngineProfile From(EngineProfile p, System.Action<EngineProfile> f) { var c = p.Clone(); f(c); return c; }
        public static readonly EngineProfile I6Dyno = From(I6Turbo, p => { p.Name = "turbo six on the dyno"; p.Bank = "i6real"; });
        public static readonly EngineProfile Rotary = From(I6Turbo, p => { p.Name = "rotary"; p.Cyl = 6; p.Idle = 950; p.Redline = 8800; p.Bank = null; p.H2 = 2.2f; p.Decay = 2.1f; p.Drive = 2.9f; p.Noise = 0.3f; p.Uneven = 0.1f; p.Bright = 1.5f; });
        public static readonly EngineProfile Turbo4 = From(I4, p => { p.Name = "turbo four"; p.Idle = 900; p.Redline = 7600; p.Drive = 2.2f; p.Bright = 1.15f; p.Turbo = 0.9f; p.Flutter = p.BlowOff = p.Pops = true; p.Volume = 1f; });
        public static readonly EngineProfile Vtec = From(I4, p => { p.Name = "high-rev four"; p.Idle = 900; p.Redline = 9000; p.Gears = 6; p.Drive = 2f; p.Bright = 1.4f; p.Pops = true; p.Volume = 1f; });
        public static readonly EngineProfile Hellcat = From(V8, p => { p.Name = "supercharged hemi"; p.Redline = 6500; p.Gears = 8; p.Volume = 1.15f; });
        public static readonly EngineProfile V10 = From(V12, p => { p.Name = "v10"; p.Cyl = 10; p.Idle = 800; p.Redline = 7000; p.Gears = 6; p.Scream = 0.78f; p.Volume = 1.05f; });
        public static readonly EngineProfile W16 = From(TwinV8, p => { p.Name = "quad turbo w16"; p.Redline = 6900; p.Turbo = 1f; p.Scream = 0.84f; p.Volume = 1.1f; });
        public static readonly EngineProfile Classic6 = From(V6, p => { p.Name = "classic six"; p.Bank = "i6"; p.Scream = 0.9f; p.Redline = 6000; p.Gears = 4; p.Drive = 1.7f; p.Bright = 0.85f; p.Pops = false; });
        public static readonly EngineProfile Inline5 = From(Turbo4, p => { p.Name = "turbo five"; p.Cyl = 5; p.Bank = "i6real"; p.Scream = 0.87f; p.Uneven = 0.12f; p.Drive = 2.6f; });
        public static readonly EngineProfile TurboV6 = From(V6, p => { p.Name = "twin turbo v6"; p.Idle = 700; p.Redline = 6200; p.Gears = 10; p.Turbo = 0.6f; p.BlowOff = true; p.Pops = false; p.Scream = 0.9f; });
        public static readonly EngineProfile TurboFour = From(I4, p => { p.Name = "turbo four, quiet"; p.Idle = 750; p.Redline = 6300; p.Gears = 8; p.Turbo = 0.45f; p.Volume = 0.85f; });
        public static readonly EngineProfile TurboSix = From(I6Dyno, p => { p.Name = "turbo straight six, quiet"; p.Idle = 700; p.Redline = 6500; p.Gears = 8; p.Turbo = 0.5f; p.Flutter = p.Pops = false; p.Volume = 0.85f; p.Scream = 0.92f; });
        public static readonly EngineProfile BigDiesel = From(Diesel, p => { p.Name = "v8 turbo diesel"; p.Cyl = 8; p.Idle = 620; p.Redline = 3500; p.Gears = 8; p.Uneven = 0.1f; p.Turbo = 0.7f; p.Volume = 1.05f; });
        public static readonly EngineProfile OldFour = From(I4, p => { p.Name = "old four"; p.Idle = 720; p.Redline = 4800; p.Gears = 4; p.Uneven = 0.06f; p.Volume = 0.85f; });
        /// Electric motors: one gear, no idle, a whine that climbs with speed (EngineAudio makes it silent at rest).
        public static readonly EngineProfile Motor = new EngineProfile { Name = "electric", Cyl = 1, Idle = 100, Redline = 16000, Gears = 1, Electric = true, Volume = 0.5f };
        public static readonly EngineProfile Single = From(I4, p => { p.Name = "motocross single"; p.Cyl = 1; p.Idle = 2200; p.Redline = 8300; p.Gears = 5; p.H1 = 1.3f; p.Drive = 2.4f; p.Noise = 0.35f; p.Bright = 1.1f; p.Volume = 0.95f; p.Bank = "moto"; });
        public static readonly EngineProfile BigSingle = From(Single, p => { p.Name = "supermoto single"; p.Idle = 1900; p.Redline = 9200; p.Gears = 6; p.Pops = true; });
        // Motorcycles, cut from real ones (Tools/audio/bikes.py).
        public static readonly EngineProfile VTwin = From(I4, p => { p.Name = "v-twin"; p.Cyl = 2; p.Idle = 850; p.Redline = 5500; p.Gears = 6; p.H1 = 1.3f; p.Drive = 2.2f; p.Uneven = 0.3f; p.Pops = true; p.Volume = 1.05f; p.Bank = "vtwin"; });
        public static readonly EngineProfile LongTwin = From(VTwin, p => { p.Name = "chopper v-twin"; p.Idle = 780; p.Redline = 5200; p.Gears = 5; p.Volume = 1.15f; });
        public static readonly EngineProfile Superbike = From(I4, p => { p.Name = "superbike four"; p.Idle = 2600; p.Redline = 12500; p.Gears = 6; p.Drive = 2.4f; p.Bright = 1.5f; p.Pops = true; p.Volume = 1f; p.Bank = "inline"; });
        public static readonly EngineProfile Twin = new EngineProfile { Name = "twin", Cyl = 2, Idle = 1100, Redline = 7500, Gears = 4, H1 = 1.0f, H2 = 3.0f, H2Mix = 0.4f, Decay = 2.2f, Drive = 2.2f, Noise = 0.35f, Uneven = 0.25f, Bright = 0.9f, Volume = 0.9f };
    }

    /// Makes the raw sounds as sample arrays: engine loops, turbo whistle, flutter, blow-off, pops, tire squeal.
    public static class EngineSynth
    {
        public const int Rate = 32000;

        /// One second of engine at about `rpm`. All parts repeat exactly every second, so it loops cleanly.
        public static float[] EngineLoop(EngineProfile p, float rpm, bool high, int seed)
        {
            int n = Rate;
            var data = new float[n];
            // Cam rate (one full 4-stroke cycle), rounded to whole Hz so the loop closes.
            float cam = Math.Max(2, (float)Math.Round(rpm / 120f));
            var rng = new Random(seed);
            // Each cylinder fires at its slot, a touch early or late and a touch louder or softer: that's the character.
            var phase = new float[p.Cyl];
            var amp = new float[p.Cyl];
            for (int i = 0; i < p.Cyl; i++)
            {
                float jitter = (float)(rng.NextDouble() * 2 - 1) * p.Uneven * 0.5f;
                // A cross-plane V8 fires two cylinders close together on one bank: a lumpy beat.
                if (p.Uneven > 0.1f && p.Cyl == 8) jitter += (i % 4 == 1 ? 0.35f : i % 4 == 3 ? -0.2f : 0) * p.Uneven;
                phase[i] = (i + jitter) / p.Cyl;
                amp[i] = 1f + (float)(rng.NextDouble() * 2 - 1) * (0.08f + p.Uneven * 0.9f);
            }
            // Every combustion is a little different (that's what keeps it from sounding like a pure tone).
            int cycles = (int)cam;
            var vary = new float[cycles * p.Cyl];
            var slip = new float[cycles * p.Cyl];
            for (int i = 0; i < vary.Length; i++)
            {
                vary[i] = 1f + (float)(rng.NextDouble() * 2 - 1) * (0.16f + p.Uneven * 0.5f);
                slip[i] = (float)(rng.NextDouble() * 2 - 1) * 0.012f;
            }
            float decay = p.Decay * (high ? 1.15f : 1f);
            float h2mix = p.H2Mix * (high ? 1.0f + 0.6f * p.Bright : 0.7f);
            float drive = p.Drive * (high ? 1.35f : 1f);
            // Combustion noise: white noise, smoothed, looped by running the filter twice.
            var noise = new float[n];
            float lp = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                var nr = new Random(seed * 7 + 1);
                for (int i = 0; i < n; i++)
                {
                    float w = (float)(nr.NextDouble() * 2 - 1);
                    lp += (w - lp) * (high ? 0.45f : 0.22f);
                    if (pass == 1) noise[i] = lp;
                }
            }
            for (int s = 0; s < n; s++)
            {
                double t = s / (double)Rate;
                double cycle = t * cam;
                int ci = (int)Math.Floor(cycle);
                float th = (float)(cycle - ci);
                float sum = 0, env = 0;
                for (int i = 0; i < p.Cyl; i++)
                {
                    int c = ci;
                    float x = th - phase[i];
                    if (x < 0) { x += 1; c--; }
                    int vi = (((c % cycles) + cycles) % cycles) * p.Cyl + i;
                    x -= slip[vi];
                    if (x < 0) continue;
                    float xf = x * p.Cyl;                       // in firing periods since this cylinder fired
                    if (xf > 3f) continue;
                    float e = (float)Math.Exp(-xf * decay) * amp[i] * vary[vi];
                    float body = (float)(Math.Sin(2 * Math.PI * xf * p.H1) + h2mix * Math.Sin(2 * Math.PI * xf * p.H2 + 0.7));
                    sum += e * body;
                    env += e;
                }
                float v = sum + p.Noise * noise[s] * 3f * Math.Min(1.5f, env);
                data[s] = v;
            }
            // Remove DC, saturate for grit, normalise.
            float mean = 0; foreach (var v in data) mean += v; mean /= n;
            float peak = 1e-4f;
            for (int i = 0; i < n; i++) { data[i] = (float)Math.Tanh((data[i] - mean) * drive * 0.6f); peak = Math.Max(peak, Math.Abs(data[i])); }
            for (int i = 0; i < n; i++) data[i] *= 0.9f / peak;
            return data;
        }

        /// Turbo whistle: a narrow band of noise with a faint tone, looped.
        public static float[] TurboWhistle(int seed)
        {
            int n = Rate;
            var data = new float[n];
            var bp = new Biquad(); bp.BandPass(2600, 18, Rate);
            var bp2 = new Biquad(); bp2.BandPass(5200, 12, Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                var r = new Random(seed);
                for (int i = 0; i < n; i++)
                {
                    float w = (float)(r.NextDouble() * 2 - 1);
                    float v = bp.Run(w) * 1.0f + bp2.Run(w) * 0.5f + 0.25f * (float)Math.Sin(2 * Math.PI * 2600.0 * i / Rate);
                    if (pass == 1) data[i] = v;
                }
            }
            Normalise(data, 0.8f);
            return data;
        }

        /// Supercharger whine: a gear-driven rotor scream (whole-Hz tones so the 1 s loop is seamless).
        public static float[] Whine(int seed)
        {
            int n = Rate;
            var data = new float[n];
            var r = new Random(seed);
            var bp = new Biquad(); bp.BandPass(1800, 6, Rate);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                float w = (float)(r.NextDouble() * 2 - 1);
                float v = (float)(Math.Sin(2 * Math.PI * 900 * t) + 0.55 * Math.Sin(2 * Math.PI * 1800 * t) + 0.25 * Math.Sin(2 * Math.PI * 2700 * t)
                          + 0.12 * Math.Sin(2 * Math.PI * 3600 * t)) * (1 + 0.08f * (float)Math.Sin(2 * Math.PI * 30 * t));
                data[i] = v * 0.5f + bp.Run(w) * 0.6f;
            }
            Normalise(data, 0.8f);
            return data;
        }

        /// Electric drive: a few inverter tones over soft gear mesh and tire hush (whole-Hz tones, so the loop closes).
        public static float[] MotorWhine(int seed, bool high)
        {
            int n = Rate; var data = new float[n]; var bp = new Biquad(); bp.BandPass(high ? 1500 : 600, 0.9f, Rate);
            (double hz, double amp)[] tones = high ? new[] { (620.0, 0.5), (1240.0, 0.8), (1860.0, 0.3), (3100.0, 0.22), (3720.0, 0.1) } : new[] { (210.0, 0.8), (420.0, 0.6), (630.0, 0.22), (1050.0, 0.12) };
            for (int pass = 0; pass < 2; pass++)
            {
                var r = new Random(seed);
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Rate, v = 0; foreach (var (hz, amp) in tones) v += amp * Math.Sin(2 * Math.PI * hz * t + 0.25 * Math.Sin(2 * Math.PI * 7 * t));
                    float w = bp.Run((float)(r.NextDouble() * 2 - 1));
                    if (pass == 1) data[i] = (float)v * 0.45f + w * 0.5f;
                }
            }
            Normalise(data, 0.8f);
            return data;
        }

        /// Compressor flutter on lift: "stu-tu-tu-tu", fading out.
        public static float[] Flutter(int seed)
        {
            int n = (int)(Rate * 0.75f);
            var data = new float[n];
            var r = new Random(seed);
            var bp = new Biquad(); bp.BandPass(1700, 2.5f, Rate);
            var lo = new Biquad(); lo.BandPass(420, 1.5f, Rate);
            float rate = 17f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float ph = t * rate; rate -= 0.6f / Rate * 8;    // flutter slows as it dies
                float chop = (float)Math.Pow(Math.Max(0, Math.Sin(Math.PI * (ph - Math.Floor(ph)))), 6);
                float env = (float)Math.Exp(-t * 3.2f) * Math.Min(1, t * 60);
                float w = (float)(r.NextDouble() * 2 - 1);
                data[i] = (bp.Run(w) * 0.9f + lo.Run(w) * 0.6f) * chop * env;
            }
            Normalise(data, 0.9f);
            return data;
        }

        /// Blow-off valve: a sharp airy "pssshh".
        public static float[] BlowOff(int seed)
        {
            int n = (int)(Rate * 0.55f);
            var data = new float[n];
            var r = new Random(seed);
            var hp = new Biquad(); hp.HighPass(1800, 0.7f, Rate);
            var bp = new Biquad(); bp.BandPass(4200, 3f, Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Math.Min(1, t * 120) * (float)Math.Exp(-t * 7f);
                float w = (float)(r.NextDouble() * 2 - 1);
                data[i] = (hp.Run(w) * 0.6f + bp.Run(w)) * env;
            }
            Normalise(data, 0.85f);
            return data;
        }

        /// One exhaust crackle.
        public static float[] Pop(int seed)
        {
            int n = (int)(Rate * 0.09f);
            var data = new float[n];
            var r = new Random(seed);
            var lo = new Biquad(); lo.LowPass(1400, 0.9f, Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = (float)Math.Exp(-t * 70f);
                float w = (float)(r.NextDouble() * 2 - 1);
                data[i] = (lo.Run(w) * 1.2f + 0.6f * (float)Math.Sin(2 * Math.PI * 95 * t)) * env;
            }
            Normalise(data, 0.95f);
            return data;
        }

        /// Tire squeal: rubber stick-slip, a hissy band with a wavering squeal on top. Loops (2 s).
        public static float[] Squeal(int seed)
        {
            int n = Rate * 2;
            var data = new float[n];
            var a = new Biquad(); a.BandPass(1150, 7f, Rate);
            var b = new Biquad(); b.BandPass(2350, 9f, Rate);
            var c = new Biquad(); c.BandPass(700, 1.2f, Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                var r = new Random(seed);
                float grain = 0, slow = 0;
                for (int i = 0; i < n; i++)
                {
                    float w = (float)(r.NextDouble() * 2 - 1);
                    // Stick-slip: the rubber grabs and lets go dozens of times a second.
                    grain += ((float)r.NextDouble() - grain) * 0.004f;
                    slow += ((float)r.NextDouble() - slow) * 0.0004f;
                    float squeal = a.Run(w) * (0.6f + 0.8f * slow) + b.Run(w) * (0.3f + 0.9f * grain);
                    float scrub = c.Run(w) * 0.35f;
                    if (pass == 1) data[i] = squeal * (0.55f + 0.9f * grain) + scrub;
                }
            }
            // Fade the seam a little so the restart can't click.
            int f = Rate / 50;
            for (int i = 0; i < f; i++) { float k = i / (float)f; data[i] = data[i] * k + data[n - f + i] * (1 - k); }
            Normalise(data, 0.8f);
            return data;
        }

        static void Normalise(float[] d, float to)
        {
            float peak = 1e-5f;
            foreach (var v in d) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] *= to / peak;
        }

        /// A standard two-pole filter (RBJ cookbook).
        public class Biquad
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;
            void Set(float B0, float B1, float B2, float A0, float A1, float A2) { b0 = B0 / A0; b1 = B1 / A0; b2 = B2 / A0; a1 = A1 / A0; a2 = A2 / A0; }
            public void BandPass(float f, float q, int rate)
            {
                double w = 2 * Math.PI * f / rate, al = Math.Sin(w) / (2 * q);
                Set((float)al, 0, (float)-al, (float)(1 + al), (float)(-2 * Math.Cos(w)), (float)(1 - al));
            }
            public void LowPass(float f, float q, int rate)
            {
                double w = 2 * Math.PI * f / rate, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                Set((float)((1 - c) / 2), (float)(1 - c), (float)((1 - c) / 2), (float)(1 + al), (float)(-2 * c), (float)(1 - al));
            }
            public void HighPass(float f, float q, int rate)
            {
                double w = 2 * Math.PI * f / rate, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                Set((float)((1 + c) / 2), (float)-(1 + c), (float)((1 + c) / 2), (float)(1 + al), (float)(-2 * c), (float)(1 - al));
            }
            public float Run(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }
    }

    /// The engine as the driver hears it: gears, revs, boost, and when to play the one-shots.
    /// Pure C#; EngineAudio turns it into Unity audio.
    public class EngineModel
    {
        public readonly EngineProfile P;
        public float Rpm, Boost;
        public int Gear = 1;
        public int Count, In = 1;          // a real car's own gearbox: how many gears, and the one it's in (0 = pick here)
        public float Spin;                 // spinning wheels let the revs run away
        public float LowRef, HighRef;      // rpm each loop was made at
        public bool WantFlutter, WantBlowOff;
        public int WantPops;               // crackles still to play
        public float PopScale = 1;         // the exhaust: a straight pipe crackles more
        float popTimer, liftTimer, lastGas, shiftDip;
        readonly Random rng = new Random(3);

        public EngineModel(EngineProfile p)
        {
            P = p;
            Rpm = p.Idle;
            LowRef = p.Idle * 2.2f;
            HighRef = p.Redline * 0.72f;
        }

        // Where each gear tops out, as a share of top speed: short low gears, long top gear.
        float Edge(int g) => (float)Math.Pow(g / (float)(Count > 0 ? Count : P.Gears), 0.8);

        /// Advance by dt. speed01 = speed / top speed; gas 0..1. Returns nothing; read the fields.
        public void Tick(float dt, float speed01, float gas, bool on)
        {
            speed01 = Math.Max(0, Math.Min(1.05f, speed01));
            WantFlutter = WantBlowOff = false;
            // Pick the gear (upshift near the redline, downshift with a margin).
            int g = Gear;
            if (Count > 0) g = In;
            while (Count <= 0 && g < P.Gears && speed01 > Edge(g) * 0.985f) g++;
            while (Count <= 0 && g > 1 && speed01 < Edge(g - 1) * 0.86f) g--;
            if (g > Gear && gas > 0.4f)
            {
                shiftDip = 0.12f;                               // a beat of lift while the clutch is in
                if (Boost > 0.45f) { if (P.Flutter) WantFlutter = true; else if (P.BlowOff) WantBlowOff = true; }
                if (P.Pops && rng.NextDouble() < 0.5) WantPops += 1;
            }
            Gear = g;
            float lo = g == 1 ? 0 : Edge(g - 1), hi = Edge(g);
            float band = Math.Max(0, Math.Min(1, (speed01 - lo) / Math.Max(0.01f, hi - lo)));
            float shiftRpm = P.Idle + (P.Redline - P.Idle) * 0.55f;   // where the revs land after an upshift
            float target = g == 1 ? P.Idle + (P.Redline - P.Idle) * band : shiftRpm + (P.Redline - shiftRpm) * band;
            if (Count > 0) target = Math.Max(P.Idle * 1.1f, Math.Min(P.Redline, P.Redline * speed01 / hi * (1 + 0.6f * Spin)));      // the revs that gear really turns
            // Off the line the clutch slips: revs rise with the pedal before the car really moves.
            if (g == 1) target = Math.Max(target, P.Idle + gas * (P.Redline - P.Idle) * 0.45f * Math.Max(0, 1 - speed01 * 6));
            if (!on) target = 0;
            if (shiftDip > 0) { shiftDip -= dt; target *= 0.93f; }
            float k = target > Rpm ? (g == 1 ? 6f : 9f) : 7f;
            Rpm += (target - Rpm) * Math.Min(1, dt * k);
            // Boost builds with revs under load and dumps when you lift.
            float boostTarget = gas > 0.5f && on ? Math.Max(0, (Rpm - P.Idle * 2.2f) / (P.Redline * 0.55f)) : 0;
            boostTarget = Math.Min(1, boostTarget);
            Boost += (boostTarget - Boost) * Math.Min(1, dt * (boostTarget > Boost ? 1.6f : 7f));
            // Lifting off at high revs: flutter or blow-off, then crackles.
            if (lastGas > 0.6f && gas < 0.2f)
            {
                if (P.Turbo > 0 && Boost > 0.35f) { if (P.Flutter) WantFlutter = true; else if (P.BlowOff) WantBlowOff = true; }
                if (P.Pops && Rpm > P.Redline * 0.55f) { WantPops += (int)Math.Round((3 + rng.Next(4)) * PopScale); liftTimer = 0.9f; }
            }
            if (liftTimer > 0) liftTimer -= dt;
            lastGas = gas;
            if (WantPops > 0) { popTimer -= dt; }
        }

        /// True when the next queued crackle should play now (spaced out randomly).
        public bool PopNow()
        {
            if (WantPops <= 0 || popTimer > 0) return false;
            WantPops--;
            popTimer = 0.04f + (float)rng.NextDouble() * 0.14f;
            return true;
        }

        public float Load01 => Math.Max(0, Math.Min(1, (Rpm - P.Idle) / (P.Redline - P.Idle)));
    }
}
