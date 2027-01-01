using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A ride out West that runs by itself with other people on it, and takes you along when you walk in at its gate (LifeWestRides.cs).
    public class WestRide
    {
        public string Name; public int Price = 12; public RailCurve Rail; public Transform Root; public Vector3 Gate, Exit, Seat = new Vector3(-0.31f, 0.78f, 0.3f); public float Gap = 2.8f, Eye = 1.62f, Ahead = 0.2f; public List<Transform> Cars = new List<Transform>(); public bool Ridden, Wet; public float Run;
        /// A drop tower has no rails: how high its ring goes.
        public float Tower; public Vector3 Foot; public const float Low = 1.3f, Brake = 16, Fall = 8.8f, UpTime = 14, Hold = 3.2f;
        /// A swing ride: how long it turns, its foot in Foot, its turning crown, and every chair in Cars.
        public float Swing; public Transform Crown; public const float Chain = 6, Arm = 5, Spin = 2160f / 33, Warm = 11;
        public bool Timed => Tower > 0 || Swing > 0;
        /// Degrees a second, and degrees turned, at a moment of the ride.
        float Turn(float t) => Spin * Mathf.Clamp01(Mathf.Min(t, Swing - 2 - t) / Warm);
        float Turned(float t) { float w = Swing - 2 - Warm; t = Mathf.Clamp(t, 0, Swing - 2); if (t < Warm) return Spin * t * t / (2 * Warm); if (t < w) return Spin * (t - Warm / 2); float u = Swing - 2 - t; return Spin * (w - Warm / 2) + Spin * (Warm / 2) - Spin * u * u / (2 * Warm); }
        float wait = 5;
        float DropTime => Mathf.Sqrt(2 * (Tower - Brake) / Fall);
        float StopTime => 2 * (Brake - Low) / (DropTime * Fall);
        /// Metres of rail, or seconds on the tower.
        public float Length => Swing > 0 ? Swing : Tower > 0 ? UpTime + Hold + DropTime + StopTime + 1.6f : Rail.Length;
        public float Advance(float run, float dt) => Timed ? run + dt : Rail.Advance(run, dt);
        public float High(float t)
        {
            if (t < UpTime) return Mathf.Lerp(Low, Tower, Mathf.SmoothStep(0, 1, t / UpTime)); t -= UpTime; if (t < Hold) return Tower; t -= Hold; if (t < DropTime) return Tower - Fall * t * t / 2; t -= DropTime; float v = DropTime * Fall, a = v / StopTime; return t < StopTime ? Brake - v * t + a * t * t / 2 : Low;
        }
        public float Speed(float run) => Swing > 0 ? Turn(run) * Mathf.Deg2Rad * 9.2f : Tower > 0 ? Mathf.Abs(High(run + 0.05f) - High(run - 0.05f)) * 10 : Rail.Speed(run);
        /// Over the top, when hands go up.
        public float Top => Swing > 0 ? Warm : Tower > 0 ? UpTime + Hold : Rail.Lift;
        public void Place(float run)
        {
            if (Swing > 0)
            {
                // Chairs hang straight out along the pull of the turn.
                float w = Turn(run) * Mathf.Deg2Rad, lean = Mathf.Atan(w * w * 9.2f / 9.81f), up = 6.7f + 4.6f * Mathf.SmoothStep(0, 1, Mathf.Min(run, Swing - 2 - run) / 9), turned = Turned(run); if (Crown != null) { Crown.localPosition = Foot + Vector3.up * up; Crown.localRotation = Quaternion.Euler(0, turned, 0); }
                for (int i = 0; i < Cars.Count; i++) { if (Cars[i] == null) return; var q = Quaternion.Euler(0, turned + i * 360f / Cars.Count, 0); var hang = Quaternion.AngleAxis(lean * Mathf.Rad2Deg, Vector3.forward); Cars[i].localPosition = Foot + Vector3.up * up + q * (Vector3.right * Arm + hang * Vector3.down * Chain); Cars[i].localRotation = q * hang * Quaternion.Euler(0, 180, 0); }
                return;
            }
            if (Tower > 0) { if (Cars.Count > 0 && Cars[0] != null) { Cars[0].localPosition = Foot + Vector3.up * High(run); Cars[0].localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 1, run / UpTime) * 200, 0); } return; }
            for (int i = 0; i < Cars.Count; i++) { if (Cars[i] == null) return; Rail.Pose(run - i * Gap, out var at, out var f, out var u); Cars[i].localPosition = at; Cars[i].localRotation = Quaternion.LookRotation(f, u); }
        }
        public void Tick()
        {
            if (Ridden || Root == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); if (wait > 0) { wait -= dt; return; } Run = Advance(Run, dt); if (Run >= Length - 0.1f) Rest(13); Place(Run);
        }
        /// Back in the station, doors open.
        public void Rest(float secs) { Run = 0; wait = secs; Ridden = false; Place(0); }
    }

    public partial class Town
    {
        public static readonly List<WestRide> Rides = new List<WestRide>();
        /// Puts a ride to work in the piece being built.
        void OpenRide(WestRide r) { Rides.RemoveAll(q => q.Root == null || q.Name == r.Name); r.Root = root; r.Place(0); Rides.Add(r); parcel.Ticks.Add(t => r.Tick()); }

        /// The way in: two posts with the ride's name and price over them, rails to stand in line by. Walk through and you're on.
        void RideGate(Kit k, Kit lit, Vector3 at, float yaw, string name, string hex, float wide = 4.4f)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var main = Pt(hex, 0.45f); var gold = Pt("#D9B24A", 0.8f); foreach (int e in new[] { -1, 1 }) { k.Tube(main, P(e * 1.3f, 0, 0), P(e * 1.3f, 3.5f, 0), 0.13f, 10); k.Dome(gold, P(e * 1.3f, 3.5f, 0), 0.2f, 0.26f, 10, 4); var s = P(e * 1.3f, 0, 0); Spot(s, 0.14f); for (int i = 0; i <= 4; i++) { var c = P(e * 1.3f, 0, 0.6f + i * 1.1f); k.Tube(gold, c, c + Vector3.up, 0.035f, 7); Spot(c, 0.06f); if (i > 0) foreach (float y in new[] { 0.5f, 0.97f }) k.Tube(gold, c + Vector3.up * y, P(e * 1.3f, y, 0.6f + (i - 1) * 1.1f), 0.025f, 5, false); } var u = P(e * 1.3f, 0, 0.5f); var w = P(e * 1.3f, 0, 5.1f); Solids.Add(Rect.MinMaxRect(Mathf.Min(u.x, w.x) - 0.05f, Mathf.Min(u.z, w.z) - 0.05f, Mathf.Max(u.x, w.x) + 0.05f, Mathf.Max(u.z, w.z) + 0.05f)); SeatAt(P(e * 1.9f, 0.02f, 1.6f + e * 0.7f), yaw + 180, Rest.Stand); }
            k.Box(main, P(0, 3, 0), V(wide, 0.95f, 0.16f), yaw, 0.5f, true, true); Sign(P(0, 3.12f, 0.1f), yaw, name, hex, wide - 0.5f, 0.5f, root); Sign(P(0, 2.72f, 0.1f), yaw, "$12", hex, 0.8f, 0.24f, root); for (int i = 0; i < 9; i++) foreach (float y in new[] { 2.5f, 3.5f }) lit.Dome(Shapes.Glow(Shapes.Hex("#FFE2A0")), P((i / 8f - 0.5f) * (wide - 0.2f), y, 0.09f), 0.06f, 0.08f, 6, 2);
        }

        /// Somebody along for the ride. arms: up in the air, or holding on.
        static void Rider(Kit w, Vector3 at, int s, bool arms)
        {
            string[] tops = { "#2F6FB8", "#E2A83A", "#3F8A5A", "#F1ECE0", "#8E4F9A", "#C8372D" }, skins = { "#8D5A3C", "#E0B08C", "#C68A5E", "#F0C8A8" }, hair = { "#2B1D14", "#6B4426", "#C9A25A" }; var top = Pt(tops[s % 6], 0.1f); var skin = Pt(skins[s % 4], 0.2f);
            w.Tube(top, at, at + V(0, 0.55f, 0.03f), 0.19f, 8, true, 0.17f); w.Dome(skin, at + V(0, 0.62f, 0.05f), 0.13f, 0.27f, 9, 4); w.Dome(Pt(hair[s % 3], 0.2f), at + V(0, 0.73f, 0.02f), 0.145f, 0.18f, 9, 3); foreach (int f in new[] { -1, 1 }) { var sh = at + V(f * 0.18f, 0.5f, 0.05f); w.Tube(skin, sh, arms ? sh + V(f * 0.08f, 0.62f, 0.12f) : V(sh.x, at.y + 0.25f, at.z + 0.45f), 0.05f, 6); }
        }

        public enum RideCar { Wood, Steel, Log }
        /// The cars of a train. The first row of the first one stays free: it's yours.
        IEnumerator RideTrain(WestRide r, RideCar kind, int many, string hexA, string hexB)
        {
            var a = Pt(hexA, 0.55f); var b = Pt(hexB, 0.45f); var dark = Pt("#23262A", 0.4f); var gold = Pt("#E2B33A", 0.6f); for (int c = 0; c < many; c++)
            {
                var g = new GameObject("Ride car").transform; g.SetParent(root, false); var w = new Kit { Chart = true };
                if (kind == RideCar.Log)
                {
                    var bark = Sf("timber", hexA); var inside = Sf("timber", "#C79A62"); w.Tube(bark, V(0, 0.18f, -1.7f), V(0, 0.18f, 1.7f), 0.52f, 12); w.Dome(bark, V(0, 0.1f, 1.65f), 0.5f, 0.45f, 10, 3); foreach (int e in new[] { -1, 1 }) { w.Box(bark, V(e * 0.47f, 0.62f, 0), V(0.12f, 0.5f, 3.4f), 0, 0.5f, true, true); w.Box(inside, V(0, 0.6f, e * 1.66f), V(0.95f, 0.5f, 0.12f), 0, 0.5f, true, true); w.Cyl(inside, V(e * 0.36f, 0.1f, 1.76f), 0.02f, 0.02f, 6); } for (int i = 0; i < 4; i++) if (c > 0 || i < 3) Rider(w, V(0, 0.62f, -1.2f + i * 0.72f), c * 4 + i, i % 2 == 0);
                }
                else
                {
                    bool steel = kind == RideCar.Steel; if (steel) { w.Box(a, V(0, 0.42f, 0), V(1.5f, 0.34f, 2.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { w.Tube(b, V(e * 0.74f, 0.58f, -1.15f), V(e * 0.74f, 0.58f, 1.15f), 0.13f, 8); w.Tube(dark, V(e * 0.5f, 0.1f, -0.8f), V(e * 0.5f, 0.1f, 0.8f), 0.14f, 8); } if (c == 0) { w.Dome(a, V(0, 0.25f, 1.15f), 0.72f, 0.6f, 14, 4); w.Tube(a, V(0, 0.5f, 1.2f), V(0, 0.32f, 2), 0.4f, 12, true, 0.08f); } }
                    else { w.Box(c % 2 == 0 ? a : b, V(0, 0.55f, 0), V(1.35f, 0.6f, 2.5f), 0, 0.5f, true, true); w.Box(gold, V(0, 0.86f, 0), V(1.4f, 0.06f, 2.55f), 0, 0.5f, true, true); if (c == 0) w.Dome(a, V(0, 0.3f, 1.2f), 0.66f, 0.75f, 12, 4); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -0.8f, 0.8f }) w.Tube(dark, V(e * 0.5f, 0.2f, z), V(e * 0.6f, 0.2f, z), 0.2f, 10); }
                    foreach (float z in new[] { -0.75f, 0.45f }) { w.Box(dark, V(0, 1.05f, z - 0.42f), V(1.2f, 0.75f, 0.12f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { int s = c * 4 + (z > 0 ? 2 : 0) + (e + 1) / 2; if (steel) foreach (int f in new[] { -1, 1 }) { w.Tube(b, V(e * 0.31f + f * 0.14f, 1.5f, z - 0.34f), V(e * 0.31f + f * 0.14f, 1.38f, z + 0.1f), 0.05f, 6); if (c > 0 || z < 0) w.Tube(b, V(e * 0.31f + f * 0.14f, 1.38f, z + 0.1f), V(e * 0.31f + f * 0.1f, 0.95f, z + 0.16f), 0.05f, 6); } if (c > 0 || z < 0) Rider(w, V(e * 0.31f, 0.8f, z - 0.15f), s, s % 3 != 2); } }
                }
                w.Build(g, "Car", true, true); r.Cars.Add(g); yield return null;
            }
        }

        /// Timber track on its forest of crossed boards: a bent every few metres, each as tall as the track is there.
        IEnumerator WoodTrack(Kit k, RailCurve line, string hex, string railHex)
        {
            var wood = Pt(hex, 0.2f); var rail = Pt(railHex, 0.45f); var tie = Pt("#B9A587", 0.1f); yield return null; var spots = new List<(float s, Vector3 p, Vector3 f, Vector3 u)>(line.Every(1.7f)); int n = spots.Count; Vector3 Off(int i, float side, float up) { var q = spots[i % n]; return q.p + Vector3.Cross(q.u, q.f) * side + q.u * up; } Vector3 Flat(int i) { var f = spots[i % n].f; f.y = 0; f.Normalize(); return V(f.z, 0, -f.x); }
            var stands = new bool[n]; for (int i = 0; i < n; i += 3) { stands[i] = !line.TrackBelow(spots[i].p, spots[i].s, 2.9f); if (Pace.Long) yield return null; }
            for (int i = 0; i < n; i++)
            {
                if (Pace.Long) yield return null; int j = i + 1; foreach (int e in new[] { -1, 1 }) { k.Tube(rail, Off(i, e * 0.55f, 0), Off(j, e * 0.55f, 0), 0.07f, 4, false); k.Tube(wood, Off(i, e * 1.35f, 0.75f), Off(j, e * 1.35f, 0.75f), 0.035f, 3, false); k.Tube(wood, Off(i, e * 0.75f, -0.3f), Off(j, e * 0.75f, -0.3f), 0.12f, 4, false); } var at = spots[i]; k.Box(tie, at.p - at.u * 0.13f, V(2.7f, 0.09f, 0.28f), Quaternion.LookRotation(at.f, at.u), Vector2.one, true, true);
                if (i % 3 != 0) continue; foreach (int e in new[] { -1, 1 }) k.Tube(wood, Off(i, e * 1.35f, -0.1f), Off(i, e * 1.35f, 0.75f), 0.035f, 3, false); float High(int q) => spots[q % n].p.y - 0.4f - Mathf.Abs(Vector3.Cross(spots[q % n].u, spots[q % n].f).y) * 0.9f; float up = High(i); if (up < 0.5f || !stands[i]) continue; Vector3 Leg(int e, float y, int q) { var p = spots[q % n].p; var l = p + Flat(q) * e * (0.95f + (p.y - 0.4f - y) * 0.055f); l.y = y; return l; }
                foreach (int e in new[] { -1, 1 }) k.Tube(wood, Leg(e, -0.2f, i), Leg(e, up, i), 0.1f, 4, false); k.Tube(wood, Leg(-1, up, i), Leg(1, up, i), 0.08f, 4, false); int next = (i + 3) % n; bool on = i + 3 < n && stands[next]; float there = High(next);
                for (float y = 0; y < up - 0.6f; y += 3.6f) { float t = Mathf.Min(up, y + 3.6f); k.Tube(wood, Leg(-1, y, i), Leg(1, t, i), 0.05f, 3, false); k.Tube(wood, Leg(1, y, i), Leg(-1, t, i), 0.05f, 3, false); k.Tube(wood, Leg(-1, t, i), Leg(1, t, i), 0.06f, 3, false); if (on && t <= there + 0.1f) foreach (int e in new[] { -1, 1 }) { k.Tube(wood, Leg(e, t, i), Leg(e, t, next), 0.05f, 3, false); if (i % 6 == 0) k.Tube(wood, Leg(e, y, i), Leg(e, t, next), 0.045f, 3, false); } }
            }
        }

        /// Steel track: two rails, a fat spine and its ties, on round columns with a brace where they're tall.
        IEnumerator SteelTrack(Kit k, Kit lit, RailCurve line, string hex, string postHex)
        {
            var rail = Pt(hex, 0.5f); var post = Pt(postHex, 0.4f); var dark = Pt("#2A2D35", 0.5f); yield return null; var spots = new List<(float s, Vector3 p, Vector3 f, Vector3 u)>(line.Every(1f)); int n = spots.Count; float lift = line.Lift; Vector3 Off(int i, float side, float up) { var q = spots[i % n]; return q.p + Vector3.Cross(q.u, q.f) * side + q.u * up; }
            for (int i = 0; i < n; i++) { if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) { k.Tube(rail, Off(i, e * 0.5f, 0), Off(i + 1, e * 0.5f, 0), 0.06f, 5, false); k.Tube(rail, Off(i, e * 0.5f, -0.02f), Off(i, 0, -0.4f), 0.035f, 4, false); if (i % 4 == 0 && spots[i].p.y > 3) lit.Box(Shapes.Glow(Shapes.Hex("#FFD98A")), Off(i, e * 0.62f, -0.06f), V(0.09f, 0.09f, 0.09f)); } k.Tube(rail, Off(i, 0, -0.42f), Off(i + 1, 0, -0.42f), 0.16f, 7, false); k.Tube(rail, Off(i, -0.5f, -0.03f), Off(i, 0.5f, -0.03f), 0.03f, 4, false); if (spots[i].s < lift + 3) k.Tube(dark, Off(i, 0, 0.03f), Off(i + 1, 0, 0.03f), 0.04f, 4, false); }
            for (int i = 0; i < n; i += 9)
            {
                if (Pace.Long) yield return null; var a = spots[i]; var top = Off(i, 0, -0.5f); if (a.p.y < 1.2f || line.TrackBelow(a.p, a.s, 1.8f)) continue; k.Cyl(Sf("concrete", "#CFC8BA"), V(top.x, 0, top.z), 0.5f, 0.25f, 12); k.Tube(post, V(top.x, -0.2f, top.z), top, a.p.y > 12 ? 0.3f : 0.21f, 10, false); if (a.p.y < 8) continue; var side = Vector3.Cross(Vector3.up, a.f).normalized;
                foreach (int e in new[] { 1, -1 }) { var foot = top + side * e * a.p.y * 0.26f; if (line.TrackBelow(foot, a.s, 1.9f) || line.TrackBelow((foot + top) / 2, a.s, 1.9f)) continue; k.Tube(post, V(foot.x, -0.2f, foot.z), top - V(0, 0.8f, 0), 0.15f, 8, false); break; }
            }
        }

        /// A log flume: a trough full of water on timber trestles.
        IEnumerator FlumeTrack(Kit k, RailCurve line)
        {
            var wood = Sf("timber", "#9A7B54"); var liner = Pt("#4E8FA0", 0.5f); var post = Sf("timber", "#7E5F3E"); yield return null; var spots = new List<(float s, Vector3 p, Vector3 f, Vector3 u)>(line.Every(1.6f)); int n = spots.Count; Vector3 Off(int i, float side, float up) { var q = spots[i % n]; return q.p + Vector3.Cross(q.u, q.f) * side + q.u * up; }
            for (int i = 0; i < n; i++)
            {
                if (Pace.Long) yield return null; int j = i + 1; Sheet(k, WestPool, Off(i, -0.8f, 0.06f), Off(j, -0.8f, 0.06f), Off(j, 0.8f, 0.06f), Off(i, 0.8f, 0.06f)); k.Quad(wood, Off(i, 0.9f, -0.5f), Off(j, 0.9f, -0.5f), Off(j, -0.9f, -0.5f), Off(i, -0.9f, -0.5f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                foreach (int e in new[] { -1, 1 }) { Vector3 a = Off(i, e * 0.8f, -0.5f), b = Off(j, e * 0.8f, -0.5f), c = Off(j, e * 0.8f, 0.5f), d = Off(i, e * 0.8f, 0.5f), a2 = Off(i, e * 0.92f, -0.5f), b2 = Off(j, e * 0.92f, -0.5f), c2 = Off(j, e * 0.92f, 0.5f), d2 = Off(i, e * 0.92f, 0.5f); if (e > 0) { Sheet(k, liner, b, a, d, c); Sheet(k, wood, a2, b2, c2, d2); Sheet(k, wood, d, d2, c2, c); } else { Sheet(k, liner, a, b, c, d); Sheet(k, wood, b2, a2, d2, c2); Sheet(k, wood, d2, d, c, c2); } }
                if (i % 2 != 0) continue; var q = spots[i]; if (q.p.y < 1.5f) { if (q.p.y > 0.6f) foreach (int e in new[] { -1, 1 }) k.Tube(post, V(Off(i, e * 0.7f, 0).x, -0.2f, Off(i, e * 0.7f, 0).z), Off(i, e * 0.7f, -0.5f), 0.1f, 5, false); continue; } var side = Vector3.Cross(Vector3.up, q.f).normalized; Vector3 L(int e, float y) { var t = q.p + side * e * (0.8f + (q.p.y - y) * 0.07f); t.y = y; return t; } float up = q.p.y - 0.55f; foreach (int e in new[] { -1, 1 }) k.Tube(post, L(e, -0.2f), L(e, up), 0.13f, 6, false); for (float y = 0; y < up - 1; y += 3.4f) { float t = Mathf.Min(up, y + 3.4f); k.Tube(post, L(-1, y), L(1, t), 0.07f, 4, false); k.Tube(post, L(-1, t), L(1, t), 0.08f, 4, false); }
            }
        }

        /// A white rail fence, its posts three metres apart, along x or along z.
        void ParkRail(Kit k, float x0, float z0, float x1, float z1, string hex = "#F4F1E8")
        {
            var white = Pt(hex, 0.3f); Vector3 a = V(x0, 0, z0), b = V(x1, 0, z1); float len = (b - a).magnitude; if (len < 0.5f) return; var d = (b - a) / len; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; int n = Mathf.Max(1, Mathf.RoundToInt(len / 3)); float u = len / n; for (int i = 0; i <= n; i++) { var p = a + d * u * i; k.Box(white, p + Vector3.up * 0.6f, V(0.14f, 1.3f, 0.14f), yaw, 0.5f, true, true); k.Dome(white, p + Vector3.up * 1.25f, 0.1f, 0.13f, 6, 2); if (i < n) { foreach (float y in new[] { 0.28f, 0.68f, 1.08f }) k.Box(white, p + d * u / 2 + Vector3.up * y, V(0.05f, 0.13f, u), yaw, 0.5f, true, true); } }
            for (float s = 0; s < len - 0.01f; s += 15) { Vector3 p = a + d * s, q = a + d * Mathf.Min(len, s + 15); Solids.Add(Rect.MinMaxRect(Mathf.Min(p.x, q.x) - 0.08f, Mathf.Min(p.z, q.z) - 0.08f, Mathf.Max(p.x, q.x) + 0.08f, Mathf.Max(p.z, q.z) + 0.08f)); }
        }

        /// A covered platform beside straight track that runs along x. side: which way the walk lies (-1: toward -z).
        void RidePlatform(Kit k, Kit lit, float x0, float x1, float z, float high, int side, string hex, string say)
        {
            var deck = Surf.Get("planks", "#9A7B54"); var wood = Pt("#F3EFE4", 0.25f); var roof = Sf("corrugated", hex); float far = z + side * 1.15f, near = far + side * 2.8f, mid = (x0 + x1) / 2, len = x1 - x0, top = high + 3.6f; k.Box(deck, V(mid, high / 2, (far + near) / 2), V(len, high, 2.8f), 0, 0.5f, true, true); Solids.Add(Rect.MinMaxRect(x0, Mathf.Min(far, near), x1, Mathf.Max(far, near)));
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 6)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0 + 0.3f, x1 - 0.3f, i / (float)n); k.Box(wood, V(x, top / 2, near - side * 0.15f), V(0.22f, top, 0.22f)); k.Box(wood, V(x, top / 2, z - side * 1.6f), V(0.22f, top, 0.22f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFE6B0")), V(x, top - 0.2f, z + side * 1.4f), V(0.9f, 0.08f, 0.2f), 0, 0.5f, true, true); } for (int i = 0; i <= 2; i++) k.Box(wood, V(mid, high + 0.35f + i * 0.35f, near - side * 0.1f), V(len, 0.07f, 0.06f), 0, 0.5f, true, true);
            float ridge = z + side * 1.1f; foreach (int e in new[] { -1, 1 }) { float eave = ridge + e * 3.5f; if (e > 0) Sheet(k, roof, V(x1 + 0.6f, top, eave), V(x0 - 0.6f, top, eave), V(x0 - 0.6f, top + 1.5f, ridge), V(x1 + 0.6f, top + 1.5f, ridge)); else Sheet(k, roof, V(x0 - 0.6f, top, eave), V(x1 + 0.6f, top, eave), V(x1 + 0.6f, top + 1.5f, ridge), V(x0 - 0.6f, top + 1.5f, ridge)); if (e < 0) Sheet(k, roof, V(x1 + 0.6f, top - 0.03f, eave), V(x0 - 0.6f, top - 0.03f, eave), V(x0 - 0.6f, top + 1.47f, ridge), V(x1 + 0.6f, top + 1.47f, ridge)); else Sheet(k, roof, V(x0 - 0.6f, top - 0.03f, eave), V(x1 + 0.6f, top - 0.03f, eave), V(x1 + 0.6f, top + 1.47f, ridge), V(x0 - 0.6f, top + 1.47f, ridge)); }
            float board = Mathf.Min(len - 1, say.Length * 1.05f + 1.5f), face = ridge + side * 3.7f; k.Box(Pt(hex, 0.4f), V(mid, top + 0.9f, face), V(board, 1.9f, 0.24f), 0, 0.5f, true, true); Sign(V(mid, top + 0.9f, face + side * 0.14f), side < 0 ? 180 : 0, say, hex, board - 0.8f, 1.4f, root); for (int i = 0; i <= 14; i++) foreach (float y in new[] { -0.02f, 1.82f }) lit.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFE2A0" : "#FF7A5C")), V(mid + (i / 14f - 0.5f) * board, top + y, face + side * 0.14f), 0.09f, 0.12f, 6, 2);
            for (int i = 0; i < 4; i++) SeatAt(V(Mathf.Lerp(x0 + 2, x1 - 2, i / 3f), high, near - side * 1.2f), side < 0 ? 0 : 180, Rest.Stand);
        }
    }
}
