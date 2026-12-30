using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple's airfield: three runways that never cross (one along the north fence, one down each side),
    /// hangars and cargo at the ends of the concourses, and jets that land, roll between the
    /// concourses and take off again all day.
    public partial class Town
    {
        public const float SideW = -101, SideE = 701, SideS = 828, SideN = 1184;

        /// A runway running north-south at x.
        void SideRunway(Kit k, float x, string south, string north)
        {
            var tarmac = Look.Asphalt(); var paint = Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f); var white = Shapes.Glow(Shapes.Hex("#FFF1C9")); float half = RunwayWidth / 2, mid = (SideS + SideN) / 2, len = SideN - SideS;
            var r = Rect.MinMaxRect(x - half, SideS, x + half, SideN); k.Ground(tarmac, r, 0.085f, 0.25f); Map.Add((r, Shapes.Hex("#555A63"), 2));
            foreach (int s in new[] { -1, 1 }) { k.Box(paint, V(x + s * (half - 1.2f), 0.13f, mid), V(0.9f, 0.01f, len - 4), 0, 0.5f); for (float z = SideS; z <= SideN; z += 30) k.Box(white, V(x + s * (half + 1.2f), 0.25f, z), V(0.25f, 0.35f, 0.25f), 0, 0.5f); }
            for (float z = SideS + 66; z < SideN - 60; z += 42) k.Box(paint, V(x, 0.13f, z), V(0.9f, 0.01f, 26), 0, 0.5f);
            foreach (var (z0, d, text, yaw) in new[] { (SideS, 1f, south, 0f), (SideN, -1f, north, 180f) })
            {
                for (int i = 0; i < 11; i++) if (i != 5) k.Box(paint, V(x - 17.5f + i * 3.5f, 0.13f, z0 + d * 14), V(1.8f, 0.01f, 24), 0, 0.5f);
                foreach (var dx in new[] { -8, 8 }) k.Box(paint, V(x + dx, 0.13f, z0 + d * 92), V(4.5f, 0.01f, 30), 0, 0.5f);
                RunwayNumbers(x, yaw, text, z0 + d * 40);
            }
            // Its links to the taxiway beside it.
            float tx = x < 300 ? -48 : 648; var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f);
            foreach (var z in new[] { SideS + 12, SideN - 14 }) { k.Ground(tarmac, Rect.MinMaxRect(Mathf.Min(x, tx), z - 10, Mathf.Max(x, tx), z + 10), 0.09f, 0.25f); k.Box(yellow, V((x + tx) / 2, 0.13f, z), V(Mathf.Abs(x - tx), 0.01f, 0.35f), 0, 0.5f); for (int i = 0; i < 4; i++) k.Box(yellow, V(x + (x < 300 ? 1 : -1) * (half + 4 + i * 0.6f), 0.13f, z), V(0.25f, 0.01f, 18), 0, 0.5f); }
        }

        void Airfield(Kit k)
        {
            SideRunway(k, SideW, "35L", "17R"); SideRunway(k, SideE, "35R", "17L");
            Tower(k, TowerAt);
            AirfieldLights(k);
            // East end: Maple Air's maintenance bay and cargo, with its truck yard behind (TownCargo.cs).
            MapleHangar(); Hangar(k, V(606, 0, 1010), "SKY CARGO", 90); Hangar(k, V(606, 0, 1138), "SKY CARGO  ·  SORTING", 90);
            // West end: the private jets, Skyline's hangar, and the fire station.
            Hangar(k, V(-5, 0, 881), "SUMMIT PRIVATE AVIATION", 270); Hangar(k, V(-5, 0, 1010), "SKYLINE  ·  HANGAR 2", 270);
            FireStation(k, V(0, 0, 1138));
            CargoYard(k, Rect.MinMaxRect(30, 968, 64, 1052));
            CargoYard(k, Rect.MinMaxRect(30, 846, 92, 908));
            // Windsocks, and the radar turning by the tower (AirTraffic turns it).
            foreach (var p in new[] { V(-60, 0, 1204), V(662, 0, 1204), V(-66, 0, 1000) }) { k.Cyl(Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f), p, 0.08f, 6, 6); }
            k.Cyl(Steel, V(540, 0, 1140), 0.9f, 14, 10, true, 0.5f, 0.6f);
        }

        /// Stacks of air-cargo cans, pallets under nets, dollies and forklifts.
        void CargoYard(Kit k, Rect r)
        {
            var rng = new System.Random((int)r.x * 3 + (int)r.y); string[] cans = { "#B8BEC6", "#C7CCD3", "#8FA3B5", "#D9A441", "#A8443A", "#3E6B8A" }; var net = Shapes.Mat(Shapes.Hex("#4A515C"), 0.3f); var tyre = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f); var box = Shapes.Mat(Shapes.Hex("#B98A5E"), 0.1f);
            for (float x = r.xMin + 3; x < r.xMax - 2; x += 6.2f)
                for (float z = r.yMin + 3; z < r.yMax - 2; z += 7.5f)
                {
                    int what = rng.Next(6); var at = V(x, 0.05f, z); if (what <= 3) Solids.Add(Rect.MinMaxRect(x - 1.5f, z - 1.6f, x + 1.5f, z + 1.6f)); else if (what == 4) Solids.Add(Rect.MinMaxRect(x - 0.65f, z - 1.05f, x + 0.65f, z + 1.3f));
                    if (what < 3) for (int up = 0; up <= rng.Next(2); up++) { var c = Shapes.Mat(Shapes.Hex(cans[rng.Next(cans.Length)]), 0.5f); k.Block(c, at + V(0, up * 2.3f, 0), V(3.0f, 2.2f, 3.2f), 0, 0.5f); for (int q = -1; q <= 1; q++) k.Box(net, at + V(q * 0.9f, up * 2.3f + 1.1f, -1.63f), V(0.06f, 2.1f, 0.04f), 0, 0.5f); k.Box(net, at + V(0, up * 2.3f + 1.1f, -1.63f), V(2.9f, 0.06f, 0.04f), 0, 0.5f); }
                    else if (what == 3) { k.Block(net, at, V(3, 0.2f, 3.4f), 0, 0.5f); for (int b = 0; b < 8; b++) k.Block(box, at + V(-0.9f + (b % 3) * 0.9f, 0.2f + b / 6 * 0.8f, -1 + (b / 3 % 2) * 1.6f), V(0.85f, 0.8f, 1.3f), rng.Next(-5, 5), 0.5f); }
                    else if (what == 4)
                    {
                        var y = Shapes.Mat(Shapes.Hex("#F0B429"), 0.4f); k.Block(y, at + V(0, 0.35f, 0), V(1.3f, 0.9f, 2.1f), 0, 0.5f); foreach (var dx in new[] { -0.55f, 0.55f }) { k.Box(net, at + V(dx, 1.8f, 1.2f), V(0.1f, 3.2f, 0.12f), 0, 0.5f); k.Box(net, at + V(dx * 0.7f, 0.25f, 1.9f), V(0.14f, 0.06f, 1.3f), 0, 0.5f); foreach (var dz in new[] { -0.7f, 0.8f }) k.Tube(tyre, at + V(dx * 1.3f - 0.1f, 0.35f, dz), at + V(dx * 1.3f + 0.1f, 0.35f, dz), 0.35f, 10); }
                        foreach (var dx in new[] { -0.55f, 0.55f }) foreach (var dz in new[] { -0.8f, 0.6f }) k.Box(net, at + V(dx, 1.7f, dz), V(0.07f, 1.1f, 0.07f), 0, 0.5f); k.Box(y, at + V(0, 2.25f, -0.1f), V(1.3f, 0.08f, 1.6f), 0, 0.5f);
                    }
                }
        }
    }

    /// Keeps the airfield moving while you're near enough to see it: four jets, a minute apart, each
    /// landing on the west runway, rolling between the concourses (or under the footbridge), waiting its
    /// turn, and taking off from the east runway over the parking lots. Tugs run baggage between gates.
    public class AirTraffic : MonoBehaviour
    {
        struct Mark { public Vector3 At; public float Yaw, Pitch; }
        class Tug { public Transform T; public Vector3[] Way; public float D; }
        const float Tick = 0.25f, Gap = 60; const int Jets = 4;
        static readonly float[] Lanes = { 826, 937, 1083 };

        readonly float[] lands = new float[3], rolls = new float[3]; readonly AudioSource[] roar = new AudioSource[Jets]; readonly float[] was = new float[Jets];
        readonly List<Mark>[] routes = new List<Mark>[3];
        readonly Transform[] jets = new Transform[Jets]; readonly List<Tug> tugs = new List<Tug>(); Transform radar; float clock = 60; bool shown = true;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public void Begin()
        {
            for (int i = 0; i < 3; i++)
            {
                var r = routes[i] = Route(Lanes[i]);
                lands[i] = r.FindIndex(m => m.At.y < 0.1f) * Tick;
                for (int q = r.Count - 2; q > 0; q--) if ((r[q + 1].At - r[q].At).sqrMagnitude < 0.0001f) { rolls[i] = q * Tick; break; }
            }
            var paints = new[] { Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.Nordvind };
            for (int i = 0; i < Jets; i++) { var k = new Kit(); Town.FarJet(k, Vector3.zero, 0, paints[i]); k.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), V(0, 6.2f, 0), V(0.3f, 0.3f, 0.3f), 0, 0.5f); foreach (var x in new[] { -1.4f, 1.4f }) k.Box(Shapes.Glow(Shapes.Hex("#FFFBE8")), V(x, 3.0f, 5.4f), V(0.35f, 0.3f, 0.1f), 0, 0.5f); jets[i] = k.Build(transform, "Moving jet", false).transform; }
            for (int i = 0; i < Jets; i++) { var s = roar[i] = jets[i].gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1; s.dopplerLevel = 0.4f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 45; s.maxDistance = 750; s.volume = 0.85f; was[i] = -1; }
            var d = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#D9DCE1"), 0.4f); d.Box(steel, V(0, 1.2f, 0), V(7, 2.2f, 0.3f), 0, 0.5f); d.Box(steel, V(0, 0.6f, -0.8f), V(0.5f, 0.5f, 1.6f), 0, 0.5f); radar = d.Build(transform, "Radar", false).transform; radar.position = V(540, 14, 1140);
            for (int i = 0; i < 4; i++)
            {
                var k = new Kit(); Town.Train(k, i); float z = i < 2 ? 878.4f : 993.8f, x0 = 118 + i % 2 * 180, x1 = x0 + 170;
                tugs.Add(new Tug { T = k.Build(transform, "Baggage tug", false).transform, Way = new[] { V(x0, 0.06f, z), V(x1, 0.06f, z), V(x1, 0.06f, z + 1.8f), V(x0, 0.06f, z + 1.8f) }, D = i * 170 });
            }
        }

        /// Where a jet is every quarter second, from the approach to gone.
        static List<Mark> Route(float lane)
        {
            var marks = new List<Mark>(); const float north = Town.SideN - 14, west = -48, east = 648, taxi = 12;
            // In over the prairie, down onto the west runway, and brake.
            float z = Town.SideS + 40 - 62 * 16, v = 62;
            while (z < north - 24) { float gap = Town.SideS + 40 - z; if (gap < 0) v = Mathf.Max(taxi, Mathf.Sqrt(Mathf.Max(0, 62 * 62 - 2 * 6.8f * -gap))); marks.Add(new Mark { At = V(Town.SideW, Mathf.Max(0.09f, gap > 60 ? 2.2f + (gap - 60) * 0.075f : gap * gap * 0.0006f), z), Pitch = gap > 60 ? 3 : Mathf.Clamp(gap * 0.1f, 0, 6) }); z += v * Tick; }
            // Taxi: off the runway, down to the lane, across, and up to the hold line of the east runway.
            var turns = new[] { V(Town.SideW, 0, north - 24), V(Town.SideW, 0, north), V(west, 0, north), V(west, 0, lane), V(east, 0, lane), V(east, 0, north), V(Town.SideE - 28, 0, north) };
            Rounded(marks, turns, taxi);
            float roll = (north - lane) * 2; int wait = Mathf.RoundToInt(((north - Lanes[0]) * 2 - roll) / taxi / Tick) + 16; var hold = marks[marks.Count - 1]; for (int i = 0; i < wait; i++) marks.Add(hold);
            Rounded(marks, new[] { hold.At, V(Town.SideE, 0, north), V(Town.SideE, 0, north - 34) }, 8);
            for (int i = 0; i < 12; i++) marks.Add(marks[marks.Count - 1]);
            // Takeoff to the south, over the lots.
            z = north - 34; v = 0; float y = 0.09f, pitch = 0;
            while (z > 60) { v = Mathf.Min(78, v + 7.4f * Tick); z -= v * Tick; if (v > 60) { pitch = Mathf.Min(12, pitch + 5 * Tick); y += v * Mathf.Sin(pitch * Mathf.Deg2Rad) * Tick; } marks.Add(new Mark { At = V(Town.SideE, y, z), Pitch = pitch }); }
            // Point each one the way it's going.
            float yaw = 0;
            for (int i = 0; i < marks.Count; i++) { var a = marks[Mathf.Max(0, i - 2)].At; var b = marks[Mathf.Min(marks.Count - 1, i + 2)].At; var g = V(b.x - a.x, 0, b.z - a.z); if (g.sqrMagnitude > 0.5f) yaw = Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg; var m = marks[i]; m.Yaw = yaw; marks[i] = m; }
            return marks;
        }

        /// Along the corners at a steady speed, cutting each one with a curve.
        static void Rounded(List<Mark> marks, Vector3[] p, float speed)
        {
            var pts = new List<Vector3> { p[0] };
            for (int i = 1; i < p.Length - 1; i++)
            {
                float r = Mathf.Min(22, Mathf.Min((p[i] - p[i - 1]).magnitude, (p[i + 1] - p[i]).magnitude) * 0.5f); var a = p[i] + (p[i - 1] - p[i]).normalized * r; var b = p[i] + (p[i + 1] - p[i]).normalized * r;
                for (int s = 0; s <= 10; s++) { float t = s / 10f; pts.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], t), Vector3.Lerp(p[i], b, t), t)); }
            }
            pts.Add(p[p.Length - 1]); float left = speed * Tick;
            for (int i = 1; i < pts.Count; i++) { var a = pts[i - 1]; float len = (pts[i] - a).magnitude, d = left; while (d <= len) { var q = Vector3.Lerp(a, pts[i], d / len); q.y = 0.09f; marks.Add(new Mark { At = q }); d += speed * Tick; } left = d - len; }
        }

        /// Where a jet on this lane is, t seconds into its visit. False while it is away.
        public bool Where(int lane, float t, out Vector3 at, out Quaternion rot)
        {
            var r = routes[lane]; int i = Mathf.FloorToInt(t / Tick); at = Vector3.zero; rot = Quaternion.identity;
            if (i < 0 || i >= r.Count - 1) return false;
            float f = t / Tick - i; at = Vector3.Lerp(r[i].At, r[i + 1].At, f); rot = Quaternion.Euler(-Mathf.Lerp(r[i].Pitch, r[i + 1].Pitch, f), Mathf.LerpAngle(r[i].Yaw, r[i + 1].Yaw, f), 0);
            return true;
        }

        /// The black jet is out (LifeHangar.cs).
        public static bool Hold;

        int LaneOf(int jet, int visit) => ((visit * Jets + jet) % 3 + 3) % 3;

        /// Seconds until the next wheels touch the west runway.
        public float NextTouchdown()
        {
            float best = 999;
            for (int i = 0; i < Jets; i++) for (int ahead = 0; ahead < 2; ahead++) { float t = clock - i * Gap; int visit = Mathf.FloorToInt(t / (Jets * Gap)) + ahead; float left = lands[LaneOf(i, visit)] - (t - visit * Jets * Gap); if (left > 0) best = Mathf.Min(best, left); }
            return best;
        }

        /// The recording builds for a while before the engines pass you, so it starts a little way in.
        void Roar(int i, float t, int lane)
        {
            float roll = rolls[lane];
            if (was[i] >= 0 && was[i] < roll && t >= roll && jets[i].gameObject.activeInHierarchy)
            {
                if (roar[i].clip == null) roar[i].clip = AirSounds.Clip("takeoff");
                roar[i].time = 9; roar[i].Play();
            }
            was[i] = t;
        }

        void Update()
        {
            var cam = Camera.main; var me = cam != null ? cam.transform.position : Avatar.Player != null ? Avatar.Player.position : Vector3.zero;
            bool near = Abroad.Here == null && Mathf.Abs(me.x - 300) < 1000 && me.z > -100 && me.z < 1900;
            if (near != shown) { shown = near; foreach (Transform c in transform) c.gameObject.SetActive(near); }
            clock += Time.deltaTime;
            if (!near) return;
            // Something that isn't on any schedule has the west runway: the tower holds everybody else a long way out.
            if (Hold) { clock = 0; for (int i = 0; i < Jets; i++) { if (jets[i].gameObject.activeSelf) jets[i].gameObject.SetActive(false); was[i] = -1; } radar.Rotate(0, Time.deltaTime * 60, 0); return; }
            // Each jet flies a visit, then comes back four slots later on another lane.
            const float round = Jets * Gap;
            for (int i = 0; i < Jets; i++)
            {
                float t = clock - i * Gap; int visit = Mathf.FloorToInt(t / round); int lane = LaneOf(i, visit); float mine = t - visit * round; bool on = Where(lane, mine, out var at, out var rot);
                if (jets[i].gameObject.activeSelf != on) jets[i].gameObject.SetActive(on);
                if (on) jets[i].SetPositionAndRotation(at, rot);
                Roar(i, on ? mine : -1, lane);
            }
            radar.Rotate(0, Time.deltaTime * 60, 0);
            foreach (var g in tugs)
            {
                g.D += Time.deltaTime * 5; float d = g.D; int s = 0; float len;
                while (d > (len = (g.Way[(s + 1) % 4] - g.Way[s]).magnitude)) { d -= len; s = (s + 1) % 4; }
                var dir = (g.Way[(s + 1) % 4] - g.Way[s]) / len; g.T.position = g.Way[s] + dir * d; g.T.rotation = Quaternion.Slerp(g.T.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 3);
            }
        }
    }
}
