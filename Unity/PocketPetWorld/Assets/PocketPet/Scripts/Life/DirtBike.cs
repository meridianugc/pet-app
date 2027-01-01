using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Every motorcycle, from the motocross bike you call from your phone to the ones Iron Horse sells. It drives
    /// as a Car (narrow and light), and this is everything you see: it leans into turns, lifts the front wheel,
    /// turns its bars, spins its wheels, and carries its rider with hands on the grips, boots on the pegs and a
    /// helmet on. On a sport bike the rider hangs off the inside and drags a knee.
    [DefaultExecutionOrder(70)]
    public class DirtBike : MonoBehaviour
    {
        public static readonly Car.Model Spec = new Car.Model
        {
            Brand = "Cobalt", Name = "MX 450", Kit = "moto", Engine = "moto", Bike = true, OffRoad = true, Width = 0.72f, Slides = true, Balance = 50,
            TopSpeed = 30, Accel = 12.5f, Grip = 1.15f, Drift = 1.1f, Drag = 0.95f, Paint = "#1F6BFF",
            Build = c => c.gameObject.AddComponent<DirtBike>().Make(c),
        };

        static readonly Motorcycles.Shape Mx = new Motorcycles.Shape
        {
            Head = Town.MotoHead, FrontHub = Town.MotoFrontHub, BackHub = Town.MotoBackHub, FrontR = Town.MotoFront, BackR = Town.MotoBack, Rake = Town.MotoRake,
            Seat = Town.MotoSeat, Peg = Town.MotoPeg, MaxLean = 46, Back = 22, Tuck = 16, Length = 2.1f, Width = 0.72f,
        };

        /// Where Mochi sits, behind you or in the sidecar.
        public Transform Perch { get; private set; }
        /// Which bike this is, with its parts (null: the dirt bike).
        public OwnedMoto Fit { get; private set; }
        public float LeanNow => lean;
        public bool KneeDown { get; private set; }
        /// Down on its side after a crash, until somebody picks it up.
        public int Fallen;

        Car car;
        Motorcycles.Shape shape = Mx;
        Transform fork, front, back, helmet, chair, chairWheel;
        Vector3 grip;                       // the right-hand grip, seen from the fork
        Quaternion rake = Quaternion.identity, unrake = Quaternion.identity;
        Avatar rider;
        readonly RiderRig bones = new RiderRig();
        Vector3 posWas;
        float yawWas, lean, steer, spin, wheelie, crouch, nose, hang, lift, drop, sparkAt;
        Quaternion wrote;
        /// Whoever sits on the perch moves with the bike, after it has leaned.
        public Dog Passenger;
        public Vector2 Off;            // test report: how far each wrist is from its grip

        void Make(Car c)
        {
            car = c;
            Town.BuildDirtBike(c.Body, c.Spec.Paint, out fork, out front, out back);
            grip = Town.MotoGrip; rake = Quaternion.Euler(-Town.MotoRake, 0, 0);
            Finish(new Vector3(0, 0.965f, -0.52f));
        }

        void Finish(Vector3 perch)
        {
            Perch = new GameObject("Perch").transform; Perch.SetParent(car.Body, false); Perch.localPosition = perch;
            car.Length = shape.Length; car.Width = chair != null ? 1.5f : shape.Width;
            posWas = transform.position; yawWas = transform.eulerAngles.y;
        }

        // ---------- The modeled bikes ----------

        /// Puts the model together: the parts that turn go on the fork, wheels and discs on their hubs, and only
        /// what's fitted shows.
        public void Make(Car c, OwnedMoto o)
        {
            car = c; Fit = o; shape = Motorcycles.All[o.model].Shape;
            var prefab = Catalog.Find("bl-moto-" + Motorcycles.All[o.model].Id);
            if (prefab == null) { Debug.LogError("[PocketPet] No model for " + Motorcycles.All[o.model].Full); Fit = null; shape = Mx; Make(c); return; }
            var m = Instantiate(prefab, c.Body); m.name = "Bike";
            BlenderCar.Dress(m, Shapes.Hex(c.Spec.Paint));
            Transform Find(string n) => BlenderCar.Part(m.transform, n);
            Square(m, c.Body, shape);

            Transform Hub(string n, Transform parent, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(c.Body, false); t.localPosition = at; if (parent != null) t.SetParent(parent, true); return t; }
            fork = Hub("Steering", null, shape.Head); front = Hub("Front hub", fork, shape.FrontHub); back = Hub("Back hub", null, shape.BackHub);
            int Has(Motorcycles.Slot s) => Motorcycles.Has(o, s);
            bool turnsBody = o.model == 1 || o.model == 2;       // the windshield and the front fender ride on the fork
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                var t = r.transform; string n = t.name; bool on = true; Transform to = null;
                int last = n.Length > 0 && char.IsDigit(n[n.Length - 1]) ? n[n.Length - 1] - '0' : -1;
                if (n == "Fork") to = fork;
                else if (n == "HeadLamps") to = shape.LampsTurn ? fork : null;
                else if (n == "Wheel_F") to = front;
                else if (n == "Wheel_R") to = back;
                else if (n.StartsWith("WF_")) { to = front; on = last == Has(Motorcycles.Slot.Wheels); }
                else if (n.StartsWith("WR_")) { to = back; on = last == Has(Motorcycles.Slot.Wheels); }
                else if (n.StartsWith("DF_")) { to = front; on = last == Has(Motorcycles.Slot.Brakes); }
                else if (n.StartsWith("DR_")) { to = back; on = last == Has(Motorcycles.Slot.Brakes); }
                else if (n.StartsWith("Opt_brakes_")) { bool rear = n.EndsWith("b"); if (!rear) to = fork; on = n[11] - '0' == Has(Motorcycles.Slot.Brakes); }
                else if (n.StartsWith("Opt_bars_")) { to = fork; on = last == Has(Motorcycles.Slot.Bars); }
                else if (n.StartsWith("Opt_body_")) { if (turnsBody && last == 2) to = fork; on = last == Has(Motorcycles.Slot.Body); }
                else if (n.StartsWith("Opt_exhaust_")) on = last == Has(Motorcycles.Slot.Exhaust);
                else if (n.StartsWith("Opt_seat_")) on = last == Has(Motorcycles.Slot.Seat);
                else if (n.StartsWith("Opt_intake_")) on = last == Has(Motorcycles.Slot.Intake);
                else if (n.StartsWith("Opt_turbo_")) on = Has(Motorcycles.Slot.Turbo) > 0;
                else if (n.StartsWith("Opt_nitro_")) on = Has(Motorcycles.Slot.Nitro) > 0;
                else if (n == "Shocks") { if (o.model == 2) to = fork; Springs(r, Has(Motorcycles.Slot.Shocks)); }
                if (!on) { Destroy(t.gameObject); continue; }
                if (to != null) t.SetParent(to, true);
            }
            rake = Quaternion.Euler(-shape.Rake, 0, 0); unrake = Quaternion.Inverse(rake);
            grip = shape.Grips[Mathf.Clamp(Has(Motorcycles.Slot.Bars), 0, shape.Grips.Length - 1)] - shape.Head;
            drop = new[] { 0, 0.004f, 0.018f, 0.04f }[Has(Motorcycles.Slot.Shocks)];
            var perch = shape.Perch[Mathf.Clamp(Has(Motorcycles.Slot.Seat), 0, shape.Perch.Length - 1)];
            if (Has(Motorcycles.Slot.Sidecar) > 0 && AddChair(c)) perch = shape.Side + new Vector3(0, 0.47f, -0.12f);
            float tail = shape.BackHub.z - 0.1f; bool under = o.model == 0 && Has(Motorcycles.Slot.Exhaust) == 2;
            c.TipL = under ? new Vector3(-0.06f, 0.9f, -0.8f) : new Vector3(0.2f, o.model == 3 ? 0.84f : 0.36f, tail); c.TipR = under ? new Vector3(0.06f, 0.9f, -0.8f) : c.TipL.Value;
            if (!string.IsNullOrEmpty(o.glow)) Glow(o.glow);
            Finish(perch);
        }

        /// Facing +Z and at its real size, hubs where the shape says, however it was imported.
        static void Square(GameObject m, Transform on, Motorcycles.Shape shape)
        {
            Transform wf = BlenderCar.Part(m.transform, "Wheel_F"), wr = BlenderCar.Part(m.transform, "Wheel_R");
            Vector3 Mid(Transform t) => on.InverseTransformPoint(t.TryGetComponent<Renderer>(out var r) ? r.bounds.center : t.position);
            var axis = Mid(wf) - Mid(wr); axis.y = 0;
            m.transform.localRotation = Quaternion.FromToRotation(axis.normalized, Vector3.forward) * m.transform.localRotation;
            float size = (shape.FrontHub - shape.BackHub).magnitude / Mathf.Max(0.001f, (Mid(wf) - Mid(wr)).magnitude);
            if (Mathf.Abs(size - 1) > 0.01f) m.transform.localScale *= size;
            m.transform.localPosition += shape.BackHub - Mid(wr);
        }

        /// One part on its own, off the bike: for the parts wall and the pictures in the shop. Null if that choice is
        /// an empty spot. It hangs around its own middle, still facing the way it does on the bike.
        public static GameObject Loose(Transform parent, int model, Motorcycles.Slot slot, int option, string paint = null)
        {
            var bike = Motorcycles.All[model]; bool chair = slot == Motorcycles.Slot.Sidecar;
            if (chair && option == 0) return null;
            var prefab = Catalog.Find(chair ? "bl-moto-sidecar" : "bl-moto-" + bike.Id); if (prefab == null) return null;
            var root = new GameObject("Part " + slot + option); root.transform.SetParent(parent, false);
            var m = Instantiate(prefab, root.transform);
            BlenderCar.Dress(m, Shapes.Hex(string.IsNullOrEmpty(paint) ? bike.Paint : paint));
            if (!chair) Square(m, root.transform, bike.Shape);
            bool Mine(string n)
            {
                switch (slot)
                {
                    case Motorcycles.Slot.Exhaust: return n == "Opt_exhaust_" + option;
                    case Motorcycles.Slot.Bars: return n == "Opt_bars_" + option;
                    case Motorcycles.Slot.Wheels: return n == "Wheel_F" || n == "WF_" + option;
                    case Motorcycles.Slot.Brakes: return n == "DF_" + option || n == "Opt_brakes_" + option;
                    case Motorcycles.Slot.Intake: return n == "Opt_intake_" + option;
                    case Motorcycles.Slot.Body: return n == "Opt_body_" + option;
                    case Motorcycles.Slot.Seat: return n == "Opt_seat_" + option;
                    case Motorcycles.Slot.Turbo: return option > 0 && n == "Opt_turbo_1";
                    case Motorcycles.Slot.Nitro: return option > 0 && n == "Opt_nitro_1";
                    case Motorcycles.Slot.Shocks: return n == "Shocks";
                    default: return true;
                }
            }
            Bounds box = default; bool any = false;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                if (!Mine(r.name)) { r.enabled = false; Destroy(r.gameObject); continue; }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (slot == Motorcycles.Slot.Shocks) Springs(r, option);
                if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; }
            }
            if (!any) { Destroy(root); return null; }
            m.transform.position += root.transform.position - box.center;
            return root;
        }

        bool AddChair(Car c)
        {
            var prefab = Catalog.Find("bl-moto-sidecar"); if (prefab == null) return false;
            chair = new GameObject("Sidecar").transform; chair.SetParent(c.Body, false);
            var m = Instantiate(prefab, chair); m.name = "Tub";
            BlenderCar.Dress(m, Shapes.Hex(c.Spec.Paint));
            // It carries its own lamps: named apart so the bike's are found first.
            Transform lamp = BlenderCar.Part(m.transform, "HeadLamps"), tail = BlenderCar.Part(m.transform, "BrakeLights"), wheel = BlenderCar.Part(m.transform, "Wheel_S");
            if (lamp != null) lamp.name = "Chair lamp"; if (tail != null) { tail.name = "Chair tail"; }
            var b = Catalog.LocalBounds(chair, m.transform);
            if (b.size.z > 0.01f && (b.size.z < 1.5f || b.size.z > 2.3f)) m.transform.localScale *= 1.86f / b.size.z;
            // The wheel goes on the outside, away from the bike.
            if (wheel != null && chair.InverseTransformPoint(wheel.position).x < 0) m.transform.localRotation = Quaternion.Euler(0, 180, 0) * m.transform.localRotation;
            if (wheel != null)
            {
                chairWheel = new GameObject("Chair hub").transform; chairWheel.SetParent(chair, false); chairWheel.position = wheel.position; wheel.SetParent(chairWheel, true);
            }
            chair.localPosition = shape.Side;
            return true;
        }

        static readonly string[] SpringHex = { null, "#C4171C", "#C9A24A", "#141518" };
        static readonly Dictionary<string, Material> springs = new Dictionary<string, Material>();

        static void Springs(Renderer r, int level)
        {
            if (level <= 0) return;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith("Spring")) continue;
                string hex = SpringHex[Mathf.Min(level, 3)];
                if (!springs.TryGetValue(hex, out var m) || m == null) springs[hex] = m = new Material(Shapes.Mat(Shapes.Hex(hex), 0.75f)) { name = "Spring" + hex };
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }

        void Glow(string hex)
        {
            var glow = Shapes.Glow(Shapes.Hex(hex)); float z0 = shape.BackHub.z + shape.BackR + 0.06f, z1 = shape.FrontHub.z - shape.FrontR - 0.08f;
            foreach (int e in new[] { -1, 1 }) Shapes.RoundedBox(car.Body, new Vector3(e * 0.12f, 0.17f, (z0 + z1) / 2), new Vector3(0.014f, 0.014f, z1 - z0), glow, "Underglow", false, 0.006f);
            var l = new GameObject("Underglow light").AddComponent<Light>(); l.transform.SetParent(car.Body, false); l.transform.localPosition = new Vector3(0, 0.3f, 0);
            l.type = LightType.Point; l.range = 2.2f; l.intensity = 1.6f; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None;
        }

        // ---------- The rider ----------

        /// Someone climbs on, dressed as they are.
        public void Seat(string model, int skin, int hair, int top, int bottom, int under, int socks, int shoes)
        {
            Empty(); Fallen = 0;
            rider = Avatar.Spawn(car.Body, model, skin, hair, top, bottom, "Rider", under, socks, shoes);
            rider.AutoLook = false; rider.Fade = 1000;
            rider.Play("sitdown"); rider.Freeze("sitdown");
            bones.Find(rider);
            helmet = Fit == null || Fit.model == 3 ? Town.MotoHelmet(car.Body, car.Spec.Paint) : Town.RoadHelmet(car.Body, car.Spec.Paint, Fit.model != 0);
            Settle(0);
        }

        public void Empty()
        {
            if (rider != null) Destroy(rider.gameObject);
            if (helmet != null) Destroy(helmet.gameObject);
            rider = null; helmet = null;
        }

        void LateUpdate() => Settle(Time.deltaTime);

        void Settle(float dt)
        {
            var p = transform.position; float yaw = transform.eulerAngles.y; bool three = chair != null;
            if (dt > 0)
            {
                float turn = Mathf.DeltaAngle(yawWas, yaw) / dt, v = Vector3.Dot(p - posWas, transform.forward) / dt;
                if (Mathf.Abs(v) > 60) { v = 0; turn = 0; }                // it was put somewhere else
                bool ridden = rider != null || Mathf.Abs(v) > 0.5f;
                float force = v * turn * Mathf.Deg2Rad / 9.81f;            // sideways, in g
                float want = ridden ? Mathf.Clamp(Mathf.Atan(force) * Mathf.Rad2Deg, -shape.MaxLean, shape.MaxLean) : Fallen != 0 ? Fallen * 71 : -9;    // left alone: over on its stand
                // Three wheels don't lean. Hard round to the right, though, and the chair comes up off the road.
                if (three) want = force > 0.55f ? -Mathf.Min((force - 0.55f) * 22, 13) : Mathf.Clamp(-force * 2.5f, -2, 2);
                else if (car.Drifting) want *= 0.55f;                      // sideways, a supermoto stands up under you
                lean = Mathf.Lerp(lean, want, 1 - Mathf.Exp(-dt * (three ? 5 : 8)));
                float bars = car.Player ? car.Drifting ? Mathf.Clamp(-car.Slip * 0.7f, -34, 34) : car.Steer * Mathf.Lerp(32, 5, Mathf.Abs(v) / 16) : ridden ? Mathf.Clamp(turn * 0.15f, -25, 25) : -18;
                if (three && !ridden) bars = 0;
                steer = Mathf.Lerp(steer, bars, 1 - Mathf.Exp(-dt * 10));
                spin = Mathf.Repeat(spin + v * dt / shape.BackR * Mathf.Rad2Deg, 360);
                // Hard on the gas from low speed, the front comes up; on the brakes it dives.
                float kick = car.Player && !three && !car.Reverse && !car.Airborne ? car.Throttle * Mathf.Clamp01(Mathf.InverseLerp(0.3f, 3, v)) * Mathf.Lerp(car.Spec.Accel, 0, v / 15) * (1 - Mathf.Abs(car.Steer)) - car.Brake * Mathf.Clamp01(v / 8) * 2.5f : 0;
                wheelie = Mathf.Lerp(wheelie, kick, 1 - Mathf.Exp(-dt * 5));
                crouch = Mathf.Lerp(crouch, Mathf.Clamp01(Mathf.Abs(v) / 24) * (car.Wheelie > 5 ? 0.2f : 1), 1 - Mathf.Exp(-dt * 3));
                hang = Mathf.Lerp(hang, three ? 0 : Mathf.Sign(lean) * Mathf.InverseLerp(shape.Knee ? 20 : 30, shape.Knee ? 44 : 52, Mathf.Abs(lean)), 1 - Mathf.Exp(-dt * 6));
                lift = Mathf.Lerp(lift, Mathf.InverseLerp(10, 45, car.Wheelie), 1 - Mathf.Exp(-dt * 6));
                Scrape(v);
            }
            posWas = p; yawWas = yaw;
            // The slope of the ground comes from the car; the lean and the wheelie are the bike's own.
            var body = car.Body;
            if (!body.localRotation.Equals(wrote)) nose = Mathf.DeltaAngle(0, body.localEulerAngles.x);      // set by the car since last time
            float up = PocketPet.Num.Max(wheelie, car.Wheelie, 0);
            var pivot = new Vector3(0, 0, shape.BackHub.z);             // it lifts about where the back tire touches down
            // Fat tires roll onto their shoulder: the ground stays under the edge it's leaning on.
            body.localRotation = Quaternion.Euler(nose - up, 0, -lean); wrote = body.localRotation;
            body.localPosition = Quaternion.Euler(nose, 0, 0) * pivot - Quaternion.Euler(nose - up, 0, 0) * pivot - Vector3.up * (drop - (Fallen != 0 && !three ? 0.13f * Mathf.InverseLerp(20, 70, Mathf.Abs(lean)) : 0));
            fork.localRotation = rake * Quaternion.Euler(0, steer, 0) * unrake;
            front.localRotation = Quaternion.Euler(spin * shape.BackR / shape.FrontR, 0, 0); back.localRotation = Quaternion.Euler(spin, 0, 0);
            if (chairWheel != null) chairWheel.localRotation = Quaternion.Euler(spin * 1.15f, 0, 0);
            if (rider != null) Pose();
            if (Passenger != null) Passenger.HoldOn();
        }

        /// A knee on the road, or the floorboards of a cruiser: sparks where it touches.
        void Scrape(float v)
        {
            float touch = shape.Knee ? 45 : shape.MaxLean - 5;
            KneeDown = shape.Knee && car.Player && Mathf.Abs(lean) > touch && v > 8;
            bool boards = Fit != null && !shape.Knee && Fit.model != 3 && chair == null && car.Player && Mathf.Abs(lean) > touch && v > 6;
            if ((!KneeDown && !boards) || Time.time < sparkAt) return;
            sparkAt = Time.time + Random.Range(0.05f, 0.11f);
            float side = Mathf.Sign(lean);
            var at = transform.position + transform.right * side * (shape.Knee ? 0.62f : 0.42f) + transform.forward * (shape.Knee ? -0.05f : 0.25f) + Vector3.up * 0.03f;
            Bullets.Burst(at, Vector3.up, transform.forward, Bullets.Kind.Metal, 0.6f);
        }

        void Pose()
        {
            if (rider.Current != "sitdown") rider.Freeze("sitdown");
            if (!bones.Ready) bones.Find(rider);
            var b = rider.Body; var bike = car.Body;
            if (b == null) return;
            // Your weight goes forward as the front lifts and as you get going, and off to the inside in a corner.
            float inside = shape.Knee ? 0.17f : 0.06f;
            b.localPosition = shape.Seat + new Vector3(hang * inside, -0.02f - Mathf.Abs(hang) * (shape.Knee ? 0.05f : 0), 0.03f * crouch - 0.05f * lift);
            b.localRotation = shape.Knee ? Quaternion.Euler(0, -hang * 12, -hang * 9) : Quaternion.identity;
            Vector3 Grip(int e) => fork.TransformPoint(new Vector3(e * grip.x, grip.y, grip.z));
            bones.Lean(bike, shape.Back + crouch * shape.Tuck + lift * 12, Grip(-1), Grip(1));
            foreach (int e in new[] { -1, 1 })
            {
                float open = shape.Knee && Mathf.Sign(hang) == e ? Mathf.Abs(hang) : 0;
                bones.Leg(e, bike, bike.TransformPoint(new Vector3(e * shape.Peg.x, shape.Peg.y + 0.1f, shape.Peg.z - 0.09f)), 0.35f + open * 1.5f);
                float miss = bones.Hold(e, bike, fork, Grip(e), 0.9f, 0.25f);
                if (e < 0) Off.x = miss; else Off.y = miss;
            }
            if (helmet == null || bones.Head == null) return;
            var look = Quaternion.LookRotation(bike.forward, Vector3.Slerp(bike.up, Vector3.up, 0.45f)) * Quaternion.Euler(6 + lift * 30, steer * 0.5f + hang * 14, 0);
            helmet.SetPositionAndRotation(bones.Head.position + look * new Vector3(0, 0.018f, 0.01f), look);
        }
    }
}
