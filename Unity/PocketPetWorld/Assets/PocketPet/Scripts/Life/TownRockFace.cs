using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Real rock on the steep walls round a mountain basin. The mountains are one sheet seen from above, so on a
    /// wall steeper than it is wide their picture stretches into long smears. This lays a face of its own over the
    /// steep parts: measured along the wall and up it, so the rock keeps its size, with ledges that step back and
    /// snow lying on them. Where the wall eases off the face sinks into the ground, so there is no edge to see.
    public partial class Town
    {
        /// The mountain sheet's own height here (its squares are 5 m, so between corners it differs from Mtn.Grid).
        float SheetY(float x, float z)
        {
            const float step = 5, size = 121;
            float ox = World.xMin + Mathf.Floor((x - World.xMin) / size) * size, oz = Mtn.Field.yMin + Mathf.Floor((z - Mtn.Field.yMin) / size) * size;
            float ax = ox + Mathf.Floor((x - ox) / step) * step, az = oz + Mathf.Floor((z - oz) / step) * step;
            float bx = Mathf.Min(ax + step, ox + size), bz = Mathf.Min(az + step, oz + size);
            float s = Mathf.InverseLerp(ax, bx, x), t = Mathf.InverseLerp(az, bz, z);
            float a = Mtn.Grid(ax, az), c = Mtn.Grid(bx, bz);
            if (s >= t) { float b = Mtn.Grid(bx, az); return a + s * (b - a) + t * (c - b); }
            float d = Mtn.Grid(ax, bz); return a + t * (d - a) + s * (c - d);
        }

        /// The face round basin r, reaching Reach metres back from its edge.
        void RockFace(Rect r, float reach)
        {
            var rock = Surf.Get("rock", "#837D75", 0.75f, true); var snow = Surf.Get("snow", "#DDE3EA", 1, true);
            // Round the basin: straight along each side, fanning out at the corners.
            var foot = new List<Vector2>(); var outward = new List<Vector2>(); var along = new List<float>(); float run = 0;
            void Side(Vector2 a, Vector2 b, Vector2 o)
            {
                int n = Mathf.CeilToInt((b - a).magnitude / 3);
                for (int i = 0; i <= n; i++) { foot.Add(Vector2.Lerp(a, b, i / (float)n)); outward.Add(o); along.Add(run); if (i < n) run += (b - a).magnitude / n; }
                var next = new Vector2(o.y, -o.x);
                for (int i = 1; i < 14; i++) { float t = i / 14f * Mathf.PI / 2; run += 2.6f; foot.Add(b); outward.Add(o * Mathf.Cos(t) + next * Mathf.Sin(t)); along.Add(run); }
                run += 2.6f;
            }
            Vector2 sw = new Vector2(r.xMin, r.yMin), se = new Vector2(r.xMax, r.yMin), nw = new Vector2(r.xMin, r.yMax), ne = new Vector2(r.xMax, r.yMax);
            Side(sw, nw, Vector2.left); Side(nw, ne, Vector2.up); Side(ne, se, Vector2.right); Side(se, sw, Vector2.down);
            foot.Add(foot[0]); outward.Add(outward[0]); along.Add(run);

            int wide = foot.Count, fine = Mathf.CeilToInt(reach / 0.5f); const int rows = 60;
            var at = new Vector3[wide, rows]; var up = new float[wide, rows]; var shown = new float[wide, rows]; var soft = new Vector3[wide, rows];
            var len = new float[fine + 1]; var high = new float[fine + 1];
            for (int i = 0; i < wide; i++)
            {
                for (int k = 0; k <= fine; k++)
                {
                    var q = foot[i] + outward[i] * (k * reach / fine); high[k] = Mathf.Max(Mtn.Grid(q.x, q.y), SheetY(q.x, q.y));
                    len[k] = k == 0 ? 0 : len[k - 1] + new Vector2(reach / fine, high[k] - high[k - 1]).magnitude;
                }
                for (int j = 0, k = 0; j < rows; j++)
                {
                    float l = len[fine] * j / (rows - 1); while (k < fine - 1 && len[k + 1] < l) k++;
                    float f = Mathf.InverseLerp(len[k], len[k + 1], l); var q = foot[i] + outward[i] * ((k + f) * reach / fine); float y = Mathf.Lerp(high[k], high[k + 1], f);
                    float gx = (Mtn.Grid(q.x + 2, q.y) - Mtn.Grid(q.x - 2, q.y)) / 4, gz = (Mtn.Grid(q.x, q.y + 2) - Mtn.Grid(q.x, q.y - 2)) / 4, slope = Mathf.Sqrt(gx * gx + gz * gz);
                    float m = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1.5f, slope + (Mathf.PerlinNoise(q.x / 9 + 2.3f, (q.y + y) / 9 + 5.1f) - 0.5f) * 0.5f));
                    if (!Mtn.In(q.x, q.y) || q.x < World.xMin + 6 || Mtn.OnPath(q.x, q.y, 6) != null) m = 0;
                    // Ledges: the wall climbs nearly straight, then steps back. They tilt and wander a little.
                    float bed = (y + q.x * 0.05f + (Mathf.PerlinNoise(q.x / 34 + 8.2f, q.y / 34 + 3.7f) - 0.5f) * 9) / 12.5f, step = bed - Mathf.Floor(bed);
                    float ledge = Mathf.Min(step / 0.76f, (1 - step) / 0.24f) * (1.4f + 1.8f * Mathf.PerlinNoise(q.x / 19 + 4.4f, q.y / 19 + Mathf.Floor(bed) * 3.1f));
                    float lump = 1.7f * Mathf.PerlinNoise(q.x / 6.5f + y / 11 + 1.9f, q.y / 6.5f + y / 9 + 6.6f) + 0.8f * Mathf.PerlinNoise(along[i] / 2.9f + 7.7f, y / 3.7f + 2.8f);
                    var flat = new Vector3(-gx, 0, -gz) / Mathf.Max(slope, 0.01f); var n = new Vector3(-gx, 1, -gz).normalized;
                    at[i, j] = new Vector3(q.x, y, q.y) + n * Mathf.Lerp(-1.8f, 0.5f, m) + flat * ((ledge + lump) * m);
                    up[i, j] = l; shown[i, j] = m;
                }
            }
            // The ends of the ring are one line: the same light on both.
            int last = wide - 1;
            for (int i = 0; i < wide; i++)
                for (int j = 0; j < rows; j++)
                {
                    int a = i == 0 ? last - 1 : i - 1, b = i == last ? 1 : i + 1, c = Mathf.Max(0, j - 1), d = Mathf.Min(rows - 1, j + 1);
                    soft[i, j] = Vector3.Cross(at[i, d] - at[i, c], at[b, j] - at[a, j]).normalized;
                }
            const int part = 32;
            for (int from = 0; from < last; from += part)
                foreach (bool white in new[] { false, true })
                {
                    var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var tan = new List<Vector4>(); var t = new List<int>(); var seen = new Dictionary<int, int>();
                    // The pattern slides and bends along the wall, so its repeats never line up in rows.
                    Vector2 Pattern(int i, int j)
                    {
                        var p = at[i, j]; float bend = Mathf.PerlinNoise(p.x / 47 + 3.3f, (p.z + p.y * 1.3f) / 47 + 8.8f), lift = Mathf.PerlinNoise(p.x / 61 + 12.6f, p.z / 61 + 1.4f);
                        return new Vector2(along[i] + bend * 17 + up[i, j] * 0.13f, up[i, j] + lift * 19) / 2;
                    }
                    // Snow keeps to where the rock lies flat enough, and ends along a line, not at the corners of squares.
                    float Lies(int i, int j) { var p = at[i, j]; return shown[i, j] < 0.02f ? -1 : soft[i, j].y - 0.62f - 0.22f * (Mathf.PerlinNoise(p.x / 4.3f + 5.2f, p.z / 4.3f + p.y / 5 + 9.1f) - 0.5f); }
                    void Drift(int ai, int aj, int bi, int bj, int ci, int cj)
                    {
                        var ring = new[] { (i: ai, j: aj), (i: bi, j: bj), (i: ci, j: cj) }; int start = v.Count;
                        for (int e = 0; e < 3; e++)
                        {
                            var (p, q) = (ring[e], ring[(e + 1) % 3]); float f = Lies(p.i, p.j), g = Lies(q.i, q.j);
                            if (f >= 0) Lay(p, q, 0); if (f >= 0 != g >= 0) Lay(p, q, f / (f - g));
                        }
                        for (int k = start + 1; k + 1 < v.Count; k++) { t.Add(start); t.Add(k); t.Add(k + 1); }
                    }
                    void Lay((int i, int j) p, (int i, int j) q, float f)
                    {
                        var nor = Vector3.Lerp(soft[p.i, p.j], soft[q.i, q.j], f).normalized; var pos = Vector3.Lerp(at[p.i, p.j], at[q.i, q.j], f) + nor * 0.07f; var side = Vector3.Cross(nor, Vector3.forward).normalized;
                        v.Add(pos); n.Add(nor); u.Add(new Vector2(pos.x, pos.z) / 2); tan.Add(new Vector4(side.x, side.y, side.z, -1));
                    }
                    int Corner(int i, int j)
                    {
                        int key = i * rows + j; if (seen.TryGetValue(key, out int k)) return k;
                        var nor = soft[i, j]; var side = (at[Mathf.Min(i + 1, last), j] - at[Mathf.Max(i - 1, 0), j]).normalized; side = (side - nor * Vector3.Dot(side, nor)).normalized;
                        v.Add(at[i, j]); n.Add(nor); u.Add(Pattern(i, j)); tan.Add(new Vector4(side.x, side.y, side.z, Vector3.Cross(nor, side).y >= 0 ? 1 : -1));
                        return seen[key] = v.Count - 1;
                    }
                    for (int i = from; i < Mathf.Min(from + part, last); i++)
                        for (int j = 0; j + 1 < rows; j++)
                        {
                            if (Mathf.Max(Mathf.Max(shown[i, j], shown[i + 1, j]), Mathf.Max(shown[i, j + 1], shown[i + 1, j + 1])) <= 0.02f) continue;
                            if (white) { Drift(i, j, i, j + 1, i + 1, j + 1); Drift(i, j, i + 1, j + 1, i + 1, j); continue; }
                            int a = Corner(i, j), b = Corner(i, j + 1), c = Corner(i + 1, j + 1), d = Corner(i + 1, j);
                            t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d);
                        }
                    if (t.Count == 0) continue;
                    var mesh = new Mesh { name = white ? "Snow on the ledges" : "Rock face" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTangents(tan); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                    MeshPack.Early(mesh);
                    var go = new GameObject("Mountains"); go.transform.SetParent(pineRoot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var show = go.AddComponent<MeshRenderer>(); show.sharedMaterial = white ? snow : rock; show.shadowCastingMode = ShadowCastingMode.Off;
                }
        }
    }
}
