using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Finds everything that stops you with nothing there to see. The ground is cut into half-metre squares. Every
    /// shape in the world is cut to the height of a person and drawn onto them, triangle by triangle, so a merged
    /// street only counts where its walls really are. Then the squares you can get to, on foot and by car, are filled
    /// in from the street outside home with the game's own rules, and wherever that filling stops there has to be
    /// something visible within arm's reach. Only used by the "wallscan" tours (LifeWallScanShots.cs).
    public partial class Town
    {
        public class WallScan
        {
            public const float C = 0.5f, Low = 0.25f, High = 2.2f;   // the size of a square; what's lower than your shin or over your head can't stop you
            const int Near = 2;                                       // squares between where you stop and what you see: a metre or a bit more
            public const byte Seen = 1, Hidden = 2, Wet = 4, Distant = 8, Rail = 16;

            public readonly Rect Area; public readonly int W, H; public readonly Abroad.Land Land;
            public readonly byte[] See, Close;                        // what's drawn in each square; the same with its neighbours
            public readonly byte[] Foot, Drive;                       // 1 blocked, 2 reached, 4 stops you with nothing to see, 8 stops you
            readonly Town town; readonly float[] ground; readonly int gw, gh; const float GC = 2;
            readonly HashSet<int> done = new HashSet<int>(); readonly Dictionary<string, int> closed = new Dictionary<string, int>();
            public bool AtOnce;                                        // read without a pause: what you read is only there for a moment
            readonly sbyte[] landTop, wetTop;                                // the top of the ground and of the water in each square, in steps of 5 cm
            public int Shapes, Closed, Broken; public long Triangles; public Action<string> Beat;
            public readonly StringBuilder Log = new StringBuilder();

            public WallScan(Town t, Rect area, Abroad.Land land, bool room = false, float floor = 0)
            {
                town = t; Area = area; Land = land; W = Mathf.CeilToInt(area.width / C); H = Mathf.CeilToInt(area.height / C);
                See = new byte[W * H]; Close = new byte[W * H]; Foot = new byte[W * H]; Drive = new byte[W * H]; landTop = new sbyte[W * H]; wetTop = new sbyte[W * H]; for (int i = 0; i < landTop.Length; i++) landTop[i] = wetTop[i] = sbyte.MinValue;
                gw = Mathf.CeilToInt(area.width / GC) + 2; gh = Mathf.CeilToInt(area.height / GC) + 2; ground = new float[gw * gh];
                for (int z = 0; z < gh; z++) for (int x = 0; x < gw; x++) { float wx = area.xMin + x * GC, wz = area.yMin + z * GC; ground[z * gw + x] = room ? floor : land != null ? Top(land, wx, wz) : Manor.In(wx, wz) ? Manor.H(wx, wz) : RoughGround(wx, wz); }
            }

            public Vector2 At(int i) => new Vector2(Area.xMin + (i % W + 0.5f) * C, Area.yMin + (i / W + 0.5f) * C);
            public int Index(float x, float z) { int cx = Mathf.FloorToInt((x - Area.xMin) / C), cz = Mathf.FloorToInt((z - Area.yMin) / C); return cx < 0 || cz < 0 || cx >= W || cz >= H ? -1 : cz * W + cx; }

            /// The ground there, or the top of a wall-walk that is solid all the way down.
            static float Top(Abroad.Land land, float x, float z) { float y = Abroad.H(x, z); foreach (var d in land.Decks) if (d.Solidly(x, z) && d.Over(x, z, out _, out _, out float h) && (h > y || d.Beach)) y = h; return y; }

            float Ground(float x, float z)
            {
                if (float.IsNaN(x) || float.IsNaN(z)) return 0;
                float fx = Mathf.Clamp((x - Area.xMin) / GC, 0, gw - 1.001f), fz = Mathf.Clamp((z - Area.yMin) / GC, 0, gh - 1.001f); int ix = (int)fx, iz = (int)fz; fx -= ix; fz -= iz; int i = iz * gw + ix;
                return Mathf.Lerp(Mathf.Lerp(ground[i], ground[i + 1], fx), Mathf.Lerp(ground[i + gw], ground[i + gw + 1], fx), fz);
            }

            // ---------- What there is to see ----------

            /// Is anything standing in this patch?
            public bool Stands(float x0, float z0, float x1, float z1)
            {
                for (float z = z0 + C / 2; z < z1; z += C) for (float x = x0 + C / 2; x < x1; x += C) { int i = Index(x, z); if (i >= 0 && (See[i] & Seen) != 0) return true; }
                return false;
            }

            readonly HashSet<(Vector3, Vector3, int, byte, string, int)> again = new HashSet<(Vector3, Vector3, int, byte, string, int)>();
            void Mark(float x, float z, byte what) { int i = Index(x, z); if (i >= 0) See[i] |= what; }

            /// The engine gives the number of a shape that was taken down to a new one, which would then count as read: called when pieces come and go.
            public void Forget() => done.Clear();

            /// Reads every shape under 'root' that hasn't been read yet.
            public IEnumerator Read(Transform root, HashSet<Transform> leaveOut, Func<Transform, string> hidden)
            {
                var list = root.GetComponentsInChildren<MeshFilter>(true); int n = 0;
                foreach (var f in list)
                {
                    if (f == null || !done.Add(f.GetInstanceID())) continue;
                    var m = f.sharedMesh; var r = f.GetComponent<MeshRenderer>();
                    if (m == null || r == null || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                    var b = m.bounds; var to = f.transform.localToWorldMatrix; var box = Bounds(b, to);
                    if (box.max.x < Area.xMin || box.min.x > Area.xMax || box.max.z < Area.yMin || box.min.z > Area.yMax) continue;
                    if (!f.gameObject.activeInHierarchy || leaveOut != null)
                    {
                        bool skip = false; if (leaveOut != null) for (var t = f.transform; t != null; t = t.parent) if (leaveOut.Contains(t)) { skip = true; break; }
                        if (skip) continue;
                    }
                    byte what = Seen;
                    if (!f.gameObject.activeInHierarchy) { string why = hidden(f.transform); if (why != null) what = why == "far" ? Distant : Hidden; }
                    else if (hidden(f.transform) == "far") what = Distant;
                    // A wood or a street that came back as you walked round: the same shape in the same place, read before.
                    if (Land != null && !again.Add((box.center, box.extents, m.vertexCount, what, f.name, r.sharedMaterial != null ? r.sharedMaterial.GetInstanceID() : 0 /* two colors of containers can fill the very same space */))) continue;
                    try { Draw(m, to, box, what, IsWet(f, r)); } catch (Exception e) { Log.AppendLine("couldn't read " + f.name + " in " + (f.transform.parent != null ? f.transform.parent.name : "") + ": " + e.Message); }
                    Shapes++;
                    if (++n % 400 == 0 && !AtOnce) { if (n % 4000 == 0) Beat?.Invoke("shapes read: " + n); yield return null; }
                }
            }

            /// Somebody standing or sitting there is something you see.
            public void People()
            {
                foreach (var s in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
                    if (s.enabled && s.gameObject.activeInHierarchy) { var c = s.bounds.center; for (float x = -0.25f; x < 0.3f; x += 0.25f) for (float z = -0.25f; z < 0.3f; z += 0.25f) Mark(c.x + x, c.z + z, Seen); }
            }

            /// The floor there: how high it is, or that there's none (within 4 m down).
            public string Floor(float x, float z) { int i = Index(x, z); return i < 0 || landTop[i] == sbyte.MinValue ? "none" : (landTop[i] / 20f).ToString("0.0"); }

            static Bounds Bounds(Bounds b, Matrix4x4 m)
            {
                var c = m.MultiplyPoint3x4(b.center); Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2), e = b.extents;
                return new Bounds(c, 2 * new Vector3(Mathf.Abs(x.x) * e.x + Mathf.Abs(y.x) * e.y + Mathf.Abs(z.x) * e.z, Mathf.Abs(x.y) * e.x + Mathf.Abs(y.y) * e.y + Mathf.Abs(z.y) * e.z, Mathf.Abs(x.z) * e.x + Mathf.Abs(y.z) * e.y + Mathf.Abs(z.z) * e.z));
            }

            static bool IsWet(MeshFilter f, MeshRenderer r)
            {
                bool Says(string s) { s = s.ToLowerInvariant(); foreach (var w in new[] { "water", "ocean", "pond", "lake", "river", "sea bed", "surf sea" }) if (s.Contains(w)) return true; return false; }      // not "surf": that's every surface
                if (Says(f.name)) return true;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue; if (Says(m.name)) return true;
                    if (m.shader != null) { string n = m.shader.name.ToLowerInvariant(); if (n.Contains("sea") || n.Contains("water") || n.Contains("pool")) return true; }
                }
                return false;
            }

            Vector3[] pts = new Vector3[0]; readonly Vector3[] cutA = new Vector3[12], cutB = new Vector3[12];

            void Draw(Mesh m, Matrix4x4 to, Bounds box, byte what, bool wet)
            {
                int[] tri = null; Vector3[] v = null;
                if (m.isReadable) { v = m.vertices; tri = m.triangles; }
                else if (!FromChip(m, out v, out tri))
                {
                    // A shape whose copy is gone: its box, unless it's so big that a box says nothing.
                    Closed++; closed.TryGetValue(m.name, out int had); closed[m.name] = had + 1;
                    if (box.size.x > 12 && box.size.z > 12) return;
                    float g = Ground(box.center.x, box.center.z); if (box.min.y > g + High || box.max.y < g + Low) return;
                    for (float x = box.min.x; x <= box.max.x; x += C) for (float z = box.min.z; z <= box.max.z; z += C) Mark(x, z, what);
                    return;
                }
                if (pts.Length < v.Length) pts = new Vector3[Mathf.Max(v.Length, 4096) * 3 / 2];
                if (wet)
                {
                    // A big flat sheet of water lies level while the ground under it goes up and down: measured square by square.
                    bool flat = true; float y0 = 0; for (int i = 0; i < v.Length && flat; i++) { float y = to.MultiplyPoint3x4(v[i]).y; if (i == 0) y0 = y; else flat = Mathf.Abs(y - y0) < 0.05f; }
                    if (flat && v.Length > 0)
                    {
                        for (int t = 0; t + 2 < tri.Length; t += 3) { Vector3 a = to.MultiplyPoint3x4(v[tri[t]]), b = to.MultiplyPoint3x4(v[tri[t + 1]]), c = to.MultiplyPoint3x4(v[tri[t + 2]]); a.y = b.y = c.y = 0; level = y0; Fill(a, b, c, -4, Deep, Wet, wetTop); level = float.NaN; }
                        Triangles += tri.Length / 3; return;
                    }
                }
                // Several sheets in one shape, each at its own height (a river and a lake): the big level ones are measured the same way, piece by piece.
                if (wet)
                {
                    var rest = new List<int>();
                    for (int t = 0; t + 2 < tri.Length; t += 3)
                    {
                        Vector3 a = to.MultiplyPoint3x4(v[tri[t]]), b = to.MultiplyPoint3x4(v[tri[t + 1]]), c = to.MultiplyPoint3x4(v[tri[t + 2]]); float y = a.y; bool big = Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)) > 144;
                        if (!big || Mathf.Abs(b.y - y) > 0.05f || Mathf.Abs(c.y - y) > 0.05f) { rest.Add(tri[t]); rest.Add(tri[t + 1]); rest.Add(tri[t + 2]); continue; }
                        a.y = b.y = c.y = 0; level = y; Fill(a, b, c, -4, Deep, Wet, wetTop); level = float.NaN; Triangles++;
                    }
                    tri = rest.ToArray();
                }
                for (int i = 0; i < v.Length; i++) { var p = to.MultiplyPoint3x4(v[i]); pts[i] = new Vector3(p.x, p.y - Ground(p.x, p.z), p.z); }
                Triangles += tri.Length / 3; bool decks = nearDeck != null && Land == null && town.Spans.Count > 0;
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    Vector3 a = pts[tri[t]], b = pts[tri[t + 1]], c = pts[tri[t + 2]]; if (float.IsNaN(a.x + b.x + c.x + a.z + b.z + c.z + a.y + b.y + c.y)) { Broken++; continue; }
                    if (Sheer) { Vector3 wa = a, wb = b, wc = c; wa.y += Ground(a.x, a.z); wb.y += Ground(b.x, b.z); wc.y += Ground(c.x, c.z); if (Relief(wa, wb, wc, out float low, out float top)) { if (!wet && (Mathf.Min(wa.y, Mathf.Min(wb.y, wc.y)) > top + High + 0.5f || Mathf.Max(wa.y, Mathf.Max(wb.y, wc.y)) < low - 5)) continue; } if (Steep(wa, wb, wc)) { Split(wa, wb, wc, what, 0); continue; } }
                    float lo = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), hi = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                    if (wet && lo < 1.5f && hi > -9) Fill(a, b, c, -9, 1.5f, Wet, wetTop);
                    else if (!wet && what == Seen && lo < Low && hi > -4) { var up = Vector3.Cross(b - a, c - a); if (Mathf.Abs(up.y) > 0.5f * up.magnitude) Fill(a, b, c, -4, Low, 0, landTop); }
                    if (lo < High && hi > Low) Fill(a, b, c, Low, High, what);
                    if (decks && (hi > -6 || a.x < Mtn.East) && lo < 40 && what == Seen) RailMarks(a, b, c);      // in a tunnel the ground is the mountain over it
                }
            }

            /// Where the ground drops off a rampart, a wall's corners can stand over ground of very different heights: such a triangle is cut small and each piece measured from its own ground.
            bool Sheer => Land != null && (sheer ??= Land.Decks.Exists(d => d.Fill)); bool? sheer;
            /// The lowest and highest ground under a triangle of up to 16 m, from a list of 4 m squares measured once: most of a wood hangs well over it, or stands on even ground.
            bool Relief(Vector3 a, Vector3 b, Vector3 c, out float lo, out float hi)
            {
                lo = 1e9f; hi = -1e9f; int x0 = Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - Area.xMin) / 4), x1 = Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Area.xMin) / 4), z0 = Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - Area.yMin) / 4), z1 = Mathf.FloorToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - Area.yMin) / 4), w = Mathf.CeilToInt(Area.width / 4), h = Mathf.CeilToInt(Area.height / 4);
                if (x0 < 0 || z0 < 0 || x1 >= w || z1 >= h || x1 - x0 > 4 || z1 - z0 > 4) return false; if (reliefLo == null) { reliefLo = new float[w * h]; reliefHi = new float[w * h]; for (int i = 0; i < reliefLo.Length; i++) reliefLo[i] = float.NaN; }
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    int i = z * w + x; if (float.IsNaN(reliefLo[i])) { float l = 1e9f, t = -1e9f; for (int j = 0; j <= 8; j++) for (int k = 0; k <= 8; k++) { float g = Ground(Area.xMin + (x + j / 8f) * 4, Area.yMin + (z + k / 8f) * 4); if (g < l) l = g; if (g > t) t = g; } reliefLo[i] = l; reliefHi[i] = t; }
                    if (reliefLo[i] < lo) lo = reliefLo[i]; if (reliefHi[i] > hi) hi = reliefHi[i];
                }
                return true;
            }
            float[] reliefLo, reliefHi;
            bool Steep(Vector3 a, Vector3 b, Vector3 c) { if (Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)) < 0.5f || Relief(a, b, c, out float even, out float over) && over - even <= 2) return false; float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z)); if (x1 < Area.xMin || x0 > Area.xMax || z1 < Area.yMin || z0 > Area.yMax || x1 - x0 > 300 || z1 - z0 > 300) return false; float lo = 1e9f, hi = -1e9f; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { float g = Ground(Mathf.Lerp(x0, x1, i / 4f), Mathf.Lerp(z0, z1, j / 4f)); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); } return hi - lo > 2; }
            void Split(Vector3 a, Vector3 b, Vector3 c, byte what, int deep)
            {
                if (deep < 14 && Steep(a, b, c)) { float ab = (a - b).sqrMagnitude, bc = (b - c).sqrMagnitude, ca = (c - a).sqrMagnitude; if (ab >= bc && ab >= ca) { var m = (a + b) / 2; Split(a, m, c, what, deep + 1); Split(m, b, c, what, deep + 1); } else if (bc >= ca) { var m = (b + c) / 2; Split(a, b, m, what, deep + 1); Split(a, m, c, what, deep + 1); } else { var m = (c + a) / 2; Split(a, b, m, what, deep + 1); Split(m, b, c, what, deep + 1); } return; }
                a.y -= Ground(a.x, a.z); b.y -= Ground(b.x, b.z); c.y -= Ground(c.x, c.z); if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < High && Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > Low) Fill(a, b, c, Low, High, what);
            }

            float Deep => Land != null ? 12 : 1.5f;      // a lake abroad may be this deep under a dock
            float level = float.NaN;      // how high the sheet of water being drawn lies

            /// The part of a triangle between two heights, drawn onto the squares.
            void Fill(Vector3 a, Vector3 b, Vector3 c, float low, float high, byte what, sbyte[] tops = null)
            {
                Vector3 v0 = a, up = Vector3.Cross(b - a, c - a); bool flat = tops != null && Mathf.Abs(up.y) > 1e-9f;
                cutA[0] = a; cutA[1] = b; cutA[2] = c; int n = 3;
                n = Cut(cutA, n, cutB, low, 1); if (n < 2) return; n = Cut(cutB, n, cutA, high, -1); if (n < 2) return;
                float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = cutA[i], q = cutA[(i + 1) % n]; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                    float len = Mathf.Max(Mathf.Abs(q.x - p.x), Mathf.Abs(q.z - p.z)); int k = Mathf.Min(20000, Mathf.CeilToInt(len / 0.25f));
                    if (float.IsNaN(level)) for (int s = 0; s <= k; s++) { float f = k == 0 ? 0 : (float)s / k; Mark(p.x + (q.x - p.x) * f, p.z + (q.z - p.z) * f, what); }
                }
                if (x1 - x0 < C || z1 - z0 < C) return;
                int cx0 = Mathf.Max(0, Mathf.FloorToInt((x0 - Area.xMin) / C)), cx1 = Mathf.Min(W - 1, Mathf.FloorToInt((x1 - Area.xMin) / C)), cz0 = Mathf.Max(0, Mathf.FloorToInt((z0 - Area.yMin) / C)), cz1 = Mathf.Min(H - 1, Mathf.FloorToInt((z1 - Area.yMin) / C));
                for (int cz = cz0; cz <= cz1; cz++)
                {
                    float z = Area.yMin + (cz + 0.5f) * C, l = 1e9f, r = -1e9f;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = cutA[i], q = cutA[(i + 1) % n]; if (p.z > z == q.z > z) continue;
                        float x = p.x + (q.x - p.x) * (z - p.z) / (q.z - p.z); l = Mathf.Min(l, x); r = Mathf.Max(r, x);
                    }
                    if (l > r) continue; int a0 = Mathf.Max(cx0, Mathf.FloorToInt((l - Area.xMin) / C)), a1 = Mathf.Min(cx1, Mathf.FloorToInt((r - Area.xMin) / C));
                    for (int cx = a0; cx <= a1; cx++)
                    {
                        int i = cz * W + cx;
                        if (!float.IsNaN(level)) { float o = level - Ground(Area.xMin + (cx + 0.5f) * C, z); if (o > (what == Wet ? -9 : -4) && o < Deep) { See[i] |= what; sbyte w = (sbyte)Mathf.Clamp(Mathf.RoundToInt(o * 20), -127, 127); if (w > tops[i]) tops[i] = w; } continue; }
                        See[i] |= what; if (!flat) continue;
                        float x = Area.xMin + (cx + 0.5f) * C, y = Mathf.Clamp(v0.y - (up.x * (x - v0.x) + up.z * (z - v0.z)) / up.y, low, high); sbyte t = (sbyte)Mathf.Clamp(Mathf.RoundToInt(y * 20), -127, 127); if (t > tops[i]) tops[i] = t;
                    }
                }
            }

            static int Cut(Vector3[] from, int n, Vector3[] into, float at, int side)
            {
                int k = 0;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = from[i], q = from[(i + 1) % n]; float dp = (p.y - at) * side, dq = (q.y - at) * side;
                    if (dp >= 0) into[k++] = p;
                    if (dp > 0 && dq < 0 || dp < 0 && dq > 0) into[k++] = Vector3.Lerp(p, q, dp / (dp - dq));
                }
                return k;
            }

            /// Anything that stands up from a deck, whichever deck is right under it.
            void RailMarks(Vector3 a, Vector3 b, Vector3 c)
            {
                Edge(a, b); Edge(b, c); Edge(c, a);
                void Edge(Vector3 p, Vector3 q)
                {
                    int k = Mathf.Min(4000, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(q.x - p.x), Mathf.Abs(q.z - p.z)) / 0.5f));
                    for (int s = 0; s <= k; s++)
                    {
                        var e = Vector3.Lerp(p, q, k == 0 ? 0 : (float)s / k); int i = Index(e.x, e.z);
                        if (i < 0 || (See[i] & Rail) != 0 || !nearDeck[i]) continue;
                        float y = e.y + Ground(e.x, e.z), d = Mathf.Max(town.DeckBelow(e.x, e.z, y - 0.15f), town.WayBelow(e.x, e.z, y - 0.15f, 0.8f)); if (d > 0.05f && y - d < 2) See[i] |= Rail;
                    }
                }
            }
            bool[] nearDeck;

            /// Marks the squares with a deck over them, before the shapes are read.
            public void Decks()
            {
                nearDeck = new bool[W * H]; if (Land != null) return;
                void Paint(float x0, float z0, float x1, float z1)
                {
                    int cx0 = Mathf.Max(0, Mathf.FloorToInt((x0 - Area.xMin) / C)), cx1 = Mathf.Min(W - 1, Mathf.FloorToInt((x1 - Area.xMin) / C)), cz0 = Mathf.Max(0, Mathf.FloorToInt((z0 - Area.yMin) / C)), cz1 = Mathf.Min(H - 1, Mathf.FloorToInt((z1 - Area.yMin) / C));
                    for (int z = cz0; z <= cz1; z++) for (int x = cx0; x <= cx1; x++) nearDeck[z * W + x] = true;
                }
                foreach (var o in town.Spans) { float w = o.R.Width / 2 + 3; if (o.R.Horizontal) Paint(o.Lo - 2, o.R.At - w, o.Hi + 2, o.R.At + w); else Paint(o.R.At - w, o.Lo - 2, o.R.At + w, o.Hi + 2); }
                foreach (var w in town.Ways) foreach (var p in w.P) if (p.y > 0.05f) Paint(p.x - w.Half - 6, p.z - w.Half - 6, p.x + w.Half + 6, p.z + w.Half + 6);
                foreach (var p in town.pierRects) Paint(p.xMin - 1, p.yMin - 1, p.xMax + 1, p.yMax + 1);
            }

            /// The graphics chip's copy of a shape (model files don't keep another).
            static bool FromChip(Mesh m, out Vector3[] v, out int[] tri)
            {
                v = null; tri = null;
                try
                {
                    if (!m.HasVertexAttribute(VertexAttribute.Position) || m.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32) return false;
                    int s = m.GetVertexAttributeStream(VertexAttribute.Position), at = m.GetVertexAttributeOffset(VertexAttribute.Position), size = m.GetVertexBufferStride(s);
                    using (var vb = m.GetVertexBuffer(s)) using (var ib = m.GetIndexBuffer())
                    {
                        if (vb == null || ib == null) return false;
                        var raw = new byte[vb.count * vb.stride]; vb.GetData(raw); v = new Vector3[m.vertexCount]; bool some = false;
                        for (int i = 0; i < v.Length; i++) { int o = i * size + at; v[i] = new Vector3(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4), BitConverter.ToSingle(raw, o + 8)); some |= v[i] != Vector3.zero; }
                        if (!some) return false;
                        var ix = new byte[ib.count * ib.stride]; ib.GetData(ix); var all = new List<int>();
                        for (int sub = 0; sub < m.subMeshCount; sub++)
                        {
                            var d = m.GetSubMesh(sub); if (d.topology != MeshTopology.Triangles) continue;
                            for (int i = 0; i < d.indexCount; i++) { int k = d.indexStart + i; all.Add(d.baseVertex + (ib.stride == 2 ? BitConverter.ToUInt16(ix, k * 2) : BitConverter.ToInt32(ix, k * 4))); }
                        }
                        tri = all.ToArray(); foreach (int i in tri) if (i < 0 || i >= v.Length) return false;
                        return true;
                    }
                }
                catch (Exception) { return false; }
            }

            public string ClosedOnes() { var l = new List<KeyValuePair<string, int>>(closed); l.Sort((a, b) => b.Value.CompareTo(a.Value)); var s = new StringBuilder(); for (int i = 0; i < l.Count && i < 25; i++) s.Append(l[i].Key + " " + l[i].Value + ", "); return s.ToString(); }

            // ---------- Where you can go ----------

            void Paint(byte[] on, Rect r, byte with)
            {
                int cx0 = Mathf.Max(0, Mathf.CeilToInt((r.xMin - Area.xMin) / C - 0.5f)), cx1 = Mathf.Min(W - 1, Mathf.CeilToInt((r.xMax - Area.xMin) / C - 0.5f) - 1), cz0 = Mathf.Max(0, Mathf.CeilToInt((r.yMin - Area.yMin) / C - 0.5f)), cz1 = Mathf.Min(H - 1, Mathf.CeilToInt((r.yMax - Area.yMin) / C - 0.5f) - 1);
                // Thinner than a square: it still stops you.
                if (cx1 < cx0) cx0 = cx1 = Mathf.Clamp(Mathf.FloorToInt((r.center.x - Area.xMin) / C), 0, W - 1);
                if (cz1 < cz0) cz0 = cz1 = Mathf.Clamp(Mathf.FloorToInt((r.center.y - Area.yMin) / C), 0, H - 1);
                for (int z = cz0; z <= cz1; z++) for (int x = cx0; x <= cx1; x++) on[z * W + x] |= with;
            }

            public List<Rect> FootRects, CarRects;

            public IEnumerator Rules(List<Rect> carSolids)
            {
                // Water under the ground isn't water you see.
                for (int i = 0; i < See.Length; i++) if ((See[i] & Wet) != 0 && landTop[i] > wetTop[i] + 1) See[i] &= unchecked((byte)~Wet);
                // Things with a height of their own, spread by a metre.
                for (int z = 0; z < H; z++)
                    for (int x = 0; x < W; x++)
                    {
                        byte s = See[z * W + x]; if (s == 0) continue;
                        for (int j = Mathf.Max(0, z - Near); j <= Mathf.Min(H - 1, z + Near); j++) for (int i = Mathf.Max(0, x - Near); i <= Mathf.Min(W - 1, x + Near); i++) Close[j * W + i] |= s;
                    }
                yield return null;
                bool inArea(Rect r) => r.Overlaps(Area);
                if (Land == null)
                {
                    FootRects = town.Solids.FindAll(inArea); CarRects = carSolids.FindAll(r => inArea(r) && !PocketPet.Pole.Owns(r));
                    var kept = town.Solids; town.Solids = new List<Rect>();
                    for (int z = 0; z < H; z++)
                    {
                        for (int x = 0; x < W; x++)
                        {
                            int i = z * W + x; var p = new Vector3(Area.xMin + (x + 0.5f) * C, 0, Area.yMin + (z + 0.5f) * C); p.y = Ground(p.x, p.z);
                            if (ParkingGarage.At(p) != null) { Foot[i] = Drive[i] = 1; Close[i] |= Seen; continue; }
                            if (!town.Walkable(p)) Foot[i] = 1;
                            if (Manor.Blocked(new Vector2(p.x, p.z))) Drive[i] = 1;
                        }
                        if (z % 200 == 0) { town.Solids = kept; Beat?.Invoke("rules, line " + z); yield return null; town.Solids = new List<Rect>(); }
                    }
                    town.Solids = kept;
                    foreach (var r in FootRects) Paint(Foot, r, 1); foreach (var r in CarRects) Paint(Drive, r, 1);
                }
                else
                {
                    // Only what stands at the height of the ground: a rail up on the pier stops nobody on the sand under it.
                    FootRects = CarRects = new List<Rect>();
                    for (int i = 0; i < Land.Solids.Count; i++) { var r = Land.Solids[i]; if (inArea(r) && Land.Reaches(i, Ground(r.center.x, r.center.y) + 0.02f)) FootRects.Add(r); }
                    for (int z = 0; z < H; z++)
                    {
                        for (int x = 0; x < W; x++)
                        {
                            int i = z * W + x; var q = new Vector2(Area.xMin + (x + 0.5f) * C, Area.yMin + (z + 0.5f) * C); bool water = Land.OnWater(q);
                            if (water && !Wade(q)) { Foot[i] = Drive[i] = 1; continue; }
                            if (Basement.StopsWalk(q.x, q.y)) Foot[i] = 1;
                        }
                        if (z % 200 == 0) { Beat?.Invoke("rules, line " + z); yield return null; }
                    }
                    foreach (var r in FootRects) { Paint(Foot, r, 1); Paint(Drive, r, 1); }
                }
            }

            /// Water you can walk on into: a beach that goes on under it, or a bridge that starts level with the ground.
            bool Wade(Vector2 q) { foreach (var d in Land.Decks) if (d.Over(q.x, q.y, out _, out _, out float h) && (d.Beach || h < 0.35f && h > -3)) return true; return false; }

            /// Where a rail begins: a deck's edge holds a car a metre in from it.
            bool RailBy(int at) { int x = at % W, z = at / W; for (int j = Mathf.Max(0, z - 3); j <= Mathf.Min(H - 1, z + 3); j++) for (int i = Mathf.Max(0, x - 3); i <= Mathf.Min(W - 1, x + 3); i++) if ((See[j * W + i] & (Seen | Rail)) != 0) return true; return false; }

            /// The water's edge, or the edge of a drop: you see why you stop, a little before you're in it.
            bool Shore(int from, int at, int reach)
            {
                int x = at % W, z = at / W; float High(int i) => landTop[i] / 20f;      // over the lie of the land: a hillside is no edge
                bool floor = landTop[from] != sbyte.MinValue; float top = floor ? High(from) : 0;
                for (int nz = Mathf.Max(0, z - reach); nz <= Mathf.Min(H - 1, z + reach); nz++)
                    for (int nx = Mathf.Max(0, x - reach); nx <= Mathf.Min(W - 1, x + reach); nx++)
                    {
                        int i = nz * W + nx; if ((See[i] & Wet) != 0) return true;
                        if (floor && Mathf.Abs(nx - x) <= Near && Mathf.Abs(nz - z) <= Near && landTop[i] != sbyte.MinValue && High(i) < top - 0.4f) return true;
                    }
                return false;
            }

            /// How high the floor of a room is there, or NaN if there's none.
            public float FloorAt(float x, float z) { int i = Index(x, z); return i < 0 || landTop[i] == sbyte.MinValue ? float.NaN : landTop[i] / 20f; }

            /// Fills in everywhere you can get to, and marks where you stop with nothing in sight.
            public int Fill(byte[] on, Vector3 from, bool car)
            {
                int first = Index(from.x, from.z), stops = 0;
                if ((on[first] & 1) != 0) { for (int r = 1; r < 60 && (on[first] & 1) != 0; r++) for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward * r * C; int i = Index(from.x + d.x, from.z + d.z); if (i >= 0 && (on[i] & 1) == 0) { first = i; break; } } }
                var todo = new Queue<int>(1 << 20); todo.Enqueue(first); on[first] |= 2;
                while (todo.Count > 0)
                {
                    int i = todo.Dequeue(), x = i % W, z = i / W;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (nx < 0 || nz < 0 || nx >= W || nz >= H) { on[i] |= 16; continue; }
                        int j = nz * W + nx; byte b = on[j]; bool stop = (b & 1) != 0;
                        if (!stop && (b & 2) != 0) continue;
                        if (!stop && car && nearDeck[j]) { var p = At(i); var q = At(j); float y = Ground(p.x, p.y); stop = town.DeckWall(new Vector3(p.x, y, p.y), new Vector3(q.x, y, q.y));
                            if (stop)
                            {
                                // On a ramp you're as high as the ramp by now: going on up it isn't a stop (Rails looks at its sides).
                                float up = Mathf.Max(town.DeckBelow(p.x, p.y, y + 1.3f), town.WayBelow(p.x, p.y, y + 1.3f, 0));
                                if (up > y + 0.2f && !town.DeckWall(new Vector3(p.x, up, p.y), new Vector3(q.x, up, q.y))) { on[j] |= 8; continue; }
                                on[j] |= 32;
                            }
                        }
                        if (stop && !car)
                        {
                            // The way down to an underground garage: Walkable says no, but StepOk lets you walk down it.
                            var p = At(i); var q = At(j); float y = Ground(p.x, p.y);
                            if (Basement.StopsWalk(q.x, q.y) && !Basement.Stops(new Vector3(p.x, y, p.y), new Vector3(q.x, y, q.y), false) && Basement.GroundY(q.x, q.y, y, out _)) { on[j] |= 8; continue; }
                        }
                        if (stop && car && town.HillBank(At(j))) { on[j] |= 8; continue; }
                        if (stop) { if ((b & 8) == 0) { stops++; on[j] |= 8; if ((Close[j] & (Seen | Wet | ((on[j] & 32) != 0 ? Rail : 0))) == 0 && !((on[j] & 32) != 0 && RailBy(j)) && !Shore(i, j, car ? 6 : 4)) on[j] |= 4; } continue; }
                        on[j] |= 2; todo.Enqueue(j);
                    }
                }
                return stops;
            }

            // ---------- What it found ----------

            public struct Spot { public Rect R; public int N; public Vector2 At; public string By, Off; public Rect Solid; }

            /// The squares that stop you unseen, joined up into spots, the longest first.
            public List<Spot> Spots(byte[] on, List<Rect> rects)
            {
                var spots = new List<Spot>(); var seen = new HashSet<int>(); var todo = new Queue<int>(); var hits = new Dictionary<int, int>();
                for (int s = 0; s < on.Length; s++)
                {
                    if ((on[s] & 4) == 0 || !seen.Add(s)) continue;
                    todo.Enqueue(s); int n = 0, x0 = W, x1 = 0, z0 = H, z1 = 0, mid = s; byte near = 0; bool deck = false; var all = new List<int>();
                    while (todo.Count > 0)
                    {
                        int i = todo.Dequeue(), x = i % W, z = i / W; n++; all.Add(i); near |= Close[i]; deck |= (on[i] & 32) != 0; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z);
                        for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++) { int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= W || nz >= H) continue; int j = nz * W + nx; if ((on[j] & 4) != 0 && seen.Add(j)) todo.Enqueue(j); }
                    }
                    mid = all[all.Count / 2]; var at = At(mid); hits.Clear(); int most = -1;
                    for (int k = 0; k < all.Count; k += Mathf.Max(1, all.Count / 40)) { var q = At(all[k]); for (int r = 0; r < rects.Count; r++) { var c = rects[r]; if (q.x < c.xMin - 0.3f || q.x > c.xMax + 0.3f || q.y < c.yMin - 0.3f || q.y > c.yMax + 0.3f) continue; hits.TryGetValue(r, out int h); hits[r] = h + 1; if (most < 0 || h + 1 > hits[most]) most = r; } }
                    spots.Add(new Spot
                    {
                        R = Rect.MinMaxRect(Area.xMin + x0 * C, Area.yMin + z0 * C, Area.xMin + (x1 + 1) * C, Area.yMin + (z1 + 1) * C), N = n, At = at, Solid = most >= 0 ? rects[most] : default,
                        By = most >= 0 ? "box " + Fmt(rects[most]) : deck ? "deck side" : Land != null && Land.OnWater(at) ? "water that isn't drawn" : town.WayStopsWalk(new Vector3(at.x, 0, at.y)) ? "side of a curved ramp" : CargoTunnel.StopsWalk(at.x, at.y) ? "cargo tunnel" : Basement.StopsWalk(at.x, at.y) ? "underground garage" : Manor.Blocked(at) ? "manor" : "?",
                        Off = (near & Hidden) != 0 ? "something switched off stands there" : (near & Distant) != 0 ? "only its far-off shape stands there" : "",
                    });
                }
                spots.Sort((a, b) => b.N.CompareTo(a.N)); return spots;
            }

            /// Ground you can't get to although nothing blocks it.
            public List<(Rect r, int n, Vector2 at)> ShutIn(byte[] on, int least)
            {
                var l = new List<(Rect, int, Vector2)>(); var seen = new bool[on.Length]; var todo = new Queue<int>();
                for (int s = 0; s < on.Length; s++)
                {
                    if ((on[s] & 3) != 0 || seen[s]) continue; seen[s] = true; todo.Enqueue(s); int n = 0, x0 = W, x1 = 0, z0 = H, z1 = 0;
                    while (todo.Count > 0)
                    {
                        int i = todo.Dequeue(), x = i % W, z = i / W; n++; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z);
                        for (int k = 0; k < 4; k++) { int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (nx < 0 || nz < 0 || nx >= W || nz >= H) continue; int j = nz * W + nx; if ((on[j] & 3) == 0 && !seen[j]) { seen[j] = true; todo.Enqueue(j); } }
                    }
                    if (n >= least) l.Add((Rect.MinMaxRect(Area.xMin + x0 * C, Area.yMin + z0 * C, Area.xMin + (x1 + 1) * C, Area.yMin + (z1 + 1) * C), n, At(s)));
                }
                l.Sort((a, b) => b.Item2.CompareTo(a.Item2)); return l;
            }

            /// Decks: wherever the edge of one stops a car, there has to be a rail. And every center barrier has to be there.
            public List<string> Rails()
            {
                var bad = new List<string>(); if (Land != null) return bad;
                bool Drawn(Vector3 p, byte what) { int i = Index(p.x, p.z); return i < 0 || (Close[i] & what) != 0; }
                void Walk(string name, float len, Func<float, float, Vector3> at, float half)
                {
                    foreach (int e in new[] { -1, 1 })
                    {
                        float from = -1, last = 0; Vector3 a = default, b = default;
                        for (float s = 1; s <= len; s += 1)
                        {
                            var i = at(s, e * (half - 0.75f)); var o = at(s, e * (half - 0.25f)); o.y = i.y;
                            bool wrong = i.y > 0.9f && town.DeckWall(i, o) && !Drawn(at(s, e * half), Rail);
                            if (wrong) { if (from < 0) { from = s; a = o; } last = s; b = o; }
                            if (from >= 0 && (!wrong && s - last > 2 || s + 1 > len)) { bad.Add(name + (e < 0 ? " low side" : " high side") + ": no rail to see for " + (last - from + 1).ToString("0") + " m, " + a.ToString("0.0") + " to " + b.ToString("0.0")); from = -1; }
                        }
                    }
                }
                foreach (var r in town.deckRoads) { var road = r; Walk(r.Name, r.To - r.From, (s, l) => { float g = r.From + s; var p = road.Horizontal ? new Vector3(g, 0, road.At + l) : new Vector3(road.At + l, 0, g); p.y = town.DeckOn(road, g); return p; }, r.Width / 2); }
                foreach (var w in town.Ways) { var way = w; Walk("way " + w.Name, w.Len, (s, l) => { var p = way.At(s); var q = way.At(Mathf.Min(way.Len, s + 0.5f)); var d = q - way.At(Mathf.Max(0, s - 0.5f)); d.y = 0; d.Normalize(); return p + new Vector3(d.z, 0, -d.x) * l; }, w.Half); }
                foreach (var m in town.Medians)
                {
                    int gone = 0, n = 0; Vector3 at = default;
                    for (float s = m.S0 + 0.5f; s < m.S1; s += 1) { n++; var p = m.R.Horizontal ? new Vector3(s, 0, m.R.At) : new Vector3(m.R.At, 0, s); if (!Drawn(p, m.Raised ? (byte)(Rail | Seen) : Seen)) { gone++; at = p; } }
                    if (gone > 1) bad.Add("center barrier of " + m.R.Name + (m.Raised ? " up on the deck" : "") + ", " + m.S0.ToString("0") + " to " + m.S1.ToString("0") + ": nothing to see for " + gone + " of " + n + " m, one spot " + at.ToString("0"));
                }
                return bad;
            }

            /// Everything it knows, a dot for each square: red what's drawn, green on foot, blue by car.
            public void Save(string folder, string name)
            {
                int slices = Mathf.CeilToInt(W / 2048f);
                for (int k = 0; k < slices; k++)
                {
                    int w = Mathf.Min(2048, W - k * 2048); var px = new Color32[w * H];
                    for (int z = 0; z < H; z++) for (int x = 0; x < w; x++) { int i = z * W + k * 2048 + x; px[z * w + x] = new Color32((byte)(See[i] * 8), (byte)(Foot[i] * 4), (byte)(Drive[i] * 4), 255); }
                    var t = new Texture2D(w, H, TextureFormat.RGBA32, false); t.SetPixels32(px); File.WriteAllBytes(Path.Combine(folder, name + "-" + (k + 1) + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
                }
                var s = new StringBuilder("area " + Fmt(Area) + " square " + C + "\n"); foreach (var r in FootRects) s.Append("foot " + r.xMin.ToString("0.00") + " " + r.yMin.ToString("0.00") + " " + r.xMax.ToString("0.00") + " " + r.yMax.ToString("0.00") + "\n");
                if (CarRects != FootRects) foreach (var r in CarRects) s.Append("car " + r.xMin.ToString("0.00") + " " + r.yMin.ToString("0.00") + " " + r.xMax.ToString("0.00") + " " + r.yMax.ToString("0.00") + "\n");
                File.WriteAllText(Path.Combine(folder, name + "-boxes-report.txt"), s.ToString());
            }
        }

        /// The shop windows you only see up close, put out one row after the other. where: only the rows in there.
        public IEnumerator FrontsNear(Rect? where, Action<Transform> read, Action<string> beat)
        {
            int n = 0;
            foreach (var f in cityFronts.ToArray())
            {
                if (where != null && !where.Value.Overlaps(f.Area)) continue;
                bool was = f.Near != null; for (int i = 0; i < 100000 && !f.Ready; i++) PutOut(f);
                if (f.Near != null) { f.Near.SetActive(true); foreach (var i in f.Insides) i.SetActive(true); foreach (var r in f.Shades) r.enabled = true; foreach (var r in f.Parts8) r.enabled = true; foreach (var r in f.Tiny) r.enabled = true; read(f.Near.transform); }
                if (!was && f.Near != null) TakeIn(f);
                if (++n % 4 == 0) { beat("shop fronts " + n + " of " + cityFronts.Count); yield return null; }
            }
        }

        /// Shop fronts, lodges and gas stations are only there while you're near: puts each one out in turn, has it read
        /// and takes it in again.
        public IEnumerator EachNear(Action<Transform> read, Action<string> beat)
        {
            int n = 0; var fronts = FrontsNear(null, read, beat); while (fronts.MoveNext()) yield return null;
            foreach (var b in pineBlocks.ToArray())
            {
                while (pineMade != null) MakePine();
                if (b.Near == null) { pineMade = b; pineMadeAt = 0; pineMadeKit = null; b.Near = new GameObject("Near"); b.Near.transform.SetParent(b.G, false); while (pineMade != null) MakePine(); }
                read(b.Near.transform); if (b.Room != null) read(b.Room.transform);
                TakeInPine(b); if (++n % 4 == 0) { beat("lodges, thing " + n); yield return null; }
            }
            var gas = GasEach(null, read, beat); while (gas.MoveNext()) yield return null;
            var at = GameObject.Find("Edge fences"); if (at != null) beat("edge fences " + LimitMetres.ToString("0") + " m");
        }

        /// The pumps, the signs and the shop of every gas station, or of the one in this piece of the West.
        public IEnumerator GasEach(Transform under, Action<Transform> read, Action<string> beat)
        {
            foreach (var s in gasStops.ToArray())
            {
                if (under != null && !s.G.IsChildOf(under)) continue;
                if (s.Near == null)
                {
                    var t = new GameObject("Near").transform; t.SetParent(s.G, false); for (var steps = GasNear(s, t); steps.MoveNext();) { }
                    read(t); TakeIn(t.gameObject); s.Doors = null;
                    if (s.Room == null)
                    {
                        var inside = new GameObject("Inside").transform; inside.SetParent(s.G, false); for (var steps = GasRoom(s, inside); steps.MoveNext();) { }
                        read(inside); TakeIn(inside.gameObject); s.Inside.Lamps.Clear();
                    }
                }
                else
                {
                    read(s.Near.transform);
                    if (s.Room != null) read(s.Room.transform);
                    else { var inside = new GameObject("Inside").transform; inside.SetParent(s.G, false); for (var steps = GasRoom(s, inside); steps.MoveNext();) { } read(inside); TakeIn(inside.gameObject); s.Inside.Lamps.Clear(); }
                }
                beat("gas station " + s.Name); yield return null;
            }
        }

        /// Every block and every side of one in a country, for standing beside each in turn.
        public static List<Vector3> EuroSpots(Abroad.Land l) { var at = new List<Vector3>(); if (euroLands.TryGetValue(l, out var list)) foreach (var b in list) { at.Add(b.Area.center); foreach (var f in b.Faces) at.Add(f.Area.center); } return at; }

        /// The names of the shapes standing round a spot, for the wall check's report.
        public string StandsAt(Rect r) { if (feet.Count == 0) return ""; var near = new List<int>(); FeetIn(Rect.MinMaxRect(r.xMin - 0.5f, r.yMin - 0.5f, r.xMax + 0.5f, r.yMax + 0.5f), RoughGround(r.center.x, r.center.y), near); return Names(near); }
    }
}
