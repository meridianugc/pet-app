using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Halls you walk into and what stands in them (a club, a fish auction, a beer tent), landing stages, steel bridges, container ships.
    public abstract partial class EuroCity
    {
        /// Four walls and a flat ceiling with an open doorway in the front, 2*W wide and D deep behind v = 0. doors is half a doorway.
        /// back: another doorway in the back wall. The front of the building stays with whoever draws it (Rows, Opening).
        protected void Shell(Kit k, Kit ki, Site s, float W, float D, float H, float door, float high, Material outer, Material inner, Material floor, bool back = false, Material over = null)
        {
            const float T = 0.7f; void Wall(Site q, float u0, float u1, float y0, float y1, float cut = 0) { q.Box(k, outer, u0, u1, y0, y1, 0, T * 0.6f); float ca = cut > 0 || u0 > -W + 0.01f ? cut : T * 0.6f, cb = cut > 0 || u1 < W - 0.01f ? cut : T * 0.6f; q.Box(ki, inner, u0 + ca, u1 - cb, y0, y1, T * 0.6f, T); if (y0 < 1) q.Solid(u0, u1, 0, T); }
            foreach (var (q, open) in new[] { (s, true), (s.In(0, 0, D, 180), back) }) { if (!open) { Wall(q, -W, W, 0, H); continue; } Wall(q, -W, -door, 0, H); Wall(q, door, W, 0, H); Wall(q, -door, door, high, H); }
            Wall(s.In(-W, 0, D / 2, 90), -D / 2, D / 2, 0, H, T * 0.6f); Wall(s.In(W, 0, D / 2, -90), -D / 2, D / 2, 0, H, T * 0.6f); s.Box(ki, over ?? shade, -W + T, W - T, H - 0.3f, H - 0.1f, T, D - T); { int n = Mathf.RoundToInt(W * 2 / 5); for (int i = 0; i <= n; i++) { float u = Mathf.Lerp(-W + 1, W - 1, i / (float)n); s.Box(ki, over ?? wood, u - 0.16f, u + 0.16f, H - 0.72f, H - 0.3f, T, D - T); } }
            var a = s.W(-W + T * 0.5f, 0, 0) - P(0, 0, 0); var b = s.W(W - T * 0.5f, 0, D) - P(0, 0, 0); ki.Ground(floor, L.R(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)), s.W(0, 0, 0).y + 0.05f, 0.4f);
        }

        /// Closes the corners of a square deck so that a round floor is left.
        protected void Round(Rooftops.Deck deck, float x, float z, float r) { int n = Mathf.CeilToInt(r); for (int i = -n; i < n; i++) { float m = i + 0.5f, w = Mathf.Sqrt(Mathf.Max(0, r * r - m * m)); if (r - w < 0.3f) continue; foreach (int e in new[] { -1, 1 }) { float c = x + e * (w + (r - w) / 2); Rooftops.Block(deck, P(c, z + m).x, P(c, z + m).z, r - w, 1); } } }

        /// A long table with two benches and full glasses on it.
        protected void BeerTable(float x, float z, float yaw) { var s = At(x, z, yaw); var k = K(x, z); s.Box(k, wood, -1.9f, 1.9f, 0.7f, 0.78f, -0.4f, 0.4f); foreach (int e in new[] { -1, 1 }) { s.Box(k, wood, -1.9f, 1.9f, 0.4f, 0.46f, e * 0.85f - 0.16f, e * 0.85f + 0.16f); foreach (int a in new[] { -1, 1 }) { s.Box(k, iron, a * 1.5f - 0.03f, a * 1.5f + 0.03f, 0, 0.7f, e * 0.3f - 0.03f, e * 0.3f + 0.03f); s.Box(k, iron, a * 1.5f - 0.03f, a * 1.5f + 0.03f, 0, 0.4f, e * 0.85f - 0.12f, e * 0.85f + 0.12f); } } for (int i = 0; i < 4; i++) { var o = s.W(-1.5f + i, 0.78f, i % 2 * 0.36f - 0.18f); k.Cyl(M("#E8A93A", 0.8f), o, 0.055f, 0.17f, 8); k.Cyl(white, o + Vector3.up * 0.17f, 0.06f, 0.04f, 8); } s.Solid(-1.9f, 1.9f, -1, 1); }

        /// A wooden stage on the water you can walk out on. It has to touch the quay, or another one.
        protected void Pontoon(float x0, float z0, float x1, float z1, string hex = "#A8947A")
        {
            var plank = PocketPet.Look.Wood(hex); var r = L.R(x0, z0, x1, z1); L.Dry.Add(r); L.Map.Add((r, Shapes.Hex("#E3D6BC"), 3)); spans.Add(Rect.MinMaxRect(x0, z0, x1, z1)); bool alongX = x1 - x0 > z1 - z0; float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            if (alongX) Pier("Pontoon", P(x0, 0.05f, cz), P(x1, 0.05f, cz), (z1 - z0) / 2); else Pier("Pontoon", P(cx, 0.05f, z0), P(cx, 0.05f, z1), (x1 - x0) / 2);
            float len = alongX ? x1 - x0 : z1 - z0; for (float t = 0; t < len - 0.1f; t += 40) { float e = Mathf.Min(len, t + 40); var k = alongX ? K(x0 + (t + e) / 2, cz) : K(cx, z0 + (t + e) / 2); if (alongX) B(k, plank, x0 + t, x0 + e, -0.5f, 0.04f, z0, z1); else B(k, plank, x0, x1, -0.5f, 0.04f, z0 + t, z0 + e); for (float p = t + 2; p < e; p += 8) foreach (int s in new[] { -1, 1 }) k.Cyl(M("#3A3D42", 0.3f), alongX ? P(x0 + p, -4, cz + s * ((z1 - z0) / 2 - 0.3f)) : P(cx + s * ((x1 - x0) / 2 - 0.3f), -4, z0 + p), 0.22f, 5, 8); }
        }

        /// A long road bridge north and south over wide water: steel arches either side of the road, stone piers under them.
        protected void Arched(string name, float x0, float z0, float x1, float z1, float level, int arches, string hex)
        {
            spans.Add(Rect.MinMaxRect(x0, z0, x1, z1)); var w = L.R(x0, z0, x1, z1); L.Dry.Add(w); L.Roads.Add(w); L.Map.Add((w, Shapes.Hex("#F3E9D6"), 3)); var m = M(hex, 0.4f); float cx = (x0 + x1) / 2, half = (x1 - x0) / 2, part = (z1 - z0) / arches;
            for (int i = 0; i < arches; i++)
            {
                float a = z0 + i * part, b = a + part, c = (a + b) / 2; var k = K(cx, c); k.Ground(asphalt, L.R(x0, a - (i == 0 ? 0.5f : 0), x1, b + (i == arches - 1 ? 0.5f : 0)), 0.02f, 0.3f); B(k, m, x0, x1, -0.9f, -0.02f, a, b); const int N = 14; float rise = part * 0.24f;
                foreach (int e in new[] { -1, 1 })
                {
                    float x = cx + e * (half - 0.3f); Vector3 A(int j, float up) { float t = j / (float)N; return P(x, Mathf.Sin(t * Mathf.PI) * rise + up, Mathf.Lerp(a, b, t)); }
                    for (int j = 0; j < N; j++) { k.Tube(m, A(j, 0.2f), A(j + 1, 0.2f), 0.34f, 6, false); k.Tube(m, A(j, 1.9f), A(j + 1, 1.9f), 0.26f, 6, false); k.Tube(m, A(j, 0.2f), A(j + 1, 1.9f), 0.1f, 4, false); if (j > 0) k.Tube(m, P(x, 0, A(j, 0).z - P(0, 0, 0).z), A(j, 0.2f), 0.08f, 4, false); }
                    foreach (float y in new[] { 0.55f, 1.05f }) k.Tube(iron, P(x - e * 0.5f, y, a), P(x - e * 0.5f, y, b), 0.04f, 5, false); for (float z = a; z < b; z += 2) k.Cyl(iron, P(x - e * 0.5f, 0, z), 0.035f, 1.05f, 5, false); Solid(x - 0.55f, a, x + 0.35f, b); if (i > 0) k.Cyl(stone, P(cx + e * half * 0.5f, level - 1.5f, a), half * 0.55f, -level + 0.7f, 10, true, 0.4f, half * 0.45f);
                }
                for (int j = 4; j <= N - 4; j += 3) { float t = j / (float)N, y = Mathf.Sin(t * Mathf.PI) * rise + 1.9f, z = Mathf.Lerp(a, b, t); k.Tube(m, P(x0 + 0.3f, y, z), P(x1 - 0.3f, y, z), 0.16f, 5, false); }
            }
            Road(name, Town.WayStreet, Mathf.Min(half * 2 - 3, 8), true, cx, z0 - 7, cx, z1 + 7); Lamps(x0 + 1.1f, z0 + 4, x0 + 1.1f, z1 - 4, Mathf.RoundToInt((z1 - z0) / 24)); Lamps(x1 - 1.1f, z0 + 16, x1 - 1.1f, z1 - 16, Mathf.RoundToInt((z1 - z0) / 30));
        }

        /// A container ship, the boxes stacked high on her and the bridge near the stern. yaw 0 points north.
        protected void BoxShip(Vector3 at, float yaw, string hull, float len, int seed)
        {
            if (AutoYards) { var o = L.W(0, 0, 0); freight.Add((new Vector3(at.x - o.x, at.y - o.y, at.z - o.z), yaw, hull, len, seed)); return; } BoxShipOut(at, yaw, hull, len, seed);
        }
        void BoxShipOut(Vector3 at, float yaw, string hull, float len, int seed)
        {
            Town.EuroThing(L, at, len * 0.4f, len * 0.4f, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); var r = new System.Random(seed); string[] c = { "#A83A2E", "#2F5D8A", "#D98A2E", "#3E7A56", "#8E9499", "#6E2F4A", "#E3DFD2" }; float wide = len * 0.15f, high = len * 0.075f; Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z); void Bx(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, A(x, y, z), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true);
                Town.EuroHull(k, p, q, M(hull, 0.45f), M("#8E4A3E", 0.2f), len, wide, high, len * 0.025f, 0.2f, 0.5f); int bays = Mathf.FloorToInt((len * 0.72f) / 13), rows = Mathf.FloorToInt((wide - 0.6f) / 2.5f);
                for (int b = 0; b < bays; b++) { float z = -len * 0.27f + b * 13 + (b > bays / 5 ? 3 : 0); int most = b == bays - 1 ? 2 : 4; for (int i = 0; i < rows; i++) { int n = Mathf.Max(1, most - r.Next(3)); float x = (i - (rows - 1) / 2f) * 2.5f; for (int j = 0; j < n; j++) Bx(M(c[r.Next(7)], 0.2f), x, high + 1.4f + j * 2.62f, z, 2.42f, 2.55f, 12.1f); } }
                float back = -len * 0.38f; Bx(white, 0, high + 10, back, wide * 0.8f, 20, 8); Bx(white, 0, high + 20.6f, back + 1, wide * 1.04f, 2.6f, 5); Bx(dark, 0, high + 20.9f, back + 3.55f, wide * 0.98f, 1.1f, 0.12f); for (int f = 0; f < 5; f++) for (int i = 0; i < 6; i++) Bx(dark, (i - 2.5f) * wide * 0.12f, high + 3 + f * 3.4f, back + 4.04f, wide * 0.07f, 1.2f, 0.1f); Bx(M(hull, 0.3f), 0, high + 24, back - 5, 4.4f, 9, 4.4f); k.Tube(steel, A(0, high + 21, back + 1), A(0, high + 29, back + 1), 0.16f, 6);
            });
        }

        /// A toy train going round and round on a table while somebody is near enough to see it.
        protected void ToyLine(Vector3 mid, float rx, float rz, string engine, string wagon, int wagons, float pace)
        {
            var go = new GameObject("Toy train"); go.transform.SetParent(L.Tile(mid), true); go.transform.position = mid; var t = go.AddComponent<ToyTrain>(); t.Rx = rx; t.Rz = rz; t.Pace = pace; for (int i = 0; i <= wagons; i++) { var c = new GameObject("Wagon").transform; c.SetParent(go.transform, false); var b = Shapes.Box(c, new Vector3(0, 0.05f, 0), new Vector3(0.09f, 0.1f, 0.3f), Shapes.Mat(Shapes.Hex(i == 0 ? engine : wagon), 0.5f), "Toy"); foreach (var x in b.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x); t.Cars.Add(c); }
        }
    }

    public class ToyTrain : MonoBehaviour
    {
        public float Rx = 1, Rz = 1, Pace = 0.5f; public readonly List<Transform> Cars = new List<Transform>(); float at;
        void Update()
        {
            var cam = Camera.main; if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 30 * 30) return; at += Pace * Time.deltaTime / Mathf.Max(0.1f, (Rx + Rz) / 2);
            for (int i = 0; i < Cars.Count; i++) { float a = at - i * 0.34f / ((Rx + Rz) / 2); Cars[i].localPosition = new Vector3(Mathf.Cos(a) * Rx, 0, Mathf.Sin(a) * Rz); Cars[i].localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a) * Rx, 0, Mathf.Cos(a) * Rz)); }
        }
    }
}
