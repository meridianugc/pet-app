using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A car with a trailer on the back, a car on a trailer, and the trailer itself as other drivers see it.
    public partial class Car
    {
        [System.NonSerialized] public Trailer Tow;        // what it's pulling
        [System.NonSerialized] public Trailer Riding;     // the trailer it's standing on
        [System.NonSerialized] public Trailer Haul;       // this is a trailer's own body
        [System.NonSerialized] public Trailer OnDeck;     // driving up or down that trailer's ramp
        /// Off: the trailer goes the other way from your wheel, like a real one.
        public static bool EasyBack = true;

        public static Car TrailerShell(Transform parent, TrailerKind k, TrailerSave s)
        {
            var go = new GameObject(k.Name); go.transform.SetParent(parent, false); var c = go.AddComponent<Car>();
            c.Spec = new Model { Brand = "", Name = k.Name, Kit = k.Model, TopSpeed = 1, Weight = Mathf.RoundToInt(k.Empty), Paint = s.paint }; c.Body = new GameObject("Body").transform; c.Body.SetParent(go.transform, false);
            c.Length = k.Nose - k.Rear; c.Width = k.Out * 2; c.Ai = true; c.Running = false; var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, k.Tall / 2 + 0.1f, 0); box.size = new Vector3(c.Width, k.Tall - 0.2f, c.Length); All.Add(c); return c;
        }

        /// How far behind the middle of the car the hitch ball sits, and where that is.
        public float BallBack => Length / 2 + 0.16f;
        public Vector3 Ball => transform.position - transform.forward * BallBack;
        public float Pounds => Spec.Weight > 1 ? Spec.Weight * Spec.WeightX + 180 : 3600;

        /// What's left of the engine's push with that much more to move.
        float TowShare => Tow == null ? 1 : Pounds / (Pounds + Tow.Weight);
        float TowBrake => Tow == null ? 1 : Tow.BrakeLeft(this);
        /// Back end down, nose up: degrees.
        public float Squat => Tow == null ? 0 : Mathf.Clamp(Tow.Weight / Mathf.Max(TrailerKind.Rated(Spec), 1500f) * (0.4f + Tow.Tongue * 0.09f), 0.1f, 4.2f);

        public void TowedAt(float speed) { Speed = speed; }
        /// The tail being shoved about.
        public void Wag(float degrees) { transform.Rotate(0, degrees, 0); moveYaw += degrees * 0.6f; }

        /// After the truck has moved: the trailer comes along, or holds it where it was.
        void Haulage(Vector3 was, Quaternion turned, float moving, float dt)
        {
            if (Tow == null || Tow.Pull(this, dt)) { if (Tow != null && Tow.Rubbing > 0) { Speed = Mathf.MoveTowards(Speed, 0, (0.5f + Mathf.Abs(Speed) * 0.25f) * dt); Rub(); } return; }
            float hit = Mathf.Abs(Speed); transform.SetPositionAndRotation(was, turned); moveYaw = moving; Speed = hit > 2 ? -Speed * 0.08f : 0;
            if (hit > 1.2f) { HitMine = hit; BumpedInto = null; rubbed = false; Bumped?.Invoke(Mathf.Min(hit, 12)); }
        }
        void Rub() { scrape = Mathf.Max(scrape, 0.4f); }

        /// On a ramp or a deck: kept in line, slowly, and stopped at the front.
        void Ramps(float dt)
        {
            OnDeck = null; if (Trailer.All.Count == 0 || !Player) return;
            foreach (var t in Trailer.All)
            {
                if (t == Tow || (t.A - transform.position).sqrMagnitude > 200 || !t.Takes(this)) continue;
                OnDeck = t; t.Guide(this, dt, out bool stop); if (stop) { bool nose = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, t.Yaw)) < 90; if (nose ? Speed > 0 : Speed < 0) { if (Mathf.Abs(Speed) > 1) Crunch(transform.position, 2); Speed = 0; } }
                Speed = Mathf.Clamp(Speed, -2.4f, 3.2f); if (!t.S.ramp) Speed = 0; break;
            }
        }

        /// The road, or the deck of a trailer it's driving onto.
        float Floor(float x, float z, float y)
        {
            float g = Town.WheelY(x, z, y); return OnDeck != null && OnDeck.Floor(x, z, out float d) && d > g ? d : g;
        }
        /// The height under the middle: between the axles, so a car rocks over the top of a ramp instead of sinking into it.
        float Under(Vector3 p)
        {
            if (OnDeck == null) return Town.WheelY(p.x, p.z, p.y);
            var f = transform.forward * Length * 0.31f; return (Floor(p.x + f.x, p.z + f.z, p.y) + Floor(p.x - f.x, p.z - f.z, p.y)) / 2;
        }

        // ---------- The trailer's own sides ----------

        /// How deep a trailer standing there would be in a wall or another car, and the way out.
        public float ShellDepth(Vector3 at, float yaw, out Vector3 n)
        {
            n = Vector3.zero; float worst = 0; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var u = new Vector2(f.x, f.z); var c = new Vector2(at.x, at.z); var truck = Haul.Puller; var go = truck.transform.forward * truck.Speed;
            foreach (var b in near)
            {
                if (b.Other == truck || b.Other != null && b.Other.Riding == Haul) continue; bool post = b.Other == null && Mathf.Max(b.Hw, b.Hl) < 0.4f; var mid = b.Other != null ? new Vector2(b.Other.transform.position.x, b.Other.transform.position.z) : b.C;
                if (!Overlap(c, u, Width * (post ? 0.3f : 0.48f), Length * 0.49f, mid, b.U, b.Hw, b.Hl, out var way, out float deep)) continue;
                if (b.Other != null && b.Other.Shovable) { if (go.sqrMagnitude > 0.5f && !b.Other.Loose) { b.Other.Shove(new Vector3(-way.x, 0, -way.y) * Mathf.Min(go.magnitude * 0.5f, 5), at); Crunch(b.Other.transform.position, Mathf.Min(go.magnitude, 8)); } continue; }
                if (deep > worst) { Against = (b.Other != null ? b.Other.Spec.Name : "solid") + " " + mid.ToString("0.0") + " " + b.Hw.ToString("0.0") + "x" + b.Hl.ToString("0.0"); worst = deep; n = new Vector3(way.x, 0, way.y); }
            }
            if (at.z < -5000)
            {
                int hits = 0; var way = Vector3.zero; var side = new Vector3(f.z, 0, -f.x) * Width * 0.46f;
                for (int i = -2; i <= 2; i++) for (int s = -1; s <= 1; s += 2) { var q = at + f * (Length * 0.48f * i / 2) + side * s; q.y = transform.position.y; if (Abroad.CarBlocked(transform.position, q, false)) { hits++; way += at - q; } }
                if (hits * 0.08f > worst) { worst = hits * 0.08f; way.y = 0; n = way.normalized; }
            }
            foreach (var q in Pole.Around(at, Length * 0.7f)) if (!q.Down && Mathf.Abs(q.Foot.y - transform.position.y) < 1.5f && go.sqrMagnitude > 0.1f && Overlap(c, u, Width * 0.48f, Length * 0.49f, new Vector2(q.Foot.x, q.Foot.z), Vector2.up, 0.12f, 0.12f, out _, out _)) q.Snap(go, Aside(go, q.Foot - at));
            return worst;
        }

        /// The walls round the trailer, looked up once a frame like the truck's own.
        void GatherTow(float frame) { if (Tow != null) Tow.Shell.GatherNear(frame + 0.1f); }

        // ---------- The ball ----------

        public string Against = "";
        GameObject ballMount;
        /// A receiver, a shank and a chrome ball under the back bumper.
        public void ShowBall()
        {
            if (ballMount != null || Body == null) return; var g = new GameObject("Hitch").transform; g.SetParent(Body, false); g.localPosition = new Vector3(0, 0, -BallBack); ballMount = g.gameObject;
            var black = Shapes.Mat(Shapes.Hex("#17181B"), 0.45f); var chrome = Shapes.Mat(Shapes.Hex("#DfE2E6"), 0.92f);
            Shapes.Box(g, new Vector3(0, 0.40f, 0.42f), new Vector3(0.09f, 0.09f, 0.5f), black, "Receiver"); Shapes.Box(g, new Vector3(0, 0.40f, 0.10f), new Vector3(0.06f, 0.05f, 0.34f), black, "Shank"); Shapes.Box(g, new Vector3(0, 0.385f, 0), new Vector3(0.11f, 0.025f, 0.13f), black, "Plate");
            Shapes.Cylinder(g, new Vector3(0, 0.42f, 0), new Vector3(0.035f, 0.03f, 0.035f), chrome, "Neck"); Shapes.Ball(g, new Vector3(0, 0.475f, 0), 0.062f, chrome, "Ball"); foreach (int s in new[] { -1, 1 }) Shapes.Ball(g, new Vector3(s * 0.085f, 0.40f, 0.20f), 0.045f, black, "Chain loop");
        }
    }
}
