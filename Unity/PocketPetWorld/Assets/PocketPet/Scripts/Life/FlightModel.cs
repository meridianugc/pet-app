using UnityEngine;

namespace PocketPet
{
    /// How the Skylark flies: about 1,080 kg, 16 square metres of wing, 160 horsepower. The Kestrel (Twin) is three
    /// times as heavy with two big engines: longer to get going, faster, steadier and slower to answer. Lift, drag, weight and
    /// thrust are the real sums, so it needs speed to fly, climbs by spending power, turns by banking, floats over
    /// the runway and stalls when it's too slow. The stick asks for a bank and a climb, not for raw control
    /// surfaces: let go and it levels itself and holds its height for as long as it has the speed.
    /// Nothing here knows about the town. Pos is where the wheels are.
    public class FlightModel
    {
        public Vector3 Pos;
        public float V, Gamma, Yaw, Pitch, Bank;             // metres a second, degrees (climb, heading, nose, right wing down)
        public float Lever, Power;                           // the throttle, and the engine catching up with it
        public int FlapSetting; public float FlapDeg;        // 0 to 3, ten degrees each
        public bool OnGround = true, Stalled;
        public float Shake, Alpha, Climb, Load = 1, SteerDeg;
        /// Set when the wheels meet the ground; whoever runs this reads it and clears it.
        public bool Touched; public float TouchSink, TouchBank, TouchPitch;
        public float Aileron, Elevator;

        public const float G = 9.81f, Air = 1.225f, ToKnots = 1.944f, Ceiling = 1200;
        public float Mass = 1080, Wing = 16.2f, Pull = 3500, Watts = 95000, Quick = 1, Base = 1.95f, TooFast = 78;
        /// How hard the brakes hold, how much of the lift is left on the ground once the spoilers are up, how far the nose
        /// comes up on the runway and from what speed, the steepest climb it takes and how far it banks.
        public float Slick = 1, Grip = 0.5f, Spoiled = 1, MaxNose = 11, NoseFrom = 12, Steep = 21, Lean = 54;
        /// How far the nose points up standing still, for one on a tail wheel.
        public float Sit;
        float Weight => Mass * G; const float Slope = 5;     // lift per radian
        /// The air it flies in, moving over the ground (metres a second). Close to the ground there's less of it.
        public Vector3 Wind;
        /// Nothing left in the tank: the propeller only windmills.
        public bool Dry;
        /// What it's really doing over the ground.
        public Vector3 Drift => OnGround ? Vector3.zero : Wind * Mathf.Lerp(0.35f, 1, Mathf.Clamp01((Pos.y - over) / 40)); float over;

        public static FlightModel Twin() => new FlightModel { Mass = 2900, Wing = 24, Pull = 12000, Watts = 340000, Quick = 0.72f, Base = 2.47f, TooFast = 92 };
        /// The black jet: heavy, very strong, and happiest going fast. It still turns like something with a small wing.
        public static FlightModel Dark() => new FlightModel { Mass = 5200, Wing = 44, Pull = 44000, Watts = 1700000, Quick = 1.05f, Base = 6.8f, TooFast = 130 };

        /// A 737 half full: 58 tonnes. Its engines push harder than the real ones and it brakes harder, so 1,500 m is plenty.
        public static FlightModel Medium() => new FlightModel { Mass = 58000, Wing = 125, Pull = 275000, Watts = 22000000, Quick = 0.55f, Base = 15.6f, TooFast = 172, Grip = 0.42f, Spoiled = 0.15f, MaxNose = 8.5f, NoseFrom = 52, Steep = 15, Lean = 36 };

        /// This one, with her upgrades and her wear.
        public static FlightModel For(AirSpec s) { var f = For(s.Id); if (s.Fit == null) return f; f.Pull *= s.Fit.Pull; f.Watts *= s.Fit.Pull; f.Grip *= s.Fit.Grip; f.Slick = s.Fit.Slick; return f; }

