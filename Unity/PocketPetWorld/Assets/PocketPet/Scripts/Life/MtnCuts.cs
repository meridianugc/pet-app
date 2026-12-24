using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Highways through the mountains: open cuts where a road runs below the hillside, and bored
    /// tunnels (I-10 West) where it runs under it. Roads hand their middle line in here before the
    /// height grid is built, so the ground, the snow texture, the trees and the camera all agree.
    public static partial class Mtn
    {
        public class Cut
        {
            public string Name;
            public Vector3[] P;          // the middle line (y = road height)
            public float[] S;           // distance along
            public float Half;          // half the road's width (shoulders included)
            public float RoofA = -1, RoofB = -1;   // the stretch under a roof (a tunnel), if any
            public float TubeHalf;      // half the tunnel's inside width
            public Rect Box;            // everything it touches, with room for the cut's slopes
            public Rect TubeBox;        // just the tunnel
            public bool Roofed(float s) => RoofB > RoofA && s > RoofA && s < RoofB;
        }

        public static readonly List<Cut> Cuts = new List<Cut>();
        /// A tunnel's inside, from the road up to the ceiling.
        public const float TubeClear = 7.2f;
        const float Reach = 80;          // how far out a cut's slope can run up a hillside

        /// Road 'name' runs along pts (y = road height), 'half' wide each side. roofA..roofB (distance
        /// along) is a tunnel 'tubeHalf' wide each side. Call before the height grid is built.
        public static void AddCut(string name, IList<Vector3> pts, float half, float roofA = -1, float roofB = -1, float tubeHalf = 0)
        {
            var c = new Cut { Name = name, P = new Vector3[pts.Count], S = new float[pts.Count], Half = half, RoofA = roofA, RoofB = roofB, TubeHalf = tubeHalf };
            float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
            for (int i = 0; i < pts.Count; i++)
            {
                c.P[i] = pts[i];
                if (i > 0) c.S[i] = c.S[i - 1] + new Vector2(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z).magnitude;
                x0 = Mathf.Min(x0, pts[i].x); x1 = Mathf.Max(x1, pts[i].x); z0 = Mathf.Min(z0, pts[i].z); z1 = Mathf.Max(z1, pts[i].z);
            }
            float pad = half + Reach;
            c.Box = Rect.MinMaxRect(x0 - pad, z0 - pad, x1 + pad, z1 + pad);
            float tx0 = 1e9f, tz0 = 1e9f, tx1 = -1e9f, tz1 = -1e9f;
            for (int i = 0; i < pts.Count; i++)
                if (c.S[i] > roofA - 30 && c.S[i] < roofB + 30) { tx0 = Mathf.Min(tx0, pts[i].x); tx1 = Mathf.Max(tx1, pts[i].x); tz0 = Mathf.Min(tz0, pts[i].z); tz1 = Mathf.Max(tz1, pts[i].z); }
            if (roofB > roofA) c.TubeBox = Rect.MinMaxRect(tx0 - tubeHalf - 30, tz0 - tubeHalf - 30, tx1 + tubeHalf + 30, tz1 + tubeHalf + 30);
            int was = Cuts.FindIndex(o => o.Name == name);
            if (was >= 0)
            {
                // Same road as last time (the town is built again on every load): keep the grid.
                var o = Cuts[was]; bool same = o.P.Length == c.P.Length && o.Half == c.Half && o.RoofA == c.RoofA && o.RoofB == c.RoofB;
                for (int i = 0; same && i < c.P.Length; i++) same = (o.P[i] - c.P[i]).sqrMagnitude < 1e-4f;
                if (same) return;
                Cuts.RemoveAt(was);
            }
            Cuts.Add(c);
            grid = null;
        }

        /// After the raw heights: dig every cut down under its road, then put the hill back over the tunnels.
        static void ApplyCuts()
        {
            foreach (var c in Cuts)
                for (int i = 0; i + 1 < c.P.Length; i++)
                {
                    if (c.Roofed(c.S[i]) && c.Roofed(c.S[i + 1])) continue;
                    Each(c, i, c.Half + Reach, (k, d, t, y, s) =>
                    {
                        if (c.Roofed(s)) return;
                        // Past the end of the open stretch, towards a tunnel mouth: leave the hill alone. The round
                        // end dug a bowl 80 m across into the mountain over the portal, ringed by a sheer wall.
                        if ((t < 0 && c.Roofed(s - 40)) || (t > 1 && c.Roofed(s + 40))) return;
                        // A rock face up from the shoulder, a little steeper than 1:1, broken up like the rest of the
                        // mountain so it doesn't read as a smooth ramp from town.
                        float rise = Mathf.Max(0, d - (c.Half + 2));
                        float allowed = y - 0.6f + rise * 1.35f + CutRock(k, rise);
                        if (grid[k] > allowed) grid[k] = allowed;
                    });
                }
            foreach (var c in Cuts)
            {
                if (c.RoofB <= c.RoofA) continue;
                for (int i = 0; i + 1 < c.P.Length; i++)
                {
                    if (!c.Roofed(c.S[i]) && !c.Roofed(c.S[i + 1])) continue;
                    float w = c.TubeHalf + 1.5f;
                    Each(c, i, w + 24, (k, d, t, y, s) =>
                    {
                        if (!c.Roofed(s)) return;
                        float over = y + TubeClear + 3.8f - Mathf.Max(0, d - w) * 0.5f + Mathf.Max(0, CutRock(k, 12));   // never less than a few metres of rock over the roof
                        if (grid[k] < over) grid[k] = over;
                    }, true);
                }
            }
        }

        /// Crags and gullies for a cut's sides: none at the shoulder, full a dozen metres up.
        static float CutRock(int k, float rise)
        {
            if (rise <= 0) return 0;
            float x = Field.xMin + (k / nz) * Cell, z = Field.yMin + (k % nz) * Cell;
            float r = 6.5f * Ridged(x / 36f + 5.3f, z / 36f + 1.9f) + 3.2f * Mathf.PerlinNoise(x / 13f + 2.2f, z / 13f + 8.4f) - 3.6f;
            return Mathf.Min(1, rise / 12f) * r;
        }

        /// Calls f(cell, distance, t, road height, distance along) for every grid cell within reach of segment i.
        static void Each(Cut c, int i, float reach, System.Action<int, float, float, float, float> f, bool inside = false)
        {
            Vector3 a = c.P[i], b = c.P[i + 1];
            var ab = new Vector2(b.x - a.x, b.z - a.z); float len2 = Mathf.Max(ab.sqrMagnitude, 1e-4f), len = Mathf.Sqrt(len2);
            int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach - Field.xMin) / Cell)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach - Field.xMin) / Cell));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z) - reach - Field.yMin) / Cell)), j1 = Mathf.Min(nz - 1, Mathf.CeilToInt((Mathf.Max(a.z, b.z) + reach - Field.yMin) / Cell));
            for (int gi = i0; gi <= i1; gi++)
                for (int gj = j0; gj <= j1; gj++)
                {
                    float x = Field.xMin + gi * Cell, z = Field.yMin + gj * Cell;
                    float t = ((x - a.x) * ab.x + (z - a.z) * ab.y) / len2;
                    if (inside && (t < 0 || t > 1)) continue;
                    float tc = Mathf.Clamp01(t);
                    float dx = x - (a.x + ab.x * tc), dz = z - (a.z + ab.y * tc), d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > reach) continue;
                    f(gi * nz + gj, d, t, Mathf.Lerp(a.y, b.y, tc), c.S[i] + tc * len);
                }
        }

        /// The nearest point on a cut's middle line: how far off it (signed, + to the right), how far along, the road height there.
        public static bool Nearest(Cut c, float x, float z, out float lat, out float s, out float y, out Vector3 dir)
        {
            lat = s = y = 0; dir = Vector3.forward;
            if (!c.Box.Contains(new Vector2(x, z))) return false;
            float best = float.MaxValue;
            for (int i = 0; i + 1 < c.P.Length; i++)
            {
                Vector3 a = c.P[i], b = c.P[i + 1];
                float abx = b.x - a.x, abz = b.z - a.z, len2 = Mathf.Max(abx * abx + abz * abz, 1e-4f);
                float t = Mathf.Clamp01(((x - a.x) * abx + (z - a.z) * abz) / len2);
                float px = a.x + abx * t, pz = a.z + abz * t, dd = (x - px) * (x - px) + (z - pz) * (z - pz);
                if (dd >= best) continue;
                best = dd;
                float len = Mathf.Sqrt(len2);
                dir = new Vector3(abx / len, 0, abz / len);
                lat = (x - px) * dir.z - (z - pz) * dir.x;     // + to the right
                s = c.S[i] + t * len; y = Mathf.Lerp(a.y, b.y, t);
            }
            return best < float.MaxValue;
        }

        /// Inside a tunnel's walls at (x, z)? The road height and the cut it belongs to.
        public static bool InBore(float x, float z, out float roadY, out Cut cut, float margin = 0)
        {
            roadY = 0; cut = null;
            foreach (var c in Cuts)
            {
                if (c.RoofB <= c.RoofA || !c.TubeBox.Contains(new Vector2(x, z)) || !Nearest(c, x, z, out float lat, out float s, out float y, out _)) continue;
                if (s > c.RoofA - margin && s < c.RoofB + margin && Mathf.Abs(lat) < c.TubeHalf) { roadY = y; cut = c; return true; }
            }
            return false;
        }

        /// The floor under something at height fromY in a tunnel (so the hill above doesn't lift a car out through the roof).
        public static bool TubeFloor(float x, float z, float fromY, out float floor)
        {
            floor = 0;
            // A little past each mouth too: the hill over the portal starts in the same grid cell.
            if (!InBore(x, z, out float y, out _, 8) || fromY > y + TubeClear - 0.5f) return false;
            floor = y - 0.3f;
            return true;
        }

        /// Down inside a tunnel (between the floor and the ceiling).
        public static bool InTube(Vector3 p) => InBore(p.x, p.z, out float y, out _) && p.y > y - 2 && p.y < y + TubeClear;

        /// The chase camera stays inside the tunnel with the car: between the walls and under the ceiling.
        public static Vector3 TubeFit(Vector3 car, Vector3 cam)
        {
            if (!InBore(car.x, car.z, out float yc, out var c)) return cam;
            if (Nearest(c, cam.x, cam.z, out float lat, out float s, out float y, out var dir) && s > c.RoofA - 25 && s < c.RoofB + 25)
            {
                float lim = c.TubeHalf - 1.1f;
                if (Mathf.Abs(lat) > lim) { float back = Mathf.Sign(lat) * (Mathf.Abs(lat) - lim); cam.x -= dir.z * back; cam.z += dir.x * back; }
                if (c.Roofed(s)) cam.y = Mathf.Clamp(cam.y, y + 0.8f, y + TubeClear - 0.9f);
                else cam.y = Mathf.Min(cam.y, Mathf.Max(y + 0.8f, yc + TubeClear - 0.9f));
            }
            return cam;
        }

        /// Close to a road in an open cut (not over a tunnel): keeps trees off the road and its shoulders.
        public static bool NearCut(float x, float z, float pad)
        {
            foreach (var c in Cuts)
                if (Nearest(c, x, z, out float lat, out float s, out _, out _) && Mathf.Abs(lat) < c.Half + pad && !c.Roofed(s) && s >= -pad && s <= c.S[c.S.Length - 1] + pad) return true;
            return false;
        }

        /// The ground mesh leaves a hole where a tunnel mouth opens (the portal's face covers the edges).
        public static bool PortalHole(float x, float z)
        {
            foreach (var c in Cuts)
            {
                if (c.RoofB <= c.RoofA || !c.TubeBox.Contains(new Vector2(x, z)) || !Nearest(c, x, z, out float lat, out float s, out _, out _) || Mathf.Abs(lat) > c.TubeHalf + 1) continue;
                if (Mathf.Abs(s - c.RoofA) < 6 || Mathf.Abs(s - c.RoofB) < 6) return true;
            }
            return false;
        }
    }
}
