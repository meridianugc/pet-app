using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The sniper anywhere: which buildings stand between you and the street (home, the West pieces, the
    /// cities abroad), the pavements people walk on below you in any town or country, and the real ground
    /// height under them on hills, beaches and abroad.
    public partial class Life
    {
        readonly List<(Rect foot, float top, float floor)> nestRoofs = new List<(Rect, float, float)>();
        float nestGround;

        /// The buildings within reach of this nest, gathered once when you lie down.
        void GatherNestRoofs()
        {
            nestRoofs.Clear();
            var c = new Vector2(perch.Roof.x, perch.Roof.z); float reach = perch.Far + 60;
            void Take(Rect f, float top, float stands = 0)
            {
                float dx = PocketPet.Num.Max(f.xMin - c.x, c.x - f.xMax, 0), dz = PocketPet.Num.Max(f.yMin - c.y, c.y - f.yMax, 0);
                if (dx * dx + dz * dz < reach * reach) nestRoofs.Add((f, top, UnderFloor(f, top, stands)));
            }
            foreach (var r in Town.Roofs) Take(r.foot, r.top);
            if (Abroad.At(perch.Roof) != null) foreach (var r in Town.EuroRoofs) Take(r.foot, r.top);
            if (Town.I != null)
                foreach (var s in Town.I.WestParcels)
                    if (s.Ready) foreach (var r in s.Roofs) Take(s.W(r.foot), s.At.y + r.top, s.At.y);
            // Your own roof by the box it's filed under, if it is.
            if (perch.Own.width <= 0)
                foreach (var r in nestRoofs) if (r.foot.Contains(c) && Mathf.Abs(r.top - perch.Roof.y) < 3) { perch.Own = r.foot; break; }
        }

        /// Where a building's walls begin. One on a pier stands on the pier: on the sand below it there's nothing in a bullet's way.
        static float UnderFloor(Rect f, float top, float stands)
        {
            var c = f.center; var l = c.y > -5000 ? null : Abroad.At(c); if (l == null) return 0; float floor = stands > Abroad.H(c.x, c.y) + 2 ? stands - 0.3f : 0;
            foreach (var (r, y) in l.Piers) if (r.Contains(c) && y < top - 1 && y > Abroad.H(c.x, c.y) + 2) floor = Mathf.Max(floor, y - 0.3f);
            return floor;
        }

        Vector3 StreetY(Vector3 p, float from = 0.5f) { p.y = Town.GroundY(p.x, p.z, from); return p; }

        Vector3 WalkerAt(Walker w)
        {
            var p = w.A + w.Along * w.S;
            p.y = Town.GroundY(p.x, p.z, p.y + 0.6f);
            return p;
        }

        void BuildLanes()
        {
            lanes.Clear();
            var eye = Eye;
            var fwd = Quaternion.Euler(0, perch.Yaw, 0) * Vector3.forward;
            bool Seen(Vector3 p)
            {
                var flat = new Vector3(p.x - eye.x, 0, p.z - eye.z);
                return flat.magnitude > 14 && flat.magnitude < perch.Far && Vector3.Angle(fwd, flat) < 70 && Town.Walkable(p) && !Blocked(eye, p + Vector3.up * 1.2f);
            }
            var land = Abroad.At(eye);
            if (land == null)
            {
                foreach (var r in Town.Roads)
                {
                    if (r.Highway || r.Sky) continue;
                    if (r.Horizontal ? (Mathf.Abs(r.At - eye.z) > perch.Far + 10 || r.To < eye.x - perch.Far || r.From > eye.x + perch.Far)
                                     : (Mathf.Abs(r.At - eye.x) > perch.Far + 10 || r.To < eye.z - perch.Far || r.From > eye.z + perch.Far)) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float off = r.Width / 2 + 1.3f;
                        Vector3 runA = Vector3.zero, last = Vector3.zero; int run = 0;
                        for (float u = r.From; u <= r.To + 0.01f; u += 3)
                        {
                            var p = StreetY(r.Horizontal ? new Vector3(u, 0, r.At + side * off) : new Vector3(r.At + side * off, 0, u));
                            bool ok = Seen(p);
                            if (ok) { if (run == 0) runA = p; last = p; run++; }
                            if (!ok || u + 3 > r.To + 0.01f) { if (run >= 6) lanes.Add((runA, last, r.Name)); run = 0; }
                        }
                    }
                }
            }
            else
            {
                // Abroad and on the coast: the pavements of every named street, cut into straight stretches where it bends.
                foreach (var w in land.Ways)
                {
                    if (w.Kind > 1 || w.Lift > 0.5f || w.Len < 18) continue;
                    var b = w.Box;
                    if (b.xMax < eye.x - perch.Far || b.xMin > eye.x + perch.Far || b.yMax < eye.z - perch.Far || b.yMin > eye.z + perch.Far) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float off = w.Width / 2 + 1.6f;
                        Vector3 runA = Vector3.zero, last = Vector3.zero; Vector2 runDir = Vector2.zero; int run = 0;
                        for (float u = 0; u <= w.Len + 0.01f; u += 3)
                        {
                            var c = w.At(u, out var d);
                            var q = c + new Vector2(d.y, -d.x) * side * off;
                            var p = StreetY(new Vector3(q.x, 0, q.y), 400);
                            bool bend = run > 0 && Vector2.Dot(d, runDir) < 0.97f;
                            bool ok = Seen(p) && !bend;
                            if (ok) { if (run == 0) { runA = p; runDir = d; } last = p; run++; }
                            if (!ok || u + 3 > w.Len + 0.01f)
                            {
                                if (run >= 6) lanes.Add((runA, last, string.IsNullOrEmpty(w.Name) ? "the street" : w.Name));
                                run = 0;
                                if (bend && Seen(p)) { runA = p; runDir = d; last = p; run = 1; }
                            }
                        }
                    }
                }
            }
            // Busy lanes first: close and long ones get more people.
            lanes.Sort((a, b) => ((a.a + a.b) / 2 - eye).magnitude.CompareTo(((b.a + b.b) / 2 - eye).magnitude));
            if (lanes.Count > 14) lanes.RemoveRange(14, lanes.Count - 14);
            if (lanes.Count == 0)
            {
                // Nothing in view: a stretch of pavement straight ahead.
                var a = StreetY(new Vector3(eye.x, 0, eye.z) + fwd * 40, 400);
                lanes.Add((a, StreetY(a + fwd * 60, 400), "the street"));
            }
            float sum = 0; foreach (var l in lanes) sum += (l.a.y + l.b.y) / 2;
            nestGround = sum / lanes.Count;
        }
    }
}