        /// How each plane in the fleet flies: weight, wing and engines close to the real one's, half full. Jets push and brake harder than real, so the runways are long enough.
        public static FlightModel For(string id)
        {
            FlightModel M(float mass, float wing, float pull, float watts, float quick, float wheels, float fast, float grip = 0.5f, float spoiled = 1, float nose = 11, float from = 20, float steep = 21, float lean = 50) => new FlightModel { Mass = mass, Wing = wing, Pull = pull, Watts = watts, Quick = quick, Base = wheels, TooFast = fast, Grip = grip, Spoiled = spoiled, MaxNose = nose, NoseFrom = from, Steep = steep, Lean = lean };
            switch (id)
            {
                case "sr22": return M(1450, 13.5f, 5600, 205000, 1.05f, 1.82f, 100);
                case "baron": return M(2250, 18.5f, 10000, 400000, 0.88f, 2.15f, 112);
                case "caravan": return M(3500, 26, 14000, 520000, 0.74f, 3.3f, 92);
                case "kingair": return M(6100, 28.8f, 27000, 1500000, 0.72f, 4.75f, 135, 0.5f, 0.6f, 10, 32, 20, 46);
                case "cj4": return M(6800, 30.7f, 34000, 3400000, 0.86f, 6.1f, 160, 0.48f, 0.4f, 10, 34, 20, 46);
                case "g650": return M(33000, 119, 165000, 15000000, 0.66f, 13.7f, 174, 0.45f, 0.25f, 10, 40, 19, 42);
                case "atr72": return M(19500, 61, 92000, 4700000, 0.58f, 10.77f, 132, 0.46f, 0.4f, 8.5f, 38, 16, 38);
                case "e175": return M(33000, 72.7f, 165000, 13500000, 0.62f, 11.4f, 170, 0.44f, 0.2f, 9, 46, 17, 40);
                case "a320": return M(60000, 122.6f, 285000, 23000000, 0.57f, 12.64f, 172, 0.42f, 0.15f, 9, 50, 16, 37);
                case "787": return M(185000, 360, 900000, 78000000, 0.44f, 25.8f, 174, 0.42f, 0.12f, 9, 50, 14, 33);
                case "747": return M(270000, 525, 1300000, 112000000, 0.37f, 24.4f, 174, 0.42f, 0.12f, 9, 50, 13, 31);
                case "dhc6": return M(4900, 39, 24000, 920000, 0.74f, 4.45f, 96);
                case "lear": return M(6000, 21.5f, 27000, 3000000, 1.05f, 5.35f, 170, 0.48f, 0.4f, 10, 34, 20, 48);
                case "c130": return M(45000, 162, 290000, 13500000, 0.50f, 10.0f, 140, 0.48f, 0.3f, 10, 34, 18, 42);
                case "cv440": return M(20000, 76, 88000, 4200000, 0.52f, 8.05f, 130, 0.46f, 0.6f, 9, 36, 17, 38);
                case "cub": { var f = M(520, 16.6f, 2900, 62000, 1.08f, 4.72f, 66, 0.4f, 1, 11, 9, 20, 52); f.Sit = 11.5f; return f; }
                case "a5": return M(640, 12.9f, 3500, 90000, 1.10f, 2.25f, 68, 0.45f, 1, 11, 12, 20, 52);
                case "kestrel": return M(2600, 22, 11500, 360000, 0.80f, 2.13f, 100);
                case "kodiak": return M(3050, 22.3f, 14800, 580000, 0.78f, 2.72f, 96);
                case "dhc6s": return M(5000, 39, 27000, 1080000, 0.75f, 4.45f, 98);
                case "pc12": return M(4200, 25.8f, 18500, 950000, 0.76f, 3.54f, 134, 0.5f, 0.6f, 10, 30, 20, 47);
                case "dc3": { var f = M(11300, 91.7f, 52000, 2100000, 0.50f, 12, 106, 0.42f, 0.8f, 11, 18, 16, 38); f.Sit = 11.5f; return f; }
                case "sf50": return M(2500, 18.2f, 11500, 1150000, 0.96f, 3.4f, 146, 0.5f, 0.5f, 10, 30, 20, 48);
                case "lear45": return M(8600, 29, 41000, 4200000, 0.92f, 6.6f, 170, 0.48f, 0.4f, 10, 34, 20, 47);
                case "cl650": return M(16800, 48.5f, 84000, 8300000, 0.72f, 8.0f, 172, 0.46f, 0.3f, 10, 38, 19, 43);
                case "f8x": return M(26000, 72, 130000, 12000000, 0.68f, 10.9f, 174, 0.45f, 0.25f, 10, 38, 19, 43);
                case "dash8": return M(25500, 64, 128000, 7200000, 0.58f, 13.94f, 150, 0.46f, 0.35f, 7.5f, 40, 17, 38);
                case "crj7": return M(29500, 70.6f, 148000, 12200000, 0.64f, 14.9f, 170, 0.44f, 0.2f, 9, 46, 17, 40);
                case "a220": return M(52000, 112, 256000, 20500000, 0.59f, 13.6f, 172, 0.43f, 0.16f, 9, 48, 16, 38);
                case "max8": return M(60000, 127, 290000, 23500000, 0.55f, 15.6f, 172, 0.42f, 0.15f, 8.5f, 52, 15, 36);
                case "a321": return M(72000, 128, 352000, 28500000, 0.52f, 16.9f, 174, 0.42f, 0.15f, 8, 54, 15, 35);
                case "757": return M(85000, 185, 470000, 38000000, 0.52f, 18.3f, 174, 0.42f, 0.14f, 8.5f, 50, 17, 35);
                case "767": return M(135000, 283, 680000, 57000000, 0.47f, 22.8f, 174, 0.42f, 0.13f, 8.5f, 50, 15, 34);
                case "a330": return M(182000, 361, 885000, 76000000, 0.44f, 25.4f, 174, 0.42f, 0.12f, 8.5f, 50, 14, 33);
                case "777": return M(245000, 436, 1230000, 104000000, 0.40f, 31.2f, 174, 0.42f, 0.12f, 8, 53, 13.5f, 32);
                case "737f": return M(64000, 125, 300000, 24000000, 0.53f, 15.6f, 172, 0.42f, 0.15f, 8.5f, 53, 15, 35);
                case "767f": return M(150000, 283, 750000, 63000000, 0.45f, 22.8f, 174, 0.42f, 0.13f, 8.5f, 52, 14, 33);
                case "747f": return M(290000, 525, 1410000, 120000000, 0.36f, 24.4f, 174, 0.42f, 0.12f, 9, 52, 13, 30);
                case "p51": { var f = M(4100, 21.8f, 25000, 590000, 0.95f, 5.75f, 126, 0.45f, 1, 11, 20, 21, 78); f.Sit = 11.5f; f.Slick = 0.62f; f.RollRate = 115; f.Pulls = 7; return f; }
                case "pitts": { var f = M(720, 11.6f, 5200, 170000, 1.15f, 3.72f, 104, 0.45f, 1, 11, 12, 21, 72); f.Sit = 12; f.Slick = 0.8f; f.RollRate = 175; f.Pulls = 7; return f; }
                case "extra": { var f = M(860, 9.8f, 7000, 265000, 1.25f, 4.45f, 118, 0.45f, 1, 11, 14, 21, 74); f.Sit = 10.5f; f.Slick = 0.7f; f.RollRate = 235; f.Pulls = 9; return f; }
                case "geebee": { var f = M(1390, 7.6f, 9500, 215000, 1.0f, 3.45f, 132, 0.45f, 1, 11, 18, 21, 78); f.Sit = 12; f.Slick = 0.6f; f.RollRate = 100; f.Pulls = 6; return f; }
                case "conc": return M(120000, 358, 720000, 82000000, 0.55f, 18.2f, 200, 0.42f, 0.12f, 12, 58, 20, 40);
                default: return Medium();
            }
        }

