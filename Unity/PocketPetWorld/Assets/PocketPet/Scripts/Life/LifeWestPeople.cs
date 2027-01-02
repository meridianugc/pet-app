using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// People out in the West: along Ocean Avenue and the shop streets, through the park, on the pier, on the beach path
    /// and up in the Palisades. There are never more than these few; whoever falls far behind turns up on another walk ahead.
    public partial class Life
    {
        class Passer { public Avatar Look; public int Walk = -1; public float S, Pace, Side, Rest; public bool Back, Moving, Jogs; public float Y; public Passer Friend; public Gesture Hands; public GameObject Pram; public Pup Dog; public HungBag Bag; public float Busy; public float Blocked, Weave, Aside, Want, Through; public Vector3 At; }

        class Promenade { public readonly List<Vector3> P = new List<Vector3>(); public readonly List<float> L = new List<float>(); public float Room, Share, Clear = 0.15f; }

        static int WestCrowd => PerfLog.OlderPhone ? 30 : 46;
        readonly List<Passer> passers = new List<Passer>(); List<Promenade> promenades; float passerNext; readonly List<float> walksNear = new List<float>();

        /// Where people walk, in shore metres: a line, how far they spread to the sides, and how busy it is.
        static List<Promenade> WestWalks()
        {
            var all = new List<Promenade>();
            void Walk(float room, float share, params Vector3[] shore)
            {
                var w = new Promenade { Room = room, Share = share }; float s = 0;
                for (int i = 0; i < shore.Length; i++) { if (i > 0) s += Flat(shore[i] - shore[i - 1]).magnitude; w.P.Add(West.W(shore[i])); w.L.Add(s); }
                all.Add(w);
            }
            const float T = West.TownY;
            Walk(0.5f, 3, new Vector3(-6, T, 73), new Vector3(-690, T, 73)); Walk(0.5f, 1.5f, new Vector3(-6, T, 54.4f), new Vector3(-480, T, 54.4f)); Walk(1.1f, 2, new Vector3(-12, T, 48.5f), new Vector3(-480, T, 48.5f));
            Walk(0.6f, 2.5f, new Vector3(-6, T, 130.4f), new Vector3(-690, T, 130.4f)); Walk(0.6f, 2.5f, new Vector3(-6, T, 145.6f), new Vector3(-690, T, 145.6f));
            for (int i = 0; i < 7; i++) foreach (int e in new[] { -1, 1 }) { float x = West.StreetX(i) + e * (i == 4 || i == 2 ? 8.6f : 7.6f); if (x < 4) Walk(0.4f, 0.5f, new Vector3(x, T, 74), new Vector3(x, T, West.InlandEnd - 6)); }
            // Downtown: the Promenade is the busiest walk of all, both sides of its trees, and on through Santa Monica Place.
            foreach (float z in new[] { 206.2f, 221.8f }) Walk(0.8f, 4, new Vector3(-112, T, z), new Vector3(-388, T, z)); foreach (float z in new[] { 211f, 217f }) Walk(0.5f, 3, new Vector3(-112, T, z), new Vector3(-388, T, z)); Walk(0.8f, 2, new Vector3(-14, T, 208.8f), new Vector3(-108, T, 208.8f));
            foreach (var (z, share) in new[] { (283.6f, 1.6f), (300.4f, 1.6f), (362.6f, 1), (377.4f, 1) }) Walk(0.5f, share, new Vector3(-6, T, z), new Vector3(-780, T, z)); foreach (float z in new[] { 206.6f, 221.4f }) Walk(0.5f, 1, new Vector3(-412, T, z), new Vector3(-780, T, z));
            Walk(3, 1.2f, new Vector3(0, T, 53), new Vector3(0, 13, 14), new Vector3(0, West.PierY, West.PierFoot)); Walk(2.9f, 4, new Vector3(0, West.PierY, West.PierFoot - 2), new Vector3(0, West.PierY, -262)); all[all.Count - 1].Clear = 1.5f;
            foreach (var s in West.PierStairs) if (Mathf.Abs(s[0].x) < 11) { var down = new List<Vector3> { new Vector3(s[0].x * 0.5f, West.PierY, s[0].z) }; down.AddRange(s); var foot = s[s.Length - 1]; down.Add(new Vector3(foot.x * 1.15f, foot.y, foot.z - 7)); Walk(0.5f, 1, down.ToArray()); }
            var path = new List<Vector3>(); for (float x = 90; x > -1700; x -= 30) path.Add(new Vector3(x, 0, West.C(x) - 47.5f)); Walk(1, 5, path.ToArray());
            var hill = new List<Vector3>(); foreach (var p in West.Bluffs.P) if (p.x < -1130 && p.x > -1560) hill.Add(p + new Vector3(0, 0, -6)); if (hill.Count > 1) Walk(0.4f, 1, hill.ToArray());
            MalibuWalks((room, share, line) => Walk(room, share, line)); LaWalks((room, share, line) => Walk(room, share, line)); VillageWalks((room, share, line) => Walk(room, share, line)); VeniceWalks((room, share, line) => Walk(room, share, line));
            return all;
        }

        void WestPeopleTick(bool there, Vector3 me)
        {
            if (!there) { if (passers.Count > 0) { foreach (var p in passers) { if (p.Look != null) Destroy(p.Look.gameObject); if (p.Pram != null) Destroy(p.Pram); if (p.Dog != null) Destroy(p.Dog.gameObject); } passers.Clear(); } return; }
            promenades ??= WestWalks(); float dt = Mathf.Min(Time.deltaTime, 0.1f); passerNext -= dt; if (dt <= 0) return;
            if (passers.Count < WestCrowd && passerNext <= 0 && WestSpot(me, out int walk, out float s))
            {
                passerNext = 0.35f; int i = passers.Count; var body = Avatar.Bodies[Random.Range(0, Avatar.Bodies.Length)].model;
                var old = OldFace(me);
                var a = old != null ? Avatar.Spawn(transform, old.model, old.skin, old.hair, old.top, old.bottom, "Passer-by") : Avatar.Spawn(transform, body, Random.Range(0, 6), Random.Range(0, 8), Random.Range(0, 12), Random.Range(0, 8), "Passer-by"); var p = new Passer { Look = a }; p.Hands = a.gameObject.AddComponent<Gesture>();
                // Every third one or so is out with somebody.
                if (i % 3 == 2 && passers[i - 1].Friend == null) { p.Friend = passers[i - 1]; p.Walk = p.Friend.Walk; Along(p, 0); } else Set(p, walk, s); Recall(a, old); passers.Add(p);
            }
            float lose = InCar ? 170 : 118;
            foreach (var p in passers) if (p.Look != null) p.At = p.Look.transform.position;
            foreach (var p in passers)
            {
                if (p.Look == null) continue; if (p.Friend != null) { if (p.Friend.Look == null || p.Friend.Look.Limp || p.Look.Limp || Scared.On(p.Look) || Scared.On(p.Friend.Look)) { p.Friend = null; p.Hands.Clear(); } else { Along(p, dt); continue; } } var w = promenades[p.Walk]; var pos = p.Look.transform.position; float far = Flat(pos - me).magnitude;
                if (far > lose || p.Look.Limp && far > 90) { if (passerNext <= 0 && !p.Look.Limp && WestSpot(me, out int next, out float at)) { passerNext = 0.1f; Set(p, next, at); } continue; }
                if (p.Look.Limp) continue; if (Scared.On(p.Look)) { p.Moving = false; p.Hands.Clear(); if (p.Dog != null) p.Dog.Owner = null; continue; } if (p.Dog != null) p.Dog.Owner = p.Look.transform; Busy(p, dt);
                if (p.Rest > 0) { p.Rest -= dt; if (p.Moving) { p.Moving = false; p.Look.Play("idle", false, true); } continue; }
                // Round whoever stands or comes there, and only waiting when there's no way round.
                if (far < 45) { if (!Way(p, dt, out bool aside)) { if (p.Moving != aside) { p.Moving = aside; p.Look.Play(!aside ? "idle" : p.Jogs ? "run" : "walk", false, true); } Stand(p, dt); continue; } } else p.Aside = Mathf.MoveTowards(p.Aside, 0, dt);
                if (!p.Moving) { p.Moving = true; p.Look.Play(p.Jogs ? "run" : "walk", false, true); }
                float high = MindOf(p.Look).High; p.S += (p.Back ? -1 : 1) * p.Pace * (p.Jogs ? 1 : 1 - 0.42f * high) * dt; if (high > 0 && !p.Jogs) { p.Weave = Mathf.Sin(Time.time * 0.9f + p.Side * 9) * 0.3f * high; if (Random.value < 0.0025f * high) p.Rest = Random.Range(2f, 7f); } else p.Weave = 0; float len = w.L[w.L.Count - 1]; if (p.S < 0 || p.S > len) { p.S = Mathf.Clamp(p.S, 0, len); About(p); } else if (Random.value < 0.0006f) p.Rest = Random.Range(2f, 6f);
                Stand(p, dt);
            }
            // Turning round: they were on the right of the way there, and that's the left of the way back.
            void About(Passer p) { var w = promenades[p.Walk]; p.Aside = -2 * (Mathf.Abs(p.Side) * w.Room + w.Clear) - p.Aside; p.Want = 0; p.Back = !p.Back; }
            bool Way(Passer p, float step, out bool aside)
            {
                aside = false; PasserAt(promenades[p.Walk], p.S, out var f); if (p.Back) f = -f; var r = Vector3.Cross(Vector3.up, f); var pos = p.At; float want = 0, near = 9; bool shut = false, you = false; p.Through -= step;
                void Look(Vector3 at, bool isYou, bool along, bool first)
                {
                    var q = at - pos; if (Mathf.Abs(q.y) > 1.5f) return; float on = Vector3.Dot(q, f), side = Vector3.Dot(q, r); if (on < -0.25f || on > (along ? 1.1f : 2.8f) || Mathf.Abs(side) > 0.72f) return;
                    // On the same spot as somebody: the later one gives way.
                    if (on < 0.3f && first && !isYou) return; if (on < 0.62f && Mathf.Abs(side) < 0.42f) { shut = true; you |= isYou; }
                    if (on < near) { near = on; bool left = Mathf.Abs(side) < 0.12f ? p.Want <= 0 && !(p.Want == 0 && first) : side > 0; want = left ? side - 0.8f : side + 0.8f; }
                }
                if (!InCar) Look(YouAt, true, false, false); bool after = false;
                foreach (var o in passers) { if (o == p) { after = true; continue; } if (o.Friend == p || o.Look == null || o.Look.Limp) continue; Look(o.At, false, o.Moving && o.Walk == p.Walk && o.Back == p.Back, after); }
                if (near < 9)
                {
                    bool Free(float by) { var q = pos + r * by + f * 0.3f; return StreetOk(q); }
                    if (!Free(want)) { want = want > 0 ? want - 1.6f : want + 1.6f; if (!Free(want)) want = 0; } p.Want = want;
                    float by = Mathf.MoveTowards(0, want, step * 1.1f); if (by != 0 && StreetOk(pos + r * (by + Mathf.Sign(by) * 0.2f))) { p.Aside += by; aside = true; }
                }
                else { p.Want = 0; p.Aside = Mathf.MoveTowards(p.Aside, 0, step * 0.3f); }
                if (!shut || p.Through > 0) { p.Blocked = Mathf.Max(0, p.Blocked - step); return true; }
                if ((p.Blocked += step) < 1.8f) return false; p.Blocked = 0;
                if (you) { Say(MindOf(p.Look), "Excuse me.", "Can I get by?", "You're in the way, you know."); if (MindOf(p.Look).Temper < 0.6f) About(p); } else p.Through = 1.5f;
                return false;
            }
            void Set(Passer p, int walk0, float s0) { p.Walk = walk0; p.S = s0; p.Back = Random.value < 0.5f; p.Jogs = promenades[walk0].Room >= 1 && promenades[walk0].Room < 1.2f && Random.value < 0.4f; p.Pace = p.Jogs ? Random.Range(2.5f, 3.2f) : Random.Range(1.05f, 1.5f); p.Side = Random.Range(-1f, 1f); p.Rest = !p.Jogs && Random.value < 0.2f ? Random.Range(1f, 5f) : 0; p.Moving = false; p.Aside = p.Want = p.Blocked = p.Through = 0; p.Y = PasserAt(promenades[walk0], s0, out _).y + 0.5f; p.Look.Play("idle", false, true); Outfit(p); Stand(p, 0); }
            // What they have with them this time: a bag from a shop, a dog, a pram, a phone.
            void Outfit(Passer p)
            {
                p.Hands.Clear(); p.Busy = Random.Range(2f, 25f); if (p.Pram != null) { Destroy(p.Pram); p.Pram = null; } if (p.Dog != null) { Destroy(p.Dog.gameObject); p.Dog = null; } if (p.Bag != null) p.Bag.gameObject.SetActive(false); if (p.Jogs) return;
                int prams = 0, dogs = 0; foreach (var o in passers) { if (o.Pram != null) prams++; if (o.Dog != null) dogs++; } float r = Random.value;
                if (r < 0.08f && prams < 2) { p.Pram = StreetThings.Pram(transform); p.Busy = 1e9f; }
                else if (r < 0.2f && dogs < 4) { int b = Random.Range(0, 5); p.Dog = Pup.Spawn(transform, b % 2 == 0 ? "ShibaInu" : "Husky", "stranger's dog", Shapes.Hex(new[] { "#FFFFFF", "#9A9AA6", "#D98A5A", "#FFFFFF", "#F2E2C4" }[b]), p.Look.transform.position, b % 2 == 0 ? 0.95f : 1.1f); p.Dog.Owner = p.Look.transform; p.Busy = 1e9f; }
                else if (r < 0.42f) { if (p.Bag == null) p.Bag = HungBag.On(p.Look, passers.IndexOf(p) + 1); if (p.Bag != null) p.Bag.gameObject.SetActive(true); p.Busy = 1e9f; }
            }
            // Something to do with their hands on the way.
            void Busy(Passer p, float step)
            {
                if (p.Jogs || (p.Busy -= step) > 0) return; if (p.Hands.Now != PocketPet.Gesture.Kind.None) { p.Hands.Clear(); p.Busy = Random.Range(12f, 45f); return; }
                float r = Random.value; p.Hands.Set(r < 0.4f ? PocketPet.Gesture.Kind.Text : r < 0.7f ? PocketPet.Gesture.Kind.Call : PocketPet.Gesture.Kind.Sip); p.Busy = Random.Range(8f, 25f);
            }
            // Side by side where there's room, half a step behind where there isn't, talking by turns.
            void Along(Passer p, float step)
            {
                var o = p.Friend; var w = promenades[o.Walk]; p.Walk = o.Walk; p.S = o.S; p.Back = o.Back; p.Pace = o.Pace; p.Side = o.Side; p.Y = o.Y; p.Jogs = o.Jogs; if (p.Moving != o.Moving || step == 0) { p.Moving = o.Moving; p.Look.Play(!p.Moving ? "idle" : p.Jogs ? "run" : "walk", false, true); }
                var lead = o.Look.transform; bool wide = w.Room >= 0.8f; var goal = lead.position + (wide ? -lead.right * 0.72f - lead.forward * 0.08f : -lead.forward * 0.85f - lead.right * 0.25f); goal.y = Abroad.Level(goal.x, goal.z, o.Y) + 0.1f * (w.Room < 1 ? 1 : 0);
                var t = p.Look.transform; t.position = step == 0 || (t.position - goal).sqrMagnitude > 4 ? goal : Vector3.MoveTowards(t.position, goal, (p.Pace + 0.6f) * step); var face = !p.Moving ? Flat(lead.position - t.position) : lead.forward; if (face.sqrMagnitude > 0.01f) t.rotation = step == 0 ? lead.rotation : Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(face), 240 * step);
                if (p.Jogs || o.Pram != null || (p.Busy -= step) > 0) return; bool talks = p.Hands.Now == PocketPet.Gesture.Kind.Talk; if (talks) p.Hands.Clear(); else p.Hands.Set(PocketPet.Gesture.Kind.Talk); p.Busy = talks ? Random.Range(5f, 14f) : Random.Range(3f, 8f);
            }
            void Stand(Passer p, float step)
            {
                var w = promenades[p.Walk]; var at = PasserAt(w, p.S, out var dir); if (p.Back) dir = -dir; at += Vector3.Cross(Vector3.up, dir) * (Mathf.Abs(p.Side) * w.Room + w.Clear + p.Aside + p.Weave);
                at.y = p.Y = Abroad.Level(at.x, at.z, p.Y); var t = p.Look.transform; t.position = at + Vector3.up * 0.1f * (w.Room < 1 ? 1 : 0); var turn = Quaternion.LookRotation(dir); t.rotation = step > 0 ? Quaternion.RotateTowards(t.rotation, turn, 300 * step) : turn;
                if (p.Pram != null) { p.Pram.transform.SetPositionAndRotation(t.position + t.forward * 0.98f, t.rotation); var bar = t.position + t.forward * 0.44f + Vector3.up * 1.03f; if (p.Hands.Now != PocketPet.Gesture.Kind.Push) p.Hands.Set(PocketPet.Gesture.Kind.Push, bar); p.Hands.At = bar; }
                if (p.Dog != null) { var d = p.Dog.transform.position; d.y = Abroad.Level(d.x, d.z, p.Y); p.Dog.transform.position = d; }
            }
        }

        static Vector3 PasserAt(Promenade w, float s, out Vector3 dir)
        {
            int i = 0; while (i + 2 < w.L.Count && w.L[i + 1] < s) i++; dir = w.P[i + 1] - w.P[i]; float t = Mathf.Clamp01((s - w.L[i]) / Mathf.Max(0.01f, w.L[i + 1] - w.L[i])); var p = Vector3.Lerp(w.P[i], w.P[i + 1], t); dir.y = 0; dir.Normalize(); return p;
        }

        /// A place on a walk near you where nobody would see someone appear.
        bool WestSpot(Vector3 me, out int walk, out float s)
        {
            // Only the walks near you count, or a big coast would leave each street empty.
            float all = 0; walksNear.Clear(); foreach (var w in promenades) { bool near = false; for (int i = 0; i + 1 < w.P.Count && !near; i++) { var d = Flat(w.P[i + 1] - w.P[i]); var q = Flat(me - w.P[i]); float t = Mathf.Clamp01(Vector3.Dot(q, d) / Mathf.Max(d.sqrMagnitude, 0.01f)); near = (q - d * t).sqrMagnitude < 135 * 135; } walksNear.Add(near ? w.Share : 0); all += near ? w.Share : 0; }
            if (all <= 0) { walk = 0; s = 0; return false; }
            for (int tries = 0; tries < 12; tries++)
            {
                float r = Random.value * all; walk = 0; while (walk + 1 < promenades.Count && r > walksNear[walk]) r -= walksNear[walk++]; if (walksNear[walk] <= 0) continue;
                var w = promenades[walk]; s = Random.value * w.L[w.L.Count - 1]; var p = PasserAt(w, s, out _); float far = Flat(p - me).magnitude; if (far < 14 || far > (InCar ? 135 : 95)) continue;
                var seen = Rig.Cam.WorldToViewportPoint(p + Vector3.up); if (far < 85 && !Shooting && seen.z > 0 && seen.x > -0.05f && seen.x < 1.05f) continue; return true;
            }
            walk = 0; s = 0; return false;
        }
    }

    /// A shopping bag that hangs straight down from the left hand, whatever the arm does.
    public class HungBag : MonoBehaviour
    {
        Transform fist, body;
        public static HungBag On(Avatar a, int look)
        {
            Transform hand = null; foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.L") { hand = t; break; } if (hand == null) return null;
            var go = StreetThings.Bag(a.transform, look); var b = go.AddComponent<HungBag>(); b.fist = hand; b.body = a.transform; return b;
        }
        void LateUpdate() => transform.SetPositionAndRotation(fist.position - body.up * 0.06f, body.rotation * Quaternion.Euler(0, 90, 0));
    }
}
