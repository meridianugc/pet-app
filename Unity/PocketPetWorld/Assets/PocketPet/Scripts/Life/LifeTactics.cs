using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Everybody fights their own way. Vipers spray, shout and run once half of them are down. Night Owls and Iron
    /// Jacks work in pairs: one keeps your head down while another comes round the side. The police tell you to drop
    /// it first, then shoot from behind their car doors and call for help. SWAT comes slowly, together, behind a shield.
    public partial class Life
    {
        enum Manner { Street, Owls, Jacks, Cop, Swat, Squad }

        partial class Foe
        {
            public Manner Style;
            public bool March;                     // on the way out of an alley to the fight (LifeKarsa)
            public bool Fled;                      // running for it
            public float PinUntil = -9;            // keeping your head down for somebody
            public float RunAt = -1;               // loses their nerve then
            public bool Flanking, AtDoor;
            public Riot Shield;
        }

        float planClock, orderAt = -99, firedAt = -99, helpAt = -99, flashAt = -99, shoutAt = -99, swatSeen = -99;
        const float OrderTime = 3.4f;

        static readonly string[] WildLines = { "Come on then!", "You want some?", "Get off our block!", "I got you now!", "Light 'em up!" };
        static readonly string[] RunLines = { "Nah, I'm out!", "Forget this! Run!", "It's not worth it, man!", "Go, go, go!" };
        static readonly string[] PinLines = { "I got them pinned. Move!", "Covering you. Go!", "Keep their head down!" };
        static readonly string[] FlankLines = { "Going around!", "Moving left!", "Moving right!", "Cover me!" };
        static readonly string[] HelpLines = { "Shots fired, shots fired! Send backup!", "Officer down! I need units now!", "We need more cars down here!" };

        /// You put it away when they told you to.
        bool Complying => Save.wanted > 0 && Save.wanted <= 3 && !gunOut && !InCar && firedAt < orderAt && Time.time - orderAt < 25;
        /// They've told you to drop it and are waiting to see what you do.
        bool HoldsFire(Foe f) => f.Style == Manner.Cop && firedAt < orderAt && (Time.time - orderAt < OrderTime || Complying);

        void Shout(Foe f, string[] lines, float quiet = 2.4f)
        {
            if (f.Body == null || Time.time - shoutAt < quiet || Flat(f.Pos - YouAt).sqrMagnitude > 40 * 40) return;
            shoutAt = Time.time; NpcLine(f.Body, lines[Random.Range(0, lines.Length)], 1.8f);
        }

        /// How far off their aim is on top of everything else.
        float StyleErr(Foe f) => (f.Style == Manner.Street ? 1.5f : f.Style == Manner.Jacks ? -0.35f : f.Style == Manner.Swat ? -0.5f : f.Style == Manner.Squad ? 1.1f : 0) + (Time.time < f.PinUntil ? 1.3f : 0) + (f.Shield != null ? 1 : 0);

        /// How long until the next shot, and how long the burst.
        void StyleFire(Foe f, Arms.Gun gun)
        {
            if (Time.time < f.PinUntil) { f.NextShot = Time.time + (gun.Auto && f.Burst > 0 ? Mathf.Max(0.09f, gun.Rate) : Random.Range(0.28f, 0.6f)); if (gun.Auto && f.Burst <= 0) f.Burst = Random.Range(4, 9); }
            else if (f.Style == Manner.Street && gun.Auto && f.Burst <= 0) { f.Burst = muleOn ? Random.Range(7, 16) : Random.Range(4, 10); if (muleOn) f.NextShot = Time.time + Random.Range(0.35f, 0.9f); }
        }

        void TacticsTick(float dt)
        {
            ShieldsTick();
            if ((planClock -= dt) > 0) return;
            planClock = 0.5f; float now = Time.time;
            int street = 0, streetDown = 0, cops = 0, copsDown = 0, swat = 0;
            foreach (var f in foes)
            {
                if (f.Body == null || f.Calm) continue;
                bool lost = !f.Active && !f.GaveUp && (f.Fled || now - f.DownAt < 90);
                if (f.Team == 0 && f.Style == Manner.Street) { if (f.Active) street++; else if (lost) streetDown++; }
                if (f.Style == Manner.Cop && f.Team == 1) { if (f.Active) cops++; else if (f.Down && now - f.DownAt < 60) copsDown++; }
                if (f.Style == Manner.Swat && f.Active) swat++;
            }

            // Half of them gone: the rest lose their nerve, one after another.
            if (street > 0 && streetDown >= 2 && streetDown >= street)
                foreach (var f in foes) if (f.Active && !f.Calm && !f.Held_ && f.Team == 0 && f.Style == Manner.Street && f.RunAt < 0 && !Stays(f)) f.RunAt = now + Random.Range(0.4f, 3.5f);
            foreach (var f in foes)
            {
                if (f.RunAt > 0 && now > f.RunAt && f.Active && !f.Held_) { Flee(f); continue; }
                if (f.Active && !f.Calm && f.Style == Manner.Street && f.Team == 0 && f.Saw && Random.value < 0.05f) Shout(f, muleOn ? AweLines : WildLines, 5);
            }

            PairUp(Manner.Owls); PairUp(Manner.Jacks); PairUp(Manner.Squad); Direct();

            if (cops > 0) PoliceTalk(cops, copsDown);
            if (swat > 0) SwatThinks();
        }

        void Flee(Foe f)
        {
            f.RunAt = -1; f.Leaving = f.Fled = true; f.GaveUp = false; f.DownAt = Time.time - 1.2f; f.HasHide = f.Rush = false; f.Phase = 0;
            if (lockFoe == f) lockFoe = null;
            if (f.Held != null && Random.value < 0.6f) { DropGun(f.Held, f.Pos); f.Held = null; }
            f.Way.Clear(); f.WayAt = 0; Shout(f, muleOn ? MuleRunLines : RunLines, 1);
        }

        /// One of them shoots to keep you down, another goes round to where your cover doesn't help.
        void PairUp(Manner style)
        {
            float now = Time.time; Foe pin = null, runner = null; int up = 0; float best = float.MaxValue;
            var me = Flat(YouAt);
            foreach (var f in foes)
            {
                if (f.Style != style || !f.Active || f.Calm || f.Held_ || f.LegHurt >= 0) continue;
                up++;
                if (f.Flanking) { if (f.Rush) return; f.Flanking = false; }      // somebody's still on the way
                if (now < f.PinUntil) continue;
                if (f.Saw && f.Held != null && f.ArmHurt < 0) { float d = Flat(f.Pos - me).magnitude + (Arms.Guns[f.Gun].Auto ? 0 : 6); if (d < best) { best = d; pin = f; } }
            }
            if (up < 2 || pin == null || InCar || now < nextPair) return;
            var way = Flat(pin.Pos - me).normalized; float far = 0;
            foreach (var f in foes)
            {
                if (f == pin || f.Back || f.Posted || f.Style != style || !f.Active || f.Calm || f.Held_ || f.LegHurt >= 0 || f.Rush || !FightMap.Inside(f.Pos)) continue;
                float side = Vector3.Angle(way, Flat(f.Pos - me)); if (side >= far) { far = side; runner = f; }      // whoever is already the furthest round
            }
            if (runner == null || !RoundTheSide(runner, me, way)) { nextPair = now + 1.5f; return; }
            nextPair = now + Random.Range(6f, 10f) * (style == Manner.Jacks ? 0.8f : 1);
            pin.PinUntil = now + Random.Range(4f, 6.5f); if (pin.HasHide) { pin.Phase = 2; pin.Until = pin.PinUntil; }
            Shout(Random.value < 0.5f ? pin : runner, Random.value < 0.5f ? PinLines : FlankLines, 3);
        }

        float nextPair;

        bool RoundTheSide(Foe f, Vector3 me, Vector3 way)
        {
            float side = Vector3.SignedAngle(way, Flat(f.Pos - me), Vector3.up) >= 0 ? 1 : -1;
            for (int i = 0; i < 14; i++)
            {
                float turn = side * Mathf.Lerp(105, 60, i / 14f) * (i % 4 == 3 ? -1 : 1);
                var spot = me + Quaternion.Euler(0, turn, 0) * way * Random.Range(7f, 12f);
                if (!FightMap.Inside(spot) || FightMap.Blocked(spot, 0.3f) || !WalkableHere(new Vector3(spot.x, f.Pos.y, spot.z)) || !Clear(new Vector3(spot.x, f.Pos.y, spot.z), YouAt) || !FightMap.Way(Flat(f.Pos), spot, f.Way)) continue;
                f.HasHide = false; f.Rush = f.Flanking = true; f.Phase = 0; f.WayAt = 0; f.StuckFor = 0; f.PinUntil = -9;
                return true;
            }
            return false;
        }

        // ---------- The police ----------

        void PoliceTalk(int cops, int down)
        {
            float now = Time.time; if (Save.wanted < 2 || InCar) return;
            Foe near = null; float bd = 32;
            foreach (var f in foes) if (f.Style == Manner.Cop && f.Active && f.Saw) { float d = Flat(f.Pos - YouAt).magnitude; if (d < bd) { bd = d; near = f; } }
            if (near == null) return;
            // Told once, unless you've gone quiet for a good while.
            if (now - orderAt > 45 && now - firedAt > 2.5f)
            {
                orderAt = now; shoutAt = now;
                string say = gunOut ? "Police! Drop the weapon!" : "Police! Hands where I can see them!";
                NpcLine(near.Body, say, 2.6f); Hud.Say(gunOut ? "Put it away to give up." : "Stand still to give up.", Color.white, 2.6f);
                return;
            }
            if (down > 0 && now - helpAt > 18) { helpAt = now; copClock = Mathf.Min(copClock, 1); cruiserClock = Mathf.Min(cruiserClock, 1); Shout(near, HelpLines, 0.5f); Sfx("ui_click_002", 0.3f); }
        }

        /// Out of the car, one behind each open door.
        void CopsOut(Cruiser c)
        {
            c.Deployed = true; var car = c.Car; var t = car.transform; float w = car.Width / 2, l = car.Length;
            for (int s = -1; s <= 1; s += 2)
            {
                var door = CarDoor.Open(car, s, Shapes.Hex(PoliceModel.Paint)); c.Doors.Add(door);
                var spot = t.TransformPoint(new Vector3(s * (w + 0.5f), 0, l * 0.02f)); spot.y = YouAt.y;
                if (!Town.Walkable(spot)) continue;
                var f = SpawnFoe(1, spot, Save.wanted >= 3 ? 2 : 0, 55 + Save.wanted * 10, false); f.AtDoor = true;
                BehindDoor(f, car, s);
            }
            Sfx("car_door", 0.6f);
        }

        void BehindDoor(Foe f, Car car, int s)
        {
            var t = car.transform; float w = car.Width / 2, l = car.Length; Vector3 P(float x, float z) { var p = t.TransformPoint(new Vector3(x, 0, z)); p.y = 0; return p; }
            var back = -Flat(t.forward).normalized; float hinge = l * 0.17f;
            f.Hide = new FightMap.Face { A = P(s * w, hinge), B = P(s * (w + 1.0f), hinge), Out = back, Top = 1.02f, Car = car, Deep = 0.1f };
            f.HideAt = f.PeekAt = P(s * (w + 0.5f), hinge - 0.55f); f.HasHide = true; f.Phase = 1; f.Until = Time.time + Random.Range(0.4f, 1); f.Think = Time.time + 6;
        }

        // ---------- SWAT ----------

        void SwatThinks()
        {
            float now = Time.time; Foe lead = null, thrower = null;
            foreach (var f in foes) if (f.Style == Manner.Swat && f.Active) { if (f.Shield != null) lead = f; else if (f.ArmHurt < 0) thrower = f; if (f.Saw) swatSeen = now; }
            // Nobody else to carry it: the next one picks the shield up.
            if (thrower == null || InCar) return;
            float d = Flat(thrower.Pos - YouAt).magnitude;
            if (now - flashAt > 16 && d < 22 && d > 5 && (inCover || crouched || now - swatSeen > 3))
            {
                flashAt = now; Shout(thrower, new[] { "Flash out!" }, 0.2f);
                var at = YouAt + new Vector3(Random.Range(-1.6f, 1.6f), 0, Random.Range(-1.6f, 1.6f));
                ThrowFrom(thrower.Body, Thrown.Kind.Flash, at, thrower);
            }
        }

        /// Walking in behind the shield, close together. False: no team left, everybody for themselves.
        bool Stack(Foe f, Vector3 me, float d, bool sees, ref Vector3 move, ref float speed, ref Vector3 face, ref bool mayFire)
        {
            if (f.Style != Manner.Swat) return false;
            Foe lead = null; int row = 0;
            foreach (var o in foes) if (o.Style == Manner.Swat && o.Active) { if (o.Shield != null) { lead = o; break; } }
            if (lead == null) return false;
            f.HasHide = f.Rush = false; f.Phase = 0; face = Flat(me - f.Pos); mayFire = sees;
            if (f == lead)
            {
                if (d > 4.5f && Time.time > f.StaggerUntil) { move = face.normalized; speed = d > 22 ? 2.4f : 1.05f; if (FightMap.Inside(f.Pos) && !Clear(f.Pos, me) && RouteTo(f, me)) move = Flat(f.Way[Mathf.Min(f.WayAt, f.Way.Count - 1)] - f.Pos).normalized; }
                return true;
            }
            foreach (var o in foes) { if (o == f) break; if (o.Style == Manner.Swat && o.Active && o != lead) row++; }
            var ahead = Flat(me - lead.Pos).normalized; var right = Vector3.Cross(Vector3.up, ahead);
            var goal = Flat(lead.Pos) - ahead * (0.95f + row * 0.85f) + right * (row % 2 == 0 ? 0.32f : -0.32f); var to = goal - Flat(f.Pos);
            if (to.magnitude > 0.25f) { move = to.normalized; speed = Mathf.Min(3.4f, 1.1f + to.magnitude); }
            return true;
        }

        bool RouteTo(Foe f, Vector3 me)
        {
            if (Time.time > f.Think || f.Way.Count == 0) { f.Think = Time.time + 1.6f; f.WayAt = 0; if (!FightMap.Inside(me) || !FightMap.Way(Flat(f.Pos), Flat(me), f.Way)) { f.Way.Clear(); return false; } }
            while (f.WayAt < f.Way.Count - 1 && Flat(f.Way[f.WayAt] - f.Pos).sqrMagnitude < 0.25f) f.WayAt++;
            return f.Way.Count > 0;
        }

        /// Where shields are, every frame, and who takes one over.
        void ShieldsTick()
        {
            foreach (var f in foes) if (f.Shield != null && (f.Body == null || !f.Active)) { f.Shield.Drop(f.Body != null ? f.Pos.y : 0); f.Shield = null; }
        }

        /// A bullet and somebody's shield. True: that's where it stopped.
        bool ShieldRay(Vector3 from, Vector3 d, float far, out float at, out Foe who)
        {
            at = far; who = null;
            foreach (var f in foes) if (f.Shield != null && f.Alive && f.Shield.Ray(from, d, at, out float t)) { at = t; who = f; }
            return who != null;
        }
    }

    /// A ballistic shield on somebody's left arm: black, with a window to look through and POLICE across it.
    [DefaultExecutionOrder(58)]
    public class Riot : MonoBehaviour
    {
        const float Wide = 0.56f, High = 0.98f;
        Avatar body; public float Left = 420;
        static Mesh plate; static Material glass;

        public static Riot On(Avatar a)
        {
            var go = new GameObject("Shield"); go.transform.SetParent(a.transform, false); var r = go.AddComponent<Riot>(); r.body = a;
            var black = Shapes.Mat(Shapes.Hex("#15171A"), 0.45f); var rim = Shapes.Mat(Shapes.Hex("#26292E"), 0.3f);
            glass ??= Shapes.Mat(Shapes.Hex("#5C6B78"), 0.95f); plate ??= Plate();
            var p = new GameObject("Plate"); p.transform.SetParent(go.transform, false); p.AddComponent<MeshFilter>().sharedMesh = plate; p.AddComponent<MeshRenderer>().sharedMaterial = black;
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.27f, 0.012f), new Vector3(0.36f, 0.13f, 0.02f), rim, "Window frame", false, 0.02f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.27f, 0.018f), new Vector3(0.32f, 0.095f, 0.02f), glass, "Window", false, 0.01f);
            Shapes.Cylinder(go.transform, new Vector3(0, -0.02f, -0.06f), new Vector3(0.03f, 0.1f, 0.03f), rim, "Grip");
            Jet.Letters(go.transform, new Vector3(0, 0.07f, 0.022f), 0, "POLICE", "#E9ECEF", 0.46f, 0.13f);
            r.LateUpdate(); return r;
        }

        /// Bent slightly round whoever carries it.
        static Mesh Plate()
        {
            const int N = 10; var v = new List<Vector3>(); var tri = new List<int>();
            for (int side = 0; side < 2; side++)
                for (int i = 0; i <= N; i++)
                {
                    float x = Mathf.Lerp(-1, 1, i / (float)N), z = -x * x * 0.07f - side * 0.012f, h = High / 2 - Mathf.Pow(Mathf.Abs(x), 6) * 0.05f;
                    v.Add(new Vector3(x * Wide / 2, -h, z)); v.Add(new Vector3(x * Wide / 2, h, z));
                }
            void Quad(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
            int k = (N + 1) * 2;
            for (int i = 0; i < N; i++) { int a = i * 2; Quad(a, a + 2, a + 3, a + 1); Quad(k + a, k + a + 1, k + a + 3, k + a + 2); Quad(a + 1, a + 3, k + a + 3, k + a + 1); Quad(a, k + a, k + a + 2, a + 2); }
            Quad(0, 1, k + 1, k); Quad(N * 2, k + N * 2, k + N * 2 + 1, N * 2 + 1);
            var m = new Mesh { name = "Riot plate" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        void LateUpdate()
        {
            if (body == null) return;
            var t = body.transform; float low = body.TryGetComponent<GunPose>(out var pose) ? pose.Crouch : 0;
            transform.SetPositionAndRotation(t.position + t.forward * 0.46f - t.right * 0.08f + Vector3.up * (1.12f - low * 0.5f), t.rotation);
            var hand = KnifeHands.On(body); hand.Shield = transform;
        }

        public bool Ray(Vector3 from, Vector3 d, float far, out float at)
        {
            at = 0; var p = transform.InverseTransformPoint(from); var q = transform.InverseTransformDirection(d);
            if (p.z < 0 || q.z >= -0.05f) return false;                      // only from the front
            at = -p.z / q.z; var h = p + q * at;
            return at < far && Mathf.Abs(h.x) < Wide / 2 && Mathf.Abs(h.y) < High / 2;
        }

        public void Drop(float ground)
        {
            if (body != null && body.TryGetComponent<KnifeHands>(out var h)) h.Shield = null;
            body = null; transform.SetParent(null, true); gameObject.AddComponent<FallenGun>().Drop(ground); Destroy(gameObject, 90);
        }
    }

    /// A front door standing open, to crouch behind.
    public class CarDoor : MonoBehaviour
    {
        public static readonly List<CarDoor> All = new List<CarDoor>();
        const float Long = 1.0f; Transform hinge; float swing; int side;

        public static CarDoor Open(Car car, int side, Color paint)
        {
            var go = new GameObject("Open door"); go.transform.SetParent(car.transform, false); var d = go.AddComponent<CarDoor>(); d.side = side; d.hinge = go.transform;
            go.transform.localPosition = new Vector3(side * (car.Width / 2 - 0.03f), 0, car.Length * 0.17f);
            var body = Shapes.Mat(paint, 0.75f); var dark = Shapes.Mat(Shapes.Hex("#17181B"), 0.35f); var glass = Shapes.Mat(Shapes.Hex("#3A4854"), 0.95f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.62f, -Long / 2), new Vector3(0.07f, 0.62f, Long), body, "Panel", false, 0.03f);
            Shapes.RoundedBox(go.transform, new Vector3(-side * 0.045f, 0.62f, -Long / 2), new Vector3(0.05f, 0.54f, Long * 0.92f), dark, "Lining", false, 0.03f);
            Shapes.RoundedBox(go.transform, new Vector3(side * 0.045f, 0.80f, -Long * 0.84f), new Vector3(0.03f, 0.035f, 0.14f), dark, "Handle", false, 0.012f);
            Shapes.RoundedBox(go.transform, new Vector3(0, 1.12f, -Long / 2 - 0.05f), new Vector3(0.02f, 0.4f, Long * 0.78f), glass, "Glass", false, 0.01f);
            foreach (var (y, z, h, l) in new[] { (1.33f, -0.55f, 0.04f, 0.8f), (1.13f, -0.96f, 0.42f, 0.045f) }) Shapes.RoundedBox(go.transform, new Vector3(0, y, z), new Vector3(0.045f, h, l), dark, "Frame", false, 0.012f);
            var post = Shapes.RoundedBox(go.transform, new Vector3(0, 1.13f, -0.09f), new Vector3(0.045f, 0.46f, 0.045f), dark, "Frame", false, 0.012f); post.transform.localRotation = Quaternion.Euler(-28, 0, 0);
            Shapes.RoundedBox(go.transform, new Vector3(side * 0.12f, 0.98f, -0.1f), new Vector3(0.2f, 0.13f, 0.08f), body, "Mirror", false, 0.03f);
            All.Add(d); return d;
        }

        void OnDestroy() => All.Remove(this);
        void Update() { swing = Mathf.MoveTowards(swing, 72, Time.deltaTime * 210); hinge.localRotation = Quaternion.Euler(0, -side * swing, 0); }

        /// Where a bullet meets the panel or the window.
        public static bool Ray(Vector3 from, Vector3 d, float far, out float at, out Vector3 normal, out bool pane)
        {
            at = far; normal = Vector3.up; pane = false; bool any = false;
            foreach (var c in All)
            {
                if (c == null) continue;
                var p = c.hinge.InverseTransformPoint(from); var q = c.hinge.InverseTransformDirection(d); if (Mathf.Abs(q.x) < 0.02f) continue;
                float t = -p.x / q.x; var h = p + q * t; if (t <= 0 || t >= at || h.z > 0 || h.z < -Long || h.y < 0.3f || h.y > 1.34f) continue;
                at = t; normal = c.hinge.TransformDirection(new Vector3(-Mathf.Sign(q.x), 0, 0)); pane = h.y > 0.94f; any = true;
            }
            return any;
        }
    }
}
