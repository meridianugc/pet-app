using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// A kit's shapes worked out beside the game, on another core, while you play: sorting, lining up and packing all the points
    /// of a block takes longer than the rest of the block together. The main thread only hands them to the graphics chip.
    /// The shapes are the very same ones BuildSteps makes: same order, same squares of shade, same lighter versions.
    public static class KitAside
    {
        public struct Point { public Vector3 At; public uint Way0, Way1, Along0, Along1; public Vector2 Spot; }
        public struct Dark { public Vector3 At; public uint Way0, Way1; }

        public static readonly VertexAttributeDescriptor[] PointForm =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };
        public static readonly VertexAttributeDescriptor[] DarkForm =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4)
        };

        /// One material's points and corners, as the kit holds them.
        public struct Job { public List<Vector3> V, N; public List<Vector2> U; public List<int> T; public bool Thin, Shades; public int Of; }

        /// One finished shape: where its points and corners lie in the big lists.
        public class Piece { public int Of, From, Count, Corner, Corners; public Bounds Box; public int[] Versions; public bool Shade; }

        /// Everything a kit is made into. The big lists are handed on from kit to kit.
        public class Load
        {
            public Point[] Points = new Point[20000]; public Dark[] Darks = new Dark[12000]; public ushort[] Corners = new ushort[60000]; public int P, D, C;
            public readonly List<Piece> Pieces = new List<Piece>(); public readonly List<Job> Jobs = new List<Job>(); public Task Work; public bool Cut;      // the shade in squares (asked for, then whether it was)
            internal readonly MeshThin.Sorter Sorter = new MeshThin.Sorter(); internal int[] Map = new int[8000], Mark = new int[8000]; internal int Round;
            internal readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); internal readonly List<int> T = new List<int>(); internal readonly Dictionary<long, List<int>> Squares = new Dictionary<long, List<int>>();
            internal readonly List<int> Src = new List<int>(); internal Vector4[] Along = new Vector4[8000];
            internal void Room(int n) { if (Map.Length < n) { Map = new int[n + n / 2]; Mark = new int[Map.Length]; Round = 0; } }
        }

        static readonly Stack<Load> spare = new Stack<Load>();
        public static Load Borrow() => spare.Count > 0 ? spare.Pop() : new Load();
        public static void Return(Load l)
        {
            l.P = l.D = l.C = 0; l.Pieces.Clear(); l.Jobs.Clear(); l.Work = null; l.V.Clear(); l.N.Clear(); l.T.Clear(); l.Src.Clear(); l.Squares.Clear();
            if (spare.Count < 2 && l.Points.Length < 250000 && l.Darks.Length < 250000 && l.Corners.Length < 900000) spare.Push(l);
        }

        /// One shape never has more points than fit in 16 bits.
        const int Max = 60000;

        /// The whole kit, on another core. "shade": all of it once more as plain shapes that only throw the shadow.
        public static void Make(Load l, bool shade)
        {
            if (shade) Shade(l);
            foreach (var j in l.Jobs)
            {
                var T = j.T; if (T.Count == 0) continue; l.Sorter.Clear(); if (j.Thin) MeshThin.Order(T, j.V, l.Sorter); l.Room(j.V.Count);
                for (int start = 0; start < T.Count;)
                {
                    int begin = start; l.Src.Clear(); int round = ++l.Round, corner = l.C; Grow(ref l.Corners, l.C + T.Count - start);
                    while (start < T.Count && l.Src.Count < Max) for (int q = 0; q < 3; q++) { int src = T[start++]; if (l.Mark[src] != round) { l.Mark[src] = round; l.Map[src] = l.Src.Count; l.Src.Add(src); } l.Corners[l.C++] = (ushort)l.Map[src]; }
                    int n = l.Src.Count; Grow(ref l.Points, l.P + n); if (l.Along.Length < n) l.Along = new Vector4[n + n / 2];
                    for (int i = 0; i < n; i++) l.Along[i] = new Vector4(1, 0, 0, -1);
                    for (int i = corner; i < l.C; i += 3)
                    {
                        int a = l.Corners[i], b = l.Corners[i + 1], c = l.Corners[i + 2], sa = l.Src[a], sb = l.Src[b], sc = l.Src[c];
                        Vector3 e1 = j.V[sb] - j.V[sa], e2 = j.V[sc] - j.V[sa]; Vector2 d1 = j.U[sb] - j.U[sa], d2 = j.U[sc] - j.U[sa]; float det = d1.x * d2.y - d2.x * d1.y; if (Mathf.Abs(det) < 1e-12f) continue;
                        Vector3 along = ((e1 * d2.y - e2 * d1.y) / det).normalized, up = (e2 * d1.x - e1 * d2.x) / det;
                        l.Along[a] = l.Along[b] = l.Along[c] = new Vector4(along.x, along.y, along.z, Vector3.Dot(Vector3.Cross(j.N[sa], along), up) < 0 ? -1 : 1);
                    }
                    Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                    for (int i = 0; i < n; i++)
                    {
                        int s = l.Src[i]; var at = j.V[s]; var way = j.N[s]; var w = l.Along[i]; lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at);
                        l.Points[l.P + i] = new Point { At = at, Way0 = MeshPack.Two(way.x, way.y), Way1 = MeshPack.Two(way.z, 0), Along0 = MeshPack.Two(w.x, w.y), Along1 = MeshPack.Two(w.z, w.w), Spot = j.U[s] };
                    }
                    Add(l, j.Of, l.P, n, corner, lo, hi, begin, j.Thin, false); l.P += n;
                }
            }
        }

        static void Add(Load l, int of, int from, int n, int corner, Vector3 lo, Vector3 hi, int begin, bool thin, bool shade)
        {
            var box = new Bounds(); box.SetMinMax(lo, hi);
            l.Pieces.Add(new Piece { Of = of, From = from, Count = n, Corner = corner, Corners = l.C - corner, Box = box, Shade = shade, Versions = thin ? MeshThin.Versions(l.Sorter, box, begin, l.C - corner, shade) : null });
        }

        static void Shade(Load l)
        {
            var v = l.V; var n = l.N; var t = l.T; v.Clear(); n.Clear(); t.Clear(); l.Squares.Clear();
            foreach (var j in l.Jobs) if (j.Shades) { int at = v.Count; v.AddRange(j.V); n.AddRange(j.N); for (int i = 0; i + 2 < j.T.Count; i += 3) if (!Kit.Speck(j.V, j.T, i)) { t.Add(at + j.T[i]); t.Add(at + j.T[i + 1]); t.Add(at + j.T[i + 2]); } }
            if (t.Count == 0) return;
            if (l.Cut && t.Count > 3 * Kit.ShadeWhole) { Kit.IntoSquares(v, t, l.Squares); if (l.Squares.Count > 2) { foreach (var w in l.Squares.Values) Dim(l, v, n, w); return; } }
            l.Cut = false; Dim(l, v, n, t);
        }

        static void Dim(Load l, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            l.Room(v.Count); l.Sorter.Clear(); MeshThin.Order(t, v, l.Sorter);
            for (int start = 0; start < t.Count;)
            {
                int begin = start, corner = l.C, round = ++l.Round, m = 0; Grow(ref l.Corners, l.C + t.Count - start); Vector3 lo = Vector3.one * 1e9f, hi = -lo; Grow(ref l.Darks, l.D + Mathf.Min(v.Count, Max + 3));
                while (start < t.Count && m < Max) for (int q = 0; q < 3; q++)
                {
                    int s = t[start++]; if (l.Mark[s] != round) { l.Mark[s] = round; l.Map[s] = m; var at = v[s]; var way = n[s]; lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at); l.Darks[l.D + m++] = new Dark { At = at, Way0 = MeshPack.Two(way.x, way.y), Way1 = MeshPack.Two(way.z, 0) }; }
                    l.Corners[l.C++] = (ushort)l.Map[s];
                }
                Add(l, -1, l.D, m, corner, lo, hi, begin, true, true); l.D += m;
            }
        }

        static void Grow<T>(ref T[] list, int need) { if (list.Length < need) System.Array.Resize(ref list, need + need / 4); }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        /// The finished shape, straight to the graphics chip.
        public static Mesh Up(Load l, Piece p)
        {
            var m = new Mesh { name = Kit.KitMesh };
            if (p.Shade) { m.SetVertexBufferParams(p.Count, DarkForm); m.SetVertexBufferData(l.Darks, p.From, 0, p.Count, 0, Quiet); } else { m.SetVertexBufferParams(p.Count, PointForm); m.SetVertexBufferData(l.Points, p.From, 0, p.Count, 0, Quiet); }
            m.SetIndexBufferParams(p.Corners, IndexFormat.UInt16); m.SetIndexBufferData(l.Corners, p.Corner, 0, p.Corners, Quiet);
            m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, p.Corners) { firstVertex = 0, vertexCount = p.Count, bounds = p.Box }, Quiet); m.bounds = p.Box;
            if (p.Versions != null) { MeshThin.Put(m, p.Versions, p.Box); m.bounds = p.Box; }
            m.UploadMeshData(true); return m;
        }
    }
}
