using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The phone's Rides app. A dial of everything you can ride, each one a photo of the real thing: the
    /// mountain bike and the dirt bike are under you the moment you pick them, and any car you own drives
    /// itself over from down the road, pulls up at the curb and honks.
    public partial class Life
    {
        BeachBike myBike;
        Car moto;
        bool superCalled;          // you called the Phantom: it waits for you instead of going home
        const string BikePaint = "#E8562A";

        /// You're on the dirt bike right now.
        bool OnMoto => InCar && riding && moto != null && MyCar == moto;
        /// Standing in your own yard or house, where the sidewalk out front is the nearest place to ride from.
        bool AtHome => You.Grid == Home.Grid && !You.InTown(You.transform.position);

        // ---------- The dial ----------

        void OpenRides()
        {
            Hud.CloseModal();
            var items = new List<RadialDial.Item>();
            void Add(string label, string sub, string why, string key, Func<Transform, GameObject> model, Action pick) => items.Add(new RadialDial.Item
            {
                Label = label, Sub = why ?? sub, Enabled = why == null, ModelKey = key, Model = model, Pick = pick,
            });
            string bikes = BikeBlocked(), cars = CarCallBlocked();
            Add("Mountain bike", "Trails, sidewalks, alleys  ·  free", bikes, "ride-trail", BikePhoto, CallBike);
            Add("Dirt bike", "Fast, and fits anywhere  ·  free", bikes, "ride-moto", MotoPhoto, CallMoto);
            foreach (var m in Save.motos) { var o = m; Add(Motorcycles.All[o.model].Full, "Right under you", bikes, MotoKey(o), r => MotoPhotoOf(r, o), () => CallMoto(o)); }
            var mine = PackCurrent();
            Add(CarName(Save.car), "Drives over to you", cars ?? (carStolen ? MateName + " has it right now" : Save.repo ? "Repossessed. Pay your bills to get it back" : Arriving(MyCar) ? "Already on its way" : null), CarKey(mine), r => CarForPhoto(r, mine), () => CallCar(-1));
            if (superCar != null && Save.garage >= 2)
            {
                var ph = Save.phantom ?? new OwnedCar();
                Add(SuperSpec.Full, "Drives over to you", cars ?? (Arriving(superCar) ? "Already on its way" : null), "ride-phantom" + CarKey(ph), PhantomPhoto, CallPhantom);
            }
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                int idx = i; var o = Save.fleet[i];
                Add(CarName(o.model), "Drives over to you", cars, CarKey(o), r => CarForPhoto(r, o), () => CallCar(idx));
            }
            Hud.OpenDial("Call a ride", items, new RadialDial.Options { Icon = "bicycle" });
        }

        static GameObject BikePhoto(Transform parent)
        {
            var b = BeachBike.Spawn(parent, parent.position, 100, BikePaint, true);     // side on to the camera
            b.enabled = false;
            return b.gameObject;
        }

        static GameObject MotoPhoto(Transform parent)
        {
            var c = Car.Spawn(parent, DirtBike.Spec, parent.position, 100);
            c.Running = false; c.enabled = false;
            c.GetComponent<DirtBike>().enabled = false;
            Car.All.Remove(c);
            return c.gameObject;
        }

        GameObject PhantomPhoto(Transform parent)
        {
            var o = Instantiate(superCar.gameObject, parent);
            o.transform.SetPositionAndRotation(parent.position, Quaternion.identity);
            foreach (var m in o.GetComponentsInChildren<MonoBehaviour>()) m.enabled = false;
            foreach (var l in o.GetComponentsInChildren<Light>()) l.enabled = false;
            return o;
        }

        // ---------- Where you can call from ----------

        bool Away => You.transform.position.z < -5000;

        /// Indoors no bike will do, but from a shop or a parking garage a car can still come to the street outside.
        string IndoorsBlocked(bool car = false)
        {
            var me = You.transform.position;
            if (InCar) return OnMoto ? "Hop off first" : "You're already driving";
            if (liftBusy || towerRide || garageRide || onCoaster || palmBusy || flying || Sniping || InBootCamp || armyScript) return "Not right now";
            if (car && !AtWork && Vessel.Here == null && Basement.Here == null && !Lab.Down && !Hall.At(me) && (ParkingGarage.At(me) != null || Town.RoomAt(me, out _, out _)) && CurbNear(me, out _, out _) >= 0) return null;
            if (Inside || Hall.At(me) || ParkingGarage.At(me) != null || AirHouse.At(me) != null || Basement.Here != null || Lab.Down || Vessel.Here != null || Town.RoomAt(me, out _, out _) || (!AtHome && !You.InTown(me))) return "Head outside first";
            return null;
        }

        string BikeBlocked()
        {
            var me = You.transform.position;
            return IndoorsBlocked() ?? (!AtHome && Town.SeaFloor(me.x, me.z) < -0.12f ? "Get out of the water first" : null);
        }

        string CarCallBlocked()
        {
            string why = IndoorsBlocked(true);
            if (why != null) return why;
            if (!Save.carClaimed) return "Open your gift in the driveway first";
            return testing ? "Finish the test drive first" : null;      // anywhere else, a car always finds a way to you
        }

        // ---------- The bikes ----------

        /// Where a bike shows up: right where you stand, or at the curb out front if you're at home. The heading
        /// is yours, turned only if something is in the way or the camera would have a wall at its back.
        (Vector3 at, float yaw, bool here) BikeSpot(float half)
        {
            if (AtHome) return (new Vector3(7.4f, 0, -9), 90, false);
            var me = Flat(You.transform.position); float yaw = You.transform.eulerAngles.y;
            foreach (bool roomy in new[] { true, false })
                foreach (var turn in new[] { 0f, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 })
                {
                    var f = Quaternion.Euler(0, yaw + turn, 0) * Vector3.forward;
                    if (!Town.Walkable(me + f * half) || !Town.Walkable(me - f * half)) continue;
                    if (roomy && !(Open(me + f * 2.5f) && Open(me - f * 2.5f) && Open(me - f * 4.5f))) continue;
                    return (me, yaw + turn, true);
                }
            return (me, yaw, true);
        }

        bool Open(Vector3 p) => Town.Walkable(p) && !Town.RoomAt(p, out _, out _);

        void CallBike()
        {
            if (BikeBlocked() != null) return;
            if (You.Bike != null) You.Bike.Dismount();
            You.ResetAll();
            var (at, yaw, here) = BikeSpot(0.8f);
            if (myBike == null)
            {
                myBike = BeachBike.Spawn(transform, at, yaw, BikePaint, true);
                var t = myBike.gameObject.AddComponent<Thing>();
                t.Id = "mybike"; t.Title = "Mountain bike";
                t.Add(new Act { Name = "Ride the bike", Minutes = 0.5f, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.HopOn(l.myBike) });
                myBike.Spot = t;
            }
            myBike.Home = at; myBike.HomeYaw = yaw; myBike.GoHome();
            BikeStandSpot(myBike);
            if (here) HopOn(myBike);
            else Toast("Your mountain bike is out front, by the gate.");
            Sfx("ui_pluck_001", 0.4f);
        }

        void PlaceMotoThing()
        {
            var t = moto.GetComponent<Thing>();
            var at = moto.DriverDoor; at.y = 0;
            if (!Town.Walkable(at)) { at = moto.transform.position + moto.transform.right * 0.85f; at.y = 0; }
            t.Stand = at; t.Face = moto.transform.eulerAngles.y + 90;
        }

        void RidesTick(float dt)
        {
            var me = You.transform.position;
            // Left far behind, a bike goes back in the shed until you call it again.
            if (myBike != null && You.Bike != myBike)
            {
                BikeStandSpot(myBike);
                if ((Flat(myBike.transform.position) - Flat(me)).sqrMagnitude > 160 * 160) { Destroy(myBike.gameObject); myBike = null; }
            }
            float gone = motoLoan ? 30 : 160;
            if (moto != null && MyCar != moto && (Flat(moto.transform.position) - Flat(me)).sqrMagnitude > gone * gone) { Destroy(moto.gameObject); moto = null; motoOf = null; motoLoan = false; }
            MotoTick(dt);
            ArriveTick(dt);
            CarsFollowTick();
        }

        // ---------- A car drives over ----------

        class Arrival
        {
            public Car Car;
            public Thing Spot;
            public List<Vector3> Path;      // every half meter, from where it starts to the curb
            public float[] Limit;           // how fast it can take each of those spots
            public float S, V, Waited, Gas;
        }

        Arrival coming;
        const float PathStep = 0.5f;
        bool Arriving(Car c) => coming != null && c != null && coming.Car == c;

        /// The street closest to you that a car can stop on (an index into the road graph, -1 if there's
        /// none within 250 m): no highways, ramps or bridges. A street up or down a cliff from you counts as further off.
        int CurbNear(Vector3 me, out Vector3 spot, out float away) => CurbNear(me, 250, out spot, out away);

        int CurbNear(Vector3 me, float within, out Vector3 spot, out float away)
        {
            EnsureRoadGraph();
            int best = -1; away = within; spot = me; float cost = float.MaxValue, feet = SandFeet.Ground(me);
            for (int i = 0; i < rEdges.Count; i++)
            {
                var e = rEdges[i];
                if (!Street(e)) continue;
                var q = OnSegment(rNodes[e.A].P, rNodes[e.B].P, me, out _);
                float d = (q - Flat(me)).magnitude;
                if (d >= within || d >= cost) continue;
                float c = d + 4 * Mathf.Max(0, Mathf.Abs(Town.GroundY(q.x, q.z, feet) - feet) - 3);
                if (c < cost) { cost = c; away = d; best = i; spot = q; }
            }
            return best;
        }

        /// Abroad a road is cut into many short pieces along its curves, so there even a short one is a street.
        bool Street(REdge e) => !e.Road.Highway && !e.Road.Sky && !e.OneWay && (rLand != null ? e.Road.Width > 3.4f && e.Len > 0.2f : e.Len > 4);

        /// Where the car stops: on your side of the street, clear of corners and of cars already standing there.
        /// With no street near, it comes across open ground right up to you, and if there's no room for that either
        /// it waits on the closest street there is, however far.
        List<Vector3> RouteToYou(Vector3 me, float width, float length, Car self)
        {
            int at = CurbNear(me, out var curb, out float away); float feet = SandFeet.Ground(You.transform.position);
            var road = at < 0 ? null : StreetRoute(at, me, width, length, self);
            float drop = Mathf.Abs(Town.GroundY(curb.x, curb.z, feet) - feet); bool run = road != null && road.Count * PathStep > 25;
            if (run && drop < 4 && away < 60) return road;
            var open = OpenRoute(me, 25, 1, width, length, self); if (open != null) return open;
            // A road a long way off, or at the foot of the mountain you're on, is no use while there's any other way.
            if (road != null && away < 100 && drop < 12) return road;
            return OpenRoute(me, 8, 1, width, length, self) ?? OpenRoute(me, 12, 1.6f, width, length, self) ?? road ?? OpenRoute(me, 3, 3, width, length, self)
                ?? ((at = CurbNear(me, 1e6f, out _, out _)) < 0 ? null : StreetRoute(at, me, width, length, self));
        }

        /// Straight in over a beach, a field or the desert floor, stopping with the driver's door beside you.
        /// steep: 1 for slopes any car looks right on, more for a mountainside with nothing gentler.
        List<Vector3> OpenRoute(Vector3 me, float least, float steep, float width, float length, Car self)
        {
            me = Flat(me); float feet = SandFeet.Ground(You.transform.position), half = width / 2 + 0.35f;
            // Only the walls it could meet on the way: this asks about a few thousand spots.
            var about = new Rect(me.x - 120, me.z - 120, 240, 240); var near = new List<Rect>();
            if (!Away) { foreach (var r in Town.Solids) if (r.Overlaps(about)) near.Add(r); foreach (var r in Car.Solids) if (r.Overlaps(about)) near.Add(r); }
            bool Free(Vector3 q) => Town.Walkable(q, near) && !Town.RoomAt(q, out _, out _);
            // Freeways abroad: the pieces of them it could meet.
            var fast = new List<(Vector2 a, Vector2 b, float half)>();
            if (Away && Abroad.Here != null)
                foreach (var w in Abroad.Here.Ways)
                {
                    if (!w.High || !w.Box.Overlaps(about)) continue;
                    for (int i = 0; i + 1 < w.P.Count; i++) { var lo = Vector2.Min(w.P[i], w.P[i + 1]); var hi = Vector2.Max(w.P[i], w.P[i + 1]); if (Rect.MinMaxRect(lo.x - 20, lo.y - 20, hi.x + 20, hi.y + 20).Overlaps(about)) fast.Add((w.P[i], w.P[i + 1], w.Width / 2 + 1)); }
                }
            // On it, not in the street under it: nothing lies higher there than where the car would stand.
            bool OnFreeway(Vector3 p, float g)
            {
                var q = new Vector2(p.x, p.z);
                foreach (var (a, b, reach) in fast) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, d) / Mathf.Max(d.sqrMagnitude, 0.01f)); if ((a + d * t - q).sqrMagnitude < reach * reach) return Town.GroundY(p.x, p.z, 200) < g + 1; }
                return false;
            }
            const float Step = 1;
            bool Fits(Vector3 p, Vector3 f, ref float y)
            {
                float g = Town.GroundY(p.x, p.z, y); if (Mathf.Abs(g - y) > 0.45f * steep) return false; y = g;
                // Never out on a highway: you couldn't get to it, or out of it.
                if (!Away && (Town.HighUp(new Vector3(p.x, g, p.z)) || Town.OnHighway(p) && Town.RawDeck(p.x, p.z) < 1.2f)) return false;
                if (fast.Count > 0 && OnFreeway(p, g)) return false;
                foreach (float s in new[] { 0, half, -half }) { var q = p + Right(f) * s; q.y = g; if (s != 0 && Mathf.Abs(Town.GroundY(q.x, q.z, g) - g) > half * 0.36f * steep || !Free(q) || Town.SeaFloor(q.x, q.z) < -0.1f) return false; }
                foreach (var c in Car.All) if (c != null && c != self && c != MyCar && c.isActiveAndEnabled && (Flat(c.transform.position) - p).sqrMagnitude < 9) return false;
                return true;
            }
            List<Vector3> best = null; float score = float.MinValue;
            foreach (float ring in new[] { 0f, 8, 16, 28, 42 })
            {
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    // The height is followed from your feet, so it's the level you're on and not a deck over it.
                    var mid = me + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * ring; float there = feet;
                    for (float s = 1; s <= ring; s++) { var q = Vector3.Lerp(me, mid, s / ring); there = Town.GroundY(q.x, q.z, there); }
                    if (!Free(new Vector3(mid.x, there, mid.z))) continue;
                    for (int d = 0; d < 24; d += ring == 0 ? 1 : 2)
                    {
                        var f = Quaternion.Euler(0, d * 15, 0) * Vector3.forward; var end = mid + Right(f) * (width / 2 + 1.1f); float y = Town.GroundY(end.x, end.z, there), nose = y; bool clear = Fits(end, f, ref y); for (float s = Step; clear && s <= length / 2 + 0.5f; s += Step) clear = Fits(end + f * s, f, ref nose);
                        if (!clear) continue;
                        float run = 0; while (run < 80 && Fits(end - f * (run + Step), f, ref y)) run += Step;
                        run -= length / 2; if (run < least) continue;
                        var from = end - f * run; from.y = y; bool seen = CamSees(from); from.y = 0;
                        float sc = run - (seen ? 45 : 0) - ring; if (sc <= score) continue;
                        score = sc; best = new List<Vector3>(); for (float s = run; s >= 0; s -= PathStep) best.Add(end - f * s);
                    }
                }
                if (best != null) return best;
            }
            return null;
        }

        bool CamSees(Vector3 p)
        {
            var v = Rig.Cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0 && v.z < 170 && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
        }

        List<Vector3> StreetRoute(int at, Vector3 me, float width, float length, Car self)
        {
            OnSegment(rNodes[rEdges[at].A].P, rNodes[rEdges[at].B].P, me, out float part);
            var stop = Vector3.Lerp(rNodes[rEdges[at].A].P, rNodes[rEdges[at].B].P, part);
            var edge = rEdges[at];
            Vector3 a = rNodes[edge.A].P, b = rNodes[edge.B].P, dir = (b - a).normalized;
            if (Vector3.Dot(Right(dir), Flat(me) - stop) * CurbSide < 0) { dir = -dir; (a, b) = (b, a); }      // this way you're on its curb side
            float len = (b - a).magnitude, keep = Mathf.Min(12, len * 0.4f);
            float t = Mathf.Clamp(Vector3.Dot(stop - a, dir), keep, len - keep);
            float lane = LaneOffset(a, b), curb = Mathf.Max(lane, edge.Road.Width / 2 - width / 2 - 0.35f);
            bool Taken(float s)
            {
                var p = a + dir * s + Right(dir) * curb * CurbSide;
                foreach (var c in Car.All) if (c != null && c != self && c != MyCar && (Flat(c.transform.position) - p).magnitude < (c.Length + length) / 2 + 0.6f) return true;
                return false;
            }
            for (int k = 1; k <= 6 && Taken(t); k++) t = Mathf.Clamp(t + (k % 2 == 1 ? -1 : 1) * k * 5.5f, keep, len - keep);
            stop = a + dir * t;

            // Backwards from there along the streets, every way it could have come from.
            var ways = new List<(List<Vector3> pts, float len)>();
            void Back(int node, int via, float gone, List<Vector3> pts)
            {
                if (ways.Count > 60) return;
                bool any = false;
                foreach (var (to, ei) in rNodes[node].Adj)
                {
                    var e = rEdges[ei];
                    if (ei == via || !Street(e) || (rNodes[node].Over && e.Road != rEdges[via].Road)) continue;
                    any = true;
                    Vector3 from = rNodes[node].P, far = rNodes[to].P;
                    float left = Reach0 - gone;
                    if (e.Len >= left) { ways.Add((new List<Vector3>(pts) { Vector3.MoveTowards(from, far, Mathf.Max(left, 3)) }, Reach0)); continue; }
                    Back(to, ei, gone + e.Len, new List<Vector3>(pts) { far });
                }
                if (!any) ways.Add((pts, gone));
            }
            if (t >= Reach0) ways.Add((new List<Vector3> { stop, stop - dir * Reach0 }, Reach0));
            else Back(edge.A == NodeAt(edge, a) ? edge.A : edge.B, at, t, new List<Vector3> { stop, a });

            // The best start is one you can't see, so it never pops up in front of you.
            List<Vector3> best = null; float score = float.MinValue;
            foreach (var (pts, l) in ways)
            {
                if (pts.Count < 2) continue;
                float turns = 0; for (int i = 1; i + 1 < pts.Count; i++) turns += Mathf.Min(90, Vector3.Angle(pts[i] - pts[i - 1], pts[i + 1] - pts[i]));
                var first = pts[pts.Count - 1]; first.y = Town.GroundY(first.x, first.z, 0);
                float sc = l - (CamSees(first) ? 60 : 0) - turns / 30;
                if (sc > score) { score = sc; best = pts; }
            }
            if (best == null) return null;
            var raw = new List<Vector3>(best); raw.Reverse();
            for (int i = raw.Count - 1; i > 0; i--) if ((raw[i] - raw[i - 1]).sqrMagnitude < 0.25f) raw.RemoveAt(i);
            if (raw.Count < 2) return null;
            var corners = new List<Vector3> { raw[0] + Right((raw[1] - raw[0]).normalized) * LaneOffset(raw[0], raw[1]) * CurbSide };
            corners.AddRange(InLane(raw[0], raw.GetRange(1, raw.Count - 1)));
            var path = Rounded(corners);
            Vector3 Along(int i) => (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            // Still somebody parked there (a short piece of road leaves no room to shift): stop further back.
            bool Full(Vector3 p) { foreach (var c in Car.All) if (c != null && c != self && c != MyCar && c.isActiveAndEnabled && (Flat(c.transform.position) - p).magnitude < (c.Length + length) / 2 + 0.6f) return true; return false; }
            for (int k = 0; k < 60 && path.Count > 40 && Full(path[path.Count - 1] + Right(Along(path.Count - 1)) * ((curb - lane) * CurbSide)); k++) path.RemoveAt(path.Count - 1);
            // Abroad a street can run into a wall or the water (a gate, a quay): start past the last such spot.
            if (rLand != null)
            {
                float y = SandFeet.Ground(You.transform.position);
                for (int i = path.Count - 1; i > 0; i--)
                {
                    var from = path[i]; from.y = y = Town.GroundY(from.x, from.z, y);
                    if (!Abroad.CarBlocked(from, path[i - 1], false)) continue;
                    if (path.Count - i < 16) return null;
                    path.RemoveRange(0, i); break;
                }
            }
            // Over to the curb at the end.
            int n = path.Count; var over = new Vector3[n];
            for (int i = 0; i < n; i++) over[i] = Right(Along(i)) * ((curb - lane) * CurbSide) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(16, 4, (n - 1 - i) * PathStep));
            // Cars standing along that curb (abroad they're part of the street): then it waits beside them, in its lane.
            if (LandHere != null)
            {
                bool shut = false; float y = SandFeet.Ground(You.transform.position);
                for (int i = n - 1; i >= 0 && !shut && over[i].sqrMagnitude > 0.0001f; i--)
                {
                    var f = Along(i); var c = path[i] + over[i]; y = Town.GroundY(c.x, c.z, y);
                    foreach (float u in new[] { -1f, 0, 1 }) foreach (float w in new[] { -1f, 0, 1 }) shut |= LandHere.Hit(Flat2(c + f * (u * length / 2) + Right(f) * (w * width / 2)), y);
                }
                if (shut) for (int i = 0; i < n; i++) over[i] = Vector3.zero;
            }
            for (int i = 0; i < n; i++) path[i] += over[i];
            return path;
        }

        /// 1 where people drive on the right, -1 on the left. When the rail cities come in: => AwaySide (LifeAwayTraffic.cs).
        static int CurbSide => AwaySide;
        const float Reach0 = 90;          // meters of road it covers to get to you
        int NodeAt(REdge e, Vector3 p) => (rNodes[e.A].P - p).sqrMagnitude < (rNodes[e.B].P - p).sqrMagnitude ? e.A : e.B;

        /// The corners rounded off, as a car takes them, with a point every half meter.
        static List<Vector3> Rounded(List<Vector3> c)
        {
            var fine = new List<Vector3> { c[0] };
            for (int i = 1; i + 1 < c.Count; i++)
            {
                Vector3 u = c[i] - c[i - 1], w = c[i + 1] - c[i];
                float cut = PocketPet.Num.Min(6.5f, u.magnitude * 0.48f, w.magnitude * 0.48f);
                if (Vector3.Angle(u, w) < 3 || cut < 0.2f) { fine.Add(c[i]); continue; }
                Vector3 p0 = c[i] - u.normalized * cut, p2 = c[i] + w.normalized * cut;
                for (int k = 0; k <= 12; k++) { float t = k / 12f; fine.Add((1 - t) * (1 - t) * p0 + 2 * t * (1 - t) * c[i] + t * t * p2); }
            }
            fine.Add(c[c.Count - 1]);
            var pts = new List<Vector3> { fine[0] };
            float carry = 0;
            for (int i = 1; i < fine.Count; i++)
            {
                float l = (fine[i] - fine[i - 1]).magnitude;
                for (float s = PathStep - carry; s <= l; s += PathStep) pts.Add(Vector3.Lerp(fine[i - 1], fine[i], s / l));
                carry = Mathf.Repeat(carry + l, PathStep);
            }
            return pts;
        }

        /// i: a car from your fleet, or -1 for the one you're using now.
        void CallCar(int i)
        {
            if (CarCallBlocked() != null || (i < 0 && (Save.repo || carStolen)) || i >= Save.fleet.Count) return;
            var spec = Car.Lineup[Mathf.Clamp(i < 0 ? Save.car : Save.fleet[i].model, 0, Car.Lineup.Length - 1)];
            var path = RouteToYou(You.transform.position, spec.Width > 0 ? spec.Width : 2.1f, 4.6f, null);
            if (path == null || path.Count < 4) { Toast("No way for a car to get here.", true); return; }
            CutArrival(coming?.Car);
            LeaveRental();
            float yaw = Quaternion.LookRotation(path[2] - path[0]).eulerAngles.y;
            path[0] = OnRoad(path);
            if (Away && (i >= 0 || MyCar.transform.position.z > -5000)) KeepSpot(i);
            if (i >= 0) SwapTo(i, false, path[0], yaw);
            else
            {
                UnblockCar();
                Save.carBelow = false; Save.carGarage = 0; Save.parkedOnStreetAt = -1;
                MyCar.transform.SetPositionAndRotation(path[0], Quaternion.Euler(0, yaw, 0));
                MyCar.Stop();
            }
            UnblockCar();
            SendCar(MyCar, carThing, path);
        }

        void CallPhantom()
        {
            if (CarCallBlocked() != null || superCar == null) return;
            var path = RouteToYou(You.transform.position, superCar.Width, superCar.Length, superCar);
            if (path == null || path.Count < 4) { Toast("No way for a car to get here.", true); return; }
            CutArrival(coming?.Car);
            LeaveRental();
            path[0] = OnRoad(path);
            superCar.transform.position = path[0];
            superLoose = superCalled = true;
            SendCar(superCar, superThing, path);
        }

        /// Where a route starts, on the road itself: its height is followed back from where you stand, so it's the
        /// bridge or the street under it, whichever leads to you.
        Vector3 OnRoad(List<Vector3> path)
        {
            float y = SandFeet.Ground(You.transform.position);
            for (int i = path.Count - 1; i >= 0; i--) y = Town.GroundY(path[i].x, path[i].z, y);
            var p = path[0]; p.y = y; return p;
        }

        // ---------- Your cars come along ----------

        (Vector3 at, float yaw, int garage, int bay)? carSpot;     // where the car you called over here stood at home
        Car oldRental;

        void KeepSpot(int i)
        {
            if (i < 0) { var t = MyCar.transform; carSpot = (Save.carBelow ? CarHomeSpot(0).at : t.position, Save.carBelow ? CarHomeSpot(0).yaw : t.eulerAngles.y, Save.carGarage, Save.carBay); return; }
            var o = Save.fleet[i]; var (at, yaw) = CarHomeSpot(Save.carHome == 1 && Save.villa == 0 ? 0 : Save.carHome); carSpot = (at, yaw, o.garage, o.bay);
        }

        /// Your own car, also while you're on a motorcycle or have a rental.
        Car OwnedOne() { var c = MyCar; if (riding) c = rentOld; if (c != null && c == rental) c = rentHome; return c; }

        /// You called your own car: the rental stays where you parked it, and they fetch it once you're gone.
        void LeaveRental()
        {
            if (!renting || InCar) return; LapEnd(); TougeEnd();
            if (oldRental != null) Destroy(oldRental.gameObject);
            oldRental = rental; rental = null; renting = false;
            MyCar = rentHome; rentHome = null;
            if (MyCar != null) PlaceCarThing();
            Toast("The rental company will pick up the " + oldRental.Spec.Name + ".");
        }

        /// You've gone on to another country, or home, without your car: it's back where it stood, ready to be called again.
        void CarsFollowTick()
        {
            if (oldRental != null && (Flat(oldRental.transform.position) - Flat(You.transform.position)).sqrMagnitude > 90 * 90) { Destroy(oldRental.gameObject); oldRental = null; }
            if (InCar || flying || liftBusy) return;
            // The way to a car you called over there means nothing here.
            if (waypoint != null && waypoint.Value.z < -5000 && Abroad.Here == null && (superCar != null && waypointName == "Your " + superCar.Spec.Name || OwnedOne() != null && waypointName == "Your " + OwnedOne().Spec.Name)) ClearWaypoint(false, true);
            var car = OwnedOne(); if (car == null || superOut || boating || testing || boosting || crewRide) return;
            var p = car.transform.position;
            if (p.z > -5000) { if (!Arriving(car)) carSpot = null; return; }
            if (Abroad.Here != null && Abroad.Here.Area.Contains(Flat2(p))) return;
            CutArrival(car);
            var (at, yaw, garage, bay) = carSpot ?? (CarHomeSpot(0).at, CarHomeSpot(0).yaw, 0, 0); carSpot = null;
            var g = CarBays.ById(garage);
            Save.carGarage = 0; Save.carBelow = false; Save.parkedOnStreetAt = -1;
            if (g != null && g.Valid(bay) && !BayTaken(g, bay)) { Save.carGarage = garage; Save.carBay = bay; at = g.BaySpot(bay); yaw = g.BayYaw(bay); }
            else if (garage != 0) (at, yaw) = CarHomeSpot(0);
            car.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); car.Stop();
            Save.carX = at.x; Save.carZ = at.z; Save.carYaw = yaw;
            if (car == MyCar) PlaceCarThing();
        }

        void SendCar(Car car, Thing spot, List<Vector3> path)
        {
            // How fast it can go at every spot: easy round the corners, and braking in time for the next slow one.
            int n = path.Count;
            var limit = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(n - 1, i + 3);
                float bend = i - a < 1 || b - i < 1 ? 0 : Vector3.Angle(path[i] - path[a], path[b] - path[i]) * Mathf.Deg2Rad / ((b - a) * PathStep / 2);
                limit[i] = Mathf.Clamp(bend > 1e-3f ? Mathf.Sqrt(4.2f / bend) : 99, 4, 16);
            }
            limit[n - 1] = 0;
            for (int i = n - 2; i >= 0; i--) limit[i] = Mathf.Min(limit[i], Mathf.Sqrt(limit[i + 1] * limit[i + 1] + 2 * 4.2f * PathStep));
            car.Ai = true; car.Running = true; car.SetLights(true);
            coming = new Arrival { Car = car, Spot = spot, Path = path, Limit = limit, V = Mathf.Min(11, limit[0]) };
            Place(coming, 0.001f, false);
            Toast("Your " + car.Spec.Name + " is on its way.");
            Sfx("ui_pluck_001", 0.4f);
        }

        /// Stops an arrival right where the car is (you're getting in, or calling something else).
        void CutArrival(Car car)
        {
            if (car == null || !Arriving(car)) return;
            var c = coming; coming = null;
            Settle(c);
        }

        void Settle(Arrival c)
        {
            var car = c.Car;
            car.Ai = false; car.AiGas = 0; car.Heard = 0;
            car.Stop(); car.Running = false; car.SetLights(false);
            if (car == MyCar && !superOut) { SaveCar(); PlaceCarThing(); }
            else { c.Spot.Stand = car.DriverDoor; c.Spot.Face = car.transform.eulerAngles.y + 90; }
        }

        void Place(Arrival c, float dt, bool braking)
        {
            Vector3 On(float s) { s = Mathf.Clamp(s, 0, c.Path.Count - 1.001f); int i = (int)s; return Vector3.Lerp(c.Path[i], c.Path[i + 1], s - i); }
            float at = c.S / PathStep;
            var p = On(at);
            var dir = On(at + 2.4f) - On(at - 2.8f);
            var was = c.Car.transform.position;
            p.y = Town.GroundY(p.x, p.z, was.y);
            c.Car.AiGas = c.Gas;
            c.Car.Heard = Mathf.Clamp01(1.15f - (p - Rig.Cam.transform.position).magnitude / 55) * 0.8f;
            c.Car.Drive(p, dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(Flat(dir)) : c.Car.transform.rotation, c.V, braking);
            c.Car.LeanNow(dt > 0.002f ? dt : 1);
            c.Spot.Stand = c.Car.DriverDoor; c.Spot.Face = c.Car.transform.eulerAngles.y + 90;
        }

        void ArriveTick(float dt)
        {
            if (coming == null || dt <= 0) return;
            var c = coming;
            if (c.Car == null) { coming = null; return; }
            float end = (c.Path.Count - 1) * PathStep, left = end - c.S;
            float want = c.Limit[Mathf.Clamp((int)(c.S / PathStep) + 1, 0, c.Limit.Length - 1)];
            // Another car in the way: slow down behind it, and after a few seconds find a way round. You in the
            // way: it never drives at you, it stops there and that's where you get in.
            float gap = Ahead(c, out bool you);
            if (gap < 40 && (you || c.Waited < 4)) want = Mathf.Min(want, Mathf.Sqrt(2 * 4.5f * Mathf.Max(gap - 1.5f, 0)));
            if (c.V < 0.5f && gap < 4) c.Waited += dt;
            // You're already walking over to it: it stops for you.
            bool wanted = You.Current != null && You.Current.Thing == c.Spot;
            if (wanted) want = 0;
            float before = c.V;
            bool there = left < 0.5f || (you && c.Waited > 1.2f);
            c.V = Mathf.MoveTowards(c.V, want, (want < c.V ? 7 : 4) * dt);
            if (!wanted && left > 0.4f && gap > 3) c.V = Mathf.Max(c.V, 0.6f);
            c.Gas = Mathf.MoveTowards(c.Gas, c.V > before + 0.001f ? 0.6f : c.V >= before && c.V > 3 ? 0.2f : 0, dt * 3);
            c.S = Mathf.Min(end, c.S + c.V * dt);
            Place(c, dt, c.V < before - 0.001f);
            if (!there && !(wanted && c.V < 0.05f)) return;
            coming = null;
            Settle(c);
            if (wanted) return;
            c.Car.Honk();
            StartCoroutine(Flash(c.Car));
            float far = (Flat(c.Car.transform.position) - Flat(You.transform.position)).magnitude;
            Toast("Your " + c.Car.Spec.Name + (far > 35 ? " is waiting on the nearest road, " + Mathf.RoundToInt(far * 3.28f / 10) * 10 + " feet away." : " is here."));
            if (far > 35) SetWaypoint(c.Car.transform.position, "Your " + c.Car.Spec.Name);
        }

        /// Meters of free road in front of the bumper, and whether it's you standing there.
        float Ahead(Arrival c, out bool you)
        {
            float free = 99; int from = (int)(c.S / PathStep), to = Mathf.Min(c.Path.Count, from + 60);
            float nose = c.Car.Length / 2;
            void Check(Vector3 q, float half, float wide)
            {
                q = Flat(q);
                if ((q - Flat(c.Car.transform.position)).sqrMagnitude > 38 * 38) return;
                for (int i = from + 2; i < to; i++)
                {
                    if ((Flat(c.Path[i]) - q).sqrMagnitude > wide * wide) continue;
                    free = Mathf.Min(free, (i - from) * PathStep - nose - half);
                    return;
                }
            }
            foreach (var o in Car.All) if (o != null && o != c.Car && o.gameObject.activeInHierarchy && Mathf.Abs(o.transform.position.y - c.Car.transform.position.y) < 2.5f) Check(o.transform.position, o.Length / 2 - 1, 1.7f);
            float cars = free;
            if (!InCar) Check(You.transform.position, 0.4f, 1.5f);
            you = free < cars;
            return free;
        }

        System.Collections.IEnumerator Flash(Car car)
        {
            for (int i = 0; i < 4 && car != null && !car.Player; i++) { car.SetLights(i % 2 == 0); yield return new WaitForSeconds(0.18f); }
        }
    }
}