        float F => FlapDeg / 30;
        float MaxLift => 1.62f + 0.75f * F;
        float ZeroLift => 0.28f + 0.55f * F;
        /// The slowest it flies level as it is now.
        public float StallSpeed => Mathf.Sqrt(2 * Weight / (Air * Wing * MaxLift));
        /// The speed to pull up at.
        public float LiftSpeed => Mathf.Sqrt(2 * Weight / (Air * Wing * (ZeroLift + Slope * 9 * Mathf.Deg2Rad)));
        public Vector3 Forward { get { if (Wild && !OnGround) return way; float g = Gamma * Mathf.Deg2Rad, y = Yaw * Mathf.Deg2Rad, c = Mathf.Cos(g); return new Vector3(Mathf.Sin(y) * c, Mathf.Sin(g), Mathf.Cos(y) * c); } }
        public Vector3 Velocity => Forward * V;

        public void Park(Vector3 at, float yaw)
        {
            Pos = at; Yaw = yaw; Pitch = Sit; V = Gamma = Bank = Lever = Power = Climb = Shake = 0; FlapSetting = 0; FlapDeg = 0; OnGround = true; Stalled = Touched = false;
        }

        static float Curve(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 1.35f);

        /// ground: how high the ground under the wheels is. rough: grass and dirt roll harder than asphalt.
        public void Step(float dt, Vector2 stick, float ground, float rough)
        {
            over = ground; float lever = Dry ? 0 : Lever;
            Power = Mathf.MoveTowards(Power, lever, dt * (lever > Power ? 0.55f : 0.9f));
            FlapDeg = Mathf.MoveTowards(FlapDeg, FlapSetting * 10, dt * 7);
            stick = new Vector2(Curve(stick.x), Curve(stick.y));
            Aileron = Mathf.MoveTowards(Aileron, stick.x, dt * 5); Elevator = Mathf.MoveTowards(Elevator, stick.y, dt * 5);
            float q = 0.5f * Air * V * V, thrust = Power * Mathf.Min(Pull, Watts / Mathf.Max(V, 1));
            if (OnGround) Roll(dt, stick, ground, rough, q, thrust); else if (Wild) Loose(dt, stick, ground, q, thrust); else Fly(dt, stick, ground, q, thrust);
        }

