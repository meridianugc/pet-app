using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// What stands where, for flying: every shape in the town's file and where it's placed, so walls, wires,
    /// towers and the underside of a bridge can be read off the real shapes (AirMap) without loading them.
    public static partial class ShapeShelf
    {
        class Stand { public Shape S; public MeshRenderer R; }
        static readonly List<Stand> stands = new List<Stand>();
        static readonly List<MeshRenderer> loose = new List<MeshRenderer>();

        /// Something the file doesn't have (small or shared shapes): its box has to do, if it's a size that matters.
        static void Loose(MeshFilter f, Mesh m)
        {
            if (m == null || !f.gameObject.activeInHierarchy) return;
            var r = f.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return;
            var b = r.bounds; if (b.size.y < 1.5f || b.max.y < 2 || b.size.x > 60 || b.size.z > 60 || b.center.z > Workplace.From) return;
            loose.Add(r);
        }

        /// One placed shape, readable from any thread.
        public class Placed
        {
            public long At; public int Points, Stride, Offset, PointBytes, IndexBytes, Indexes; public bool Wide, Trees;
            public Matrix4x4 M; public Bounds Box; public (int from, int count, int first)[] Parts;
            public int Bytes => PointBytes + IndexBytes;
        }

        public static string ShapeFile => path;

        /// Where one stands and how to read it, or null if its points are written some other way.
        static Placed Place(Stand st)
        {
            var s = st.S;
            int off = 0, stride = 0, at = -1; bool plain = false;
            foreach (var a in s.Points)
            {
                int wide = a.dimension * (a.format == VertexAttributeFormat.Float32 ? 4 : a.format == VertexAttributeFormat.Float16 || a.format == VertexAttributeFormat.SNorm16 || a.format == VertexAttributeFormat.UNorm16 ? 2 : 1);
                if (a.attribute == VertexAttribute.Position) { at = off; plain = a.format == VertexAttributeFormat.Float32 && a.dimension == 3; }
                off += wide;
            }
            stride = s.Count > 0 ? s.PointBytes / s.Count : 0;
            if (!plain || stride < 12) return null;
            var m = st.R.transform.localToWorldMatrix; var c = m.MultiplyPoint3x4(s.Box.center); var e = s.Box.extents;
            var half = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z, Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z, Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            var parts = new (int, int, int)[s.Parts.Length]; int k = 0;
            foreach (var q in s.Parts) if (q.topology == MeshTopology.Triangles) parts[k++] = (q.indexStart, q.indexCount, q.baseVertex);
            if (k < parts.Length) Array.Resize(ref parts, k);
            return new Placed { At = s.At, Points = s.Count, Stride = stride, Offset = at, PointBytes = s.PointBytes, IndexBytes = s.IndexBytes, Indexes = s.Indexes, Wide = s.Wide, M = m, Box = new Bounds(c, half * 2), Parts = parts };
        }

        /// Everything standing, as of now, a little each frame. boxes: the loose things.
        public static IEnumerator Standing(List<Placed> into, List<(Bounds box, bool tree)> boxes)
        {
            var tree = Trees.Material; var clock = System.Diagnostics.Stopwatch.StartNew(); bool Full() => clock.Elapsed.TotalMilliseconds > Mathf.Clamp(Time.unscaledDeltaTime * 90, 1.5f, 60);
            for (int i = 0; i < stands.Count; i++)
            {
                if ((i & 63) == 0 && Full()) { yield return null; clock.Restart(); }
                var st = stands[i];
                if (st.R == null || !st.S.Saved || st.R.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !st.R.gameObject.activeInHierarchy) continue;
                var p = Place(st); if (p == null || p.Box.max.y < 1.6f || p.Box.center.z > Workplace.From || p.Box.center.z < -2500) continue;
                p.Trees = tree != null && st.R.sharedMaterial == tree; into.Add(p);
            }
            for (int i = 0; i < loose.Count; i++)
            {
                if ((i & 63) == 0 && Full()) { yield return null; clock.Restart(); }
                var r = loose[i]; if (r != null && r.gameObject.activeInHierarchy) boxes.Add((r.bounds, tree != null && r.sharedMaterial == tree));
            }
        }
    }

    /// Everything up in the air you could fly into, in blocks 2 m on a side, read from the town's real shapes on
    /// another thread as the plane gets near. A bridge is a slab with air under it, a tower is as tall as it looks.
    /// Built when you climb in, thrown away when you're back on foot.
    public class AirMap
    {
        const int Side = 64; const float Cell = 2, Tile = Side * Cell;                       // a tile is 128 m wide, 256 m tall
        readonly Dictionary<(int, int), ulong[][]> tiles = new Dictionary<(int, int), ulong[][]>();   // the lower and the upper 128 m, each made when something's there
        readonly List<ShapeShelf.Placed> all = new List<ShapeShelf.Placed>(); bool[] done;
        readonly List<(Bounds box, bool tree)> boxes = new List<(Bounds, bool)>();
        readonly object gate = new object();
        Vector3 at, going; volatile bool stop; volatile int left = -1;
        public int Shapes => all.Count; public int Boxes => boxes.Count; public int Read { get; private set; } public int Failed { get; private set; }
        public int TileCount { get { lock (gate) return tiles.Count; } }
        /// Everything within reach has been read.
        public bool Ready => left == 0 || Also != null;
        /// Somewhere that isn't in the town's file: what's solid there, and the top of it.
        public Func<Vector3, bool> Also; public Func<float, float, float> AlsoTop;
        const float Reach = 420;

        public AirMap(Vector3 from) { at = from; }

        /// Run this once, over as many frames as it takes; the reading starts when it's through.
        public IEnumerator Start(List<(Rect foot, float top)> roofs)
        {
            var list = ShapeShelf.Standing(all, boxes); while (list.MoveNext()) { if (stop) yield break; yield return null; }
            Roofs(roofs); done = new bool[all.Count]; Mtn.Grid(0, 0);
            new System.Threading.Thread(Work) { IsBackground = true, Name = "Air map" }.Start();
        }

        public void Close() { stop = true; }
        public void Follow(Vector3 where, Vector3 speed) { lock (gate) { at = where; going = speed; } }

        /// The town's file isn't there (a full phone): the roofs we know about still stand.
        void Roofs(List<(Rect foot, float top)> roofs)
        {
            if (all.Count > 0) return;
            foreach (var (f, top) in roofs) if (top > 2) boxes.Add((new Bounds(new Vector3(f.center.x, top / 2, f.center.y), new Vector3(f.width, top, f.height)), false));
        }
        bool boxed;

        static float Ground(float x, float z) => x < Mtn.East ? Mtn.Grid(x, z) : Dunes.H(x, z);

        void Work()
        {
            FileStream f = null; byte[] buf = new byte[1 << 20];
            try
            {
                while (!stop)
                {
                    if (!boxed) { boxed = true; foreach (var (b, tree) in boxes) Fill(b, tree); }
                    Vector3 p, v; lock (gate) { p = at; v = going; }
                    // The nearest shape not read yet, counting from where the plane is about to be.
                    var ahead = p + v * 1.5f; int best = -1, more = 0; float bd = Reach;
                    for (int i = 0; i < done.Length; i++)
                    {
                        if (done[i]) continue;
                        var b = all[i].Box; float dx = Mathf.Max(Mathf.Abs(b.center.x - ahead.x) - b.extents.x, 0), dz = Mathf.Max(Mathf.Abs(b.center.z - ahead.z) - b.extents.z, 0), d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d > Reach) continue;
                        batch.Add((d, i)); more++; if (d < bd) { bd = d; best = i; }
                    }
                    left = more;
                    if (best < 0) { System.Threading.Thread.Sleep(60); batch.Clear(); continue; }
                    batch.Sort((a, b) => a.d.CompareTo(b.d));
                    for (int n = 0; n < batch.Count && n < 150 && !stop; n++)
                    {
                        var s = all[batch[n].i]; done[batch[n].i] = true;
                        try
                        {
                            f ??= new FileStream(ShapeShelf.ShapeFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
                            if (buf.Length < s.Bytes) buf = new byte[s.Bytes + (s.Bytes >> 2)];
                            f.Position = s.At; int got = 0; while (got < s.Bytes) { int k = f.Read(buf, got, s.Bytes - got); if (k <= 0) break; got += k; }
                            if (got == s.Bytes) { Splat(s, buf); Read++; } else Failed++;
                        }
                        catch (IOException) { f?.Dispose(); f = null; Failed++; }
                    }
                    batch.Clear();
                }
            }
            catch (Exception e) { Debug.LogException(e); left = 0; }
            f?.Dispose();
        }
        readonly List<(float d, int i)> batch = new List<(float, int)>();

        ulong[][] last; (int, int) lastKey = (int.MinValue, 0);

        void Mark(float x, float y, float z)
        {
            int cx = Mathf.FloorToInt(x / Cell), cz = Mathf.FloorToInt(z / Cell), cy = (int)(y / Cell);
            if (y < 0 || cy > 127) return;
            var key = (cx >> 6, cz >> 6);
            if (last == null || key != lastKey) { lock (gate) if (!tiles.TryGetValue(key, out last)) tiles[key] = last = new ulong[2][]; lastKey = key; }
            (last[cy >> 6] ??= new ulong[Side * Side])[(cz & 63) * Side + (cx & 63)] |= 1UL << (cy & 63);
        }

        void Fill(Bounds b, bool tree)
        {
            // A tree is thin at the bottom and round on top: its middle counts, not the tips of its twigs.
            var e = b.extents; if (tree) { e.x *= 0.5f; e.z *= 0.5f; e.y *= 0.9f; }
            float y0 = b.center.y - e.y, y1 = b.center.y + e.y;
            for (float x = b.center.x - e.x; ; x += 1.8f)
            {
                bool lx = x >= b.center.x + e.x; if (lx) x = b.center.x + e.x;
                for (float z = b.center.z - e.z; ; z += 1.8f)
                {
                    bool lz = z >= b.center.z + e.z; if (lz) z = b.center.z + e.z;
                    float g = Ground(x, z) + 1.6f;
                    for (float y = Mathf.Max(y0, g); y < y1; y += 1.8f) Mark(x, y, z);
                    if (y1 > g) Mark(x, y1, z);
                    if (lz) break;
                }
                if (lx) break;
            }
        }

        void Splat(ShapeShelf.Placed s, byte[] buf)
        {
            Vector3 P(int i) { int o = i * s.Stride + s.Offset; return s.M.MultiplyPoint3x4(new Vector3(BitConverter.ToSingle(buf, o), BitConverter.ToSingle(buf, o + 4), BitConverter.ToSingle(buf, o + 8))); }
            foreach (var (from, count, first) in s.Parts)
                for (int i = from; i + 2 < from + count; i += 3)
                {
                    int I(int k) => (s.Wide ? (int)BitConverter.ToUInt32(buf, s.PointBytes + k * 4) : BitConverter.ToUInt16(buf, s.PointBytes + k * 2)) + first;
                    Vector3 a = P(I(i)), b = P(I(i + 1)), c = P(I(i + 2));
                    var high = a.y >= b.y && a.y >= c.y ? a : b.y >= c.y ? b : c; float top = high.y;
                    if (top < 1.6f || top < 260 && top < Ground(high.x, high.z) + 1.6f) continue;
                    if (s.Trees && ((i / 3) & 3) != 0) continue;      // leaves by the thousand: a quarter of them mark the same blocks
                    // Dots over the triangle close enough together that no block is stepped over.
                    Vector3 u = b - a, v = c - a; float lu = Mathf.Max(u.magnitude, (c - b).magnitude), lv = v.magnitude;
                    if (lu > 700 || lv > 700) continue;                // the sea, the lawn: ground, not a thing in the way
                    int nu = Mathf.CeilToInt(lu / 1.6f), nv = Mathf.CeilToInt(lv / 1.6f);
                    if (nu <= 1 && nv <= 1) { var m = (a + b + c) / 3; if (m.y > 1.6f) Mark(m.x, m.y, m.z); if (nu + nv > 1 && a.y > 1.6f) Mark(a.x, a.y, a.z); continue; }
                    int n = Mathf.Max(nu, nv);
                    for (int p = 0; p <= n; p++)
                    {
                        // Rows from a to the far edge.
                        float t = (float)p / n; Vector3 l = a + u * t, r = a + v * t; int k = Mathf.Max(1, Mathf.CeilToInt((r - l).magnitude / 1.6f));
                        for (int q = 0; q <= k; q++) { var m = Vector3.Lerp(l, r, (float)q / k); if (m.y > 1.6f) Mark(m.x, m.y, m.z); }
                    }
                }
        }

        /// Is there something solid at this spot?
        public bool Hit(Vector3 p)
        {
            if (Also != null) return Also(p);
            int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell), cy = (int)(p.y / Cell);
            if (p.y < 0 || cy > 127) return false;
            ulong[][] t; lock (gate) if (!tiles.TryGetValue((cx >> 6, cz >> 6), out t)) return false;
            var half = t[cy >> 6]; return half != null && (half[(cz & 63) * Side + (cx & 63)] >> (cy & 63) & 1) != 0;
        }

        /// The top of whatever stands at (x, z), or 0.
        public float Top(float x, float z)
        {
            if (AlsoTop != null) return AlsoTop(x, z);
            int cx = Mathf.FloorToInt(x / Cell), cz = Mathf.FloorToInt(z / Cell);
            ulong[][] t; lock (gate) if (!tiles.TryGetValue((cx >> 6, cz >> 6), out t)) return 0;
            int at = (cz & 63) * Side + (cx & 63);
            for (int i = 127; i >= 0; i--) if (t[i >> 6] != null && (t[i >> 6][at] >> (i & 63) & 1) != 0) return (i + 1) * Cell;
            return 0;
        }
    }
}
