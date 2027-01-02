using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Traffic abroad. A dozen cars drive the streets and country roads round you, keep right, slow for corners,
    /// queue behind each other and stop for you. One that gets far away comes back on another road near you,
    /// out of sight, so there are never more than these few.
    public partial class Life
    {
        class AwayDriver
        {
            public Car Car; public readonly List<Vector3> Line = new List<Vector3>(); public readonly List<float> Top = new List<float>();
            public int Node, Edge = -1; public bool Outer; public float Speed, Cruise, Quick, Dodge, Stuck, Ghost, Along; public Vector3 At, Shift;
            public West.Road Free; public int FreeAt; public float FreeLane;      // on a freeway of Los Angeles (WestFreeways.cs)
        }

        /// Which side they drive on: 1 the right, -1 the left.
        static int AwaySide => Abroad.Here != null && Nations.Id(Abroad.Here.Id) is "uk" or "ireland" or "japan" ? -1 : 1;
        /// Towards the curb of your own lane when you drive this way.
        static Vector3 Keep(Vector3 d) => Right(d) * AwaySide;

        const int AwayCars = 12; string awayLand;
        /// How far round you they drive: closer in among the streets of a city out west, so there's always somebody on yours.
        float AwayRound(Vector3 me) { if (Abroad.Here != Abroad.Coast) return 320; var s = West.S(me.x, me.z); return West.InLA(s.x, s.y, 20) || s.x > -800 && s.y > 40 && s.y < 420 && s.x < 1062 ? 210 : 320; }

        readonly List<AwayDriver> awayDrivers = new List<AwayDriver>();
        readonly List<int> awayNear = new List<int>(); Vector3 awayNearFor; List<RNode> awayGraph; float awayNext;

        void AwayTrafficTick()
        {
            var land = Abroad.Here;
            if (land == null || flying || TougeOn || LapOn || nightTram != null) { if (awayDrivers.Count > 0) { foreach (var d in awayDrivers) if (d.Car != null) Destroy(d.Car.gameObject); awayDrivers.Clear(); awayGraph = null; } return; }
            if (LandHere == null) return;
            if (awayLand != land.Id) { awayLand = land.Id; foreach (var d in awayDrivers) if (d.Car != null) Destroy(d.Car.gameObject); awayDrivers.Clear(); awayGraph = null; }
            float dt = Mathf.Min(Time.deltaTime, 0.1f); if (dt <= 0) return;
            EnsureRoadGraph(); if (rEdges == null || rEdges.Count < 4) return;
            var me = MePos;
            if (awayGraph != rNodes) { awayGraph = rNodes; awayNearFor = Vector3.one * 1e6f; foreach (var d in awayDrivers) d.Line.Clear(); }
            if ((Flat(me) - awayNearFor).sqrMagnitude > 60 * 60)
            {
                awayNearFor = Flat(me); awayNear.Clear();
                for (int i = 0; i < rEdges.Count; i++) { var e = rEdges[i]; if (e.Len > 9 && ((rNodes[e.A].P + rNodes[e.B].P) / 2 - awayNearFor).magnitude < AwayRound(me)) awayNear.Add(i); }
            }
            awayNext -= dt;
            bool night = Save.minute < 6 * 60 || Save.minute > 19.5f * 60;
            foreach (var d in awayDrivers)
            {
                if (d.Line.Count < 2 || (Flat(d.At) - Flat(me)).magnitude > AwayRound(me) + 40) { if (awayNext <= 0 && PutOnRoad(d, me)) { awayNext = 0.25f; if (d.Car != null) d.Car.Forget(); } continue; }
                DriveAway(d, dt, me, night);
            }
            if (awayDrivers.Count < Mathf.Min(EuroCity.Of(land.Id) is { CarFree: true } ? 4 : AwayCars, awayNear.Count) && awayNext <= 0)
            {
                awayNext = 0.5f; int i = awayDrivers.Count; var d = new AwayDriver();
                if (!PutOnRoad(d, me)) return;
                string kit = Abroad.Here == Abroad.Coast && i % 9 == 4 ? "police" : i % 4 == 1 ? "taxi" : new[] { "bl-wagon", "bl-hatch", "bl-suv", "van", "bl-sprint", "bl-wagon", "delivery" }[i % 7];
                if (EuroCity.Of(land.Id) is { CarFree: true }) d.Car = Car.Spawn(transform, ElectricTaxi(i), d.At, Quaternion.LookRotation(d.Line[1] - d.Line[0]).eulerAngles.y);
                else if (AwaySide < 0 && Nations.Id(land.Id) != "japan" && (i % 4 == 1 || i % 6 == 2)) d.Car = i % 6 == 2 ? Car.Spawn(transform, LondonBus(i / 6), d.At, Quaternion.LookRotation(d.Line[1] - d.Line[0]).eulerAngles.y) : Car.Spawn(transform, LondonCab(), d.At, Quaternion.LookRotation(d.Line[1] - d.Line[0]).eulerAngles.y);
                else d.Car = Car.Spawn(transform, new Car.Model { Brand = "", Name = kit, Kit = kit, TopSpeed = 14, Paint = kit == "taxi" ? "#F2C14E" : kit == "police" ? "#1E2A50" : Traffic.TrafficPaints[(i * 3 + 1) % Traffic.TrafficPaints.Length] }, d.At, Quaternion.LookRotation(d.Line[1] - d.Line[0]).eulerAngles.y, kit, kit == "delivery" ? 2.3f : 2.1f);
                d.Car.Ai = d.Car.Shovable = true; awayDrivers.Add(d);
            }
        }

        /// Starts a driver on a road near you that you aren't looking at. False when this try found none.
        bool PutOnRoad(AwayDriver d, Vector3 me)
        {
            // Up on a freeway most of them are with you, under one a few drive overhead.
            if (Abroad.Here == Abroad.Coast) { var s = West.S(me.x, me.z); if ((West.InLA(s.x, s.y, 60) || s.y > West.TxFrom && (West.Central.Mid.Off(s.x, s.y, out _, out _) < 260 || West.Lbj.Mid.Off(s.x, s.y, out _, out _) < 260)) && Random.value < (me.y > West.TownY + 3 ? 0.85f : 0.35f)) return PutOnFreeway(d, me); }
            d.Free = null; if (awayNear.Count == 0) return false;
            int k = awayNear[Random.Range(0, awayNear.Count)]; var e = rEdges[k]; bool back = Random.value < 0.5f; if (e.Road.Track) return false;
            Vector3 a = rNodes[back ? e.B : e.A].P, b = rNodes[back ? e.A : e.B].P, mid = (a + b) / 2; float far = (mid - Flat(me)).magnitude;
            if (far < 70 || far > 300) return false;
            var seen = Rig.Cam.WorldToViewportPoint(mid + Vector3.up); if (far < 210 && seen.z > 0 && seen.x > -0.1f && seen.x < 1.1f) return false;
            foreach (var o in awayDrivers) if (o != d && (Flat(o.At) - mid).magnitude < 26) return false;
            var dir = (b - a).normalized;
            d.Outer = Random.value < 0.5f; d.Line.Clear(); d.Top.Clear(); d.Line.Add(mid + Keep(dir) * AwayLane(e, d)); d.Quick = d.Outer ? 26 + Random.value * 7 : 40 + Random.value * 14; d.Top.Add(e.Road.Fast ? d.Quick : 40); d.Node = back ? e.A : e.B; d.Edge = k;
            d.Cruise = (e.Road.Fast ? 13 : e.Road.Width > 20 ? 17 : e.Road.Width > 7.4f ? 11 : 9) + Random.value * 3; d.Speed = e.Road.Fast ? d.Quick * 0.85f : d.Cruise * 0.7f; d.Along = d.Dodge = d.Stuck = 0; d.Shift = Vector3.zero;
            Ahead(d); d.At = d.Line[0]; d.At.y = Abroad.H(d.At.x, d.At.z); if (Abroad.TunnelAt(new Vector3(d.At.x, West.TubeY(200), d.At.z), 4) != null) return false; if (d.Car != null) { var st = d.Car.transform.position; st.y = d.At.y; d.Car.transform.position = st; }
            return d.Line.Count > 1;
        }

        /// Middle of the lane, right of the middle line. The wide coast highway has two lanes each way.
        static float AwayLane(REdge e, AwayDriver d) => e.Road.Width > 20 ? d.Outer ? 8.1f : 3.65f : Mathf.Clamp(e.Road.Width / 4, 1.2f, 2.3f);

        /// Adds the next roads to a driver's line until it reaches far enough ahead. Corners are rounded off.
        void Ahead(AwayDriver d)
        {
            if (d.Free != null) { AheadFree(d); return; }
            float left = -d.Along; for (int i = 0; i + 1 < d.Line.Count; i++) left += (d.Line[i + 1] - d.Line[i]).magnitude;
            float want = rEdges[d.Edge].Road.Fast ? 230 : 90; for (int guard = 0; left < want && guard < 60; guard++)
            {
                if (d.Edge < 0 || d.Edge >= rEdges.Count || d.Node < 0 || d.Node >= rNodes.Count) return;      // the roads were planned anew under it
                var e = rEdges[d.Edge]; var n = rNodes[d.Node]; var from = rNodes[e.A == d.Node ? e.B : e.A].P; var d0 = (n.P - from).normalized; float lane0 = AwayLane(e, d);
                // Mostly straight on, never back the way it came unless the road ends.
                int next = -1; float best = -1;
                foreach (var (to, k) in n.Adj)
                {
                    if (k == d.Edge || rEdges[k].Len < 0.2f || rEdges[k].Road.Track) continue; var w = (rNodes[to].P - n.P).normalized; float turn = Vector3.Dot(d0, w); if (turn < -0.85f) continue;
                    float score = Random.value + (turn > 0.8f ? 0.6f : 0) - (rNodes[to].Adj.Count < 2 ? 1.2f : 0); if (score > best || next < 0) { best = score; next = k; }
                }
                Vector3 last = d.Line[d.Line.Count - 1];
                void Put(Vector3 p, float top) { left += (p - last).magnitude; d.Line.Add(p); d.Top.Add(top); last = p; }
                if (next < 0)
                {
                    // The end of the road: round and back.
                    var side = Keep(d0) * lane0; for (int i = 0; i <= 6; i++) { float a = i / 6f * Mathf.PI; Put(n.P - d0 * 4 + side * Mathf.Cos(a) + d0 * Mathf.Sin(a) * 2.6f, 3); }
                    d.Node = e.A == d.Node ? e.B : e.A; continue;
                }
                var f = rEdges[next]; float open = f.Road.Fast ? d.Quick : e.Road.Fast ? 24 : 40; int into = f.A == d.Node ? f.B : f.A; var d1 = (rNodes[into].P - n.P).normalized; float lane1 = AwayLane(f, d), cos = Vector3.Dot(d0, d1);
                if (cos > 0.9f) { var r = (Keep(d0) + Keep(d1)).normalized; Put(n.P + r * (lane0 + lane1) / 2 / Mathf.Max(0.8f, Vector3.Dot(r, Keep(d0))), cos > 0.99f ? open : 11); }
                else
                {
                    // Where the two lanes cross, and a curve from one into the other.
                    bool right = Vector3.Dot(Keep(d0), d1) > 0; float r0 = Mathf.Min(right ? 5 : 7, e.Len * 0.45f), r1 = Mathf.Min(right ? 5 : 7, f.Len * 0.45f); var c = n.P + Keep(d0) * lane0 * (right ? 1 : 1) + Keep(d1) * lane1; if (cos > 0.5f) c = n.P + (Keep(d0) + Keep(d1)).normalized * lane0;
                    Vector3 p0 = c - d0 * r0, p2 = c + d1 * r1; for (int i = 0; i <= 5; i++) { float t = i / 5f; Put(Vector3.Lerp(Vector3.Lerp(p0, c, t), Vector3.Lerp(c, p2, t), t), 5.5f); }
                }
                d.Edge = next; d.Node = into;
            }
        }

        void BackOnRoad(AwayDriver d, float dt)
        {
            var car = d.Car; var c = car.transform.position; int k = -1; float best = 14, at = 0; for (int i = 0; i + 1 < d.Line.Count; i++) { Vector3 a = d.Line[i], w = d.Line[i + 1] - a; a.y = w.y = 0; float len = w.magnitude; if (len < 0.05f) continue; w /= len; float u = Mathf.Clamp(Vector3.Dot(Flat(c) - a, w), 0, len), off = (a + w * u - Flat(c)).magnitude; if (off < best) { best = off; k = i; at = u; } }
            if (k < 0) return; Vector3 from = Flat(d.Line[k]), dir = (Flat(d.Line[k + 1]) - from).normalized, on = from + dir * at; bool there = car.SteerBack(on + dir * 6, dir, dt); var p = car.transform.position; p.y = Abroad.Level(p.x, p.z, c.y); car.transform.position = p; d.At = p; if (!there) return;
            for (int i = 0; i < k; i++) { d.Line.RemoveAt(0); d.Top.RemoveAt(0); } d.Along = Mathf.Max(0, Vector3.Dot(Flat(p) - from, dir)); d.Shift = Flat(p) - from - dir * d.Along; d.Dodge = 0; d.Stuck = 0; d.Speed = Mathf.Max(0, car.Speed); Ahead(d);
        }

        void DriveAway(AwayDriver d, float dt, Vector3 me, bool night)
        {
            var car = d.Car;
            // Shoved by you: a moment to get over it, then back into its lane and on. One that ended up far off the road stays there until you're gone.
            if (car.Upset) { d.At = car.transform.position; if ((Flat(d.At) - Flat(me)).magnitude > 120) d.Line.Clear(); else if (!car.Loose) BackOnRoad(d, dt); return; }
            bool fast = d.Line.Count > 1 && (d.Top[0] == d.Quick || d.Top[1] == d.Quick); float target = fast ? d.Quick : d.Cruise, s = -d.Along, look = fast ? 220 : 32, stop = fast ? 13 : 6, lead = 0;
            for (int i = 0; i < d.Line.Count && s < look; i++) { if (i > 0) s += (d.Line[i] - d.Line[i - 1]).magnitude; if (s > -6) target = Mathf.Min(target, Mathf.Sqrt(d.Top[i] * d.Top[i] + stop * Mathf.Max(0, s))); }
            var pos = car.transform.position; var fwd = car.transform.forward; var side = car.transform.right; float gap = 99;
            d.Ghost -= dt;
            if (d.Ghost <= 0)
            {
                foreach (var o in Car.All)
                {
                    if (o == car || o == null || !o.isActiveAndEnabled) continue; var rel = o.transform.position - pos; float ahead = Vector3.Dot(rel, fwd), off = Mathf.Abs(Vector3.Dot(rel, side)), along = Vector3.Dot(o.transform.forward, fwd);
                    if (ahead <= 0 || ahead > (fast ? 130 : 24 + d.Speed * 0.7f) || Mathf.Abs(rel.y) > 3) continue;
                    // One crossing in front goes first if it's nearer the middle; one coming the other way is in its own lane.
                    bool crossing = Mathf.Abs(along) < 0.7f && !o.Player; if (off > (crossing ? 4.5f : 1.8f) || (along < -0.7f && !o.Player)) continue;
                    if (crossing && ahead < off) continue;
                    float room = ahead - (car.Length + o.Length) / 2; if (fast) { room -= 6; float v = Mathf.Max(0, o.Speed) * Mathf.Max(0, along); target = Mathf.Min(target, Mathf.Sqrt(v * v + 14 * Mathf.Max(0, room))); if (room > 12) continue; lead = v; } gap = Mathf.Min(gap, room);
                }
                if (!InCar) { var rel = me - pos; float ahead = Vector3.Dot(rel, fwd); if (ahead > 0 && ahead < 22 && Mathf.Abs(Vector3.Dot(rel, side)) < 1.9f) gap = Mathf.Min(gap, ahead - car.Length / 2 - 1.2f); }
                foreach (var c in herd) { if (c.B == null) continue; var rel = c.B.transform.position - pos; float ahead = Vector3.Dot(rel, fwd); if (ahead > -1 && ahead < 34 && Mathf.Abs(Vector3.Dot(rel, side)) < 3.4f) gap = Mathf.Min(gap, ahead - car.Length / 2 - 4); }      // cattle on the road: everybody waits
                if (tokyoNight != null) gap = Mathf.Min(gap, TokyoHold(pos, fwd, car.Length / 2));      // the great crossing: red while people walk
                target = Mathf.Min(target, Mathf.Sqrt(lead * lead + 10 * Mathf.Max(0, gap - 1.6f)));
            }
            bool braking = target < d.Speed - 0.3f; d.Speed = Mathf.MoveTowards(d.Speed, target, (braking ? fast ? 14 : 8 : fast ? 4 : 2.6f) * dt);
            if (d.Speed < 0.1f && InCar) { d.Stuck += dt; if (d.Stuck > 9) { d.Stuck = 0; d.Ghost = 2.5f; } } else d.Stuck = 0;

            d.Along += d.Speed * dt;
            while (d.Line.Count > 2 && d.Along > (d.Line[1] - d.Line[0]).magnitude) { d.Along -= (d.Line[1] - d.Line[0]).magnitude; d.Line.RemoveAt(0); d.Top.RemoveAt(0); }
            Ahead(d);
            var way = d.Line[1] - d.Line[0]; float len = Mathf.Max(way.magnitude, 0.01f); way /= len; var at = d.Line[0] + way * Mathf.Min(d.Along, len);
            // Round what's parked at the curb.
            bool blocked = false; var right = Keep(way); for (int i = 0; i < 5; i++) { var q = at + way * (i * 3 - 1.5f) + right * 0.95f; if (Abroad.Here.Hit(new Vector2(q.x, q.z), at.y)) { blocked = true; break; } }
            d.Dodge = Mathf.MoveTowards(d.Dodge, blocked ? 1.5f : 0, dt * Mathf.Min(1.6f, d.Speed * 0.22f)); at -= right * d.Dodge; if (d.Shift.sqrMagnitude > 0) { at += d.Shift; d.Shift = Vector3.MoveTowards(d.Shift, Vector3.zero, dt * Mathf.Min(1, d.Speed * 0.3f)); }
            // On the road's slope, front and back.
            float was = pos.y; at.y = Abroad.Level(at.x, at.z, was); var nose = at + way * 1.4f; nose.y = Abroad.Level(nose.x, nose.z, was); var tail = at - way * 1.4f; tail.y = Abroad.Level(tail.x, tail.z, was); d.At = at;
            car.Drive(at, Quaternion.Slerp(car.transform.rotation, Quaternion.LookRotation(nose - tail), Mathf.Min(1, dt * 8)), d.Speed, braking || d.Speed < 0.2f);
            car.SetLights(night);
        }
    }
}
