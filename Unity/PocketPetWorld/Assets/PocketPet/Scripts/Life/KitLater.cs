using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// While the world is built, the phone's other cores work out the shapes of the town's kits: sorting, welding, packing. The
    /// main thread puts the objects up with empty shapes that already know their size, goes on with the next kit, and fills them
    /// as they come back, in the same order. Every shape is bit for bit the one BuildSteps makes (the tour "kitsame" compares them all).
    public static class KitLater
    {
        struct Point { public Vector3 At; public uint Way, Along; public Vector2 Spot; }
        struct Dark { public Vector3 At; public uint Way; }

        static readonly VertexAttributeDescriptor[] PointForm =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };
        static readonly VertexAttributeDescriptor[] DarkForm =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4)
        };

        /// One shape: what it's made of, and once it's worked out, its points and then its corners.
        public class Piece
        {
            public Mesh Mesh; internal Kit.Part Part; internal List<int> T; public bool Own, Thin, Shade;
            public NativeArray<byte> All; public int Points, Corners; public Bounds Box; public int[] Versions; public Hash128 Key; public bool Keyed;
        }

        /// One kit on its way.
        class Load { public List<Kit.Part> Parts, Shades; public readonly List<Piece> Pieces = new List<Piece>(); public Task Work; public int Size; }

        static readonly Queue<Load> queue = new Queue<Load>(); static int waiting;
        static readonly HashSet<Mesh> empty = new HashSet<Mesh>();
        static readonly ConcurrentBag<Kit.Bench> benches = new ConcurrentBag<Kit.Bench>();
        static readonly Stack<List<int>> lists = new Stack<List<int>>();

        /// Whether code may read this shape: one that's still empty counts as finished, because that's what it's about to be.
        public static bool Readable(Mesh m) => m.isReadable && !empty.Contains(m);
        public static List<int> Corners() => lists.Count > 0 ? lists.Pop() : new List<int>();

        const int MostPoints = 260000, MostKits = 40;

        /// Starts on a kit. The parts belong to it until its shapes are filled.
        internal static void Start(List<Kit.Part> parts, List<Kit.Part> shades, List<Piece> pieces)
        {
            var l = new Load { Parts = parts, Shades = shades }; l.Pieces.AddRange(pieces); foreach (var p in parts) l.Size += p.V.Count; foreach (var p in pieces) empty.Add(p.Mesh);
            l.Work = Task.Run(() => Make(l)); queue.Enqueue(l); waiting += l.Size;
            while (queue.Count > 0 && (queue.Peek().Work.IsCompleted || waiting > MostPoints || queue.Count > MostKits)) Next();
        }

        /// Everything still on its way, now. Before anything looks at the shapes themselves.
        public static void All() { while (queue.Count > 0) Next(); }

        /// The world stands: the work lists go.
        public static void Slim() { All(); while (benches.TryTake(out _)) { } lists.Clear(); lists.TrimExcess(); }

        static void Next()
        {
            var l = queue.Dequeue(); waiting -= l.Size; long t = Launch.Now;
            try { l.Work.Wait(); } catch (System.AggregateException e) { Debug.LogException(e); foreach (var p in l.Pieces) if (p.All.IsCreated) { p.All.Dispose(); p.All = default; } try { Make(l); } catch (System.Exception again) { Debug.LogException(again); } }
            Launch.Job("waiting for other cores", t); t = Launch.Now;
            foreach (var p in l.Pieces)
            {
                empty.Remove(p.Mesh); if (p.Own) { p.T.Clear(); if (lists.Count < 12) lists.Push(p.T); }
                if (p.Mesh == null) { if (p.All.IsCreated) p.All.Dispose(); continue; }
                if (p.All.IsCreated) { Fill(p.Mesh, p); if (!ShapeShelf.Take(p.Mesh, p)) p.All.Dispose(); }
                p.Mesh.UploadMeshData(true);
            }
            foreach (var p in l.Parts) Kit.Spare(p); Launch.Job("filling shapes", t);
        }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds;

        static void Fill(Mesh m, Piece p)
        {
            int bytes = p.Points * (p.Shade ? 16 : 28);
            m.SetVertexBufferParams(p.Points, p.Shade ? DarkForm : PointForm); m.SetVertexBufferData(p.All, 0, 0, bytes, 0, Quiet);
            m.SetIndexBufferParams(p.Corners, IndexFormat.UInt16); m.SetIndexBufferData(p.All.GetSubArray(bytes, p.Corners * 2).Reinterpret<ushort>(1), 0, 0, p.Corners, Quiet);
            m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, p.Corners) { firstVertex = 0, vertexCount = p.Points, bounds = p.Box }, Quiet); m.bounds = p.Box;
            if (p.Versions != null) MeshThin.Put(m, p.Versions, p.Box); m.bounds = p.Box;
        }

        // ---------- On another core ----------

        static void Make(Load l)
        {
            if (!benches.TryTake(out var b)) b = new Kit.Bench();
            // The shade first: it's made of the corners in the order the kit has them, and the parts are sorted in place.
            foreach (var p in l.Pieces) if (p.Shade) Shade(l.Shades, p, b);
            foreach (var p in l.Pieces) if (!p.Shade) One(p, b);
            b.Clear(); benches.Add(b);
        }

        static void One(Piece p, Kit.Bench b)
        {
            b.Clear(); var from = p.Part; var T = p.T; if (p.Thin) MeshThin.Order(T, from.V, b.Sorter);
            b.Room(from.V.Count); var map = b.Map; var mark = b.Mark; int round = ++b.Round; var v = b.V; var n = b.N; var u = b.U; var t = b.T;
            for (int k = 0; k < T.Count; k++) { int src = T[k]; if (mark[src] != round) { mark[src] = round; map[src] = v.Count; v.Add(from.V[src]); n.Add(from.N[src]); u.Add(from.U[src]); } t.Add(map[src]); }
            if (v.Count == 0) return; var along = Kit.Tangents(v, n, u, t, b.Along); Room(p, v.Count, t.Count);
            var to = p.All.GetSubArray(0, v.Count * 28).Reinterpret<Point>(1);
            for (int i = 0; i < v.Count; i++) { var w = n[i]; var a = along[i]; to[i] = new Point { At = v[i], Way = MeshPack.Four(w.x, w.y, w.z, 0), Along = MeshPack.Four(a.x, a.y, a.z, a.w), Spot = u[i] }; }
            Done(p, v, t, b, v.Count * 28);
        }

        static void Shade(List<Kit.Part> parts, Piece p, Kit.Bench b)
        {
            b.Clear(); var v = b.V; var n = b.N; var t = b.T; Kit.Dark(parts, v, n, t); MeshThin.Order(t, v, b.Sorter); Kit.Weld(v, n, t, b);
            if (v.Count == 0) { p.Box = default; return; } Room(p, v.Count, t.Count);
            var to = p.All.GetSubArray(0, v.Count * 16).Reinterpret<Dark>(1); for (int i = 0; i < v.Count; i++) { var w = n[i]; to[i] = new Dark { At = v[i], Way = MeshPack.Four(w.x, w.y, w.z, 0) }; }
            Done(p, v, t, b, v.Count * 16);
        }

        static void Room(Piece p, int points, int corners) { p.Points = points; p.Corners = corners; p.All = new NativeArray<byte>(points * (p.Shade ? 16 : 28) + corners * 2, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); }

        static void Done(Piece p, List<Vector3> v, List<int> t, Kit.Bench b, int at)
        {
            var corners = p.All.GetSubArray(at, t.Count * 2).Reinterpret<ushort>(1); for (int i = 0; i < t.Count; i++) corners[i] = (ushort)t[i];
            Vector3 lo = v[0], hi = lo; for (int i = 1; i < v.Count; i++) { var w = v[i]; lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); }
            var box = new Bounds(); box.SetMinMax(lo, hi); p.Box = box; if (p.Shade || p.Thin) p.Versions = MeshThin.Versions(b.Sorter, box, 0, t.Count, p.Shade);
            if (ShapeShelf.Wants(p.All.Length, box)) { p.Key = Hash128.Compute(p.All); p.Keyed = true; }
        }

        // ---------- The tour "kitsame" ----------

        /// Makes every kit both ways and compares.
        public static bool Check; static readonly Queue<Piece> due = new Queue<Piece>(); public static int Same, Other, Kits; public static readonly List<string> Odd = new List<string>();

        internal static void Expect(List<Kit.Part> shades, List<Piece> pieces)
        {
            Left(); Kits++; var of = new Dictionary<Kit.Part, Kit.Part>(); Kit.Part Twin(Kit.Part p) { if (!of.TryGetValue(p, out var c)) { of[p] = c = new Kit.Part(); c.V.AddRange(p.V); c.N.AddRange(p.N); c.U.AddRange(p.U); c.T.AddRange(p.T); } return c; }
            var l = new Load { Shades = shades.ConvertAll(Twin) }; foreach (var p in pieces) { if (p.Part != null) { var was = p.Part; p.Part = Twin(was); p.T = p.Own ? p.T : p.Part.T; } l.Pieces.Add(p); due.Enqueue(p); }
            Task.Run(() => Make(l)).Wait();
        }
        static void Left() { if (due.Count > 0) Tell(due.Count + " shapes the old way never made"); while (due.Count > 0) { var p = due.Dequeue(); if (p.All.IsCreated) p.All.Dispose(); } }
        static void Tell(string what) { Other++; if (Odd.Count < 20) Odd.Add(what); }

        /// The old way's shape, packed and not yet handed over.
        public static void Compare(Mesh m)
        {
            if (due.Count == 0 || m.name != Kit.KitMesh) return; var p = due.Dequeue(); var made = new Mesh { name = m.name };
            if (p.All.IsCreated) Fill(made, p); string no = null;
            if (made.vertexCount != m.vertexCount) no = "points " + made.vertexCount + " for " + m.vertexCount;
            else if (m.vertexCount > 0)
            {
                if (m.indexFormat != made.indexFormat || m.GetVertexBufferStride(0) != made.GetVertexBufferStride(0)) no = "form";
                else using (var a = Mesh.AcquireReadOnlyMeshData(m)) using (var b = Mesh.AcquireReadOnlyMeshData(made))
                {
                    if (!a[0].GetVertexData<byte>(0).AsReadOnlySpan().SequenceEqualTo(b[0].GetVertexData<byte>(0).AsReadOnlySpan())) no = "what the points hold";
                    else if (!a[0].GetIndexData<byte>().AsReadOnlySpan().SequenceEqualTo(b[0].GetIndexData<byte>().AsReadOnlySpan())) no = "corners";
                }
                if (no == null && (m.bounds.center - made.bounds.center).magnitude + (m.bounds.extents - made.bounds.extents).magnitude > 0.001f) no = "size " + made.bounds + " for " + m.bounds;
                if (no == null && m.lodCount != made.lodCount) no = "lighter versions " + made.lodCount + " for " + m.lodCount;
                if (no == null && m.lodCount > 1) { var a = m.GetLods(0); var b = made.GetLods(0); for (int i = 0; i < a.Length; i++) if (Mathf.Abs((long)a[i].indexCount - b[i].indexCount) > 0) no = "a lighter version, " + b[i].indexCount + " for " + a[i].indexCount; }
            }
            if (no == null) Same++; else Tell(no + (p.Shade ? " (shade)" : "") + ", " + m.vertexCount + " points"); if (p.All.IsCreated) p.All.Dispose(); Object.DestroyImmediate(made);
        }
        static bool SequenceEqualTo(this System.ReadOnlySpan<byte> a, System.ReadOnlySpan<byte> b) => System.MemoryExtensions.SequenceEqual(a, b);

        public static string Report() { Left(); return (Other == 0 && Same > 1000 ? "ALL PASS\n" : "FAIL\n") + Kits + " kits, " + Same + " shapes the same bit for bit, " + Other + " not\n" + string.Join("\n", Odd) + "\n"; }
    }
}
