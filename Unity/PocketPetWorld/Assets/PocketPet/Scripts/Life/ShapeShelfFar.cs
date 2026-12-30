using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The long view from the air. A block of town is hundreds of separate things to draw, and from up there you see
    /// a hundred blocks. Past FarFrom (well past where shadows end) everything standing in one 320 m square that's made of the same material is
    /// drawn as one piece instead: the same points in the same places, so nothing looks different, only the number of
    /// things to draw goes down. The pieces are put together on another thread from the shapes' file, and the town's
    /// own shapes are put away while a piece stands in for them, so it costs no extra memory either.
    public static partial class ShapeShelf
    {
        const float FarSquare = 320, FarFrom = 350, FarBack = 290, FarFetch = 420, FarDrop = 230;

        /// Working room that's used over and over: the pieces are put together in it and copied to the graphics chip
        /// from it, so a flight doesn't leave a trail of big empty blocks behind.
        class Room<T>
        {
            readonly Dictionary<int, Stack<T[]>> free = new Dictionary<int, Stack<T[]>>();
            public T[] Take(int least) { int n = 4096; while (n < least) n <<= 1; lock (free) if (free.TryGetValue(n, out var s) && s.Count > 0) return s.Pop(); return new T[n]; }
            public void Give(T[] a) { lock (free) { if (!free.TryGetValue(a.Length, out var s)) free[a.Length] = s = new Stack<T[]>(); s.Push(a); } }
            public T[] Grow(T[] a) { var b = Take(a.Length * 2); Array.Copy(a, b, a.Length); Give(a); return b; }
            public void Clear() { lock (free) free.Clear(); }
        }
        static readonly Room<byte> roomV = new Room<byte>(); static readonly Room<ushort> roomI = new Room<ushort>();

        class Square
        {
            public Vector3 Low = Vector3.one * 1e9f, High = -Vector3.one * 1e9f; public readonly List<Stand> Of = new List<Stand>(); public readonly List<(Stand st, Placed p, Material[] looks)> Parts = new List<(Stand, Placed, Material[])>();
            public readonly List<MeshRenderer> Pieces = new List<MeshRenderer>(); public volatile int Pending = -1; public bool Asked, Built, Shown, Broken, Wanted; public int Check; public long Bytes;
            public float Away(Vector3 p) { float x = Mathf.Max(Low.x - p.x, p.x - High.x, 0), y = Mathf.Max(Low.y - p.y, p.y - High.y, 0), z = Mathf.Max(Low.z - p.z, p.z - High.z, 0); return Mathf.Sqrt(x * x + y * y + z * z); }
        }

        /// Points of one material, and everything of one makeup in a square: one shape with a part for each material. A phone hands
        /// out graphics memory in blocks of 16 KB, so thousands of small shapes would take far more than they hold.
        class Chunk { public Material Look; public byte[] V; public ushort[] I; public int Count, Turns; public Bounds Box; }
        class Piece { public Square Of; public VertexAttributeDescriptor[] Points; public int Stride, Bytes; public readonly List<Chunk> Parts = new List<Chunk>(); }
        const int PieceBytes = 1500000;         // about what goes to the graphics chip in one go
        const float LightFrom = 280;            // joined pieces are never seen from nearer than FarBack
        static bool roomy;

        static readonly List<Square> squares = new List<Square>(); static readonly ConcurrentQueue<Piece> pieces = new ConcurrentQueue<Piece>();
        static BlockingCollection<Square> joining; static Dictionary<Transform, float> comes; static Transform farRoot; static bool farOn; static int farPlanned = -1;
        static readonly Dictionary<MeshRenderer, int> userOf = new Dictionary<MeshRenderer, int>();
        public static int FarPieces { get; private set; } public static int FarSquares { get; private set; } public static int FarShown { get; private set; } public static int FarHidden { get; private set; } public static long FarBytes { get; private set; } public static int FarBroken { get; private set; }
        public static bool FarReady => farOn && farPlanned < 0 && !farMore && squares.TrueForAll(s => s.Built || s.Broken || !s.Asked); static bool farMore; static int farUsers;

        /// Up in a plane: join what's far off. Back on the ground: the town's own shapes come back first, then the joined ones go.
        public static void FarView(bool on)
        {
            if (Off || broken || !started || stands.Count == 0) return;
            farOn = on; if (on) Horizon.Off = true;
            if (!on || squares.Count > 0 || farPlanned >= 0) return;
            farPlanned = 0; farRoot = new GameObject("Far view").transform; joining = new BlockingCollection<Square>();
            var jobs = joining; new Thread(() => Join(jobs)) { IsBackground = true, Name = "Far view" }.Start();
        }

        static readonly Dictionary<(int, int), Square> bySquare = new Dictionary<(int, int), Square>();

        /// Sorts what stands into squares, a little each frame.
        static void Plan(System.Diagnostics.Stopwatch clock)
        {
            var tree = Trees.Material;
            for (; farUsers < users.Length && clock.Elapsed.TotalMilliseconds < 3; farUsers++) if (users[farUsers].R != null) userOf[users[farUsers].R] = farUsers;
            for (; farPlanned < stands.Count && clock.Elapsed.TotalMilliseconds < 3; farPlanned++)
            {
                var st = stands[farPlanned]; var r = st.R;
                if (r == null || !st.S.Saved || r.gameObject.layer != 0 || !Drawn(r) || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.HasPropertyBlock()) continue;
                if (comes != null && Limit(r.transform, null, comes) > 0 || r.GetComponentInParent<LODGroup>() != null || FarAway.Owns(r.transform)) continue;
                var looks = r.sharedMaterials; bool plain = looks.Length >= st.S.Parts.Length; foreach (var m in looks) if (m == null || m.renderQueue > 2500 || m == tree) plain = false; if (!plain) continue;
                var p = Place(st); if (p == null) continue; var e = p.Box.extents; if (e.x > 260 || e.z > 260 || p.Box.center.z > Workplace.From) continue;
                var key = (Mathf.FloorToInt(p.Box.center.x / FarSquare), Mathf.FloorToInt(p.Box.center.z / FarSquare)); if (!bySquare.TryGetValue(key, out var sq)) bySquare[key] = sq = new Square();
                sq.Low = Vector3.Min(sq.Low, p.Box.min); sq.High = Vector3.Max(sq.High, p.Box.max); sq.Of.Add(st); sq.Parts.Add((st, p, looks));
            }
            if (farPlanned < stands.Count) return;
            squares.AddRange(bySquare.Values); squares.RemoveAll(s => s.Of.Count < 3); bySquare.Clear(); farPlanned = -1; FarSquares = squares.Count;
        }

        static bool Drawn(MeshRenderer r) => r.enabled && r.gameObject.activeInHierarchy;

        static void FarTick(Vector3 eye, System.Diagnostics.Stopwatch clock)
        {
            if (farPlanned >= 0) { if (farOn) Plan(clock); return; }
            if (squares.Count == 0) return;
            // As many pieces to the graphics chip as fit in a small part of the frame.
            double spend = Mathf.Clamp(Time.unscaledDeltaTime * 100, 1.5f, 120); while (clock.Elapsed.TotalMilliseconds < spend && pieces.TryDequeue(out var got)) Raise(got);
            int shown = 0, hidden = 0, waitingFor = 0; Square next = null; float nextAway = 1e9f;
            foreach (var s in squares)
            {
                if (s.Asked && !s.Built && !s.Broken) { if (s.Pending == 0) s.Built = true; else waitingFor++; }
                float away = s.Away(eye);
                if (farOn && !s.Asked && away > FarFrom * 0.8f && away < nextAway) { next = s; nextAway = away; }
                if (s.Shown) { shown++; hidden += s.Of.Count; }
                if (!s.Built || s.Broken) continue;
                // Right over it, or on the ground again with the town's own shapes back: the joined ones go at once.
                if (!s.Shown && (!farOn || away < FarDrop)) { Drop(s); continue; }
                if (!s.Shown) { if (farOn && away > FarFrom && Same(s, true)) Swap(s, true); continue; }
                // Something in it changed (a building went up, a sign was swapped): show the real thing from now on.
                if (!Same(s, false)) { s.Broken = true; FarBroken++; Swap(s, false); continue; }
                bool want = away < FarFetch || !farOn && away < 1000; if (want != s.Wanted) { s.Wanted = want; Near(s, want); }
                if (away < FarBack || !farOn) if (!farOn && away >= 1000 || AllHere(s)) Swap(s, false);
            }
            farMore = next != null; FarShown = shown; FarHidden = hidden;
            if (next != null && waitingFor < 3) { next.Asked = true; joining.Add(next); roomy = true; }
            if (next == null && waitingFor == 0 && roomy) { roomy = false; roomV.Clear(); roomI.Clear(); }      // the working room goes back until it's needed again
            if (!farOn && shown == 0) FarClear();
        }

        /// Everything it stands for is still there and looks as it did. all: check every one, otherwise a few each frame.
        static bool Same(Square s, bool all)
        {
            int n = s.Parts.Count, k = all ? n : Mathf.Min(6, n);
            for (int i = 0; i < k; i++)
            {
                var (st, p, looks) = s.Parts[s.Check = (s.Check + 1) % n]; var r = st.R;
                if (r == null || !Drawn(r) || r.forceRenderingOff == all || r.sharedMaterial != looks[0] || ((Vector3)p.M.GetColumn(3) - r.transform.position).sqrMagnitude > 0.01f) return false;
            }
            return true;
        }

        static void Near(Square s, bool near) { foreach (var st in s.Of) if (st.R != null && userOf.TryGetValue(st.R, out int u)) users[u].Far = !near; }

        static bool AllHere(Square s)
        {
            foreach (var st in s.Of) if (st.R != null && st.S.Mesh == null && !st.S.Fixed) return false;
            return true;
        }

        static void Swap(Square s, bool joined)
        {
            s.Shown = joined; s.Wanted = !joined; Near(s, !joined);
            foreach (var r in s.Pieces) if (r != null) r.enabled = joined;
            foreach (var st in s.Of) if (st.R != null) st.R.forceRenderingOff = joined;
        }

        /// You're right over it, so the real thing is drawn: the joined pieces go, and are put together again on the way out.
        static void Drop(Square s)
        {
            foreach (var r in s.Pieces) if (r != null) { UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.Destroy(r.gameObject); }
            FarPieces -= s.Pieces.Count; FarBytes -= s.Bytes; s.Pieces.Clear(); s.Bytes = 0; s.Pending = -1; s.Asked = s.Built = false;
        }

        static void Raise(Piece p)
        {
            int points = 0, turns = 0; foreach (var c in p.Parts) { points += c.Count; turns += c.Turns; }
            int bytes = points * p.Stride + turns * 2, v = 0, t = 0; var box = p.Parts[0].Box; var looks = new Material[p.Parts.Count];
            var m = new Mesh { name = "Far view" }; m.SetVertexBufferParams(points, p.Points); m.SetIndexBufferParams(turns, IndexFormat.UInt16); m.subMeshCount = p.Parts.Count;
            for (int i = 0; i < p.Parts.Count; i++)
            {
                var c = p.Parts[i]; m.SetVertexBufferData(c.V, 0, v * p.Stride, c.Count * p.Stride, 0, Quiet); m.SetIndexBufferData(c.I, 0, t, c.Turns, Quiet); looks[i] = c.Look; box.Encapsulate(c.Box);
                m.SetSubMesh(i, new SubMeshDescriptor(t, c.Turns) { baseVertex = v, firstVertex = v, vertexCount = c.Count, bounds = c.Box }, Quiet); v += c.Count; t += c.Turns; roomV.Give(c.V); roomI.Give(c.I);
            }
            m.bounds = box; m.UploadMeshData(true);
            var go = new GameObject("Far town"); go.transform.SetParent(farRoot, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = looks; r.shadowCastingMode = ShadowCastingMode.Off; r.enabled = p.Of.Shown;
            p.Of.Pieces.Add(r); FarPieces++; FarBytes += bytes; p.Of.Bytes += bytes; Interlocked.Decrement(ref p.Of.Pending);
        }

        static void FarClear()
        {
            Horizon.Off = false; joining.CompleteAdding(); joining = null;
            foreach (var s in squares) { s.Broken = true; Near(s, true); foreach (var r in s.Pieces) if (r != null) UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh); }
            squares.Clear(); if (farRoot != null) UnityEngine.Object.Destroy(farRoot.gameObject); farRoot = null; FarPieces = FarShown = FarHidden = 0; FarBytes = 0;
            while (pieces.TryDequeue(out _)) { } roomV.Clear(); roomI.Clear();
        }

        // ---------- On the other thread ----------

        /// Which of its lighter versions the engine itself would draw from where joined pieces begin (MeshThin): what's under half a dot
        /// of the screen there never shows, so it isn't copied either.
        static int Level(Shape s, Matrix4x4 m)
        {
            if (s.Lods == null) return 0;
            float size = Mathf.Sqrt(Mathf.Max(m.GetColumn(0).sqrMagnitude, Mathf.Max(m.GetColumn(1).sqrMagnitude, m.GetColumn(2).sqrMagnitude))) * s.Box.extents.magnitude; if (size <= 0) return 0;
            int most = int.MaxValue; foreach (var part in s.Lods.Of) most = Mathf.Min(most, part.Length - 1);
            return Mathf.Clamp(Mathf.FloorToInt(s.Lods.Curve.lodSlope * Mathf.Log(LightFrom * MeshThin.Dot / (2 * size), 2) + s.Lods.Curve.lodBias), 0, most);
        }

        class Heap { public Material Look; public string Makeup; public VertexAttributeDescriptor[] Points; public int Stride, N, T; public byte[] V; public ushort[] I; public Vector3 Low, High; }

        static string Makeup(VertexAttributeDescriptor[] a) { var s = ""; foreach (var d in a) s += (int)d.attribute + ":" + (int)d.format + "x" + d.dimension + " "; return s; }

        static void Join(BlockingCollection<Square> jobs)
        {
            FileStream f = null; var buf = new byte[1 << 20]; var map = new int[70000]; var mark = new int[70000]; int round = 0;
            foreach (var sq in jobs.GetConsumingEnumerable())
            {
                int made = 0; var open = new Dictionary<string, Piece>(); var heaps = new Dictionary<(Material, string), Heap>();
                void Out(Heap h, bool more)
                {
                    if (h.T == 0) return;
                    if (!open.TryGetValue(h.Makeup, out var p)) open[h.Makeup] = p = new Piece { Of = sq, Points = h.Points, Stride = h.Stride };
                    p.Parts.Add(new Chunk { Look = h.Look, Count = h.N, Turns = h.T, V = h.V, I = h.I, Box = new Bounds((h.Low + h.High) / 2, h.High - h.Low) }); p.Bytes += h.N * h.Stride + h.T * 2;
                    if (p.Bytes > PieceBytes) { made++; pieces.Enqueue(p); open.Remove(h.Makeup); }
                    h.N = h.T = 0; h.V = more ? roomV.Take(h.Stride * 1024) : null; h.I = more ? roomI.Take(4096) : null;
                }
                try
                {
                    sq.Pending = 1 << 20;        // counted down as they're raised, set right at the end
                    foreach (var (st, p, looks) in sq.Parts)
                    {
                        f ??= new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
                        if (buf.Length < p.Bytes) buf = new byte[p.Bytes + (p.Bytes >> 2)];
                        f.Position = p.At; int got = 0; while (got < p.Bytes) { int k = f.Read(buf, got, p.Bytes - got); if (k <= 0) break; got += k; }
                        if (got < p.Bytes) throw new IOException("short read");
                        if (map.Length < p.Points) { map = new int[p.Points * 2]; mark = new int[p.Points * 2]; }
                        var points = st.S.Points; string makeup = Makeup(points); int normal = -1, tangent = -1, off = 0, stride = 0, packed = 0; var slim = new VertexAttributeDescriptor[points.Length]; var runs = new List<(int from, int to, int bytes)>();
                        foreach (var a in points) { if (a.attribute == VertexAttribute.Normal) { normal = off; packed = Each(a.format); } if (a.attribute == VertexAttribute.Tangent) { tangent = off; if (normal >= 0 && Each(a.format) != packed) throw new InvalidDataException("mixed directions"); }
                            // From this far off a byte is plenty for each part of a direction.
                            bool way = a.attribute == VertexAttribute.Normal || a.attribute == VertexAttribute.Tangent; slim[runs.Count] = way ? new VertexAttributeDescriptor(a.attribute, VertexAttributeFormat.SNorm8, 4) : a;
                            runs.Add((off, stride, way ? 0 : Wide(a))); stride += way ? 4 : Wide(a); off += Wide(a); }
                        int place = 0; foreach (var (a, b, _) in runs) if (a == p.Offset) place = b;
                        var M = p.M; bool moved = !(M.m00 == 1 && M.m11 == 1 && M.m22 == 1 && M.m01 == 0 && M.m02 == 0 && M.m10 == 0 && M.m12 == 0 && M.m20 == 0 && M.m21 == 0), flip = M.determinant < 0; var N = M.inverse.transpose;
                        int level = Level(st.S, M);
                        for (int q = 0; q < st.S.Parts.Length; q++)
                        {
                            var part = st.S.Parts[q]; if (part.topology != MeshTopology.Triangles) continue;
                            if (!heaps.TryGetValue((looks[q], makeup), out var h)) heaps[(looks[q], makeup)] = h = new Heap { Look = looks[q], Makeup = makeup, Points = slim, Stride = stride, V = roomV.Take(stride * 256), I = roomI.Take(1024) };
                            round++;
                            int start = part.indexStart, end = start + part.indexCount; if (level > 0) { var light = st.S.Lods.Of[q][level]; start += (int)light.indexStart; end = start + (int)light.indexCount; }
                            for (int i = start; i + 2 < end; i += 3)
                            {
                                if (h.N + 3 > 65000) { Out(h, true); round++; }
                                for (int c = 0; c < 3; c++)
                                {
                                    int at = i + (flip && c > 0 ? 3 - c : c), src = (p.Wide ? (int)MemoryMarshal.Read<uint>(buf.AsSpan(p.PointBytes + at * 4)) : MemoryMarshal.Read<ushort>(buf.AsSpan(p.PointBytes + at * 2))) + part.baseVertex;
                                    if (mark[src] != round)
                                    {
                                        mark[src] = round; map[src] = h.N; int to = h.N++ * h.Stride; if (h.V.Length < to + h.Stride) h.V = roomV.Grow(h.V);
                                        var v = h.V.AsSpan(to, h.Stride); var own = buf.AsSpan(src * p.Stride, p.Stride);
                                        foreach (var (a, b, n) in runs) if (n > 0) own.Slice(a, n).CopyTo(v.Slice(b)); else Turn(own.Slice(a), v.Slice(b, 4), a == normal ? N : M, packed, a == tangent, moved);
                                        var xyz = MemoryMarshal.Cast<byte, float>(v.Slice(place, 12)); var w = M.MultiplyPoint3x4(new Vector3(xyz[0], xyz[1], xyz[2])); xyz[0] = w.x; xyz[1] = w.y; xyz[2] = w.z;
                                        if (h.N == 1) h.Low = h.High = w; else { h.Low = Vector3.Min(h.Low, w); h.High = Vector3.Max(h.High, w); }
                                    }
                                    if (h.I.Length <= h.T) h.I = roomI.Grow(h.I); h.I[h.T++] = (ushort)map[src];
                                }
                            }
                        }
                    }
                    foreach (var h in heaps.Values) Out(h, false);
                    foreach (var p in open.Values) { made++; pieces.Enqueue(p); }
                    Interlocked.Add(ref sq.Pending, made - (1 << 20));
                }
                catch (Exception e) { f?.Dispose(); f = null; sq.Broken = true; Debug.LogWarning("[PocketPet] Far view: a square stays as it is: " + e.Message); }
            }
            f?.Dispose();
        }

        static int Wide(VertexAttributeDescriptor a) => a.dimension * (a.format == VertexAttributeFormat.Float32 || a.format == VertexAttributeFormat.UInt32 || a.format == VertexAttributeFormat.SInt32 ? 4 : a.format == VertexAttributeFormat.UNorm8 || a.format == VertexAttributeFormat.SNorm8 || a.format == VertexAttributeFormat.UInt8 || a.format == VertexAttributeFormat.SInt8 ? 1 : 2);

        /// Bytes for each number of a direction, the way MeshPack left it.
        static int Each(VertexAttributeFormat f) => f == VertexAttributeFormat.SNorm8 ? 1 : f == VertexAttributeFormat.SNorm16 ? 2 : 4;

        /// A direction from the file, turned the way the thing stands, as four signed bytes.
        static void Turn(ReadOnlySpan<byte> from, Span<byte> to, Matrix4x4 m, int packed, bool side, bool moved)
        {
            Vector3 d; float w = 0;
            if (packed == 1) { var s = MemoryMarshal.Cast<byte, sbyte>(from.Slice(0, 4)); d = new Vector3(s[0], s[1], s[2]); if (side) w = s[3] < 0 ? -1 : 1; }
            else if (packed == 2) { var s = MemoryMarshal.Cast<byte, short>(from.Slice(0, 8)); d = new Vector3(s[0], s[1], s[2]); if (side) w = s[3] < 0 ? -1 : 1; }
            else { var s = MemoryMarshal.Cast<byte, float>(from.Slice(0, side ? 16 : 12)); d = new Vector3(s[0], s[1], s[2]); if (side) w = s[3] < 0 ? -1 : 1; }
            if (moved) d = m.MultiplyVector(d); d = d.normalized * 127;
            to[0] = (byte)(sbyte)Mathf.RoundToInt(d.x); to[1] = (byte)(sbyte)Mathf.RoundToInt(d.y); to[2] = (byte)(sbyte)Mathf.RoundToInt(d.z); to[3] = (byte)(sbyte)(w * 127);
        }
    }
}
