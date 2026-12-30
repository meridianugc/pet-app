using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a real car can do, worked out from its power, torque, weight and shape.
    /// The factory figures (0-60 and top speed) set how well it launches and how much air it pushes; every
    /// upgrade then changes power, grip or weight, and the new 0-60 and top speed fall out of the same sums.
    /// Air drag grows with the square of speed, so twice the power is only about a quarter more top speed.
    public class CarPower
    {
        const float Hp = 745.7f, Pound = 0.4536f, Mph = 0.44704f, Air = 0.6f;   // Air: half of its density
        const float Roll = 0.15f, MostGrip = 24;                                 // m/s2
        const float Dt = 0.02f;

        /// Watts at the wheels, kg with a driver, the most it can push off with, how much air it pushes (per kg),
        /// where the gearing or the limiter ends it, and how early the engine pulls (high = lots of torque).
        public float Watts, Mass, Grab, Drag, Limit, Rich;
        public float Pace = 1;                      // a drag rival's whole run, scaled
        public float Top { get; private set; }      // m/s
        public float Sixty { get; private set; }    // seconds
        public float Accel { get; private set; }    // the same 0-60 in the old engine line, for things that still use it
        public float Street { get; private set; }   // how fast it is after eight seconds flat out: a pace for town

        static readonly Dictionary<(float, float, float, float, float, string, float, bool), CarPower> factory = new Dictionary<(float, float, float, float, float, string, float, bool), CarPower>();

        /// How much of the engine reaches the road.
        static float Driveline(Car.Model m) => m.BornElectric ? 0.9f : m.Drive == "fwd" ? 0.87f : m.Drive == "awd" ? 0.8f : m.Drive == "4wd" ? 0.78f : 0.85f;

        /// The car as it left the factory.
        static CarPower Factory(Car.Model m)
        {
            var key = (m.Hp, m.Torque, m.Weight, m.TopMph, m.Sixty, m.Drive, m.CdA, m.BornElectric);
            if (factory.TryGetValue(key, out var p)) return p;
            p = new CarPower { Mass = (m.Weight + 180) * Pound, Watts = m.Hp * Hp * Driveline(m), Grab = MostGrip };
            // An engine with a lot of torque for its power pulls from low down; a peaky one has to be wound up.
            p.Rich = m.BornElectric ? 8 : Mathf.Lerp(2.6f, 7, Mathf.InverseLerp(0.6f, 1.15f, m.Torque / Mathf.Max(m.Hp, 1)));
            float top = m.TopMph * Mph, goal = Mathf.Max(m.Sixty, 1.5f);
            for (int pass = 0; pass < 3; pass++)
            {
                p.Shape(m, top);
                if (p.TimeTo(60 * Mph) <= goal) break;
                // Quicker than its power figure says (gearing, a modest rating): find the power that does it.
                float a = 1, b = 3, had = p.Watts;
                for (int i = 0; i < 14; i++) { float mid = (a + b) / 2; p.Watts = had * mid; if (p.TimeTo(60 * Mph) > goal) a = mid; else b = mid; }
                p.Watts = had * b;
            }
            p.Shape(m, top);
            float lo = 1, hi = MostGrip;
            for (int i = 0; i < 18; i++) { p.Grab = (lo + hi) / 2; if (p.TimeTo(60 * Mph) > goal) lo = p.Grab; else hi = p.Grab; }
            p.Grab = hi;
            return factory[key] = p;
        }

        /// How much air it pushes: from its shape where that's known (then something else ends it: a limiter, the
        /// gearing), otherwise whatever makes its power run out right at its real top speed.
        void Shape(Car.Model m, float top)
        {
            Limit = 999;
            if (m.CdA > 0) { Drag = Air * m.CdA / Mass; if (Balance() > top * 1.02f) { Limit = top; return; } }
            Drag = Mathf.Max((Watts / (Mass * top) - Roll) / (top * top), 1e-5f);
        }

        /// The car as it is now, with everything that's been done to it.
        public static CarPower Of(Car.Model m)
        {
            var f = Factory(m);
            var p = new CarPower { Pace = m.Pace, Rich = f.Rich };
            p.Mass = f.Mass * m.WeightX;
            p.Watts = f.Watts * m.PowerX * m.ShiftX;
            p.Drag = f.Drag / m.WeightX;
            // Torque helps it off the line until the tires give up; stickier tires move that point.
            float want = f.Grab * Mathf.Sqrt(Mathf.Max(m.TorqueX, 0.2f)) * m.TireX * m.ShiftX / m.WeightX;
            p.Grab = Mathf.Min(want, Mathf.Max(f.Grab * 1.12f, (m.AllWheels ? 13 : m.Drive == "fwd" ? 8 : 11) * m.TireX));
            // More power needs taller gearing and a raised limiter to be any use up top. Tuners do both.
            float gain = Mathf.Max(m.PowerX - 1, 0), stock = m.TopMph * Mph;
            float most = stock * (1 + 0.3f * Mathf.Clamp01(Mathf.Max(m.Unlocked, gain / 0.9f)) + 0.12f * Mathf.Clamp(gain - 1.4f, 0, 3));
            p.Limit = p.Balance() < stock * 1.001f ? 999 : Mathf.Max(most, stock);
            p.Work();
            return p;
        }

        void Work()
        {
            Top = Mathf.Min(Balance(), Limit) * Pace;
            Sixty = TimeTo(60 * Mph);
            Street = SpeedAfter(8);
            float goal = 60 * Mph;
            if (Sixty > 40) { goal = Top * 0.7f; }
            float t = Sixty > 40 ? TimeTo(goal) : Sixty, lo = 1, hi = 60;
            for (int i = 0; i < 16; i++) { float a = (lo + hi) / 2; if (OldTime(a, Mathf.Max(Top, 1), goal) > t) lo = a; else hi = a; }
            Accel = hi;
        }

        static float OldTime(float accel, float top, float goal)
        {
            float v = 0, t = 0;
            while (v < goal && t < 40) { v += (accel * (1 - Mathf.Clamp01(v / top) * 0.85f) - 0.6f - v * 0.04f) * Dt; t += Dt; if (v <= 0) return 40; }
            return t;
        }

        /// Where the engine and the air come out even.
        float Balance()
        {
            float lo = 3, hi = 260;
            for (int i = 0; i < 26; i++) { float v = (lo + hi) / 2; if (Watts / (Mass * v) > Drag * v * v + Roll) lo = v; else hi = v; }
            return lo;
        }

        /// How hard the engine pushes at this speed, m/s2: held back by the tires and gearing low down, by power higher up.
        public float Push(float v, bool nitrous = false)
        {
            v = Mathf.Max(v / Pace, 1);
            float off = Grab * (nitrous ? 1.25f : 1), by = Watts * (nitrous ? 1.8f : 1) / (Mass * v), x = off / by;
            // Both limits blend: a torquey engine sits right on them, a peaky one falls short in between.
            float a = x < 0.3f ? off : x > 3.3f ? by : off / Mathf.Pow(1 + Mathf.Pow(x, Rich), 1 / Rich);
            return a * Pace * Pace;
        }

        /// What the air and the tires take back.
        public float Hold(float v) { v = Mathf.Abs(v) / Pace; return (Drag * v * v + Roll) * Pace * Pace; }

        /// The fastest it goes; nitrous stretches the gearing a little.
        public float Most(bool nitrous) => nitrous ? Limit * Pace * 1.12f : Limit * Pace;

        public float Net(float v, bool nitrous = false) => v >= Most(nitrous) ? 0 : Push(v, nitrous) - Hold(v);

        /// Seconds from standing to this speed, or 99 if it never gets there.
        public float TimeTo(float goal)
        {
            float v = 0, t = 0;
            while (v < goal)
            {
                float a = Net(v);
                if (a < 0.02f || t > 60) return 99;
                float was = v; v += a * Dt; t += Dt;
                if (v >= goal) return t - Dt * (v - goal) / (v - was);
            }
            return t;
        }

        float SpeedAfter(float seconds)
        {
            float v = 0;
            for (float t = 0; t < seconds; t += Dt) v += Net(v) * Dt;
            return v;
        }
    }

    public partial class Car
    {
        public partial class Model
        {
            // The real car, stock: horsepower, torque (lb-ft), curb weight (lb), top speed as sold (mph, limiter included),
            // 0-60 (seconds), driven wheels ("rwd", "fwd", "awd", "4wd") and drag area (m2, 0 = work it out).
            // With Hp set, TopSpeed and Accel come from these sums and whatever was typed in only counts at the drift park.
            public float Hp, Torque, Weight, TopMph, Sixty, CdA;
            public string Drive = "rwd";
            // What's been done to it, as multiples of stock. Unlocked: how far a tune has lifted the limiter, 0 to 1.
            public float PowerX = 1, TorqueX = 1, WeightX = 1, TireX = 1, ShiftX = 1, Unlocked, Pace = 1;

            public bool Real => Hp > 0;
            public bool AllWheels => Drive == "awd" || Drive == "4wd";
            public bool Electric => Engine == "electric";

            float typedTop = 22, typedAccel = -1;
            CarPower power;
            /// Worked out the first time it's asked for. Change a copy (Copy), not a car that's already driving.
            public CarPower Power => power ??= CarPower.Of(this);

            public float TopSpeed { get => Real ? Power.Top : typedTop; set => typedTop = value; }
            public float Accel { get => Real ? Power.Accel : typedAccel < 0 ? 6.5f : typedAccel; set => typedAccel = value; }
            /// How strong it is at the drift park and in a slide, which keep their own handling.
            public float SlideAccel { get => typedAccel >= 0 ? typedAccel : Real ? Mathf.Clamp(Power.Street * 0.36f, 5, 17.5f) : 6.5f; set => typedAccel = value; }
            /// A quick pace through town for this car: old top speeds for simple vehicles, eight seconds flat out for real ones.
            public float StreetSpeed => Real ? Power.Street : typedTop;

            public Model Copy() { var m = (Model)MemberwiseClone(); m.power = null; m.born = BornElectric; return m; }
            bool? born;                          // stays true when a petrol engine is swapped in later
            public bool BornElectric => born ?? Electric;

            public int HorsesNow => Mathf.RoundToInt(Hp * PowerX * Pace * Pace * Pace);
            public int TorqueNow => Mathf.RoundToInt(Torque * TorqueX * Pace * Pace);

            /// How hard it stops, m/s2: sticky tires help, weight doesn't.
            /// Big brakes and sticky tires add less the more there is already, so a car with every part still stops like itself.
            public float Stopping
            {
                get
                {
                    if (!Real) return 14 * BrakePower;
                    float hold = Mathf.Sqrt(Grip) * Mathf.Pow(3400 / Mathf.Max(Weight * WeightX, 1500), 0.22f);
                    return 14 * Mathf.Pow(BrakePower, 0.3f) * Mathf.Max(hold < 1.1f ? hold : 1.1f + (hold - 1.1f) * 0.6f, 0.78f);
                }
            }
        }
    }
}
