using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The edge of the map, and the land between places that you can't go on. Add it with Limit, not Solids.Add: then
    /// a chain-link fence goes up along every stretch of it you can walk or drive up to. Nothing that stops you may be
    /// invisible (the "wallscan" tour checks).
    public partial class Town
    {
        readonly HashSet<Rect> limits = new HashSet<Rect>();
        void Limit(Rect r) { Solids.Add(r); limits.Add(r); }

        /// Something round, as strips a metre and a half wide: a square round it would stop you at its corners, in thin air.
        void SolidRound(Vector2 at, float rx, float rz)
        {
            int n = Mathf.Max(3, Mathf.CeilToInt(rz * 2 / 1.5f)); float d = rz * 2 / n;
            for (int i = 0; i < n; i++) { float z = -rz + d * (i + 0.5f), x = rx * Mathf.Sqrt(1 - z * z / (rz * rz)); Solids.Add(Rect.MinMaxRect(at.x - x, at.y + z - d / 2, at.x + x, at.y + z + d / 2)); }
        }

        const float LimitHigh = 2.4f, LimitStep = 3;
        public float LimitMetres { get; private set; }

        /// Once everything stands: a fence wherever a limit has open ground in front of it.
        public void FenceLimits()
        {
            var holder = new GameObject("Edge fences").transform; holder.SetParent(root, false); LimitMetres = 0;
            var near = new List<Rect>(); var kits = new Dictionary<Vector2Int, Kit>();
            var steel = Pt("#8E9396", 0.6f); var wood = Sf("timber", "#6E5A45");
            foreach (var r in limits)
            {
                if (r.width < 0.01f && r.height < 0.01f) continue;
                Edge(r, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), Vector2.down); Edge(r, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), Vector2.up);
                Edge(r, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), Vector2.left); Edge(r, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), Vector2.right);
            }
            foreach (var kv in kits) kv.Value.Build(holder, "Edge fence", false, true);

            // Two spots that need something of their own: a gap in the fence at the lodge road, and the north side of a
            // rock in the woods, where snow runs up it and you couldn't tell where it starts.
            var own = new Kit(); float gy = RoughGround(-1289.6f, 689.8f);
            own.Box(wood, new Vector3(-1289.6f, gy + 1.0f, 689.8f), new Vector3(0.12f, 2.4f, 3.2f));
            for (int i = 0; i < 5; i++) { float bx = -1510.4f + i * 1.65f, bz = -132.7f - (i % 2) * 0.3f; Boulder(own, new Vector3(bx, RoughGround(bx, bz) - 0.15f, bz), 1.05f, 1.3f + i % 3 * 0.25f, i + 5, "#7E7872"); }
            // The gap between each end of the terminal's front and the airfield fence behind it.
            foreach (float ex in new[] { 261.65f, 338.35f }) own.Box(Sf("concrete", "#D9DBDC"), new Vector3(ex, 1.6f, 801.9f), new Vector3(0.3f, 3.2f, 2.9f));
            own.Build(holder, "Edge rocks", true, true);

            void Edge(Rect of, Vector2 a, Vector2 b, Vector2 into)
            {
                float len = (b - a).magnitude; if (len < 0.5f) return; var d = (b - a) / len; near.Clear();
                var strip = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 1, Mathf.Min(a.y, b.y) - 1, Mathf.Max(a.x, b.x) + 1, Mathf.Max(a.y, b.y) + 1);
                foreach (var s in Solids) if (s != of && s.Overlaps(strip)) near.Add(s);
                float from = -1; int n = Mathf.CeilToInt(len);
                for (int i = 0; i <= n; i++)
                {
                    bool open = i < n && Open(a + d * (len * (i + 0.5f) / n) + into * 0.45f);
                    if (open && from < 0) from = len * i / n;
                    if (!open && from >= 0) { float to = len * i / n; if (to - from > 1.2f) Run(a + d * from, a + d * to, into); from = -1; }
                }
            }

            bool Open(Vector2 q)
            {
                if (!World.Contains(q)) return false;
                foreach (var s in near) if (s.Contains(q)) return false;
                if (q.x > RiverW && q.x < RiverE && q.y < NorthZ) return false;                      // the river has its own banks
                if (q.y < SandEdge + 2 && RoughGround(q.x, q.y) < OceanY + 1.6f) return false;        // a beach: you see the sea
                if (Mathf.Abs(q.x - CargoTunnel.NorthX) < 8 && q.y > CargoTunnel.RoadZ - 30 && q.y < CargoTunnel.RoadZ - 5) return true;      // beside the truck tunnel's ramp: the fence runs along the road
                foreach (var h in WaysAt(q.x, q.y, 0.6f, hitsA)) { float up = h.H - (q.x < Mtn.East ? Mtn.H(q.x, q.y) : 0); if (up > -1 && up < LimitHigh + 0.6f) return false; }
                return true;
            }

            void Run(Vector2 a, Vector2 b, Vector2 into)
            {
                a -= into * 0.12f; b -= into * 0.12f; float len = (b - a).magnitude; LimitMetres += len; int n = Mathf.Max(1, Mathf.CeilToInt(len / LimitStep));
                bool hills = a.x < Mtn.East; float tall = LimitHigh; Vector3 G(int i) { var q = Vector2.Lerp(a, b, i / (float)n); return new Vector3(q.x, RoughGround(q.x, q.y), q.y); }
                var p = G(0); float u = 0;
                for (int i = 0; i <= n; i++)
                {
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / 60), Mathf.FloorToInt(p.z / 60)); if (!kits.TryGetValue(key, out var k)) kits[key] = k = new Kit { Chart = true };
                    var up = Vector3.up; if (hills) k.Tube(wood, p - up * 0.6f, p + up * (tall + 0.12f), 0.075f, 6); else { k.Tube(steel, p - up * 0.3f, p + up * (tall + 0.05f), 0.035f, 6); k.Dome(steel, p + up * (tall + 0.05f), 0.045f, 0.04f, 6, 2); }
                    if (i == n) break;
                    var q = G(i + 1); float w = (q - p).magnitude, u1 = u + w / 0.62f, v1 = (tall + 0.25f) / 0.62f; var low = up * -0.25f; var high = up * tall;
                    k.Tube(steel, p + high, q + high, 0.02f, 5, false); k.Tube(steel, p + up * 0.1f, q + up * 0.1f, 0.008f, 4, false);
                    k.Quad(WireMesh, p + low, p + high, q + high, q + low, new Vector2(u, 0), new Vector2(u, v1), new Vector2(u1, v1), new Vector2(u1, 0));
                    k.Quad(WireMesh, q + low, q + high, p + high, p + low, new Vector2(u1, 0), new Vector2(u1, v1), new Vector2(u, v1), new Vector2(u, 0));
                    p = q; u = u1;
                }
            }
        }
    }
}
