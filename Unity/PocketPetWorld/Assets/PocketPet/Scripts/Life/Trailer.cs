using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a trailer is like. Lengths count from the middle of its two axles, forward to the truck; the same numbers
    /// shaped the model (Tools/blender/trailers.py): change both.
    public class TrailerKind
    {
        public string Name, Model; public int Price; public float Empty, Gear, Most;      // pounds: empty, tools and spares on board, all it may weigh
        public float Rear, Dove, Front, Nose, Stop, Coupler;      // the deck's ends, where a car's nose has to stop, the ball
        public float High, RearHigh, In, Out, Tall;               // deck heights, half widths inside and out
        public float Ramp, Jack; public bool Box; public float Best;      // the ramp's reach on the ground; where a car sits right
        public Vector2 Hinge; public float[] Rings;               // the strap rings: front pair, rear pair
        public float Drag, Fold;                                  // air it pushes, how far it folds before it hits the truck

        public static readonly TrailerKind[] All =
        {
            new TrailerKind { Name = "18-foot open trailer", Model = "bl-tr-open", Price = 6900, Empty = 2000, Gear = 150, Most = 7000, Rear = -2.75f, Dove = -2.05f, Front = 2.75f, Nose = 2.83f, Stop = 2.62f, Coupler = 4.10f,
                High = 0.55f, RearHigh = 0.45f, In = 1.10f, Out = 1.41f, Tall = 0.85f, Ramp = 1.72f, Jack = 3.37f, Best = 0.15f, Hinge = new Vector2(-2.77f, 0.425f), Rings = new[] { 2.45f, -2.35f }, Drag = 0.00022f, Fold = 52 },
            new TrailerKind { Name = "24-foot enclosed trailer", Model = "bl-tr-enclosed", Price = 18900, Empty = 4300, Gear = 1100, Most = 10000, Rear = -3.70f, Dove = -3.70f, Front = 3.60f, Nose = 4.27f, Stop = 2.46f, Coupler = 5.45f,
                High = 0.50f, RearHigh = 0.50f, In = 1.19f, Out = 1.31f, Tall = 2.70f, Ramp = 2.25f, Jack = 4.70f, Box = true, Best = -0.05f, Hinge = new Vector2(-3.735f, 0.48f), Rings = new[] { 2.30f, -2.90f }, Drag = 0.00060f, Fold = 56 },
        };

        /// What a truck may pull, in pounds: the maker's figure for its best-equipped version, or the trim's own. 0 = not a tow vehicle.
        public static int Rated(Car.Model m)
        {
            if (m == null) return 0;
            switch (m.Kit)
            {
                case "bl-maverick": return 4000; case "bl-santacruz": return 5000; case "bl-ridgeline": return 5000; case "bl-hilux85": return 3500;
                case "bl-tacoma": return 6500; case "bl-gladiator": return 7000; case "bl-colorado": return 6000; case "bl-canyon": return 6000; case "bl-frontier": return 7150; case "bl-ranger": return 7500;
                case "bl-c10": return 6000; case "bl-trx": return 8100; case "bl-raptorr": return 8700; case "bl-titan": return 9290; case "bl-powerwagon": return 10500; case "bl-cybertruck": case "bl-r1t": return 11000; case "bl-hummerev": return 12000;
                case "bl-tundra": return 12000; case "bl-sierra": return 13200; case "bl-silverado": return 13300; case "bl-f150": return 13500; case "bl-f250": return 22000;
                case "bl-tahoe": return 8400; case "bl-escalade": return 7000; case "bl-navigator": return 8700; case "bl-grandwagoneer": return 9800; case "bl-sequoia": return 9000; case "bl-patrol": return 8500; case "bl-lx600": return 8000;
                case "bl-defender110": return 8200; case "bl-rangerover": return 7700; case "bl-g63": return 7700; case "bl-r1s": return 7700; case "bl-gx550": return 7000; case "bl-landcruiser": return 6000; case "bl-lc300": return 7700; case "bl-4runner": return 6000; case "bl-h1": return 9000; case "bl-h2": return 8200; case "bl-trackhawk": return 7200;
            }
            return 0;
        }
    }

    /// One of your trailers as it's kept in the save.
    [Serializable]
    public class TrailerSave
    {
        public int id, kind; public string paint = "#15171B";
        public float x, y, z, yaw; public bool hitched, chains, ramp; public int straps;      // straps: one bit a corner
        public float loadZ; public bool loadBack;                 // where the car on it stands, and whether it went on tail first
        public float tx, ty, tz, tyaw;                            // where its truck stands while they're hitched
    }

    /// A trailer on the road, in the yard or on a hitch. Other drivers, police and crashes know it as a car (Shell);
    /// this is how it follows the truck, pushes back at it, and what it holds.
    public class Trailer : MonoBehaviour, IBays
    {
        public const int FirstId = 2000;
        public static readonly List<Trailer> All = new List<Trailer>();
        public static Trailer ById(int id) { foreach (var t in All) if (t.S.id == id && !t.ForSale) return t; return null; }

        public TrailerSave S; public TrailerKind K; public Car Shell; public Transform Root;
        public bool ForSale;                     // standing in the yard with a price on it
        public Car Puller, Load, Entering;       // the truck, the car standing on it, the car driving up or down the ramp
        public float LoadLb;
        public Vector3 A; public float Yaw;      // the ground under the axles, the way it points
        public float Swing { get; private set; } // degrees of sway on top of that
        float swingV, pitch, roll, rampNow, jackNow, lastDepth, heat, shake, bangs; Vector3 ballWas; bool followed;
        Transform ramp, jack, chains, flap; Renderer[] brakes, lights; bool braking; readonly List<Transform> wheels = new List<Transform>(); float rolled;
        readonly Transform[] straps = new Transform[4]; ParticleSystem smoke;
        public readonly List<Thing> Spots = new List<Thing>();

        // ---------- Standing in for a garage, so a car on it or hitched to it is "parked" there ----------
        public int Id => S.id; public string Name => "your " + K.Name.Substring(K.Name.IndexOf(' ') + 1);
        public bool Valid(int bay) => bay == 0 || bay == 1;
        public int BayAt(Vector3 p) => -1; public string BayName(int bay) => bay == 0 ? "loaded" : "hitched up"; public int BayNumber(int bay) => bay + 1;
        public Vector3 BaySpot(int bay) => bay == 0 ? P(0, DeckAt(S.loadZ), S.loadZ) : Puller != null ? Puller.transform.position : new Vector3(S.tx, S.ty, S.tz);
        public float BayYaw(int bay) => bay == 0 ? Yaw + (S.loadBack ? 180 : 0) : Puller != null ? Puller.transform.eulerAngles.y : S.tyaw;

        public static Trailer Spawn(Transform parent, TrailerSave s, bool forSale = false)
        {
            var k = TrailerKind.All[Mathf.Clamp(s.kind, 0, TrailerKind.All.Length - 1)];
            var shell = Car.TrailerShell(parent, k, s); var t = shell.gameObject.AddComponent<Trailer>();
            t.S = s; t.K = k; t.Shell = shell; t.Root = shell.Body; t.ForSale = forSale; shell.Haul = t; t.A = new Vector3(s.x, s.y, s.z); t.Yaw = s.yaw;
            t.Dress(); t.rampNow = s.ramp ? 1 : 0; t.jackNow = s.hitched ? 1 : 0; t.Settle(); t.Move(0); All.Add(t); return t;
        }
        void OnDestroy() { All.Remove(this); Car.All.Remove(Shell); if (Puller != null && Puller.Tow == this) Puller.Tow = null; }

        void Dress()
        {
            var prefab = Catalog.Find(K.Model); if (prefab == null) return;
            var m = Instantiate(prefab, Root); m.name = prefab.name; BlenderCar.Dress(m, Shapes.Hex(S.paint));
            Transform Turning(Transform part, Vector3 at) { var g = new GameObject(part.name + " pivot").transform; g.SetParent(Root, false); g.localPosition = at; part.SetParent(g, true); return g; }
            foreach (var p in m.GetComponentsInChildren<Transform>())
                if (p.name.StartsWith("Wheel_") && p.GetComponent<Renderer>() is Renderer r) wheels.Add(Turning(p, Root.InverseTransformPoint(r.bounds.center)));
            ramp = BlenderCar.Part(m.transform, "Ramp"); if (ramp != null) ramp = Turning(ramp, new Vector3(0, K.Hinge.y, K.Hinge.x));
            flap = BlenderCar.Part(m.transform, "Flap"); if (flap != null) flap.SetParent(ramp, true);
            jack = BlenderCar.Part(m.transform, "Jack"); if (jack != null) jack = Turning(jack, Vector3.zero); chains = BlenderCar.Part(m.transform, "Chains");
            var bl = BlenderCar.Part(m.transform, "BrakeLights"); brakes = bl != null ? bl.GetComponentsInChildren<Renderer>() : new Renderer[0];
            var li = BlenderCar.Part(m.transform, "Lights"); lights = li != null ? li.GetComponentsInChildren<Renderer>() : new Renderer[0]; foreach (var l in lights) l.sharedMaterial = Shapes.Glow(Shapes.Hex("#F4F8FF"));
            foreach (var b in brakes) b.sharedMaterial = off ??= Shapes.Mat(Shapes.Hex("#5A1414"), 0.6f);
        }
        static Material off, on, web;

        // ---------- Where things are ----------

        /// A spot on the trailer, out in the world.
        public Vector3 P(float x, float y, float z) => Root != null ? Root.TransformPoint(x, y, z) : A + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, y, z);
        Vector3 Flat(float x, float z) => A + Quaternion.Euler(0, Yaw + Swing, 0) * new Vector3(x, 0, z);
        /// The same the other way round, looked at from above: x to the right, y toward the truck.
        public Vector2 Local(Vector3 p) { var d = Quaternion.Euler(0, -(Yaw + Swing), 0) * (p - A); return new Vector2(d.x, d.z); }
        public Vector3 CouplerAt => Flat(0, K.Coupler);
        public float DeckAt(float z) => z < K.Dove ? Mathf.Lerp(K.RearHigh, K.High, Mathf.InverseLerp(K.Rear, K.Dove, z)) : K.High;
        public bool RampDown => S.ramp && rampNow > 0.97f;
        public float RampEnd => K.Hinge.x - K.Ramp;

        /// The deck or the ramp over (x, z), if that's what's under you.
        public bool Floor(float x, float z, out float y)
        {
            y = 0; var q = Local(new Vector3(x, 0, z)); if (Mathf.Abs(q.x) > K.In + 0.1f || q.y > K.Nose || q.y < RampEnd || q.y < K.Rear && !RampDown) return false;
            float h = q.y >= K.Rear ? DeckAt(q.y) : Mathf.Lerp(0, K.RearHigh, Mathf.InverseLerp(RampEnd, K.Hinge.x, q.y)); y = A.y + h - Mathf.Tan(pitch * Mathf.Deg2Rad) * q.y; return true;
        }

        /// On foot: what you're standing on (town only, where feet are counted from level ground).
        public static bool Feet(Vector3 p, out float y)
        {
            y = 0; if (p.z < -5000) return false;
            foreach (var t in All) if (Mathf.Abs(p.x - t.A.x) < 9 && Mathf.Abs(p.z - t.A.z) < 9 && t.A.y < 0.3f && t.Floor(p.x, p.z, out y)) { var q = t.Local(p); if (q.y < t.K.Rear || t.aboard) { y = Mathf.Max(0, y); return true; } }
            return false;
        }
        bool aboard;      // you went up the ramp on foot

        /// On foot: a trailer stops you, unless you go up its ramp.
        public static bool Stops(Vector3 from, Vector3 to)
        {
            foreach (var t in All)
            {
                if (Mathf.Abs(to.x - t.A.x) > 9 || Mathf.Abs(to.z - t.A.z) > 9) { t.aboard = false; continue; }
                var a = t.Local(from); var b = t.Local(to); var k = t.K;
                bool In(Vector2 q) => Mathf.Abs(q.x) < k.Out + 0.2f && q.y > k.Rear - 0.1f && q.y < k.Nose + 0.2f;
                bool was = In(a), now = In(b); if (!now) { if (was && t.aboard && b.y > k.Rear && t.K.Box) return true; t.aboard = false; if (Mathf.Abs(b.x) < 0.3f && b.y > k.Nose && b.y < k.Coupler && Mathf.Abs(a.x) >= 0.3f) return true; continue; }
                if (!was) { if (!t.RampDown || a.y > k.Rear || Mathf.Abs(b.x) > k.In - 0.15f) return true; t.aboard = true; return false; }
                if (!t.aboard) { if ((b - new Vector2(0, (k.Rear + k.Nose) / 2)).sqrMagnitude < (a - new Vector2(0, (k.Rear + k.Nose) / 2)).sqrMagnitude) return true; continue; }      // it was rolled over you: only the way out
                if (Mathf.Abs(b.x) > k.In - 0.2f && Mathf.Abs(b.x) > Mathf.Abs(a.x) || b.y > (k.Box ? k.Front - 0.1f : k.Front - 0.2f) && b.y > a.y) return true;
                if (t.Load != null) { float half = t.Load.Length / 2, side = t.Load.Width * 0.42f; if (Mathf.Abs(b.x) < side && Mathf.Abs(b.y - t.S.loadZ) < half && Mathf.Abs(b.y - t.S.loadZ) < Mathf.Abs(a.y - t.S.loadZ)) return true; }
            }
            return false;
        }

        // ---------- A car going up the ramp ----------

        /// Lined up with the ramp, or on the deck already: then it's a way up, not something in the way.
        public bool Takes(Car c)
        {
            if (ForSale || Load != null && Load != c || c == null || c.Spec.Bike) { if (Entering == c) Entering = null; return false; }
            var q = Local(c.transform.position); float half = c.Length / 2, off = Mathf.Abs(Mathf.DeltaAngle(c.transform.eulerAngles.y, Yaw)); if (off > 90) off = 180 - off;
            bool on = q.y + half > RampEnd - 0.4f && q.y < K.Front && Mathf.Abs(q.x) < (Entering == c ? 0.95f : 0.6f) && off < (Entering == c ? 30 : 20) && c.Width < K.In * 2 + 0.22f && (S.ramp || Entering == c);
            if (on) Entering = c; else if (Entering == c) Entering = null;
            return on;
        }

        /// Keeps a car on the ramp in line, and stops its nose before it goes through the front.
        public void Guide(Car c, float dt, out bool stop)
        {
            stop = false; var q = Local(c.transform.position); float go = Mathf.Abs(c.Speed) * dt, half = c.Length / 2; bool back = Mathf.Abs(Mathf.DeltaAngle(c.transform.eulerAngles.y, Yaw)) > 90;
            float k = 1 - Mathf.Exp(-go * 0.9f), x = q.x * (1 - k), z = q.y; if (z + half > K.Stop) { z = K.Stop - half; stop = true; }
            float y = c.transform.position.y; var at = Flat(x, z); at.y = y; c.transform.position = at;
            c.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(c.transform.eulerAngles.y, Yaw + (back ? 180 : 0), k), 0);
        }

        /// All of its wheels on the deck.
        public bool WheelsOn(Car c) => Local(c.transform.position).y - c.Length * 0.33f > K.Rear + 0.1f;

        /// Pounds on the hitch for every hundred on the axles: too little and it wags.
        public float Tongue => Load == null ? 12 : Mathf.Clamp(13 + (S.loadZ - K.Best) * 11 * LoadLb / Mathf.Max(Weight, 1), 0, 25);
        public float Weight => K.Empty + K.Gear + LoadLb;

        public void Hold(Car c, float lb)
        {
            Load = c; LoadLb = lb; if (c == null) { S.straps = 0; ShowStraps(); return; }
            c.Riding = this; c.Ghost = true; if (Entering == c) Entering = null; Carry(); ShowStraps();
        }

        public void LetOff(Car c) { if (c == null) return; c.Riding = null; c.Ghost = false; if (Load == c) { Load = null; LoadLb = 0; } Entering = c; ShowStraps(); }

        /// Where the car stands right now becomes its place.
        public void Park(Car c)
        {
            var q = Local(c.transform.position); S.loadZ = Mathf.Min(q.y, K.Stop - c.Length / 2); S.loadBack = Mathf.Abs(Mathf.DeltaAngle(c.transform.eulerAngles.y, Yaw)) > 90;
        }

        void Carry()
        {
            if (Load == null) return; float free = S.straps == 15 ? 0 : shake * (1 - Bits(S.straps) / 5f);
            Load.transform.SetPositionAndRotation(P(0, DeckAt(S.loadZ), S.loadZ + Mathf.Sin(Time.time * 5) * free * 0.05f), Root.rotation * Quaternion.Euler(0, S.loadBack ? 180 : 0, 0) * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 7) * free * 1.2f));
        }
        static int Bits(int v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }

        // ---------- On the hitch ----------

        public void Hitch(Car truck)
        {
            Puller = truck; truck.Tow = this; S.hitched = true; followed = false; var d = Mathf.DeltaAngle(truck.transform.eulerAngles.y, Yaw); if (Mathf.Abs(d) > K.Fold) Yaw = truck.transform.eulerAngles.y + Mathf.Clamp(d, -K.Fold, K.Fold);
            lastDepth = 9; Follow(truck); Settle(); Note();
        }

        public void Unhitch()
        {
            if (Puller != null && Puller.Tow == this) Puller.Tow = null;
            Puller = null; S.hitched = S.chains = false; Yaw += Swing; Swing = swingV = 0; Shell.TowedAt(0); Settle(); Note();
        }

        /// The point of the trailer: its axles are pulled toward the ball and never slide sideways.
        void Follow(Car truck)
        {
            var b = truck.Ball; b.y = A.y; if (followed && (b - ballWas).sqrMagnitude > 25) { Yaw = truck.transform.eulerAngles.y; A = b - Quaternion.Euler(0, Yaw, 0) * Vector3.forward * K.Coupler; A.y = truck.transform.position.y; Swing = swingV = 0; lastDepth = 9; }
            ballWas = b; followed = true; var to = b - A; to.y = 0; if (to.sqrMagnitude > 0.01f) Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            A = b - Quaternion.Euler(0, Yaw, 0) * Vector3.forward * K.Coupler;
        }

        /// One step of your driving with this on the back. False: it's up against something, the truck has to stay where it was.
        public bool Pull(Car truck, float dt)
        {
            var a0 = A; float y0 = Yaw; Follow(truck); bool jumped = (A - a0).sqrMagnitude > 4;
            float fold = Mathf.DeltaAngle(truck.transform.eulerAngles.y, Yaw);
            if (Mathf.Abs(fold) > K.Fold)
            {
                if (truck.Speed < 0) { A = a0; Yaw = y0; Folded = 1; Held = "folded"; return false; }      // jackknifed: it won't fold any further
                Yaw = truck.transform.eulerAngles.y + Mathf.Sign(fold) * K.Fold; A = ballWas - Quaternion.Euler(0, Yaw, 0) * Vector3.forward * K.Coupler;
            }
            Folded = Mathf.Max(0, Folded - dt);
            float deep = Shell.ShellDepth(Middle, Yaw, out var n);
            // Only what gets worse counts: somebody who ran into it doesn't pin you there.
            if (deep > 0.02f) lastDepth = jumped ? 99 : Shell.ShellDepth(a0 + Quaternion.Euler(0, y0, 0) * Vector3.forward * ((K.Rear + K.Nose) / 2), y0, out _);
            if (deep > 0.02f && deep > lastDepth + 1e-4f)
            {
                // Its side rubs along: the tires scrub over a little. Square on, it stops you.
                var was = A; A += n * Mathf.Min(deep, 0.05f); var to = ballWas - A; to.y = 0; Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; A = ballWas - Quaternion.Euler(0, Yaw, 0) * Vector3.forward * K.Coupler; A.y = was.y;
                float left = Shell.ShellDepth(Middle, Yaw, out _); if (left > Mathf.Max(0.03f, lastDepth) + 0.002f) { A = a0; Yaw = y0; Held = "against something " + left.ToString("0.00") + " " + Shell.Against; return false; }
                lastDepth = left; Rubbing = 0.25f;
            }
            else lastDepth = deep;
            Rubbing = Mathf.Max(0, Rubbing - dt); Sway(truck, dt); rolled += truck.Speed * dt; return true;
        }
        public float Folded, Rubbing; public string Held = "";      // what last stopped it, for the test drives
        Vector3 Middle => A + Quaternion.Euler(0, Yaw, 0) * Vector3.forward * ((K.Rear + K.Nose) / 2);

        /// The speed where it starts to wag and doesn't stop, in m/s. About 75 mph hitched and loaded right; a car too far
        /// back, loose straps or a truck that's too small bring it down.
        public float SwaySpeed(Car truck)
        {
            float v = 38 - Mathf.Max(0, 9 - Tongue) * 1.9f - Mathf.Max(0, Weight / Mathf.Max(TrailerKind.Rated(truck.Spec), 1500f) - 1) * 16;
            if (Load != null && S.straps != 15) v -= 7; return Mathf.Max(v, 11);
        }

        void Sway(Car truck, float dt)
        {
            float v = Mathf.Abs(truck.Speed), edge = SwaySpeed(truck), w = 3.3f, damp = truck.Speed < 1 ? 3 : Mathf.Clamp(1.9f * (1 - v / edge), -0.75f, 2.2f);
            float push = v > 6 ? (Mathf.PerlinNoise(Time.time * 0.9f, 3.1f) - 0.5f) * v * 0.9f : 0;
            swingV += (-w * w * Swing - damp * swingV + push) * dt; float most = 11; Swing = Mathf.Clamp(Swing + swingV * dt, -most, most); if (Mathf.Abs(Swing) >= most) swingV *= 0.5f;
            truck.Wag(-swingV * dt * 0.16f * Mathf.Clamp(Weight / Mathf.Max(truck.Pounds, 1), 0.3f, 2.2f));
            // Brakes: heavier than the truck is made for, and they cook on the way down.
            float over = Weight / Mathf.Max(TrailerKind.Rated(truck.Spec), 1500f); if (truck.Brake > 0.1f && v > 4) heat += dt * v * truck.Brake * 0.0065f * over * over; heat = Mathf.Clamp(heat - dt * 0.03f, 0, 1.3f);
            shake = Mathf.Lerp(shake, Load != null && S.straps != 15 ? Mathf.Clamp01(v / 14) : 0, dt * 3);
        }
        public float Heat => heat;
        public float BrakeLeft(Car truck) { float over = Weight / Mathf.Max(TrailerKind.Rated(truck.Spec), 1500f); return Mathf.Lerp(0.82f, 0.5f, Mathf.InverseLerp(0.85f, 1.5f, over)) * Mathf.Lerp(1, 0.45f, Mathf.InverseLerp(0.55f, 1.2f, heat)); }

        /// Backing up the easy way: the tail of the trailer goes where your thumb points, and straight when you let go.
        public float BackTurn(Car truck, float stick, float dt)
        {
            float v = Mathf.Max(Mathf.Abs(truck.Speed), 0.4f), D = K.Coupler, b = truck.BallBack, fold = Mathf.DeltaAngle(truck.transform.eulerAngles.y, Yaw) * Mathf.Deg2Rad, want = -stick * 34 * Mathf.Deg2Rad;
            float turn = -(1.5f * v * (want - fold) + -v * Mathf.Sin(fold) / D * 1f) / (1 + b * Mathf.Cos(fold) / D), most = v / Mathf.Max(truck.Length * 0.62f, 1) * Mathf.Tan(38 * Mathf.Deg2Rad);
            return Mathf.Clamp(turn, -most, most) * Mathf.Rad2Deg;
        }

        // ---------- Every frame ----------

        void LateUpdate() { Move(Time.deltaTime); }

        /// Ground under it: how high, and how it leans.
        void Settle()
        {
            var f = Quaternion.Euler(0, Yaw + Swing, 0); float from = Puller != null ? Puller.transform.position.y + 0.3f : A.y + 0.3f; var r = f * Vector3.right * 1.1f;
            float right = Town.WheelY(A.x + r.x, A.z + r.z, from), left = Town.WheelY(A.x - r.x, A.z - r.z, from); A.y = (right + left) / 2; roll = Mathf.Atan2(right - left, 2.2f) * Mathf.Rad2Deg;
            var c = A + f * Vector3.forward * K.Coupler; float at = Town.WheelY(c.x, c.z, from); if (Puller != null) at -= Puller.Squat * 0.03f; pitch = -Mathf.Atan2(at - A.y, K.Coupler) * Mathf.Rad2Deg;
        }

        void Move(float dt)
        {
            if (Puller != null) { if (!Puller.Player) Follow(Puller); Settle(); Shell.TowedAt(Puller.Speed); }
            else if (S.hitched) followed = false;
            var q = Quaternion.Euler(0, Yaw + Swing, 0); Shell.transform.SetPositionAndRotation(A + q * Vector3.forward * ((K.Rear + K.Nose) / 2), q);
            Root.localRotation = Quaternion.Euler(pitch, 0, roll); Root.position = A;
            rampNow = Mathf.MoveTowards(rampNow, S.ramp ? 1 : 0, dt / 1.1f); float up = 90 + Mathf.Asin(Mathf.Clamp01(K.Hinge.y / (K.Box ? 2.3f : 1.75f))) * Mathf.Rad2Deg;
            if (ramp != null) ramp.localRotation = Quaternion.Euler(up * (1 - Mathf.SmoothStep(0, 1, rampNow)), 0, 0); if (flap != null && flap.gameObject.activeSelf != rampNow > 0.4f) flap.gameObject.SetActive(rampNow > 0.4f);
            jackNow = Mathf.MoveTowards(jackNow, S.hitched ? 1 : 0, dt / 0.9f); if (jack != null) jack.localPosition = Vector3.up * jackNow * 0.26f; if (chains != null && chains.gameObject.activeSelf != S.chains) chains.gameObject.SetActive(S.chains);
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(rolled / 0.335f * Mathf.Rad2Deg % 360, 0, 0);
            if (Puller != null && brakes != null) { bool now = Puller.Player && Puller.Brake > 0.05f; if (now != braking) { braking = now; foreach (var b in brakes) b.sharedMaterial = now ? on ??= Shapes.Glow(Shapes.Hex("#FF2A2A")) : off; } }
            Carry();
            if (Load != null && S.straps != 15 && shake > 0.4f) { bangs -= dt; if (bangs < 0) { bangs = UnityEngine.Random.Range(0.7f, 2f); Car.Crunch(Load.transform.position, 1.5f); } }
            Smoking();
        }

        void Smoking()
        {
            bool hot = heat > 0.6f; if (!hot && smoke == null) return;
            if (smoke == null)
            {
                var g = new GameObject("Brake smoke"); g.transform.SetParent(Root, false); g.transform.localPosition = new Vector3(0, 0.3f, 0); g.transform.localRotation = Quaternion.Euler(-90, 0, 0); smoke = g.AddComponent<ParticleSystem>(); smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = smoke.main; main.loop = true; main.startLifetime = 1.8f; main.startSpeed = 0.5f; main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); main.startColor = new Color(0.75f, 0.75f, 0.78f, 0.4f); main.maxParticles = 90; main.simulationSpace = ParticleSystemSimulationSpace.World;
                var shape = smoke.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(2.6f, 1.2f, 0.1f); g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); smoke.Play();
            }
            var em = smoke.emission; em.rateOverTime = hot ? (heat - 0.5f) * 55 : 0;
        }

        /// Writes down where it is.
        public void Note()
        {
            S.x = A.x; S.y = A.y; S.z = A.z; S.yaw = Yaw; if (Puller == null) return;
            var t = Puller.transform; S.tx = t.position.x; S.ty = t.position.y; S.tz = t.position.z; S.tyaw = t.eulerAngles.y;
        }

        // ---------- Straps ----------

        /// Orange webbing from the rings in the deck to the car, one for each bit that's set.
        public void ShowStraps()
        {
            web ??= Shapes.Mat(Shapes.Hex("#E8742A"), 0.15f);
            for (int i = 0; i < 4; i++)
            {
                if (straps[i] != null) Destroy(straps[i].gameObject); straps[i] = null; if (Load == null || (S.straps & 1 << i) == 0) continue;
                bool front = i < 2; float s = i % 2 == 0 ? -1 : 1, end = S.loadZ + (front ? 1 : -1) * Load.Length * 0.36f, ring = K.Rings[front ? 0 : 1];
                var a = new Vector3(s * (K.In - 0.18f), DeckAt(ring) + 0.03f, ring); var b = new Vector3(s * 0.62f, DeckAt(end) + 0.30f, end); var d = b - a;
                var g = new GameObject("Strap").transform; g.SetParent(Root, false); g.localPosition = a; g.localRotation = Quaternion.LookRotation(d); straps[i] = g;
                Shapes.Box(g, new Vector3(0, 0, d.magnitude / 2), new Vector3(0.05f, 0.006f, d.magnitude), web, "Webbing"); float r = Mathf.Min(0.3f, d.magnitude * 0.35f);
                Shapes.Box(g, new Vector3(0, 0.02f, r), new Vector3(0.075f, 0.035f, 0.15f), Shapes.Mat(Shapes.Hex("#B9BEC4"), 0.7f), "Ratchet"); Shapes.Box(g, new Vector3(0, 0.05f, r + 0.07f), new Vector3(0.07f, 0.012f, 0.12f), Shapes.Mat(Shapes.Hex("#1B1C20"), 0.4f), "Handle");
            }
        }
    }
}