        void Roll(float dt, Vector2 stick, float ground, float rough, float q, float thrust)
        {
            float lift = q * Wing * (ZeroLift + Slope * Pitch * Mathf.Deg2Rad) * (Lever < 0.03f ? Spoiled : 1), press = Mathf.Max(Weight - lift, 0);
            float drag = q * Wing * (0.030f + 0.05f * F + 0.012f * (1 - Power));
            float slow = (rough > 0.5f ? 0.055f : 0.022f) * press + drag;
            if (Lever < 0.03f) slow += Grip * press;                  // throttle all the way back holds the brakes
            float push = (thrust - (V > 0.02f ? slow : 0)) / Mass;
            if (V <= 0.02f) push = thrust > (0.02f + (Lever < 0.03f ? Grip : 0)) * Weight ? thrust / Mass : 0;
            V = Mathf.Max(0, V + push * dt);
            // The nose wheel turns a lot when you taxi and hardly at all at speed.
            SteerDeg = Mathf.MoveTowards(SteerDeg, stick.x * Mathf.Lerp(34, 2.2f, Mathf.Clamp01(V / 26)), dt * 60);
            Yaw += Mathf.Clamp(V * Mathf.Tan(SteerDeg * Mathf.Deg2Rad) / Base, -0.95f, 0.95f) * Mathf.Rad2Deg * dt;
            Bank = Mathf.MoveTowards(Bank, 0, dt * 25);
            float up = stick.y > 0 ? stick.y * MaxNose * Mathf.Clamp01((V - NoseFrom) / 10) : 0;
            // On a tail wheel the nose is up in the sky until there's enough wind over the tail to lift it.
            if (Sit > 0) up = Mathf.Max(up, Sit * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(StallSpeed * 0.32f, StallSpeed * 0.62f, V + Mathf.Max(0, -stick.y) * 3))));
            Pitch = Mathf.MoveTowards(Pitch, up, dt * (up > Pitch ? 9 : 6));
            Gamma = 0; Alpha = Pitch; Load = 1; Climb = 0; Stalled = false;
            Shake = Mathf.Clamp01(V / 30) * (rough > 0.5f ? 0.55f : 0.16f);
            var was = Pos; Pos += Forward * V * dt;
            if (ground < was.y - 0.35f && V > 8) { OnGround = false; Gamma = 0; return; }      // off the end of something high
            Pos.y = ground;
            if (lift > Weight && Pitch > 1.5f) { OnGround = false; Gamma = 0.4f; Pos.y += 0.02f; }
        }

        void Fly(float dt, Vector2 stick, float ground, float q, float thrust)
        {
            float high = Pos.y - ground, vs = StallSpeed, most = MaxLift;
            // How far it can bank and still hold itself up at this speed.
            float spare = Mathf.Clamp(Weight / (0.90f * most * Mathf.Max(q, 1) * Wing), 0, 1), limit = Mathf.Clamp(Mathf.Acos(spare) * Mathf.Rad2Deg, 14, Lean);
            float bank = stick.x * limit;
            if (Stalled) bank += Mathf.Sin(Pos.x * 0.13f + Pos.z * 0.11f) * 16;
            Bank = Mathf.MoveTowards(Bank, bank, dt * Mathf.Min(78, 12 + Mathf.Abs(bank - Bank) * 2.6f) * Quick);

            // What the stick asks for: a climb or a dive. Hands off holds the height, or glides if there's no speed for that.
            float want = stick.y > 0 ? stick.y * Mathf.Lerp(7, Steep, Mathf.InverseLerp(28, 60, V)) : stick.y * Steep;
            if (stick.y < 0.12f) want = Mathf.Min(want, Mathf.Lerp(0, -9, (vs * 1.24f - V) / 2.6f));
            // Low, slow and the power off: it wants to land, and settles gently unless you hold it off.
            if (high < 16 && Power < 0.25f && V < vs * 1.75f && stick.y > -0.05f) want = Mathf.Min(want, want - Mathf.Asin(1.25f / Mathf.Max(V, 5)) * Mathf.Rad2Deg);
            // Lifting the nose down here with the power off holds it off the runway: it sinks slower and slower and
            // sits down, instead of swooping back up and falling out of the air.
            if (high < 12 && Power < 0.25f && V < vs * 1.75f && stick.y > 0) want = Mathf.Min(want, -Mathf.Asin((Mathf.Lerp(1.3f, 0.35f, stick.y) + high * 0.2f) / Mathf.Max(V, 5)) * Mathf.Rad2Deg);
            if (Pos.y > Ceiling - 60) want = Mathf.Min(want, (Ceiling - Pos.y) * 0.2f);
            // Close to the ground the air under the wing cushions it.
            if (high < 14 && stick.y > -0.75f) want = Mathf.Max(want, -Mathf.Asin(Mathf.Clamp01((2.3f + high * 0.5f) / Mathf.Max(V, 5))) * Mathf.Rad2Deg);
            float g = Gamma * Mathf.Deg2Rad, cb = Mathf.Max(Mathf.Cos(Bank * Mathf.Deg2Rad), Lean > 70 ? 0.2f : 0.3f);
            float pull = Mathf.Clamp(V * (want - Gamma) * Mathf.Deg2Rad * 1.7f, -0.85f * G, 1.5f * G);
            float asked = Mass * (G * Mathf.Cos(g) + pull) / cb / Mathf.Max(q * Wing, 1);
            if (!Stalled && asked > most * 1.02f && V < vs * 1.04f / Mathf.Sqrt(cb)) Stalled = true;
            if (Stalled && V > vs * 1.13f && stick.y < 0.75f || V > vs * 1.3f) Stalled = false;
            float cl = Mathf.Clamp(asked, -0.7f, most); if (Stalled) cl = most * 0.6f;
            float lift = cl * q * Wing; Load = lift / Weight;
            float near = Mathf.Clamp01(high / 9), drag = q * Wing * (0.030f + 0.05f * F + 0.012f * (1 - Power) + 0.054f * Slick * Mathf.Lerp(0.45f, 1, near) * cl * cl + (Stalled ? 0.05f : 0));
            V = Mathf.Max(6, V + ((thrust - drag) / Mass - G * Mathf.Sin(g)) * dt);
            Gamma = Mathf.Clamp(Gamma + (lift * cb / Mass - G * Mathf.Cos(g)) / V * Mathf.Rad2Deg * dt, -70, 40);
            Yaw += lift * Mathf.Sin(Bank * Mathf.Deg2Rad) / (Mass * V * Mathf.Max(Mathf.Cos(g), 0.3f)) * Mathf.Rad2Deg * dt;
            Alpha = (cl - ZeroLift) / Slope * Mathf.Rad2Deg; if (Stalled) Alpha = Mathf.Max(Alpha, 5);
            float nose = Gamma + Mathf.Clamp(Alpha, -6, 15) - 3 * F; if (Stalled) nose = Mathf.Min(nose, -9);
            Pitch = Mathf.Lerp(Pitch, nose, 1 - Mathf.Exp(-dt * (Stalled ? 1.6f : 4.5f)));
            Climb = V * Mathf.Sin(Gamma * Mathf.Deg2Rad);
            // It trembles before it lets go, and when it's dived too fast.
            float edge = Mathf.InverseLerp(0.80f, 1.0f, cl / most) * Mathf.InverseLerp(vs * 1.22f, vs, V);
            Shake = Mathf.Max(Stalled ? 1 : edge * 0.7f, Mathf.InverseLerp(TooFast, TooFast + 8, V));
            Pos += (Forward * V + Drift) * dt; SteerDeg = 0;
            if (Pos.y <= ground)
            {
                Touched = true; TouchSink = -Climb; TouchBank = Bank; TouchPitch = Pitch;
                Pos.y = ground; OnGround = true; Stalled = false;
                if (TouchSink > 2.2f && V > vs * 0.75f) { OnGround = false; Gamma = Mathf.Asin(Mathf.Clamp01(TouchSink * 0.28f / V)) * Mathf.Rad2Deg; Pos.y += 0.03f; }
                else { Gamma = 0; Climb = 0; Pitch = Mathf.Max(Pitch, 0); }
            }
        }

        // ---------- Upside down ----------

        /// How fast she rolls and how many times her own weight she can pull, for the ones that can.
        public float RollRate, Pulls = 6;
        /// The stick turns the plane itself now, not the bank it holds: across rolls her, up pulls, down pushes, as far round as you like.
        /// Let go of the roll and she stops at the nearest quarter: level, on a wing tip, or on her back. Let go of the pull and she holds her height.
        public bool Wild { get; private set; }
        /// Turned this far since you started: rolls to the right and pulls count up (degrees).
        public float Rolled, Pulled; public bool Pivot;
        Quaternion att; Vector3 way;

        public void Loosen(bool on)
        {
            if (on == Wild || RollRate <= 0) return; if (on) { way = Forward; att = Quaternion.Euler(-Pitch, Yaw, -Bank); Rolled = Pulled = 0; Pivot = false; Stalled = false; FlapSetting = 0; Wild = true; }
            else { Wild = false; Gamma = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(way.y, -1, 1)) * Mathf.Rad2Deg, -70, 40); if (new Vector2(way.x, way.z).sqrMagnitude > 0.01f) Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; }
        }

        void Loose(float dt, Vector2 stick, float ground, float q, float thrust)
        {
            float vs = StallSpeed, bite = Mathf.Clamp01((V - vs * 0.35f) / (vs * 0.65f)); Vector3 nose = att * Vector3.forward, roof = att * Vector3.up; float up = Mathf.Asin(Mathf.Clamp(nose.y, -1, 1)) * Mathf.Rad2Deg;
            float bank = 0; { var right = Vector3.Cross(Vector3.up, nose); if (right.sqrMagnitude > 0.0004f) { right.Normalize(); bank = Mathf.Atan2(-Vector3.Dot(att * Vector3.right, Vector3.up), Vector3.Dot(roof, Vector3.up)) * Mathf.Rad2Deg; } }
            // Roll: as asked, or on to the nearest quarter once the stick is let go.
            float roll = stick.x * RollRate; if (Mathf.Abs(stick.x) < 0.06f && Mathf.Abs(up) < 62) { float to = Mathf.Round(bank / 90) * 90; roll = Mathf.Clamp((to - bank) * 4, -RollRate * 0.6f, RollRate * 0.6f); }
            Aileron = Mathf.MoveTowards(Aileron, Mathf.Clamp(roll / RollRate, -1, 1), dt * 5); roll *= bite;
            // Pull: as many times her weight as she'll stand and the wing can lift at this speed.
            float most = Mathf.Min(Pulls, q * Wing * MaxLift * 1.15f / Weight), rate = Mathf.Min((most * G) / Mathf.Max(V, 8) * Mathf.Rad2Deg, 95), pull = stick.y * rate * (stick.y < 0 ? 0.6f : 1); bool idle = Mathf.Abs(stick.y) < 0.06f;
            if (!Pivot && nose.y > 0.72f && V < vs * 0.62f) Pivot = true; if (Pivot && (nose.y < -0.80f || V > vs * 1.25f)) Pivot = false;
            var turn = Quaternion.identity; if (Pivot) { turn = Quaternion.AngleAxis(150 * dt, roof); roll = pull = 0; att = turn * att; }     // out of speed on the way up: she turns on a wing tip and comes back down
            else
            {
                if (V < vs * 0.8f && nose.y > -0.7f) { var over = Vector3.Cross(nose, Vector3.down); if (over.sqrMagnitude > 0.001f) att = Quaternion.AngleAxis(Mathf.Lerp(55, 0, Mathf.InverseLerp(vs * 0.5f, vs * 0.8f, V)) * dt, over.normalized) * att; }
                att = att * Quaternion.Euler(-pull * dt, 0, -roll * dt);
                if (idle && Mathf.Abs(up) < 32 && V > vs * 0.9f) { var side = Vector3.Cross(Vector3.up, nose).normalized; float climb = Mathf.Asin(Mathf.Clamp(way.y, -1, 1)) * Mathf.Rad2Deg; att = Quaternion.AngleAxis(Mathf.Clamp(climb * 2.2f, -34, 34) * dt, side) * att; }
            }
            att = att.normalized; Rolled += roll * dt; Pulled += pull * dt; Elevator = Mathf.MoveTowards(Elevator, stick.y, dt * 5); nose = att * Vector3.forward;
            // She goes where she points, a little late; slower, she slides more. Weight pulls all the time, the wing holds it while there's speed.
            way = Vector3.Slerp(way, nose, 1 - Mathf.Exp(-dt * Mathf.Lerp(0.7f, 5.5f, bite))); float held = Mathf.Clamp01((V - vs * 0.55f) / (vs * 0.5f)); if (held < 1) way = (way * V + Vector3.down * G * (1 - held) * dt).normalized;
            float g = Mathf.Abs(pull) * Mathf.Deg2Rad * V / G + Mathf.Abs(roof.y) * 0.5f, cl = Mathf.Min(g * Weight / Mathf.Max(q * Wing, 1), MaxLift), drag = q * Wing * (0.030f + 0.012f * (1 - Power) + 0.030f * Slick * cl * cl);
            V = Mathf.Clamp(V + ((thrust * (1.25f - 0.6f * Mathf.Max(0, way.y)) - drag) / Mass - G * way.y) * dt, 7, TooFast * 1.12f); Load = pull * Mathf.Deg2Rad * V / G + roof.y; Climb = V * way.y; Alpha = Vector3.Angle(nose, way); Stalled = false;
            if (Pos.y > Ceiling - 40 && way.y > 0) { way.y = Mathf.Min(way.y, (Ceiling - Pos.y) * 0.01f); way.Normalize(); }
            Pitch = Mathf.Asin(Mathf.Clamp(nose.y, -1, 1)) * Mathf.Rad2Deg; if (new Vector2(nose.x, nose.z).sqrMagnitude > 1e-6f) Yaw = Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg; { var level = Quaternion.Euler(-Pitch, Yaw, 0); var r = Quaternion.Inverse(level) * (att * Vector3.right); Bank = Mathf.Atan2(-r.y, r.x) * Mathf.Rad2Deg; } Gamma = Mathf.Asin(Mathf.Clamp(way.y, -1, 1)) * Mathf.Rad2Deg;
            Shake = Mathf.Max(Mathf.InverseLerp(Pulls * 0.8f, Pulls, Mathf.Abs(Load)) * 0.4f, Mathf.InverseLerp(TooFast, TooFast * 1.1f, V)); Pos += (way * V + Drift) * dt; SteerDeg = 0;
            if (Pos.y <= ground) { Touched = true; TouchSink = -Climb; TouchBank = Bank; TouchPitch = Pitch; Pos.y = ground; Wild = false; OnGround = true; Climb = 0; if (Mathf.Abs(Bank) < 20) { Gamma = 0; Pitch = Mathf.Max(Pitch, 0); } }
        }
    }
}
