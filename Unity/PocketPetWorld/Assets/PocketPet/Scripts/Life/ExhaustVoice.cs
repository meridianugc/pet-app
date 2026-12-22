using System;

namespace PocketPet
{
    /// What's bolted to the engine, as far as your ears care.
    public struct EngineParts
    {
        public int Cam;              // 0 stock .. 3 race: how hard the idle chops
        public int Intake;           // 0..3: induction roar under throttle
        public int Turbo, Super;     // kits from the shop, 0..3
        public int Exhaust;          // 0 stock .. 3 race
        public string ExhaustName;   // the product ("Borla ATAK cat-back"): each one has its own voice
        public int Tips;             // body-kit exhaust: 0 stock, 1 dual, 2 quad, 3 center exit, 4 side pipes

        public string BankKey => Cam + "/" + Intake + "/" + Exhaust + "/" + (Exhaust > 0 ? ExhaustName : "") + "/" + Tips;
    }

    /// One exhaust system's tone: which frequencies it lets out, how raspy it is and how much it crackles.
    /// The recorded engine loops are run through this once, when the part goes on.
    /// Pure C# (no Unity types), so it can be rendered and checked outside the game.
    public class ExhaustVoice
    {
        public struct Band { public char Kind; public float Hz, Q, Db; public Band(char k, float hz, float q, float db) { Kind = k; Hz = hz; Q = q; Db = db; } }

        public Band[] Bands = new Band[0];
        public float Grit = 0;       // saturation, 0..1: rasp on hard throttle
        public float Pops = 1;       // how readily it crackles on lift
        public float Loud = 1;

        static Band Low(float hz, float db) => new Band('l', hz, 0.7f, db);
        static Band High(float hz, float db) => new Band('h', hz, 0.7f, db);
        static Band Peak(float hz, float q, float db) => new Band('p', hz, q, db);
        static Band Cut(float hz) => new Band('c', hz, 0.7f, 0);      // low pass: a muffler

        /// The factory system: big mufflers, everything sharp taken off.
        static ExhaustVoice Factory() => new ExhaustVoice { Bands = new[] { Cut(1100), High(1800, -4), Peak(110, 0.9f, 2f) }, Pops = 0.35f, Loud = 0.86f };

        public static ExhaustVoice For(EngineParts p)
        {
            var v = p.Exhaust <= 0 ? Factory() : Named((p.ExhaustName ?? "").ToLowerInvariant(), p.Exhaust);
            // Where the pipes come out changes it too.
            if (p.Tips == 1) v.Add(Peak(170, 1f, 1.5f));
            else if (p.Tips == 2) v.Add(Peak(240, 1f, 1.5f), High(2600, 1.5f));
            else if (p.Tips == 3) v.Add(Peak(420, 1.3f, 3f));
            else if (p.Tips == 4) { v.Add(Low(140, 3f), Peak(850, 1f, 3.5f), High(3000, 3f)); v.Loud *= 1.12f; v.Pops += 0.35f; v.Grit = Math.Min(1, v.Grit + 0.12f); }
            return v;
        }

        void Add(params Band[] more) { var b = new Band[Bands.Length + more.Length]; Bands.CopyTo(b, 0); more.CopyTo(b, Bands.Length); Bands = b; }

