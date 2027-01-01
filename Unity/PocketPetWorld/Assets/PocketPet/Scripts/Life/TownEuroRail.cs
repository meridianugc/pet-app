using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Draws a railway line abroad: ballast, rails and sleepers in the stations, and between them a stone viaduct on
    /// arches, with a gate where it leaves each yard. Only its piers and low walls are in your way; you walk, drive and
    /// sail through the arches.
    public partial class Town
    {
        const float RailEdge = 2.7f, RailDeck = 0.9f, RailLowest = 4.4f;

        /// from, to: where the viaduct starts and ends along the line. over: places along it where a road or a canal needs a
        /// wider arch. foot: how deep the ground (or the bed under water) lies there.
        public static IEnumerator EuroViaduct(Abroad.Land l, EuroRail r, Func<float, float, Kit> K, float from, float to, float[] over, Func<float, float, float> foot, Material stone, Material trim)
        {
            var gravel = Surf.Get("gravel", "#8A8078"); var steel = Pt("#A9AEB3", 0.8f); var iron = Pt("#4E565C", 0.5f); var wire = Pt("#2A2D30", 0.4f); var wood = Pt("#6B5A4A", 0.1f);
            Kit At(Vector3 p) => K(p.x - l.Origin.x, p.z - l.Origin.y);
            float Foot(Vector3 p) => foot(p.x - l.Origin.x, p.z - l.Origin.y);
            // The spans: 20 m over the wide places, about 16 m everywhere else.
            var cuts = new List<float> { from }; foreach (var o in over) { cuts.Add(o - 10); cuts.Add(o + 10); } cuts.Add(to); var ends = new List<float>();
            for (int i = 0; i + 1 < cuts.Count; i++) { int n = i % 2 == 1 ? 1 : Mathf.Max(1, Mathf.RoundToInt((cuts[i + 1] - cuts[i]) / 16)); for (int j = 0; j < n; j++) ends.Add(Mathf.Lerp(cuts[i], cuts[i + 1], j / (float)n)); }
            ends.Add(to);
            Vector3 Side(float s, int e, float more) { var p = r.Mid(s, out var d); return p + new Vector3(d.z, 0, -d.x).normalized * (e * (r.Half(s) + RailEdge + more)); }
            float Clear(float s) { var p = r.Mid(s, out _); return p.y - RailDeck - Mathf.Max(Foot(Side(s, -1, 0)), Foot(Side(s, 1, 0))); }
            bool wasOpen = false;
            for (int i = 0; i + 1 < ends.Count; i++)
            {
                float s0 = ends[i], s1 = ends[i + 1], len = s1 - s0; bool open = Mathf.Min(Clear(s0), Clear(s1)) > RailLowest; var mid = r.Mid((s0 + s1) / 2, out _); var k = At(mid); var up = Vector3.up;
                // On a bend the span is cut finer, so the walls follow the rails.
                r.Mid(s0, out var d0); r.Mid(s1, out var d1); int cut = Vector3.Dot(d0, d1) > 0.9998f ? 1 : 4;
                for (int c = 0; c < cut; c++)
                {
                    float a = Mathf.Lerp(s0, s1, c / (float)cut), b = Mathf.Lerp(s0, s1, (c + 1f) / cut); Vector3 la = Side(a, -1, 0), lb = Side(b, -1, 0), ra = Side(a, 1, 0), rb = Side(b, 1, 0);
                    k.Face(gravel, la + up * 0.1f, lb + up * 0.1f, rb + up * 0.1f, ra + up * 0.1f, Vector2.one * 0.5f);
                    foreach (int e in new[] { -1, 1 })
                    {
                        // The parapet with its coping, and a band of stone at the level of the deck.
                        Vector3 p = Side(a, e, -0.2f), q = Side(b, e, -0.2f), v = q - p; var turn = Quaternion.LookRotation(v); float w = v.magnitude + 0.05f; var m = (p + q) / 2;
                        k.Box(stone, m + up * 0.3f, new Vector3(0.4f, 1.0f, w), turn, Vector2.one * 0.5f, false); k.Box(trim, m + up * 0.87f, new Vector3(0.56f, 0.16f, w), turn, Vector2.one * 0.5f, true, true); k.Box(trim, m - up * 0.32f, new Vector3(0.8f, 0.26f, w), turn, Vector2.one * 0.5f, true, true);
                    }
                }
                foreach (int t in new[] { 0, 1 })
                {
                    Rails(k, r, t, s0, s1, cut * 2, steel);
                    // Sleepers: only their tops show between the walls.
                    int ties = Mathf.RoundToInt(len / 0.9f); for (int c = 0; c < ties; c++) { float s = Mathf.Lerp(s0, s1, (c + 0.5f) / ties); var p = r.At(t, s) + up * 0.135f; r.Mid(s, out var d); d *= 0.13f; var w = new Vector3(d.z, 0, -d.x).normalized * 1.25f; k.Face(wood, p - w - d, p - w + d, p + w + d, p + w - d, Vector2.one * 0.5f); }
                }
                if (open) Arch(k, r, Side, Foot, s0, s1, cut, stone, trim); else Low(k, Side, Foot, s0, s1, cut, stone);
                // Where the low walls end and the arches begin there's an end wall; every pier and wall stands in your way.
                if (open != wasOpen && i > 0) Cap(k, Side, Foot, s0, open, stone);
                if (open || wasOpen) Stand(l, Side, s0, i == 0 ? 0 : -1.5f, open ? 1.5f : 0);
                if (!open) Stand(l, Side, s0, 0, len);
                wasOpen = open;
                // Masts with an arm over each track, and the wire they carry.
                if (i % 3 == 0) foreach (int e in new[] { -1, 1 }) { var at = Side(s0, e, -0.55f); var arm = r.At(e < 0 ? 0 : 1, s0); k.Tube(iron, at, at + up * 6.6f, 0.11f, 6, false, 0.08f); arm.y += 5.7f; k.Tube(iron, at + up * 5.9f, arm, 0.045f, 5, false); k.Tube(iron, at + up * 6.5f, arm + (at + up * 5.9f - arm) * 0.35f, 0.03f, 4, false); }
                foreach (int t in new[] { 0, 1 }) for (int c = 0; c < cut; c++) k.Tube(wire, r.At(t, Mathf.Lerp(s0, s1, c / (float)cut)) + up * 5.4f, r.At(t, Mathf.Lerp(s0, s1, (c + 1f) / cut)) + up * 5.4f, 0.018f, 3, false);
                if (i % 24 == 23) yield return null;
            }
            foreach (float s in new[] { from, to }) LinePortal(l, r, At(r.Mid(s, out _)), s, s == from ? 1 : -1, stone, trim);
            yield return null;
        }

        /// Two rails, a little above the ballast.
        static void Rails(Kit k, EuroRail r, int track, float s0, float s1, int cut, Material steel)
        {
            for (int c = 0; c < cut; c++)
            {
                float a = Mathf.Lerp(s0, s1, c / (float)cut), b = Mathf.Lerp(s0, s1, (c + 1f) / cut); var p = r.At(track, a); var q = r.At(track, b); var v = q - p; var turn = Quaternion.LookRotation(v); var side = turn * Vector3.right;
                foreach (int e in new[] { -1, 1 }) k.Box(steel, (p + q) / 2 + side * (e * 0.75f) + Vector3.up * 0.2f, new Vector3(0.08f, 0.22f, v.magnitude + 0.02f), turn, Vector2.one * 0.5f);
            }
        }

        /// A stretch of line on the ground, in a yard or along a platform: ballast, sleepers and rails.
        public static void EuroLineBed(Abroad.Land l, EuroRail r, Func<float, float, Kit> K, float from, float to)
        {
            var gravel = Surf.Get("gravel", "#8A8078"); var steel = Pt("#A9AEB3", 0.8f); var wood = Pt("#6B5A4A", 0.1f);
            foreach (int t in new[] { 0, 1 })
                for (float s = from; s < to - 0.01f; s += 12)
                {
                    float e = Mathf.Min(to, s + 12); var p = r.At(t, s); var q = r.At(t, e); var v = q - p; var turn = Quaternion.LookRotation(v); var m = (p + q) / 2; var k = K(m.x - l.Origin.x, m.z - l.Origin.y);
                    k.Box(gravel, m + Vector3.up * 0.04f, new Vector3(3.2f, 0.12f, v.magnitude), turn, Vector2.one * 0.5f); Rails(k, r, t, s, e, 1, steel);
                    for (float x = 0.4f; x < v.magnitude; x += 0.8f) k.Box(wood, p + v.normalized * x + Vector3.up * 0.13f, new Vector3(2.5f, 0.1f, 0.26f), turn, Vector2.one * 0.5f);
                }
        }

        static void WallFace(Kit k, Material m, Vector3 a, Vector3 b, float a0, float a1, float b0, float b1, float ua, float ub)
            => k.Quad(m, new Vector3(a.x, a0, a.z), new Vector3(a.x, a1, a.z), new Vector3(b.x, b1, b.z), new Vector3(b.x, b0, b.z), new Vector2(ua, a0) / 2, new Vector2(ua, a1) / 2, new Vector2(ub, b1) / 2, new Vector2(ub, b0) / 2);

        /// One span on its arch: both faces, the vault under it, and half a pier at each end.
        static void Arch(Kit k, EuroRail r, Func<float, int, float, Vector3> Side, Func<Vector3, float> Foot, float s0, float s1, int cut, Material stone, Material trim)
        {
            const float pier = 1.5f; const int bits = 10; float o0 = s0 + pier, o1 = s1 - pier, mid = (o0 + o1) / 2, half = (o1 - o0) / 2;
            float Top(float s) => Side(s, 1, 0).y - 0.4f; float crown = Mathf.Min(Top(s0), Top(s1)) - 0.55f, low = Mathf.Max(Foot(Side(s0, 1, 0)), Foot(Side(s1, 1, 0))), rise = Mathf.Min(half, (crown - low) * 0.5f);
            float Y(float s) { float t = Mathf.Clamp((s - mid) / half, -1, 1); return crown - rise + rise * Mathf.Sqrt(Mathf.Max(0, 1 - t * t)); }
            float Down(float s, int e) => Foot(Side(s, e, 0)) - 0.4f;
            foreach (int e in new[] { -1, 1 })
            {
                void Face(float a, float b, float a0, float b0) { var p = Side(a, e, 0); var q = Side(b, e, 0); if (e > 0) WallFace(k, stone, p, q, a0, Top(a), b0, Top(b), a, b); else WallFace(k, stone, q, p, b0, Top(b), a0, Top(a), b, a); }
                Face(s0, o0, Down(s0, e), Down(o0, e)); Face(o1, s1, Down(o1, e), Down(s1, e));
                for (int j = 0; j < bits; j++)
                {
                    float a = mid - half * Mathf.Cos(j * Mathf.PI / bits), b = mid - half * Mathf.Cos((j + 1) * Mathf.PI / bits); Face(a, b, Y(a), Y(b));
                    // The ring of stones round the arch, standing a little proud of the wall.
                    var pa = Side(a, e, 0.08f); pa.y = Y(a); var pb = Side(b, e, 0.08f); pb.y = Y(b); var c = Side(mid, e, 0.08f); c.y = crown - rise; Vector3 Out(Vector3 p) => p + (p - c).normalized * 0.6f; var u = Vector2.one * 0.3f;
                    if (e > 0) k.Face(trim, pa, Out(pa), Out(pb), pb, u); else k.Face(trim, pb, Out(pb), Out(pa), pa, u);
                }
                // A band where the arch springs.
                foreach (var (a, b) in new[] { (s0, o0), (o1, s1) }) { var p = Side(a, e, 0.05f); var q = Side(b, e, 0.05f); p.y = q.y = crown - rise; k.Box(trim, (p + q) / 2, new Vector3(0.3f, 0.4f, (q - p).magnitude + 0.1f), Quaternion.LookRotation(q - p), Vector2.one * 0.5f, true, true); }
            }
            Vector3 V(float s, int e, float y) { var p = Side(s, e, 0); p.y = y; return p; } var uv = Vector2.one * 0.5f;
            // The vault, and the inner sides of the two piers.
            for (int j = 0; j < bits; j++) { float a = mid - half * Mathf.Cos(j * Mathf.PI / bits), b = mid - half * Mathf.Cos((j + 1) * Mathf.PI / bits); k.Face(stone, V(a, 1, Y(a)), V(b, 1, Y(b)), V(b, -1, Y(b)), V(a, -1, Y(a)), uv); }
            k.Face(stone, V(o0, 1, Down(o0, 1)), V(o0, 1, crown - rise), V(o0, -1, crown - rise), V(o0, -1, Down(o0, -1)), uv);
            k.Face(stone, V(o1, -1, Down(o1, -1)), V(o1, -1, crown - rise), V(o1, 1, crown - rise), V(o1, 1, Down(o1, 1)), uv);
        }

        /// Where the line is low it runs between two plain walls.
        static void Low(Kit k, Func<float, int, float, Vector3> Side, Func<Vector3, float> Foot, float s0, float s1, int cut, Material stone)
        {
            for (int c = 0; c < cut; c++)
            {
                float a = Mathf.Lerp(s0, s1, c / (float)cut), b = Mathf.Lerp(s0, s1, (c + 1f) / cut);
                foreach (int e in new[] { -1, 1 }) { var p = Side(a, e, 0); var q = Side(b, e, 0); float pa = Foot(p) - 0.4f, qa = Foot(q) - 0.4f; if (e > 0) WallFace(k, stone, p, q, pa, p.y, qa, q.y, a, b); else WallFace(k, stone, q, p, qa, q.y, pa, p.y, b, a); }
            }
        }

        static void Cap(Kit k, Func<float, int, float, Vector3> Side, Func<Vector3, float> Foot, float s, bool ahead, Material stone)
        {
            var p = Side(s, ahead ? 1 : -1, 0); var q = Side(s, ahead ? -1 : 1, 0); WallFace(k, stone, p, q, Foot(p) - 0.4f, p.y, Foot(q) - 0.4f, q.y, 0, (q - p).magnitude);
        }

        /// The ground the masonry stands on, in blocks no bigger than it, whichever way it's turned.
        static void Stand(Abroad.Land l, Func<float, int, float, Vector3> Side, float s, float back, float ahead)
        {
            var a = Side(s + back, -1, 0); var b = Side(s + ahead, 1, 0); var along = Side(s + ahead, -1, 0) - a; along.y = 0; if (along.sqrMagnitude < 0.01f) return;
            if (Mathf.Min(Mathf.Abs(along.x), Mathf.Abs(along.z)) < 0.04f * along.magnitude) { l.Solid(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z))); return; }
            // Turned: rows of small squares along its four sides.
            const float size = 0.7f; var c0 = a; var c1 = Side(s + ahead, -1, 0); var c2 = b; var c3 = Side(s + back, 1, 0);
            foreach (var (p, q) in new[] { (c0, c1), (c1, c2), (c2, c3), (c3, c0) }) { var d = q - p; d.y = 0; float len = d.magnitude; d /= Mathf.Max(len, 0.01f); var inn = new Vector3(d.z, 0, -d.x); for (float x = 0.35f; x < len; x += 0.5f) { var at = p + d * Mathf.Min(x, len - 0.35f) + inn * 0.45f; l.Solid(new Rect(at.x - size / 2, at.z - size / 2, size, size)); } }
        }

        /// A long stone house over the viaduct, open at both ends: dark inside with a lamp every 16 m, buttresses and a tiled roof outside.
        public static void EuroGallery(Abroad.Land l, EuroRail r, Func<float, float, Kit> K, float from, float to, Material stone, Material trim, Material tiles)
        {
            const float bay = 8, high = 6.4f; int n = Mathf.RoundToInt((to - from) / bay); var up = Vector3.up; var uv = Vector2.one * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = from + i * bay, b = a + bay; var p = r.Mid(a, out _); var q = r.Mid(b, out _); var v = q - p; var turn = Quaternion.LookRotation(v); var side = turn * Vector3.right; var m = (p + q) / 2; float w = r.Half(a) + RailEdge + 0.1f, len = v.magnitude + 0.02f; var k = K(m.x - l.Origin.x, m.z - l.Origin.y);
                foreach (int e in new[] { -1, 1 })
                {
                    k.Box(stone, m + side * (e * w) + up * (high / 2 - 0.2f), new Vector3(0.5f, high + 0.4f, len), turn, uv, true, true); k.Box(trim, m + side * (e * (w + 0.06f)) + up * (high - 0.1f), new Vector3(0.8f, 0.36f, len), turn, uv, true, true);
                    k.Box(stone, p + side * (e * (w + 0.42f)) + up * 2.4f, new Vector3(0.6f, 5.2f, 1.1f), turn, uv, true, true); k.Box(trim, p + side * (e * (w + 0.42f)) + up * 5.1f, new Vector3(0.75f, 0.24f, 1.3f), turn, uv, true, true);
                    // A blind arch between the buttresses.
                    k.Box(trim, m + side * (e * (w + 0.27f)) + up * 4.3f, new Vector3(0.12f, 0.3f, 4.6f), turn, uv, true, true); foreach (int f in new[] { -1, 1 }) k.Box(trim, m + side * (e * (w + 0.27f)) + turn * Vector3.forward * (f * 2.15f) + up * 2.6f, new Vector3(0.12f, 3.2f, 0.3f), turn, uv, true, true);
                }
                EuroDark(k, m, turn, w - 0.27f, high - 0.02f, len, i % 2 == 0); k.Gable(tiles, stone, m + up * (high + 0.1f), len, w * 2 + 1.2f, 1.9f, turn.eulerAngles.y - 90, 0.02f, 0.4f);
            }
            foreach (float s in new[] { from, to }) { var c = r.Mid(s, out var d); var turn = Quaternion.LookRotation(d); float w = r.Half(s) + RailEdge + 0.8f; var k = K(c.x - l.Origin.x, c.z - l.Origin.y); foreach (int e in new[] { -1, 1 }) k.Box(trim, c + turn * Vector3.right * (e * (w - 0.35f)) + up * 3.1f, new Vector3(1.1f, 7, 1), turn, uv, true, true); k.Box(trim, c + up * 6.9f, new Vector3(w * 2 + 0.6f, 0.9f, 1.1f), turn, uv, true, true); }
        }

        /// The inside of a tunnel, `len` meters of it: black walls and roof, a cable along each side, and a lamp.
        public static void EuroDark(Kit k, Vector3 mid, Quaternion turn, float half, float high, float len, bool lamp)
        {
            var black = Pt("#141416", 0.05f); var cable = Pt("#2E3136", 0.3f); var glow = Shapes.Glow(Shapes.Hex("#FFE2B0")); var side = turn * Vector3.right; var up = Vector3.up; var uv = Vector2.one * 0.5f;
            foreach (int e in new[] { -1, 1 }) { k.Box(black, mid + side * (e * half) + up * (high / 2), new Vector3(0.06f, high, len), turn, uv, true, true); k.Box(cable, mid + side * (e * (half - 0.08f)) + up * 2.3f, new Vector3(0.1f, 0.16f, len), turn, uv, true, true); if (lamp) k.Box(glow, mid + side * (e * (half - 0.07f)) + up * 3.4f, new Vector3(0.1f, 0.2f, 0.9f), turn, uv, true, true); }
            k.Box(black, mid + up * high, new Vector3(half * 2, 0.06f, len), turn, uv, true, true);
        }

        /// The end of a yard: a stone gateway over the tracks. The gates in it are moved by Life.EuroTrainTick.
        public static void LinePortal(Abroad.Land l, EuroRail r, Kit k, float s, int way, Material stone, Material trim)
        {
            var c = r.Mid(s, out var d); var right = new Vector3(d.z, 0, -d.x).normalized; var turn = Quaternion.LookRotation(d); float h = r.Half(s), w = h + RailEdge; const float open = 1.95f;
            void Wall(float a, float b) { if (b - a < 0.1f) return; var m = c + right * ((a + b) / 2); k.Box(stone, m + Vector3.up * 2.7f, new Vector3(b - a, 6.2f, 1.2f), turn, Vector2.one * 0.5f); k.Box(trim, m + Vector3.up * 0.3f, new Vector3(b - a + 0.1f, 0.9f, 1.4f), turn, Vector2.one * 0.5f); }
            Wall(-w - 1.2f, -h - open); if (h > open + 0.2f) Wall(-h + open, h - open); Wall(h + open, w + 1.2f);
            k.Box(stone, c + Vector3.up * 6.4f, new Vector3(w * 2 + 2.4f, 1.3f, 1.2f), turn, Vector2.one * 0.5f, true, true); k.Box(trim, c + Vector3.up * 7.15f, new Vector3(w * 2 + 3, 0.3f, 1.7f), turn, Vector2.one * 0.5f, true, true);
            var p = c - right * (w + 1.2f); var q = c + right * (w + 1.2f); l.Solid(Rect.MinMaxRect(Mathf.Min(p.x, q.x) - Mathf.Abs(d.x) * 0.6f, Mathf.Min(p.z, q.z) - Mathf.Abs(d.z) * 0.6f, Mathf.Max(p.x, q.x) + Mathf.Abs(d.x) * 0.6f, Mathf.Max(p.z, q.z) + Mathf.Abs(d.z) * 0.6f));
            for (int t = 0; t < 2; t++) r.Gates.Add((r.At(t, s) - d * (way * 0.4f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, t, s));
        }
    }
}
