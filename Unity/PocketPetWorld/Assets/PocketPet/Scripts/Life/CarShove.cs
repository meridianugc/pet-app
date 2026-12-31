using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cars you run into get knocked: both take their share of the hit by weight, a hit off to one side
    /// spins them, and they slide to a stop against walls, rails and each other. Then the driver sits
    /// there a moment with the hazards on, and finds the way back to their lane.
    public partial class Car
    {
        public bool Shovable;                          // a traffic car: it moves when it's hit
        public bool Loose { get; private set; }        // sliding, nobody in control
        public bool Upset { get; private set; }        // from the hit until it's back in its lane
        Vector3 knock; float spin, daze, backing, lostFor, fallV, still;

        /// How it's really moving, sliding or not.
        public Vector3 Vel => Loose ? knock : transform.forward * Speed;

        /// Tonnes, near enough.
        public static float Heft(Model m)
        {
            switch (m.Kit)
            {
                case "rgs-monster-truck": return 4;
                case "delivery": case "truck": return 3.2f;
                case "bl-tractor": return 6;
                case "van": case "bl-hauler": return 2.4f;
                case "bl-suv": case "suv": case "bl-trail": case "bl-luxe": return 2.1f;
                case "bl-hatch": return 1.2f;
            }
            return m.Weight > 0 ? Mathf.Clamp(m.Weight / 2150, 1.1f, 4) : 1.6f;
        }

        /// Knocked by a hit at 'at' that changes its speed by dv.
        public void Shove(Vector3 dv, Vector3 at)
        {
            dv.y = 0;
            if (!Loose) { knock = transform.forward * Speed; spin = 0; fallV = 0; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); }
            if (!Upset) { daze = 0; lostFor = 0; backing = 0; }
            Loose = Upset = true; still = 0;
            knock += dv;
            var arm = at - transform.position;
            float turn = (arm.z * dv.x - arm.x * dv.z) / ((Length * Length + Width * Width) / 12);
            spin = Mathf.Clamp(spin + turn * 0.6f * Mathf.Rad2Deg, -260, 260);
            float hit = dv.magnitude;
            daze = Mathf.Max(daze, 1.2f + Mathf.Min(hit * 0.35f, 6));
            if (hit > 2) joltV += new Vector2(-Vector3.Dot(dv, transform.forward), Vector3.Dot(dv, transform.right)) * 5;
            joltV = Vector2.ClampMagnitude(joltV, 80);
        }

        static readonly List<Rect> around = new List<Rect>();

        void Skate(float frame)
        {
            var p = transform.position;
            around.Clear();
            float reach = Length + knock.magnitude * frame + 1;
            if (!(Town.I != null && Town.I.UpOnDeck(p)))
                foreach (var r in Solids) if (r.xMin < p.x + reach && r.xMax > p.x - reach && r.yMin < p.z + reach && r.yMax > p.z - reach && Mathf.Max(r.width, r.height) > 0.8f) around.Add(r);
            float grip = RoadGrip(); int n = Mathf.Clamp(Mathf.CeilToInt(frame / 0.02f), 1, 12); float h = frame / n;
            for (int i = 0; i < n; i++)
            {
                // It rolls easily the way it points; sideways the tires scrub.
                var f = transform.forward; float along = Vector3.Dot(knock, f); var side = knock - f * along;
                knock = f * Mathf.MoveTowards(along, 0, 4.5f * grip * h) + Vector3.MoveTowards(side, Vector3.zero, 9 * grip * h);
                spin = Mathf.MoveTowards(spin, 0, (70 + Mathf.Abs(spin) * 0.9f) * grip * h);
                transform.Rotate(0, spin * h, 0);
                var next = transform.position + knock * h;
                if (Town.I != null && Town.I.MedianKeep(transform.position, ref next, Width * 0.5f, out var rail)) Bounce(rail);
                var go = knock.normalized;
                float ext = Mathf.Abs(Vector3.Dot(go, transform.forward)) * Length * 0.47f + Mathf.Abs(Vector3.Dot(go, transform.right)) * Width * 0.46f;
                if (knock.sqrMagnitude > 0.01f && Solid(transform.position, next + go * ext))
                {
                    if (Facing(next + go * ext, out var edge) && Vector3.Dot(edge, go) < 0) Bounce(edge); else { knock = Vector3.zero; spin *= 0.5f; }
                    next = transform.position + knock * h;
                }
                transform.position = next;
                var u = new Vector2(transform.forward.x, transform.forward.z).normalized;
                foreach (var r in around)
                {
                    var at = transform.position;
                    if (!Overlap(new Vector2(at.x, at.z), u, Width * 0.46f, Length * 0.47f, r.center, Vector2.up, r.width / 2, r.height / 2, out var way, out float depth) || depth > 1.2f) continue;
                    var w = new Vector3(way.x, 0, way.y);
                    Bounce(w); transform.position += w * Mathf.Min(depth, 0.25f);
                }
                foreach (var o in All)
                {
                    if (o == this || o == null || o.Player || !o.isActiveAndEnabled || o.Ghost) continue;      // yours works it out for itself
                    var d = o.transform.position - transform.position;
                    if (Mathf.Abs(d.y) > 2 || d.sqrMagnitude > 64) continue;
                    var of = o.transform.forward;
                    if (!Overlap(new Vector2(transform.position.x, transform.position.z), u, Width * 0.46f, Length * 0.47f, new Vector2(o.transform.position.x, o.transform.position.z), new Vector2(of.x, of.z).normalized, o.Width * 0.46f, o.Length * 0.47f, out var way, out float depth) || depth > 1.2f) continue;
                    var w = new Vector3(way.x, 0, way.y); float into = -Vector3.Dot(knock - o.Vel, w);
                    transform.position += w * Mathf.Min(depth, 0.1f);
                    if (into <= 0.3f) continue;
                    if (!o.Shovable) { Bounce(w); continue; }
                    float mine = Heft(Spec), its = Heft(o.Spec), j = 1.1f * into / (1 / mine + 1 / its);
                    var spot = Meet(this, o);
                    o.Shove(-w * (j / its), spot); Shove(w * (j / mine), spot);
                }
                // Down onto whatever's underneath.
                var here = transform.position; float ground = Town.WheelY(here.x, here.z, here.y);
                fallV = here.y > ground + 0.02f ? fallV + 20 * h : 0;
                here.y = Mathf.Max(ground, here.y - fallV * h); transform.position = here;
            }
            HitPoles(knock, frame);
            Speed = Vector3.Dot(knock, transform.forward);
            Lean(frame); Settle(frame);
            Animate(frame, 0, 0, 1, 0);
            Rubber();
            still = knock.sqrMagnitude < 0.1f && Mathf.Abs(spin) < 6 ? still + frame : 0;
            if (still > 0.25f) { Loose = false; Speed = 0; knock = Vector3.zero; spin = 0; }
        }

        void Bounce(Vector3 n)
        {
            float into = -Vector3.Dot(knock, n);
            if (into <= 0) return;
            knock += n * into * 1.2f; knock *= 0.9f; spin *= 0.7f;
            if (into > 4) Crunch(transform.position, into * 0.7f);
        }

        /// About where two cars touch.
        static Vector3 Meet(Car a, Car b)
        {
            Vector3 In(Car c, Vector3 q)
            {
                var d = q - c.transform.position; var f = c.transform.forward; var r = c.transform.right;
                return c.transform.position + f * Mathf.Clamp(Vector3.Dot(d, f), -c.Length * 0.47f, c.Length * 0.47f) + r * Mathf.Clamp(Vector3.Dot(d, r), -c.Width * 0.46f, c.Width * 0.46f);
            }
            return (In(b, a.transform.position) + In(a, b.transform.position)) / 2;
        }

        /// Taken off its spot and put down somewhere else: nothing happened to it.
        public void Forget() { Loose = Upset = false; daze = lostFor = backing = 0; knock = Vector3.zero; spin = 0; }

        /// The driver, once it has stopped: a moment to get over it, then back to 'spot', heading 'dir'.
        /// True when it's there.
        public bool SteerBack(Vector3 spot, Vector3 dir, float dt)
        {
            if (Loose) return false;
            var p = transform.position; float turn = 0, go = 0;
            if (daze > 0) daze -= dt;
            else
            {
                lostFor += dt;
                var to = spot - p; to.y = 0; dir.y = 0;
                float ang = Vector3.SignedAngle(transform.forward, to, Vector3.up), tight = 4.8f;
                Car you = null;
                foreach (var o in All) if (o != null && o.Player) you = o;
                bool ahead = false;
                if (you != null) { var q = you.transform.position - p; ahead = Mathf.Abs(q.y) < 2 && Mathf.Abs(Vector3.Dot(q, transform.right)) < 1.9f && Vector3.Dot(q, transform.forward) > 0 && Vector3.Dot(q, transform.forward) < Length + 2; }
                if (lostFor > 16)
                {
                    // No way round: ease across.
                    transform.position = Vector3.MoveTowards(p, new Vector3(spot.x, p.y, spot.z), 3 * dt);
                    transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0, transform.eulerAngles.y, 0), Quaternion.LookRotation(dir), 60 * dt);
                }
                else
                {
                    bool rev = backing > 0; backing -= dt;
                    go = rev ? -2.6f : ahead ? 0 : Mathf.Abs(ang) > 50 ? 3 : 5;
                    var probe = p + transform.forward * (rev ? -1 : 1) * (Length * 0.5f + 0.5f);
                    if (go != 0 && Walled(p, probe)) { backing = rev ? 0 : 1.5f; go = 0; }
                    else if (ahead && lostFor > 2) { backing = 1.2f; }
                    Speed = Mathf.MoveTowards(Speed, go, 5 * dt);
                    turn = Mathf.Clamp(ang * 2.5f, -1, 1) * Mathf.Min(Mathf.Abs(Speed) / tight * Mathf.Rad2Deg, Mathf.Abs(ang) * 2.5f) * (rev ? 0.8f : 1);
                    transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + turn * dt, 0);
                    transform.position = p + transform.forward * Speed * dt;
                }
                var here = transform.position; here.y = Town.WheelY(here.x, here.z, here.y + 0.3f); transform.position = here;
            }
            Lean(dt); Settle(dt);
            Animate(dt, turn, 0, daze > 0 ? 1 : 0, 0);
            // Hazards.
            var lamp = Time.time % 0.8f < 0.4f ? Hazard : brakeOff;
            foreach (var r in brakeLights) r.sharedMaterial = lamp;
            if (daze > 0) return false;
            var off = spot - transform.position; off.y = 0;
            float wide = Mathf.Abs(Vector3.Dot(off, new Vector3(dir.z, 0, -dir.x).normalized));
            if (wide > 0.4f || Vector3.Angle(transform.forward, dir) > 12) return false;
            Upset = false; lostFor = 0;
            return true;
        }

        static Material hazard;
        static Material Hazard => hazard ??= Shapes.Glow(Shapes.Hex("#FF9A1F"));

        bool Walled(Vector3 here, Vector3 there)
        {
            if (Solid(here, there)) return true;
            if (Town.I != null && Town.I.UpOnDeck(here)) return false;
            var q = new Vector2(there.x, there.z);
            foreach (var r in Solids) if (Mathf.Max(r.width, r.height) > 0.8f && q.x > r.xMin - 0.4f && q.x < r.xMax + 0.4f && q.y > r.yMin - 0.4f && q.y < r.yMax + 0.4f && !r.Contains(new Vector2(here.x, here.z))) return true;
            return false;
        }

        // ---------- What you hear ----------

        /// A hit at this speed (m/s), out in the world: a crash with glass, or just a thud.
        public static void Crunch(Vector3 at, float hit)
        {
            if (hit > 9) Play(CarSound.Any("crash"), at, Mathf.Clamp(0.45f + (hit - 9) * 0.03f, 0, 1));
            else Play(CarSound.Any("thud"), at, Mathf.Clamp(hit * 0.09f, 0.15f, 0.8f));
        }

        /// Another driver leaning on the horn.
        public static void HonkAt(Vector3 at) => Play(CarSound.Clip("horn_" + Random.Range(1, 6)), at, 0.5f);

        static void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (clip == null) return;
            var go = new GameObject("Hit sound"); go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.volume = volume; a.spatialBlend = 0.8f; a.minDistance = 14; a.maxDistance = 160; a.pitch = Random.Range(0.94f, 1.06f);
            a.Play();
            Destroy(go, clip.length + 0.3f);
        }

        AudioSource rub;
        /// How hard you're rubbing along something, 0 to 1.
        public float Rubbing { get; private set; }

        void RubSound(float dt)
        {
            Rubbing = Mathf.MoveTowards(Rubbing, touching > 0.1f && scrape > 0.05f ? Mathf.Clamp01((Mathf.Abs(Speed) - 2) / 20) : 0, dt * 6);
            if (rub == null)
            {
                if (Rubbing < 0.05f || CarSound.Clip("scrape") == null) return;
                rub = gameObject.AddComponent<AudioSource>();
                rub.clip = CarSound.Clip("scrape"); rub.loop = true; rub.volume = 0; rub.Play();
            }
            rub.volume = Mathf.Sqrt(Rubbing) * 0.45f; rub.pitch = 0.85f + Rubbing * 0.35f;
        }
    }
}