        static ExhaustVoice Named(string n, int stage)
        {
            ExhaustVoice v;
            // Most telling words first: "Kooks headers + active exhaust" is a header system before anything else.
            if (n.Contains("kooks") || n.Contains("long tube"))                                             // long tubes, no cats: raw and loud
                v = new ExhaustVoice { Bands = new[] { Low(120, 5), Peak(210, 1.1f, 4), Peak(1150, 1.2f, 5), High(3200, 5) }, Grit = 0.55f, Pops = 1.9f, Loud = 1.22f };
            else if (n.Contains("inconel"))                                                                 // thin wall race pipe: a howl
                v = new ExhaustVoice { Bands = new[] { Low(130, -3), Peak(780, 1.6f, 4.5f), Peak(2100, 1.4f, 6), High(3800, 6) }, Grit = 0.45f, Pops = 1.8f, Loud = 1.2f };
            else if (n.Contains("expreme"))                                                                 // thin titanium: bright metallic ring
                v = new ExhaustVoice { Bands = new[] { Low(140, -1), Peak(620, 1.5f, 3.5f), Peak(1700, 2.2f, 6), Peak(3100, 2.5f, 5) }, Grit = 0.5f, Pops = 1.7f, Loud = 1.16f };
            else if (n.Contains("manifold") || n.Contains("+ tomei headers"))                               // full turbo-back with a header
                v = new ExhaustVoice { Bands = new[] { Low(110, 3), Peak(340, 1.2f, 4), Peak(1450, 1.3f, 5.5f), High(3500, 5) }, Grit = 0.55f, Pops = 1.9f, Loud = 1.2f };
            else if (n.Contains("turboback"))
                v = new ExhaustVoice { Bands = new[] { Low(120, 4.5f), Peak(260, 1f, 4), Peak(950, 1f, 4), High(3000, 3.5f) }, Grit = 0.45f, Pops = 1.6f, Loud = 1.2f };
            else if (n.Contains("nismo") || n.Contains("titanium exhaust"))
                v = new ExhaustVoice { Bands = new[] { Low(130, 1), Peak(480, 1.4f, 4), Peak(1500, 1.6f, 3.5f), High(3600, 3) }, Grit = 0.32f, Pops = 1.2f, Loud = 1.1f };
            else if (n.Contains("akrapovi"))                                                                // clean and tight, a hard edge up top
                v = new ExhaustVoice { Bands = new[] { Peak(150, 1.1f, 2.5f), Peak(560, 1.8f, 3), Peak(1300, 1.6f, 3), High(3400, 1.5f) }, Grit = 0.2f, Pops = 1.1f, Loud = 1.06f };
            else if (n.Contains("capristo"))                                                                // valves open: hollow, then screaming
                v = new ExhaustVoice { Bands = new[] { Low(120, 2), Peak(390, 2, -3), Peak(900, 1.4f, 4.5f), Peak(2300, 1.5f, 4.5f) }, Grit = 0.34f, Pops = 1.4f, Loud = 1.14f };
            else if (n.Contains("flowmaster"))                                                              // chambered muffler: the hollow muscle-car thump
                v = new ExhaustVoice { Bands = new[] { Low(100, 4), Peak(135, 1.6f, 5), Peak(330, 1.8f, -4), Peak(620, 1.5f, 4), High(2600, -2) }, Grit = n.Contains("outlaw") ? 0.45f : 0.3f, Pops = n.Contains("outlaw") ? 1.6f : 1.1f, Loud = n.Contains("outlaw") ? 1.18f : 1.08f };
            else if (n.Contains("corsa"))                                                                   // deep, with the drone notched out
                v = new ExhaustVoice { Bands = new[] { Low(110, 4), Peak(160, 3, -4), Peak(440, 1.2f, 4), Peak(1300, 1.2f, 3), High(3000, 2) }, Grit = 0.35f, Pops = 1.4f, Loud = 1.14f };
            else if (n.Contains("borla"))                                                                   // straight-through: gravelly mid bark
                v = new ExhaustVoice { Bands = new[] { Low(110, 3), Peak(270, 1.2f, 4.5f), Peak(720, 1.3f, 3.5f), High(2800, 0.5f) }, Grit = n.Contains("atak") ? 0.38f : 0.24f, Pops = n.Contains("atak") ? 1.3f : 0.9f, Loud = n.Contains("atak") ? 1.1f : 1.04f };
            else if (n.Contains("magnaflow"))                                                               // mellow and deep
                v = new ExhaustVoice { Bands = new[] { Low(120, 3.5f), Peak(210, 1, 2.5f), High(2000, -2.5f), Cut(5200) }, Grit = 0.14f, Pops = 0.7f, Loud = 1f };
            else if (n.Contains("invidia"))                                                                 // quiet big-can cat-back: low burble
                v = new ExhaustVoice { Bands = new[] { Low(140, 4), Peak(300, 1.3f, 2.5f), High(2200, -1.5f) }, Grit = 0.18f, Pops = 0.8f, Loud = 1.02f };
            else if (n.Contains("greddy"))
                v = new ExhaustVoice { Bands = new[] { Peak(180, 1, 3), Peak(510, 1.4f, 3), High(2600, 0.5f) }, Grit = 0.22f, Pops = 0.9f, Loud = 1.04f };
            else if (n.Contains("hks"))                                                                     // straight can: a boomy, buzzy JDM note
                v = new ExhaustVoice { Bands = new[] { Low(120, 2), Peak(230, 2, 5), Peak(860, 1.6f, 4), High(3200, 2.5f) }, Grit = 0.34f, Pops = 1.2f, Loud = 1.1f };
            else
            {
                // A brand this list doesn't know still gets a note of its own, always the same one.
                uint h = 2166136261; foreach (char c in n) h = (h ^ c) * 16777619;
                float a = (h & 255) / 255f, b = ((h >> 8) & 255) / 255f;
                v = new ExhaustVoice { Bands = new[] { Low(120, 2 + stage), Peak(180 + 260 * a, 1.3f, 3 + stage * 0.7f), Peak(700 + 1100 * b, 1.4f, 1.5f + stage), High(3000, stage) }, Grit = 0.12f + 0.12f * stage, Pops = 0.6f + 0.4f * stage, Loud = 1 + 0.06f * stage };
            }
            return v;
        }

        const float Strength = 1.7f;     // over a phone speaker the brands have to differ more than on a test bench

