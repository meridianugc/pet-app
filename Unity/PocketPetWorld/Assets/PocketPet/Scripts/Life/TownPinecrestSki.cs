using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest part 2, the buildings and props: Summit Ski Resort (base lodge, rentals,
    /// the Summit Express chairlift, the summit, run signs, the Bear Den terrain park), the
    /// Ridge Run snowmobile trail, the Bridal Veil Falls trail up to the Eagle Peak fire
    /// lookout, and Pine Hollow Campground on the south shore of the lake.
    public partial class Town
    {
        // The lift: two bullwheels, the cable loop between them, the chairs that ride it.
        public static Vector3 LiftBaseWheel = new Vector3(-1495, 5.4f, Mtn.LiftZ), LiftTopWheel = new Vector3(-1689, Mtn.Top + 5.4f, Mtn.LiftZ);
        public const float LiftR = 2.4f, ChairDrop = 2.35f;
        public static readonly List<Transform> LiftChairs = new List<Transform>();
        public static Vector3 SkiLodgeDoor, SkiRentalDoor, LiftLoad, SummitStand, SledDoor;
        public static readonly List<(Vector3 at, float yaw)> SledSpots = new List<(Vector3, float)>();
        /// Terrain park features on Timberline: distance along the run, offset across it, 0 kicker / 1 rail.
        public static readonly List<(float s, float lat, int kind)> ParkFeatures = new List<(float, float, int)>();
        // The hike.
        public static readonly List<Vector3> HikePath = new List<Vector3>();
        public static int FallsIndex, LookoutIndex;
        public static Vector3 Trailhead, FallsView, FallsTop, LookoutTop;
        public static Transform FallsWater;
        // Camping and the animals.
        public static Vector3 CampSite, CampFireAt, CampTable;
        public static GameObject CampTent, CampFire;
        public static readonly Rect DeerMeadow = Rect.MinMaxRect(-1225, -135, -1120, -40);
        public static readonly Vector3 FoxDen = new Vector3(-1458, 0, 30);
        public static readonly Rect BearWoods = Rect.MinMaxRect(-1470, -175, -1330, -95);
        public static readonly Rect Campground = Rect.MinMaxRect(-1442, -74, -1352, -12);

        static readonly Material SkiRed = Shapes.Mat(Shapes.Hex("#C8372D"), 0.45f);
        static readonly Material SkiSteel = Shapes.Mat(Shapes.Hex("#8E969E"), 0.65f);
        static readonly Material SkiDark = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f);
        static readonly Material SkiOrange = Shapes.Mat(Shapes.Hex("#F28C28"), 0.4f);
        static readonly Material SkiBamboo = Shapes.Mat(Shapes.Hex("#D8C27A"), 0.25f);

        /// Where a point on the chairlift cable loop is, t metres round from the bottom of the
        /// up line, and which way it's moving.
        public static Vector3 LiftCable(float t, out Vector3 dir)
        {
            var span = LiftTopWheel - LiftBaseWheel;
            float L = span.magnitude, arc = Mathf.PI * LiftR;
            var up = span / L;
            var h = new Vector3(up.x, 0, up.z).normalized;
            var side = new Vector3(0, 0, 1);
            t = Mathf.Repeat(t, 2 * L + 2 * arc);
            if (t < L) { dir = up; return LiftBaseWheel + up * t - side * LiftR; }
            t -= L;
            if (t < arc)
            {
                float a = t / LiftR;
                dir = h * Mathf.Cos(a) + side * Mathf.Sin(a);
                return LiftTopWheel + h * Mathf.Sin(a) * LiftR - side * Mathf.Cos(a) * LiftR;
            }
            t -= arc;
            if (t < L) { dir = -up; return LiftTopWheel - up * t + side * LiftR; }
            t -= L;
            float b = t / LiftR;
            dir = -h * Mathf.Cos(b) - side * Mathf.Sin(b);
            return LiftBaseWheel - h * Mathf.Sin(b) * LiftR + side * Mathf.Cos(b) * LiftR;
        }

        public static float LiftLength => (LiftTopWheel - LiftBaseWheel).magnitude;
        public static float LiftLoop => 2 * LiftLength + 2 * Mathf.PI * LiftR;

        /// Everything for part 2, built before the forest so the trees keep clear of it.
        void PinecrestMountain()
        {
            SkiResort();
            SledTrail();
            HikeTrail();
            PineCampground();
            Pins.Add((new Vector2(-1560, Mtn.LiftZ), Shapes.Hex("#2D6CDF"), "Summit Ski Resort"));
            Pins.Add((new Vector2(FallsView.x, FallsView.z), Shapes.Hex("#3E9AC8"), "Bridal Veil Falls"));
            Pins.Add((new Vector2(LookoutTop.x, LookoutTop.z), Shapes.Hex("#8C5E3C"), "Eagle Peak lookout"));
            Pins.Add((new Vector2(Campground.center.x, Campground.center.y), Shapes.Hex("#3E7A5A"), "Pine Hollow Campground"));
        }

        /// Trees stay off the slopes, the trails, the campground and the meadow.
        static bool MountainClear(float x, float z)
        {
            if (Mtn.Groomed(x, z, 5) || Mtn.OnSled(x, z, 4)) return true;
            var q = new Vector2(x, z);
            if (Campground.Contains(q) || DeerMeadow.Contains(q)) return true;
            if (BizClear(x, z)) return true;
            if ((q - new Vector2(FallsView.x, FallsView.z)).sqrMagnitude < 26 * 26) return true;
            if ((q - new Vector2(LookoutTop.x, LookoutTop.z)).sqrMagnitude < 14 * 14) return true;
            for (int i = 0; i < HikePath.Count; i += 2)
                if ((q - new Vector2(HikePath[i].x, HikePath[i].z)).sqrMagnitude < 3.2f * 3.2f) return true;
            return false;
        }

        static float G(float x, float z) => Mtn.Grid(x, z);

        // ---------- Summit Ski Resort ----------

        void SkiResort()
        {
            var g = new GameObject("Summit Ski Resort").transform;
            g.SetParent(pineRoot, false);
            // The base lodge faces Lodge Road; the rental shop beside the lift.
            var lodge = LogBuilding(V(-1452, 0, 344), 90, 30, 15, 9, "#6B4A33", "#2F4F3E", 3, "SUMMIT SKI RESORT", "#2D6CDF");
            SkiLodgeDoor = lodge;
            SkiRentalDoor = LogBuilding(V(-1455, 0, 266), 90, 16, 10, 5.2f, "#8C5E3C", "#8B2E2A", 0, "SUMMIT RENTALS", "#C8372D");
            // A deck with fire pits and chairs out front of the lodge, ski racks along it.
            LodgeDeck();
            Sign(V(-1450, 4.6f, 300), 90, "SUMMIT EXPRESS ·  LIFT TICKETS", "#2D6CDF", 9, 1.1f, g);
            Shapes.Box(g, V(-1450, 2.3f, 296), V(0.25f, 4.6f, 0.25f), PineTrim, "Sign post");
            Shapes.Box(g, V(-1450, 2.3f, 304), V(0.25f, 4.6f, 0.25f), PineTrim, "Sign post");
            // The snowcat that grooms the runs at night, parked at the base.
            Snowcat(g, V(-1474, 0, 380), 200);
            Chairlift(g);
            Summit(g);
            RunMarkers(g);
            Park(g);
            Map.Add((Rect.MinMaxRect(-1700, 175, -1486, 455), Shapes.Hex("#F6F8FB"), 2));
        }

        void Snowcat(Transform g, Vector3 at, float yaw)
        {
            var c = new GameObject("Snowcat").transform; c.SetParent(g, false);
            c.position = at; c.rotation = Quaternion.Euler(0, yaw, 0);
            SnowcatLook(c);
            Shapes.Ball(c, V(0, 3.42f, 0.1f), 0.24f, Shapes.Glow(Shapes.Hex("#FFB020")), "Beacon");
            Solids.Add(new Rect(at.x - 3, at.z - 3.5f, 6, 7));
        }

        void Chairlift(Transform g)
        {
            var lift = new GameObject("Summit Express").transform; lift.SetParent(g, false);
            // Terminals: a concrete pad, a steel frame, the bullwheel and a roof over the loading ramp.
            foreach (bool top in new[] { false, true })
            {
                var w = top ? LiftTopWheel : LiftBaseWheel;
                float gy = top ? Mtn.Top : 0;
                float back = top ? -1 : 1;     // the side of the wheel away from the line
                LiftStation(w, gy, back);
                Solids.Add(Rect.MinMaxRect(w.x + back * 2.6f - 0.6f, w.z - 1.8f, w.x + back * 2.6f + 0.6f, w.z + 1.8f));
            }
            Sign(V(LiftBaseWheel.x + 5.6f, 3.6f, Mtn.LiftZ - 5.2f), 90, "SUMMIT EXPRESS", "#C8372D", 5.5f, 0.9f, lift);
            LiftLoad = V(LiftBaseWheel.x - 3.0f, 0, Mtn.LiftZ - LiftR);
            // Towers up the line.
            int tower = 0;
            var span = LiftTopWheel - LiftBaseWheel;
            for (float x = LiftBaseWheel.x - 22; x > LiftTopWheel.x + 14; x -= 24)
            {
                float t = (LiftBaseWheel.x - x) / (LiftBaseWheel.x - LiftTopWheel.x);
                float cy = LiftBaseWheel.y + span.y * t;
                LiftTower(V(x, G(x, Mtn.LiftZ), Mtn.LiftZ), cy, ++tower);
            }
            // The cable, both lines.
            foreach (int s in new[] { -1, 1 })
            {
                var a = LiftBaseWheel + V(0, 0, s * LiftR); var b = LiftTopWheel + V(0, 0, s * LiftR);
                var cable = Shapes.Cylinder(lift, (a + b) / 2, V(0.07f, (b - a).magnitude / 2, 0.07f), SkiDark, "Haul rope");
                cable.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
            }
            // The chairs, spaced evenly round the loop (moved by Life every frame).
            var seat = Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.35f);
            int n = 30;
            for (int i = 0; i < n; i++)
            {
                var c = Chair(lift, seat);
                var p = LiftCable(i * LiftLoop / n, out var d);
                PlaceChair(c, p, d);
                LiftChairs.Add(c);
            }
        }

        /// A three-seat chair hanging from its grip: local +z faces the way it travels.
        public static Transform Chair(Transform parent, Material seat)
        {
            var c = new GameObject("Chair").transform; c.SetParent(parent, false);
            ChairLook(c, "#2D5FB8");
            return c;
        }

        public static void PlaceChair(Transform c, Vector3 cable, Vector3 dir)
        {
            var flat = new Vector3(dir.x, 0, dir.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            c.SetPositionAndRotation(cable, Quaternion.LookRotation(flat.normalized));
        }

        void Summit(Transform g)
        {
            float y = Mtn.Top;
            SummitStand = V(-1695, 0, 306);
            // The summit patrol hut and the big trail map board.
            var hut = LogBuilding(V(-1706, y, 290), 90, 8, 6, 3.6f, "#9E3B2F", "#3C434E", 0, "SKI PATROL", "#C8372D");
            PatrolDoor = hut; PatrolYaw = 270;
            Shapes.Box(g, V(-1693, y + 1.5f, 313.5f), V(0.2f, 3, 0.2f), PineTrim, "Board post");
            Shapes.Box(g, V(-1693, y + 1.5f, 318.5f), V(0.2f, 3, 0.2f), PineTrim, "Board post");
            Sign(V(-1692.8f, y + 2.6f, 316), 90, "SUMMIT  ·  7,412 FT", "#1E2F45", 5.4f, 1.0f, g);
            // Run signs: green circle, blue square, black diamond, pointing the way down.
            for (int i = 0; i < Mtn.Runs.Count; i++)
            {
                var r = Mtn.Runs[i];
                var start = Mtn.PointAt(r, 6, out var d);
                var side = new Vector2(d.y, -d.x);
                var at = start + side * (r.Half + 1.5f) * (i == 1 ? -1 : 1);
                var p = V(at.x, G(at.x, at.y), at.y);
                Shapes.Box(g, p + V(0, 1.3f, 0), V(0.16f, 2.6f, 0.16f), PineTrim, "Trail sign post");
                Sign(p + V(0, 2.2f, 0), 90, r.Name.ToUpper(), r.Color, 3.2f, 0.7f, g);
                var gm = Shapes.Mat(Shapes.Hex(r.Color), 0.4f);
                if (r.Grade == "Green") Shapes.Cylinder(g, p + V(0.12f, 1.4f, 0), V(0.62f, 0.04f, 0.62f), gm, "Grade mark").transform.localRotation = Quaternion.Euler(0, 0, 90);
                else Shapes.Box(g, p + V(0.12f, 1.4f, 0), V(0.08f, 0.55f, 0.55f), gm, "Grade mark").transform.localRotation = Quaternion.Euler(r.Grade == "Black" ? 45 : 0, 0, 0);
            }
            // A ring of snow fence round the drop-off at the back of the summit.
            for (float z = 272; z <= 340; z += 3)
            {
                Shapes.Box(g, V(-1714, y + 0.6f, z), V(0.1f, 1.2f, 0.1f), PineTrim, "Fence post");
                if (z < 340) Shapes.Box(g, V(-1714, y + 0.75f, z + 1.5f), V(0.04f, 0.9f, 3), SkiOrange, "Snow fence");
            }
            Solids.Add(Rect.MinMaxRect(-1717, 268, -1713, 344));
        }

        /// Bamboo poles down both edges of each run, every 22 m, and a rope line along the lift.
        void RunMarkers(Transform g)
        {
            foreach (var r in Mtn.Runs)
            {
                var flag = Shapes.Mat(Shapes.Hex(r.Color), 0.4f);
                for (float s = 10; s < r.Total - 14; s += 22)
                {
                    var c = Mtn.PointAt(r, s, out var d);
                    var side = new Vector2(d.y, -d.x);
                    foreach (int k in new[] { -1, 1 })
                    {
                        var at = c + side * (r.Half + 0.6f) * k;
                        float y = G(at.x, at.y);
                        Shapes.Cylinder(g, V(at.x, y + 0.9f, at.y), V(0.06f, 0.9f, 0.06f), k < 0 ? SkiOrange : SkiBamboo, "Marker pole");
                        if (k > 0) Shapes.Box(g, V(at.x, y + 1.7f, at.y), V(0.04f, 0.25f, 0.35f), flag, "Marker flag");
                    }
                }
                // A banner arch at the bottom of each run.
                var end = Mtn.PointAt(r, r.Total - 5, out var de);
                var sd = new Vector2(de.y, -de.x);
                foreach (int k in new[] { -1, 1 })
                {
                    var at = end + sd * (r.Half - 1) * k;
                    Shapes.Box(g, V(at.x, 2.2f, at.y), V(0.25f, 4.4f, 0.25f), SkiSteel, "Finish post");
                }
                var mid = end;
                var banner = Shapes.Box(g, V(mid.x, 4.2f, mid.y), V(0.15f, 0.9f, r.Half * 2 - 2), Shapes.Mat(Shapes.Hex(r.Color), 0.4f), "Finish banner");
                banner.transform.rotation = Quaternion.LookRotation(new Vector3(sd.x, 0, sd.y)) * Quaternion.Euler(0, 90, 0);
            }
        }

        void Park(Transform g)
        {
            var blue = Mtn.Runs[1];
            var wood = Look.Wood("#B0884F", 0.6f);
            ParkFeatures.Clear();
            ParkFeatures.Add((blue.Total * 0.50f, 0, 0));
            ParkFeatures.Add((blue.Total * 0.60f, -3, 1));
            ParkFeatures.Add((blue.Total * 0.70f, 2, 0));
            ParkFeatures.Add((blue.Total * 0.80f, -1, 0));
            foreach (var (s, lat, kind) in ParkFeatures)
            {
                var c = Mtn.PointAt(blue, s, out var d);
                var side = new Vector2(d.y, -d.x);
                var mid = c + side * lat;
                Vector3 W(float along, float across, float up)
                {
                    var q = mid + d * along + side * across;
                    return V(q.x, G(q.x, q.y) + up, q.y);
                }
                if (kind == 0)
                {
                    // A kicker: a snow ramp 6 m long rising 1.5 m to the lip.
                    var mb = new MB();
                    float hw = 2.2f;
                    mb.Quad(W(-6, -hw, -0.1f), W(-6, hw, -0.1f), W(0, hw, 1.5f), W(0, -hw, 1.5f));
                    mb.Wall(W(-6, -hw, -0.3f), W(0, -hw, 1.5f), W(0, -hw, -0.3f), W(0, -hw, -0.3f));
                    mb.Wall(W(-6, hw, -0.3f), W(0, hw, 1.5f), W(0, hw, -0.3f), W(0, hw, -0.3f));
                    mb.Wall(W(0, -hw, -0.3f), W(0, -hw, 1.5f), W(0, hw, 1.5f), W(0, hw, -0.3f));
                    Emit(mb, PineSnow, "Kicker", true, g);
                    foreach (int k in new[] { -1, 1 }) Shapes.Cylinder(g, W(0, k * (hw + 0.3f), 0.7f), V(0.08f, 0.7f, 0.08f), SkiOrange, "Lip marker");
                }
                else
                {
                    // A rail: 10 m of steel on posts, with a little snow box up to it.
                    var a = W(-5, 0, 0.75f); var b = W(5, 0, 0.75f);
                    var rail = Shapes.Box(g, (a + b) / 2, V(0.12f, 0.12f, (b - a).magnitude), SkiSteel, "Rail");
                    rail.transform.rotation = Quaternion.LookRotation(b - a);
                    foreach (float t in new[] { -4f, 0f, 4f })
                    {
                        var p = W(t, 0, 0);
                        Shapes.Box(g, p + V(0, 0.36f, 0), V(0.1f, 0.75f, 0.1f), SkiDark, "Rail post");
                    }
                    Shapes.Box(g, W(-6.2f, 0, 0.2f), V(1.6f, 0.4f, 1.6f), wood, "Rail start box");
                }
            }
            var sAt = Mtn.PointAt(blue, blue.Total * 0.47f, out var sd);
            var sp = new Vector2(sd.y, -sd.x);
            var signAt = sAt + sp * (blue.Half + 1.5f);
            Shapes.Box(g, V(signAt.x, G(signAt.x, signAt.y) + 1.4f, signAt.y), V(0.16f, 2.8f, 0.16f), PineTrim, "Park sign post");
            Sign(V(signAt.x, G(signAt.x, signAt.y) + 2.4f, signAt.y), 90, "BEAR DEN TERRAIN PARK", "#1C1D22", 4.6f, 0.8f, g);
        }

        // ---------- The snowmobile trail ----------

        void SledTrail()
        {
            var g = new GameObject("Ridge Run Sled Trail").transform;
            g.SetParent(pineRoot, false);
            var r = Mtn.Sled;
            // Orange marker poles both sides.
            for (float s = 8; s < r.Total - 6; s += 16)
            {
                var c = Mtn.PointAt(r, s, out var d);
                var side = new Vector2(d.y, -d.x);
                foreach (int k in new[] { -1, 1 })
                {
                    var at = c + side * (r.Half + 0.8f) * k;
                    if (Mtn.OnSled(at.x, at.y, 0.2f)) continue;    // where the trail doubles back on itself
                    float y = G(at.x, at.y);
                    Shapes.Cylinder(g, V(at.x, y + 0.8f, at.y), V(0.07f, 0.8f, 0.07f), SkiOrange, "Trail marker");
                    Shapes.Box(g, V(at.x, y + 1.5f, at.y), V(0.12f, 0.2f, 0.12f), Shapes.Glow(Shapes.Hex("#FFB020")), "Reflector");
                }
            }
            // The sled shop and its lot by the trail start.
            SledDoor = LogBuilding(V(-1452, 0, 214), 90, 12, 9, 4.8f, "#3E6B4F", "#3C434E", 0, "RIDGE RUN SLEDS", "#F28C28");
            SledSpots.Clear();
            for (int i = 0; i < 4; i++) SledSpots.Add((V(-1470, 0, 204 + i * 4.2f), 270));
            Shapes.Box(g, V(-1470, 0.02f, 210.3f), V(7, 0.04f, 18), Shapes.Mat(Shapes.Hex("#E6EAF0"), 0.3f), "Sled lot");
            // The start and finish arch.
            var st = Mtn.PointAt(r, 4, out var sd);
            var ss = new Vector2(sd.y, -sd.x);
            foreach (int k in new[] { -1, 1 }) { var at = st + ss * 4.2f * k; Shapes.Box(g, V(at.x, 2, at.y), V(0.25f, 4, 0.25f), SkiDark, "Arch post"); }
            var arch = Shapes.Box(g, V(st.x, 4.1f, st.y), V(0.15f, 0.8f, 8.6f), SkiOrange, "Arch banner");
            arch.transform.rotation = Quaternion.LookRotation(new Vector3(ss.x, 0, ss.y)) * Quaternion.Euler(0, 90, 0);
            Sign(V(st.x, 5.0f, st.y), 0, "RIDGE RUN  ·  START / FINISH", "#F28C28", 6, 0.8f, g);
        }

        // ---------- Bridal Veil Falls and the Eagle Peak lookout ----------

        void HikeTrail()
        {
            var g = new GameObject("Bridal Veil Falls Trail").transform;
            g.SetParent(pineRoot, false);
            // The lookout sits on the highest ground near the end of the trail.
            Vector2 best = new Vector2(-1240, -405); float bh = -1;
            for (float x = -1300; x <= -1180; x += 5)
                for (float z = -460; z <= -345; z += 5)
                {
                    float h = G(x, z);
                    if (h > bh && Mtn.Slope(x, z) < 0.5f) { bh = h; best = new Vector2(x, z); }
                }
            var ctl = new List<Vector2> { new Vector2(-1262, -182), new Vector2(-1284, -228), new Vector2(-1310, -268), new Vector2(-1328, -306), new Vector2(-1305, -345) };
            var toPeak = best - ctl[ctl.Count - 1];
            ctl.Add(ctl[ctl.Count - 1] + toPeak * 0.5f + new Vector2(-toPeak.y, toPeak.x).normalized * 12);
            ctl.Add(best);
            FallsIndex = -1;
            HikePath.Clear();
            for (int i = 0; i + 1 < ctl.Count; i++)
            {
                Vector2 p0 = ctl[Mathf.Max(i - 1, 0)], p1 = ctl[i], p2 = ctl[i + 1], p3 = ctl[Mathf.Min(i + 2, ctl.Count - 1)];
                if (i == 3) FallsIndex = HikePath.Count;
                int n = Mathf.Max(2, Mathf.CeilToInt((p2 - p1).magnitude / 1.5f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    var q = 0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3);
                    HikePath.Add(V(q.x, G(q.x, q.y), q.y));
                }
            }
            HikePath.Add(V(best.x, G(best.x, best.y), best.y));
            LookoutIndex = HikePath.Count - 1;
            Trailhead = V(HikePath[0].x, 0, HikePath[0].z);
            // The tread: packed snow and dirt, 1.6 m wide, just above the ground.
            var mb = new MB();
            for (int i = 0; i + 1 < HikePath.Count; i++)
            {
                var a = HikePath[i]; var b = HikePath[i + 1];
                var d = b - a; d.y = 0; d.Normalize();
                var side = new Vector3(d.z, 0, -d.x) * 0.8f;
                Vector3 P(Vector3 p, Vector3 o) { var q = p + o; q.y = G(q.x, q.z) + 0.22f; return q; }
                mb.Quad(P(a, -side), P(a, side), P(b, side), P(b, -side));
            }
            Emit(mb, Shapes.Mat(Shapes.Hex("#B9AE9C"), 0.1f), "Trail tread", false, g);
            // Trailhead: a kiosk with the map and a sign.
            var th = Trailhead + V(4, 0, 2);
            Shapes.Box(g, th + V(0, 1.2f, 0), V(2.6f, 2.0f, 0.15f), PineTrim, "Kiosk board");
            Shapes.Box(g, th + V(0, 2.4f, 0), V(3.2f, 0.2f, 1.2f), Shapes.Mat(Shapes.Hex("#2F4F3E"), 0.3f), "Kiosk roof");
            Sign(th + V(0, 1.4f, 0.1f), 0, "BRIDAL VEIL FALLS  1.2 MI\nEAGLE PEAK LOOKOUT  2.1 MI", "#3E6B4F", 2.4f, 1.3f, g);
            // Trail blazes along the way.
            for (int i = 12; i < HikePath.Count - 6; i += 22)
            {
                var a = HikePath[i]; var b = HikePath[i + 1];
                var d = (b - a); d.y = 0; d.Normalize();
                var at = a + new Vector3(d.z, 0, -d.x) * 1.6f;
                at.y = G(at.x, at.z);
                Shapes.Box(g, at + V(0, 0.6f, 0), V(0.14f, 1.2f, 0.14f), PineTrim, "Trail post");
                Shapes.Box(g, at + V(0, 1.1f, 0), V(0.18f, 0.18f, 0.18f), Shapes.Mat(Shapes.Hex("#3E9AC8"), 0.4f), "Blaze");
            }
            Falls(g);
            Lookout(g);
        }

        void Falls(Transform g)
        {
            FallsView = HikePath[Mathf.Clamp(FallsIndex, 0, HikePath.Count - 1)];
            // Face the cliff uphill from the viewpoint.
            float gx = G(FallsView.x + 3, FallsView.z) - G(FallsView.x - 3, FallsView.z);
            float gz = G(FallsView.x, FallsView.z + 3) - G(FallsView.x, FallsView.z - 3);
            var up = new Vector3(gx, 0, gz);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.back;
            up.Normalize();
            var center = FallsView + up * 16;
            center.y = G(center.x, center.z) - 0.4f;
            var f = new GameObject("Bridal Veil Falls").transform; f.SetParent(g, false);
            f.position = center; f.rotation = Quaternion.LookRotation(-up);   // local +z looks back toward the viewpoint
            var rock = Shapes.Mat(Shapes.Hex("#6E6A66"), 0.15f);
            var dark = Shapes.Mat(Shapes.Hex("#57534F"), 0.15f);
            float hgt = 15;
            // A horseshoe of rock round a plunge pool.
            for (int k = -4; k <= 4; k++)
            {
                float a = k * 22 * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 8, 0, -Mathf.Cos(a) * 8);
                float h = hgt * (1 - Mathf.Abs(k) * 0.08f);
                var b = Shapes.Box(f, at + V(0, h / 2 - 1, 0), V(5.2f, h + 2, 3.5f), k % 2 == 0 ? rock : dark, "Cliff");
                b.transform.localRotation = Quaternion.Euler(0, -k * 22, (k * 7) % 5);
                Shapes.Box(f, at + V(0, h + 1.1f, 0), V(5.4f, 0.35f, 3.7f), PineSnow, "Snow on the rocks").transform.localRotation = Quaternion.Euler(0, -k * 22, 0);
            }
            foreach (var (x, z, s) in new[] { (-4.5f, 3.5f, 2.2f), (5, 2.5f, 1.8f), (3, 5.5f, 1.2f), (-2.5f, 6.5f, 1.4f) })
                Shapes.Ball(f, V(x, s * 0.3f, z), s, rock, "Boulder");
            // The pool and the falling water (Life scrolls it).
            var pool = Shapes.Cylinder(f, V(0, 0.25f, 0.5f), V(10, 0.05f, 7), Shapes.Mat(new Color(0.24f, 0.52f, 0.62f, 0.85f), 0.9f), "Plunge pool");
            var water = Shapes.Box(f, V(0, hgt / 2, -6.2f), V(2.6f, hgt, 0.2f), Shapes.Mat(new Color(0.86f, 0.93f, 0.98f, 0.82f), 0.85f), "Falling water");
            FallsWater = water.transform;
            Shapes.Box(f, V(0, hgt / 2, -6.05f), V(1.4f, hgt, 0.12f), Shapes.Glow(new Color(0.9f, 0.96f, 1f)), "Water sheen");
            // Icicles down the sides.
            for (int k = 0; k < 10; k++)
            {
                float x = (k < 5 ? -1 : 1) * (1.8f + (k % 5) * 0.45f);
                float l = 1.2f + (k * 37 % 10) * 0.25f;
                Shapes.Cylinder(f, V(x, hgt - l / 2, -6.0f), V(0.18f, l / 2, 0.18f), Shapes.Mat(new Color(0.85f, 0.94f, 1f, 0.9f), 0.9f), "Icicle");
            }
            FallsTop = f.TransformPoint(V(0, hgt, -6.2f));
            // A railing at the viewpoint and a bench.
            var vr = Quaternion.LookRotation(up);
            var rail = Shapes.Box(g, FallsView + up * 2.2f + V(0, 0.9f, 0), V(5, 0.1f, 0.1f), PineTrim, "View rail");
            rail.transform.rotation = vr;
            foreach (int s in new[] { -1, 0, 1 })
                Shapes.Box(g, FallsView + up * 2.2f + vr * V(s * 2.4f, 0, 0) + V(0, 0.45f, 0), V(0.12f, 0.9f, 0.12f), PineTrim, "Rail post");
            Sign(FallsView + up * 2.0f + vr * V(3.6f, 0, 0) + V(0, 1.3f, 0), Quaternion.LookRotation(-up).eulerAngles.y, "BRIDAL VEIL FALLS", "#3E6B4F", 2.6f, 0.6f, g);
        }

        void Lookout(Transform g)
        {
            var b = HikePath[LookoutIndex];
            var t = new GameObject("Eagle Peak lookout").transform; t.SetParent(g, false);
            t.position = b;
            const float h = 10;
            LookoutTower(b, h);
            LookoutTop = t.TransformPoint(V(1.2f, h + 0.1f, 0));
            Solids.Add(new Rect(b.x - 2.6f, b.z - 2.6f, 5.2f, 5.2f));
            var sign = HikePath[LookoutIndex - 6];
            Sign(sign + V(0, 1.6f, 0), Quaternion.LookRotation(b - sign).eulerAngles.y + 180, "EAGLE PEAK FIRE LOOKOUT", "#8C5E3C", 3.0f, 0.6f, g);
        }

        // ---------- Pine Hollow Campground ----------

        void PineCampground()
        {
            var g = new GameObject("Pine Hollow Campground").transform;
            g.SetParent(pineRoot, false);
            var c = Campground;
            Shapes.Box(g, V(c.center.x, 0.02f, c.center.y), V(c.width, 0.04f, 4), Surf.Get("gravel", "#A39A8C"), "Camp loop road");
            Sign(V(c.xMax + 1, 2.0f, c.yMax - 2), 90, "PINE HOLLOW CAMPGROUND", "#3E6B4F", 4.6f, 0.9f, g);
            Shapes.Box(g, V(c.xMax + 1, 1, c.yMax - 4.2f), V(0.2f, 2, 0.2f), PineTrim, "Sign post");
            Shapes.Box(g, V(c.xMax + 1, 1, c.yMax + 0.2f), V(0.2f, 2, 0.2f), PineTrim, "Sign post");
            var table = Look.Wood("#8C6A48", 0.6f);
            int site = 0;
            foreach (int row in new[] { -1, 1 })
                for (float x = c.xMin + 10; x < c.xMax - 6; x += 20, site++)
                {
                    var pad = V(x, 0, c.center.y + row * 15);
                    var ring = pad + V(4.5f, 0, -row * 3.2f); var tb = pad + V(-4.5f, 0, -row * 3.6f);
                    CampSiteLook(pad, row, site);
                    Sign(pad + V(-1, 0.6f, -row * 4.9f), row < 0 ? 0 : 180, "SITE " + (site + 1), "#5A3E2B", 0.9f, 0.4f, g);
                    // Other campers' tents at most sites, yours at site 1.
                    if (site == 0) { CampSite = pad; CampFireAt = ring; CampTable = tb; }
                    else if (site % 2 == 0 || site == 3) Tent(g, pad, row < 0 ? 0 : 180, site % 3 == 0 ? "#E2463F" : site % 3 == 1 ? "#3E9E5C" : "#F2C230");
                }
            CampTent = Tent(g, CampSite, 0, "#2D6CDF");
            CampTent.SetActive(false);
            // Your fire: logs, and flames that light when you light it.
            for (int k = 0; k < 3; k++)
            {
                var log = Shapes.Cylinder(g, CampFireAt + V(0, 0.18f, 0), V(0.2f, 0.45f, 0.2f), PineTrim, "Firewood");
                log.transform.rotation = Quaternion.Euler(70, k * 60, 0);
            }
            CampFire = new GameObject("Campfire");
            CampFire.transform.SetParent(g, false);
            CampFire.transform.position = CampFireAt;
            Shapes.Pill(CampFire.transform, CampFireAt + V(0, 0.55f, 0), V(0.55f, 0.6f, 0.55f), Shapes.Glow(Shapes.Hex("#FF7A1E")), "Flame");
            Shapes.Pill(CampFire.transform, CampFireAt + V(0, 0.75f, 0), V(0.3f, 0.45f, 0.3f), Shapes.Glow(Shapes.Hex("#FFD36B")), "Flame core");
            var light = new GameObject("Fire light").AddComponent<Light>();
            light.transform.SetParent(CampFire.transform, false);
            light.transform.position = CampFireAt + V(0, 1.2f, 0);
            light.type = LightType.Point; light.range = 9; light.intensity = 2.2f; light.color = Shapes.Hex("#FF9A4A");
            CampFire.SetActive(false);
            // An outhouse and a bear box.
            var oh = V(c.xMin + 2, 0, c.yMin + 2);
            Shapes.Box(g, oh + V(0, 1.2f, 0), V(1.6f, 2.4f, 1.6f), Look.Wood("#7A5236", 0.6f), "Outhouse");
            Shapes.Box(g, oh + V(0, 2.5f, 0), V(1.9f, 0.15f, 1.9f), Shapes.Mat(Shapes.Hex("#2F4F3E"), 0.3f), "Outhouse roof");
            Solids.Add(new Rect(oh.x - 0.9f, oh.z - 0.9f, 1.8f, 1.8f));
            var bb = CampTable + V(-2.2f, 0, 0);
            Shapes.Box(g, bb + V(0, 0.5f, 0), V(1.4f, 1.0f, 0.8f), SkiSteel, "Bear box");
            Map.Add((Rect.MinMaxRect(c.xMin, c.yMin, c.xMax, c.yMax), Shapes.Hex("#CFE0CF"), 2));
        }

        GameObject Tent(Transform g, Vector3 at, float yaw, string hex)
        {
            var t = new GameObject("Tent").transform; t.SetParent(g, false);
            t.position = at; t.rotation = Quaternion.Euler(0, yaw, 0);
            var cloth = Shapes.Mat(Shapes.Hex(hex), 0.3f);
            var mb = new MB();
            float w = 1.4f, l = 1.6f, h = 1.6f;
            // Built in the tent's own space, so hiding the tent hides all of it.
            mb.Wall(V(-w, 0, -l), V(0, h, -l), V(0, h, l), V(-w, 0, l));
            mb.Wall(V(w, 0, -l), V(0, h, -l), V(0, h, l), V(w, 0, l));
            mb.Wall(V(-w, 0, -l), V(0, h, -l), V(w, 0, -l), V(w, 0, -l));
            Emit(mb, cloth, "Tent fly", true, t);
            var door = new MB();
            door.Wall(V(-w * 0.55f, 0, l), V(0, h * 0.85f, l), V(w * 0.55f, 0, l), V(w * 0.55f, 0, l));
            Emit(door, Shapes.Mat(Shapes.Hex("#20242C"), 0.2f), "Tent door", false, t);
            Shapes.Box(t, V(0, h, 0), V(0.06f, 0.06f, l * 2 + 0.2f), SkiSteel, "Ridge pole");
            foreach (var p in new[] { V(-w, 0.1f, -l), V(w, 0.1f, -l), V(-w, 0.1f, l), V(w, 0.1f, l) })
                Shapes.Cylinder(t, p, V(0.03f, 0.1f, 0.03f), SkiSteel, "Stake");
            return t.gameObject;
        }
    }
}
