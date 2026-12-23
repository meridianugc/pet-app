using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        // ---------- Pier bikes ----------

        /// Where the free cruisers stand, just inside the arch of Sunset Pier, nose toward the sea.
        public static readonly (Vector3 at, string paint)[] BikeSpots =
        {
            (new Vector3(PierX + 2.9f, 0.02f, -658.6f), "#2EC4B6"), (new Vector3(PierX + 3.9f, 0.02f, -658.6f), "#E2463F"), (new Vector3(PierX + 4.9f, 0.02f, -658.6f), "#F2B705"),
        };

        void BikeStand(Transform g)
        {
            var k = new Kit { Chart = true };
            var p = new Pen(k, PierX + 3.9f, -659.4f);
            var steel = Pt("#C9CDD2", 0.75f); var blue = Pt("#1F6FB2", 0.4f);
            // A low hoop for each front wheel, on a rail bolted to the planks.
            p.Box(steel, 0, 0.05f, 0, 3.1f, 0.05f, 0.07f);
            for (int i = -1; i <= 1; i++)
                foreach (int e in new[] { -1, 1 })
                {
                    p.Tube(steel, V(i + e * 0.06f, 0.05f, 0.18f), V(i + e * 0.06f, 0.42f, 0.05f), 0.014f, 8);
                    p.Tube(steel, V(i + e * 0.06f, 0.42f, 0.05f), V(i + e * 0.06f, 0.05f, -0.2f), 0.014f, 8);
                }
            // The sign over them.
            foreach (int e in new[] { -1, 1 }) { p.Tube(blue, V(e * 1.55f, 0, -0.3f), V(e * 1.55f, 2.75f, -0.3f), 0.045f, 10); p.Ball(blue, e * 1.55f, 2.75f, -0.3f, 0.07f); }
            k.Build(g, "Bike stand");
            Sign(V(PierX + 3.9f, 2.4f, -659.62f), 0, "PIER BIKES", "#2EC4B6", 2.9f, 0.6f, g);
            Sign(V(PierX + 3.9f, 2.4f, -659.78f), 180, "PIER BIKES", "#2EC4B6", 2.9f, 0.6f, g);
        }

        public const float BikeWheel = 0.34f, BikeBase = 0.56f, BikeSaddle = 0.93f;
        public static readonly Vector3 BikeCrank = new Vector3(0, 0.31f, 0.04f), BikeHead = new Vector3(0, 0.86f, 0.36f);

        /// One wheel, round its own middle: tire, rim, hub and spokes.
        static void CruiserWheel(Pen p, Vector3 c)
        {
            var tire = Pt("#EFE6D2", 0.3f); var tread = Pt("#1B1C1F", 0.25f); var rim = Pt("#C9CDD2", 0.8f);
            const int n = 28;
            Vector3 On(float a, float r) => c + V(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                p.K.Tube(tread, p.P(On(a, 0.316f).x, On(a, 0.316f).y, On(a, 0.316f).z), p.P(On(b, 0.316f).x, On(b, 0.316f).y, On(b, 0.316f).z), 0.024f, 6, false);
                p.K.Tube(tire, p.P(On(a, 0.3f).x, On(a, 0.3f).y, On(a, 0.3f).z), p.P(On(b, 0.3f).x, On(b, 0.3f).y, On(b, 0.3f).z), 0.0265f, 6, false);
                p.K.Tube(rim, p.P(On(a, 0.274f).x, On(a, 0.274f).y, On(a, 0.274f).z), p.P(On(b, 0.274f).x, On(b, 0.274f).y, On(b, 0.274f).z), 0.012f, 5, false);
                if (i % 2 == 0) { var h = On(a + 0.5f, 0.02f) + V(i % 4 == 0 ? 0.028f : -0.028f, 0, 0); var o = On(a, 0.27f); p.Tube(rim, h, o, 0.0016f, 3); }
            }
            p.Tube(rim, c - V(0.045f, 0, 0), c + V(0.045f, 0, 0), 0.02f, 10);
        }

        /// A beach cruiser's frame: swept double top tube, chain guard, fenders, rack and a sprung saddle.
        static void CruiserFrame(Pen p, string paint)
        {
            var c = Pt(paint, 0.7f); var cream = Pt("#F4EDDC", 0.5f); var chrome = Pt("#C9CDD2", 0.8f); var tan = Pt("#8A5A34", 0.35f);
            Vector3 rear = V(0, BikeWheel, -BikeBase), post = V(0, 0.72f, -0.19f), crank = BikeCrank, head = BikeHead, low = V(0, 0.72f, 0.41f);
            void Bow(Vector3 a, Vector3 b, float sag, float r) { Vector3 was = a; for (int i = 1; i <= 8; i++) { float t = i / 8f; var q = Vector3.Lerp(a, b, t) - V(0, Mathf.Sin(t * Mathf.PI) * sag, 0); p.Tube(c, was, q, r, 10); was = q; } }
            p.Tube(c, crank, post, 0.019f, 10); p.Tube(c, low, head, 0.026f, 12);
            Bow(post, head - V(0, 0.03f, 0), 0.05f, 0.017f); Bow(V(0, 0.6f, -0.13f), low, 0.07f, 0.014f); Bow(crank, low, 0.03f, 0.021f);
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(c, crank + V(e * 0.03f, 0, 0), rear + V(e * 0.055f, 0, 0), 0.011f, 8); p.Tube(c, post + V(e * 0.015f, -0.03f, 0), rear + V(e * 0.055f, 0, 0), 0.01f, 8);
                p.Tube(chrome, rear + V(e * 0.06f, 0, 0), rear + V(e * 0.08f, 0.42f, -0.12f), 0.005f, 6);
                p.Tube(chrome, V(e * 0.08f, 0.76f, -0.32f), V(e * 0.08f, 0.76f, -0.86f), 0.006f, 6);
            }
            for (int i = 0; i < 5; i++) p.Tube(chrome, V(-0.08f, 0.76f, -0.36f - i * 0.12f), V(0.08f, 0.76f, -0.36f - i * 0.12f), 0.005f, 6);
            Fender(p, rear, cream, 25, 200);
            // Chain guard and the chain below it.
            for (int i = 0; i < 6; i++) p.Tube(cream, V(0.05f, Mathf.Lerp(0.40f, 0.385f, i / 6f), Mathf.Lerp(0.12f, -0.5f, i / 6f)), V(0.05f, Mathf.Lerp(0.40f, 0.385f, (i + 1) / 6f), Mathf.Lerp(0.12f, -0.5f, (i + 1) / 6f)), 0.022f, 8);
            p.Tube(chrome, V(0.04f, 0.225f, 0.04f), V(0.04f, 0.30f, -BikeBase), 0.005f, 5);
            // Seat post, springs and a wide leather saddle.
            p.Tube(chrome, post, V(0, 0.86f, -0.23f), 0.013f, 8);
            foreach (int e in new[] { -1, 1 }) p.Tube(chrome, V(e * 0.06f, 0.82f, -0.3f), V(e * 0.06f, 0.89f, -0.31f), 0.018f, 8);
            p.Box(tan, 0, 0.905f, -0.28f, 0.2f, 0.05f, 0.16f); p.Box(tan, 0, 0.905f, -0.17f, 0.13f, 0.045f, 0.1f); p.Box(tan, 0, 0.903f, -0.09f, 0.055f, 0.04f, 0.1f);
        }

        static void Fender(Pen p, Vector3 hub, Material m, float from, float to)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1) / (float)n) * Mathf.Deg2Rad;
                foreach (var x in new[] { -0.018f, 0.018f }) p.Tube(m, hub + V(x, Mathf.Sin(a) * 0.37f, Mathf.Cos(a) * 0.37f), hub + V(x, Mathf.Sin(b) * 0.37f, Mathf.Cos(b) * 0.37f), 0.018f, 6);
            }
        }

        /// Fork, high swept-back bars, bell, headlight and basket: everything that turns with the front
        /// wheel. Built round the head of the frame.
        static void CruiserFork(Pen p, string paint)
        {
            var c = Pt(paint, 0.7f); var cream = Pt("#F4EDDC", 0.5f); var chrome = Pt("#C9CDD2", 0.8f); var tan = Pt("#8A5A34", 0.35f); var wicker = Pt("#B98A55", 0.2f);
            var hub = V(0, BikeWheel, BikeBase) - BikeHead;
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(c, V(e * 0.045f, -0.12f, 0.05f), hub + V(e * 0.055f, 0, 0), 0.012f, 8);
                p.Tube(chrome, V(0, 0.12f, -0.03f), V(e * 0.16f, 0.24f, 0.01f), 0.011f, 8); p.Tube(chrome, V(e * 0.16f, 0.24f, 0.01f), V(e * 0.28f, 0.26f, -0.13f), 0.011f, 8);
                p.Tube(tan, V(e * 0.28f, 0.26f, -0.13f), V(e * 0.3f, 0.245f, -0.29f), 0.017f, 10);
            }
            p.Tube(c, V(-0.05f, -0.12f, 0.05f), V(0.05f, -0.12f, 0.05f), 0.018f, 8); p.Tube(chrome, V(0, 0, 0), V(0, 0.13f, -0.03f), 0.013f, 8);
            Fender(p, hub, cream, 20, 150);
            p.Ball(chrome, 0.13f, 0.235f, 0.005f, 0.03f);
            p.Tube(chrome, V(0, 0.0f, 0.03f), V(0, 0.0f, 0.1f), 0.045f, 12); p.Tube(Shapes.Glow(Shapes.Hex("#FFF1C4")), V(0, 0, 0.1f), V(0, 0, 0.104f), 0.038f, 12);
            // The basket.
            for (int r = 0; r < 6; r++)
            {
                float y = 0.06f + r * 0.035f, w = 0.13f + r * 0.006f, z0 = 0.13f - r * 0.002f, z1 = 0.35f + r * 0.006f;
                Vector3 a = V(-w, y, z0), b = V(w, y, z0), d = V(w, y, z1), e = V(-w, y, z1);
                foreach (var (u, v) in new[] { (a, b), (b, d), (d, e), (e, a) }) p.Tube(r == 5 ? tan : wicker, u, v, r == 5 ? 0.012f : 0.008f, 5);
            }
            for (int i = 0; i <= 6; i++) { float x = -0.13f + i * 0.0433f; foreach (var z in new[] { 0.13f, 0.35f }) p.Tube(wicker, V(x, 0.06f, z), V(x * 1.2f, 0.235f, z + (z > 0.2f ? 0.03f : -0.01f)), 0.006f, 4); }
            p.Box(wicker, 0, 0.055f, 0.24f, 0.26f, 0.012f, 0.22f, true);
        }

        static void CruiserCrank(Pen p)
        {
            var chrome = Pt("#C9CDD2", 0.8f); var dark = Pt("#1B1C1F", 0.3f);
            const int n = 18;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; p.Tube(chrome, V(0.04f, Mathf.Sin(a) * 0.085f, Mathf.Cos(a) * 0.085f), V(0.04f, Mathf.Sin(b) * 0.085f, Mathf.Cos(b) * 0.085f), 0.008f, 5); if (i % 6 == 0) p.Tube(chrome, V(0.04f, 0, 0), V(0.04f, Mathf.Sin(a) * 0.085f, Mathf.Cos(a) * 0.085f), 0.008f, 5); }
            p.Tube(chrome, V(-0.075f, 0, 0), V(0.075f, 0, 0), 0.014f, 8);
            foreach (int e in new[] { -1, 1 }) p.Tube(chrome, V(e * 0.075f, 0, 0), V(e * 0.085f, e * -BeachBike.Arm, 0), 0.011f, 8);
            _ = dark;
        }

        static void CruiserPedal(Pen p) => p.Box(Pt("#1B1C1F", 0.3f), 0, 0, 0, 0.1f, 0.022f, 0.09f, true);

        static Transform Piece(Transform parent, string name, Vector3 at, System.Action<Pen> draw)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at;
            var k = new Kit { Chart = true };
            draw(new Pen(k, 0, 0));
            k.Build(t, "Mesh");
            return t;
        }

        /// The moving parts of a cruiser under one root that stands on the ground between the wheels.
        public static void BuildCruiser(Transform root, string paint, out Transform fork, out Transform front, out Transform back, out Transform crank, out Transform left, out Transform right)
        {
            Piece(root, "Frame", Vector3.zero, p => CruiserFrame(p, paint));
            back = Piece(root, "Back wheel", V(0, BikeWheel, -BikeBase), p => CruiserWheel(p, Vector3.zero));
            fork = Piece(root, "Fork", BikeHead, p => CruiserFork(p, paint));
            front = Piece(fork, "Front wheel", V(0, BikeWheel, BikeBase) - BikeHead, p => CruiserWheel(p, Vector3.zero));
            crank = Piece(root, "Crank", BikeCrank, CruiserCrank);
            left = Piece(root, "Left pedal", BikeCrank, CruiserPedal);
            right = Piece(root, "Right pedal", BikeCrank, CruiserPedal);
        }

        /// A cruiser that just stands there (the rental rack), drawn into someone else's mesh.
        static void ParkedCruiser(Kit k, Vector3 at, float yaw, string paint)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y);
            CruiserFrame(p, paint);
            CruiserWheel(p, V(0, BikeWheel, -BikeBase)); CruiserWheel(p, V(0, BikeWheel, BikeBase));
            Pen Moved(Vector3 v) { var o = p.P(v.x, v.y, v.z); return new Pen(k, o.x, o.z, yaw, o.y); }
            CruiserFork(Moved(BikeHead), paint); CruiserCrank(Moved(BikeCrank));
            foreach (int e in new[] { -1, 1 }) CruiserPedal(Moved(BikeCrank + V(e * 0.14f, e * -BeachBike.Arm, 0)));
        }
    }

    /// A bike you hop on and ride with the walk stick. It leans into turns, the wheels, pedals and bars
    /// move with it, and the rider's feet stay on the pedals and hands on the grips. It goes wherever you
    /// can walk on the flat, and stays where you leave it.
    [DefaultExecutionOrder(70)]
    public class BeachBike : MonoBehaviour
    {
        public const float Arm = 0.165f, Cruise = 6.4f, Sprint = 9f;
        public Vector3 Home;
        public float HomeYaw;
        public Thing Spot;
        public Sim Rider { get; private set; }
        public float Speed { get; private set; }
        public Vector2 Off;            // test report: how far each wrist is from its grip
        public bool Held;              // test pictures: frozen mid-turn

        Transform frame, fork, front, back, crank, left, right;
        float yaw, turn, lean, steer, spin, pedal;
        Transform torso, neck, uaL, uaR, laL, laR, fistL, fistR, ulL, ulR, llL, llR, footL, footR;

        public static BeachBike Spawn(Transform parent, Vector3 at, float yaw, string paint)
        {
            var go = new GameObject("Pier bike");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var b = go.AddComponent<BeachBike>();
            b.Home = at; b.HomeYaw = b.yaw = yaw;
            b.frame = new GameObject("Bike").transform; b.frame.SetParent(go.transform, false);
            Town.BuildCruiser(b.frame, paint, out b.fork, out b.front, out b.back, out b.crank, out b.left, out b.right);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.6f, 0); box.size = new Vector3(0.7f, 1.2f, 1.9f);
            b.Pose();
            return b;
        }

        public void Mount(Sim who)
        {
            if (Rider != null || who == null) return;
            who.ResetAll();
            Rider = who;
            yaw = transform.eulerAngles.y; Speed = turn = 0;
            who.Place(new Vector3(transform.position.x, 0, transform.position.z), yaw);
            who.Bike = this;
            GetComponent<Collider>().enabled = false;
            Find();
            Sit();
        }

        void Sit() { Rider.Look.Play("sitdown"); Rider.Look.Freeze("sitdown"); }

        /// Steps off to the left; the bike stays right here on its stand.
        public void Dismount()
        {
            var who = Rider;
            if (who == null) return;
            Rider = null; who.Bike = null;
            Speed = turn = 0;
            GetComponent<Collider>().enabled = true;
            var body = who.Look.Body;
            body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity;
            who.Look.Play("idle");
            var here = transform.position; here.y = 0;
            var off = here;
            foreach (var side in new[] { -transform.right * 0.7f, transform.right * 0.7f, -transform.forward * 1.2f })
                if (Ok(who, here, here + side)) { off = here + side; break; }
            who.Place(off, yaw);
        }

        public void GoHome()
        {
            transform.SetPositionAndRotation(Home, Quaternion.Euler(0, HomeYaw, 0));
            yaw = HomeYaw; steer = lean = 0;
        }

        /// Flat ground you could walk on: no sea, no dunes or hills, no indoors.
        static bool Ok(Sim who, Vector3 from, Vector3 to)
        {
            if (Town.I == null || !who.InTown(to) || !Town.I.StepOk(from, to)) return false;
            if (Town.SeaFloor(to.x, to.z) < -0.12f || Town.RoomAt(to, out _, out _)) return false;
            return !Dunes.OnSand(to) && !Mtn.In(to.x, to.z) && !Manor.In(to) && !Abroad.Hilly(to) && ParkingGarage.At(to) == null;
        }

        /// One step of riding. drive points where the stick does, 0..1 long.
        public void Ride(Vector3 drive, bool sprint, float dt)
        {
            if (Rider == null || dt <= 0) return;
            float push = Mathf.Clamp01(drive.magnitude);
            float want = yaw, off = 0;
            if (push > 0.08f) { want = Quaternion.LookRotation(drive).eulerAngles.y; off = Mathf.DeltaAngle(yaw, want); } else push = 0;
            // The faster you go the wider you turn; at a crawl you can swing it round.
            float most = Mathf.Lerp(190, 85, Speed / 8);
            turn = Mathf.MoveTowards(turn, Mathf.Clamp(off * 4, -most, most), 520 * dt);
            float top = push * (sprint ? Sprint : Cruise) * Mathf.Lerp(0.3f, 1, Mathf.InverseLerp(120, 25, Mathf.Abs(off)));
            Speed = Mathf.MoveTowards(Speed, top, (top > Speed ? 3.4f : push > 0 ? 5 : 3.6f) * dt);
            yaw = Mathf.Repeat(yaw + turn * Mathf.Clamp01(0.4f + Speed * 0.4f) * dt, 360);
            var t = Rider.transform;
            var p = t.position;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float moved = Speed * dt;
            if (moved > 1e-5f)
            {
                var step = fwd * moved;
                if (Ok(Rider, p, p + step + fwd * 0.7f)) p += step;
                else
                {
                    // Along a rail or a wall: roll along it and turn to follow. Head on: stop.
                    var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
                    Vector3 Feel(Vector3 s) => s.sqrMagnitude < 1e-9f ? Vector3.zero : Ok(Rider, p, p + s + s.normalized * 0.7f) ? s : Vector3.zero;
                    bool xMain = Mathf.Abs(step.x) > Mathf.Abs(step.z);
                    var go = Feel(xMain ? sx : sz);
                    // Steering into the rail but also along it: keep rolling along.
                    if (go == Vector3.zero && Mathf.Min(Mathf.Abs(step.x), Mathf.Abs(step.z)) > moved * 0.2f) go = Feel(xMain ? sz : sx);
                    if (go == Vector3.zero) { Speed = Mathf.MoveTowards(Speed, 0, 30 * dt); moved = 0; }
                    else
                    {
                        p += go; moved = go.magnitude;
                        yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(go).eulerAngles.y, 200 * dt);
                        Speed = Mathf.Max(Mathf.MoveTowards(Speed, 0, 3 * dt), Mathf.Min(Speed, 1.2f));
                    }
                }
            }
            t.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            // Leaning, steering and pedaling.
            lean = Mathf.Lerp(lean, Mathf.Clamp(Mathf.Atan(Speed * turn * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -24, 24), 1 - Mathf.Exp(-dt * 7));
            steer = Mathf.Lerp(steer, Mathf.Clamp(turn * Mathf.Lerp(0.3f, 0.09f, Speed / 6), -38, 38), 1 - Mathf.Exp(-dt * 9));
            spin = Mathf.Repeat(spin + moved / Town.BikeWheel * Mathf.Rad2Deg, 360);
            if (push > 0) pedal = Mathf.Repeat(pedal + Mathf.Min(moved / 5.2f * 360, 640 * dt), 360);      // coasting: feet still
            if (Rider.Look.Current != "sitdown") Sit();
        }

        void Find()
        {
            torso = neck = uaL = uaR = laL = laR = fistL = fistR = ulL = ulR = llL = llR = footL = footR = null;
            foreach (var b in Rider.Look.GetComponentsInChildren<Transform>())
                switch (b.name)
                {
                    case "Torso": torso = b; break; case "Neck": neck = b; break;
                    case "UpperArm.L": uaL = b; break; case "UpperArm.R": uaR = b; break;
                    case "LowerArm.L": laL = b; break; case "LowerArm.R": laR = b; break;
                    case "Fist.L": fistL = b; break; case "Fist.R": fistR = b; break;
                    case "UpperLeg.L": ulL = b; break; case "UpperLeg.R": ulR = b; break;
                    case "LowerLeg.L": llL = b; break; case "LowerLeg.R": llR = b; break;
                    case "Foot.L": footL = b; break; case "Foot.R": footR = b; break;
                }
        }

        void Pose()
        {
            frame.localRotation = Quaternion.Euler(0, 0, Rider != null ? -lean : 7);      // parked: over on its stand
            if (Rider == null) { steer = Mathf.Lerp(steer, 14, 0.1f); }
            fork.localRotation = Quaternion.Euler(0, steer, 0);
            front.localRotation = back.localRotation = Quaternion.Euler(spin, 0, 0);
            crank.localRotation = Quaternion.Euler(pedal, 0, 0);
            var arm = Quaternion.Euler(pedal, 0, 0) * new Vector3(0, Arm, 0);
            left.localPosition = Town.BikeCrank + new Vector3(-0.14f, arm.y, arm.z);
            right.localPosition = Town.BikeCrank + new Vector3(0.14f, -arm.y, -arm.z);
        }

        void LateUpdate()
        {
            if (Rider == null) { Pose(); return; }
            var r = Rider.transform;
            transform.SetPositionAndRotation(new Vector3(r.position.x, 0.02f, r.position.z), r.rotation);
            Pose();
            // The rider: hips on the saddle, leaning with the bike.
            var body = Rider.Look.Body;
            if (body == null) return;
            if (torso == null || ulL == null) Find();
            var tilt = frame.localRotation;
            body.localRotation = tilt;
            body.localPosition = tilt * new Vector3(0, Town.BikeSaddle - 0.03f, -0.2f) + Vector3.up * 0.02f;
            var right0 = frame.right;
            if (torso != null) torso.rotation = Quaternion.AngleAxis(29, right0) * torso.rotation;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(-24, right0) * neck.rotation;
            Leg(ulL, llL, footL, left); Leg(ulR, llR, footR, right);
            Hand(uaL, laL, fistL, -1); Hand(uaR, laR, fistR, 1);
        }

        /// The ankle rides above and a little behind the pedal, the sole stays level on it.
        void Leg(Transform thigh, Transform shin, Transform foot, Transform on)
        {
            if (thigh == null || shin == null || foot == null) return;
            var level = foot.rotation;
            var end = shin.InverseTransformPoint(foot.position);
            var ankle = on.position + frame.up * 0.08f - frame.forward * 0.09f;
            Bend(thigh, shin, foot, ankle, thigh.position + frame.forward * 1.2f + frame.up * 0.3f);
            foot.position = shin.TransformPoint(end);
            foot.rotation = level;
        }

        void Hand(Transform ua, Transform la, Transform fist, int side)
        {
            if (ua == null || fist == null) return;
            // The wrist stops a palm short of the grip; elbows hang down and a little out.
            var grip = fork.TransformPoint(new Vector3(side * 0.292f, 0.27f, -0.23f)) + frame.up * 0.02f;
            var wrist = Vector3.MoveTowards(grip, ua.position, 0.08f) - frame.up * 0.07f + frame.forward * 0.02f;
            Bend(ua, la, fist, wrist, ua.position + frame.right * side * 0.35f - frame.up * 0.6f - frame.forward * 0.2f);
            float miss = (fist.position - wrist).magnitude; if (side < 0) Off.x = miss; else Off.y = miss;
        }

        /// Two bones to an exact spot, the middle joint pointing at the pole.
        static void Bend(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
        {
            if (a == null || b == null || c == null) return;
            Vector3 at = a.position, dir = to - at;
            var tip = b.InverseTransformPoint(c.position);      // the foot isn't the shin's child
            float ab = (b.position - at).magnitude, bc = (c.position - b.position).magnitude;
            if (ab < 1e-4f || bc < 1e-4f || dir.sqrMagnitude < 1e-6f) return;
            float far = Mathf.Clamp(dir.magnitude, Mathf.Abs(ab - bc) + 0.002f, ab + bc - 0.002f);
            dir.Normalize();
            var side = Vector3.ProjectOnPlane(pole - at, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + far * far - bc * bc) / (2 * ab * far), -1, 1);
            var joint = at + dir * (cos * ab) + side * (Mathf.Sqrt(1 - cos * cos) * ab);
            a.rotation = Quaternion.FromToRotation(b.position - at, joint - at) * a.rotation;
            b.rotation = Quaternion.FromToRotation(b.TransformPoint(tip) - b.position, at + dir * far - b.position) * b.rotation;
        }
    }
}
