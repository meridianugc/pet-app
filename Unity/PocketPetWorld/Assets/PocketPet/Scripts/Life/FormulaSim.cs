using UnityEngine;

namespace PocketPet
{
    /// How an F1 car drives. Downforce grows with speed, so it corners harder the faster it goes and
    /// feels light in slow corners. The tires have one budget to share: brake (or launch) and turn at
    /// the same time and there's less for each. Ask for too much and the front washes wide; stamp on
    /// the gas while turning hard in a slow corner and the back comes round. Tires wear, the battery
    /// drains, wings break. Runs at a fixed step, so it's the same on every phone.
    public class FormulaSim
    {
        // ---------- What a perfect car can do (the rivals' pace is worked out from the same numbers) ----------

        public const float DragK = 0.00136f, Power = 930, LatBase = 17, LatAero = 0.0045f, LatMax = 46;
        public static float Side(float v) => Mathf.Min(LatBase + LatAero * v * v, LatMax);
        public static float Push(float v) => Mathf.Min(14 + 0.003f * v * v, Power / Mathf.Max(v, 8));
        public static float Stop(float v) => 18 + 0.0045f * v * v;
        public static float DragAt(float v) => DragK * v * v + 0.3f;
        public static float CornerSpeed(float k)
        {
            k = Mathf.Max(Mathf.Abs(k), 1e-4f);
            float v = k > LatAero + 1e-5f ? Mathf.Sqrt(LatBase / (k - LatAero)) : 200;
            return Mathf.Min(Mathf.Min(v, Mathf.Sqrt(LatMax / k)), 95);
        }

        // ---------- Tires ----------

        public class Tire { public string Name, Color; public float Grip, Life; }
        /// Grip when fresh, and how many meters until they fall off a cliff.
        public static readonly Tire[] Tires =
        {
            new Tire { Name = "SOFT", Color = "#E8332E", Grip = 1.03f, Life = 9800 },
            new Tire { Name = "MEDIUM", Color = "#F5C829", Grip = 1.0f, Life = 16500 },
            new Tire { Name = "HARD", Color = "#F1F1EE", Grip = 0.972f, Life = 27000 },
        };
        public static float TireGrip(int kind, float wear) => Tires[kind].Grip * (1 - 0.035f * Mathf.Clamp01(wear) - 0.22f * Mathf.Clamp01((wear - 0.85f) / 0.3f));

        // ---------- The car ----------

        public Vector2 P;                  // x, z
        public float Heading, V;           // degrees, m/s
        public float S, Off; public int I = -1;   // where it is on the lap
        public float Slip;                 // degrees the tail is out (+ = tail to the right, nose left)
        public int Kind = 1; public float Wear, Damage, Battery = 1;
        public float TeamPower = 1, TeamGrip = 1, TeamCalm = 1;    // each team's car is good at something
        public float Tow;                  // 0..1 slipstream
        public bool DrsOpen, Boosting;
        public float Spin;                 // seconds left of a spin
        public float Slide, Scrub;         // 0..1 how hard the tires are being abused (sound and smoke)
        public bool Locked;                // brakes locked up
        public float OnGrass;              // 0 track, up to 1 fully off
        public float TurnRate;
        public bool Rumble;
        public float Hit;                  // hardest wall hit since last read
        public float LastBrake, LastGas;
        float left;

        public void Place(float s, float off, float v)
        {
            S = Circuit.Wrap(s); Off = off; P = Circuit.Point(S, off); Heading = Circuit.Yaw(S); V = v; I = Circuit.Idx(S); Slip = Spin = left = Slide = Scrub = 0; TurnRate = 0;
        }

        public float Grip => TireGrip(Kind, Wear) * TeamGrip * (1 - 0.16f * Damage);

        const float Dt = 1 / 120f;

        public void Tick(float dt, float gas, float brake, float steer, bool boost, bool drs)
        {
            left = Mathf.Min(left + dt, 0.1f);
            while (left >= Dt) { left -= Dt; StepOnce(Mathf.Clamp01(gas), Mathf.Clamp01(brake), Mathf.Clamp(steer, -1, 1), boost, drs); }
        }