        /// Runs a seamless loop through the pipe. The filters go round twice, so the ends still meet.
        public float[] Apply(float[] loop, int rate, float load, int intake = 0)
        {
            if (intake > 0 && load > 0.5f)      // an open filter under the hood: a hollow growl on throttle
            {
                var with = (ExhaustVoice)MemberwiseClone();
                with.Add(Peak(310, 1.2f, 1.6f * intake), Peak(560, 1.5f, 0.9f * intake));
                return with.Apply(loop, rate, load);
            }
            int n = loop.Length;
            var d = (float[])loop.Clone();
            double before = Power(d);
            foreach (var band in Bands)
            {
                var b = band; b.Db *= Strength;
                if (b.Hz > rate * 0.45f) continue;
                var f = new EqBand(b, rate);
                for (int i = 0; i < n; i++) f.Run(d[i]);
                for (int i = 0; i < n; i++) d[i] = f.Run(d[i]);
            }
            // Same power as it went in: a part changes the tone here, and Loud alone decides how loud it is.
            float g = (float)Math.Sqrt(before / Math.Max(1e-9, Power(d)));
            for (int i = 0; i < n; i++) d[i] *= g;
            float grit = Grit * (0.25f + 0.75f * load);
            if (grit > 0.01f)
            {
                float rms = (float)Math.Sqrt(Math.Max(1e-9, before)), k = (1 + 3 * grit) / (3 * rms);
                for (int i = 0; i < n; i++) d[i] = d[i] * (1 - grit) + grit * (float)Math.Tanh(d[i] * k + 0.12f) * rms * 1.6f;
                double dc = 0; for (int i = 0; i < n; i++) dc += d[i]; dc /= n;
                for (int i = 0; i < n; i++) d[i] -= (float)dc;
                g = (float)Math.Sqrt(before / Math.Max(1e-9, Power(d)));
                for (int i = 0; i < n; i++) d[i] *= g;
            }
            float peak = 0; foreach (var x in d) peak = Math.Max(peak, Math.Abs(x));
            if (peak > 0.98f) for (int i = 0; i < n; i++) d[i] *= 0.98f / peak;
            return d;
        }

        static double Power(float[] d) { double s = 0; foreach (var x in d) s += x * x; return s / d.Length; }

        /// One EQ band (RBJ cookbook): l low shelf, h high shelf, p peak, c low pass.
        class EqBand
        {
            readonly double b0, b1, b2, a1, a2; double z1, z2;
            public EqBand(Band b, int rate)
            {
                double A = Math.Pow(10, b.Db / 40), w = 2 * Math.PI * b.Hz / rate, cs = Math.Cos(w), al = Math.Sin(w) / (2 * b.Q), s = 2 * Math.Sqrt(A) * al, a0;
                if (b.Kind == 'p') { a0 = 1 + al / A; b0 = 1 + al * A; b1 = -2 * cs; b2 = 1 - al * A; a1 = -2 * cs; a2 = 1 - al / A; }
                else if (b.Kind == 'c') { a0 = 1 + al; b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; a1 = -2 * cs; a2 = 1 - al; }
                else
                {
                    double m = b.Kind == 'l' ? 1 : -1;     // the high shelf is the low shelf mirrored
                    a0 = (A + 1) + m * (A - 1) * cs + s;
                    b0 = A * ((A + 1) - m * (A - 1) * cs + s); b1 = m * 2 * A * ((A - 1) - m * (A + 1) * cs); b2 = A * ((A + 1) - m * (A - 1) * cs - s);
                    a1 = -m * 2 * ((A - 1) + m * (A + 1) * cs); a2 = (A + 1) + m * (A - 1) * cs - s;
                }
                b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
            }
            public float Run(float x) { double y = b0 * x + z1; z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y; return (float)y; }
        }
    }

    /// The chop of a big cam at idle. The valves overlap so long that cylinders skip a beat: the engine
    /// surges, drops, catches and surges again. The shape is measured from a real big-cam Corvette idling.
    public static class CamLope
    {
        /// Loudness over time, 100 steps a second, 1 = average. Filled from the recording (Tools/audio/car_audio.py).
        public static readonly float[] Shape = CamLopeShape.Table;

        public static float At(float t)
        {
            float x = t * 100; int n = Shape.Length, i = (int)Math.Floor(x);
            float f = x - i; i = ((i % n) + n) % n;
            return Shape[i] + (Shape[(i + 1) % n] - Shape[i]) * f;
        }

        /// How much of the chop is left at these revs: all of it at idle, gone once the cam comes on.
        public static float Amount(int cam, float rpm, float idle)
        {
            if (cam <= 0) return 0;
            float top = idle * (1.7f + 0.35f * cam), x = Math.Max(0, Math.Min(1, (top - rpm) / Math.Max(1, top - idle * 1.15f)));
            return (cam == 1 ? 0.38f : cam == 2 ? 0.72f : 1f) * x;
        }
    }
}