        void StepOnce(float gas, float brake, float steer, bool boost, bool drs)
        {
            LastBrake = brake; LastGas = gas;
            float over = Mathf.Abs(Off) - Circuit.Half;
            Rumble = over > -0.7f && over < Circuit.Kerb && V > 8;
            // Two wheels on the grass costs a little, all four a lot.
            OnGrass = Mathf.Clamp01((over - 0.4f) / 1.8f);
            float grip = Grip * Mathf.Lerp(1, 0.42f, OnGrass);

            if (Spin > 0)
            {
                Spin -= Dt; V = Mathf.MoveTowards(V, 0, (15 + OnGrass * 6) * Dt); Slide = 1; TurnRate = 0;
                Slip = 0;
                Move(Dt);
                return;
            }

            float side = Side(V) * grip, push = Mathf.Min((14 + 0.003f * V * V) * grip, Power * TeamPower / Mathf.Max(V, 8)), stop = Stop(V) * grip;
            // The battery: extra shove while you hold it, topped up by braking.
            Boosting = boost && Battery > 0.01f && gas > 0.3f && brake < 0.1f && V > 15;
            if (Boosting) { push += 190 / Mathf.Max(V, 20); Battery = Mathf.Max(0, Battery - Dt / 11f); }
            else Battery = Mathf.Min(1, Battery + (brake > 0.1f && V > 20 ? 0.085f : gas < 0.1f && V > 20 ? 0.035f : 0.004f) * Dt);
            DrsOpen = drs && brake < 0.1f && V > 30;
            float drag = DragAt(V) * (DrsOpen ? 0.78f : 1) * (1 - 0.32f * Tow) * (1 + 0.10f * Damage) + OnGrass * (3 + 0.10f * V);

            // How much of the tires' budget the pedals use.
            float traction = (14 + 0.003f * V * V) * grip;
            float drive = gas * Mathf.Min(1, push / traction), use = Mathf.Max(brake, drive * 0.55f);
            float s = Mathf.Sign(steer) * Mathf.Pow(Mathf.Abs(steer), 1.35f);
            float ask = s * Side(V) * TeamGrip * 1.22f;
            float have = side * Mathf.Sqrt(1 - Mathf.Min(0.92f, use * use * 0.9f));
            float under = Mathf.Max(0, Mathf.Abs(ask) - have) / Mathf.Max(1, Side(V));
            float lat = Mathf.Sign(ask) * Mathf.Min(Mathf.Abs(ask), have * (1 - 0.18f * Mathf.Clamp01(under * 2)));
            Locked = brake > 0.9f && under > 0.32f && V > 14;

            // The back steps out when you're hard on the gas and hard on the wheel with little downforce.
            float loose = Mathf.Clamp01(drive * drive + s * s * 1.1f - 1.12f) * Mathf.Clamp01((56 - V) / 18f) * Mathf.Clamp01(V / 8);
            float shove = loose * 175 / TeamCalm * (OnGrass > 0.3f ? 1.5f : 1);
            Slip += (-Mathf.Sign(steer) * -shove - Slip * (gas < 0.2f ? 5.5f : 3.0f)) * Dt;
            // Turning into the slide catches it.
            if (Mathf.Abs(Slip) > 4 && Mathf.Sign(steer) != Mathf.Sign(Slip) && Mathf.Abs(steer) > 0.15f) Slip = Mathf.MoveTowards(Slip, 0, 60 * Dt);
            if (Mathf.Abs(Slip) > 38) { Spin = 1.9f; Slip = 0; Slide = 1; Battery *= 0.9f; }

            float a = gas * push * (1 - Mathf.Clamp01(Mathf.Abs(Slip) / 60)) - brake * stop * (Locked ? 0.8f : 1) - drag - under * 7 * Mathf.Clamp01(V / 20) - Mathf.Abs(Slip) * 0.06f;
            V = Mathf.Max(0, V + a * Dt);
            float curve = Mathf.Clamp(lat / Mathf.Max(V * V, 1), -0.115f, 0.115f);
            TurnRate = curve * V * Mathf.Rad2Deg;
            Heading += (TurnRate + Slip * 0.35f) * Dt;

            Scrub = Mathf.Clamp01(under * 2.2f);
            Slide = Mathf.MoveTowards(Slide, Mathf.Max(Mathf.Max(Mathf.Clamp01(Mathf.Abs(Slip) / 22), Locked ? 0.9f : 0), Scrub * 0.6f * Mathf.Clamp01(V / 25)), 5 * Dt);
            float harsh = 1 + Scrub * 2.2f + (Locked ? 5 : 0) + Mathf.Abs(Slip) * 0.12f;
            Wear += V * Dt * harsh / Tires[Kind].Life;
            Move(Dt);
        }

        void Move(float dt)
        {
            float r = Heading * Mathf.Deg2Rad; var go = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            P += go * V * dt;
            var (s, off) = Circuit.Find(P, I); S = s; Off = off; I = Circuit.Idx(s);
            float wl = Circuit.At(Circuit.WallL, s) - 1.1f, wr = -Circuit.At(Circuit.WallR, s) + 1.1f;
            if (off <= wl && off >= wr) return;
            // Into the barrier: slide along it, lose speed, break things.
            var d = Circuit.Dir(s); int into = off > wl ? 1 : -1;
            float cross = d.x * go.y - d.y * go.x;                  // + = heading left of the track
            float square = Mathf.Max(0, cross * into) * V;
            Off = into > 0 ? wl : wr; P = Circuit.Point(s, Off);
            if (square > 0.5f)
            {
                Hit = Mathf.Max(Hit, square);
                V *= Mathf.Clamp01(1 - square / 26f - 0.02f);
                if (square > 5) Damage = Mathf.Min(1, Damage + (square - 4) / 22f);
                Heading = Circuit.Yaw(s) + into * 1.5f; Slip = 0;
            }
            else V = Mathf.Max(0, V - 6 * dt);
        }

        // ---------- A driver ----------

        /// Drives the racing line at a share of the car's limit (test laps, screenshots and the rest of the lap after the flag).
        public void Auto(float share, out float gas, out float brake, out float steer, float shift = 0)
        {
            float look = 7 + V * 0.30f;
            float aim = Mathf.Clamp(Circuit.At(Circuit.Line, S + look) + shift, -Circuit.Half + 1.1f, Circuit.Half - 1.1f);
            var to = Circuit.Point(S + look, aim) - P;
            float bend = 2 * Mathf.Sin(Mathf.DeltaAngle(Heading, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad) / Mathf.Max(2, to.magnitude);
            float s = bend * V * V / (Side(V) * TeamGrip * 1.22f);
            steer = Mathf.Clamp(Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1 / 1.35f), -1, 1);
            float want = Circuit.At(Circuit.Pace, S + V * 0.03f + 1) * share * Mathf.Sqrt(Mathf.Min(1.03f, Grip));
            float d = want - V;
            brake = d < -0.8f ? Mathf.Clamp01(-d / 3.5f) : 0;
            gas = d > 0 ? Mathf.Clamp01(d / 1.5f + 0.15f) : 0;
            if (Mathf.Abs(steer) > 0.55f && V < 45) gas = Mathf.Min(gas, Mathf.Lerp(1, 0.35f, (Mathf.Abs(steer) - 0.55f) / 0.4f));
        }
    }
}
