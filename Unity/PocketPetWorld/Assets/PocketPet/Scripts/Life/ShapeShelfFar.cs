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
    /// a hundred blocks. Past FarFrom (well past where shadows end) everything standing in one 200 m square that's made of the same material is
    /// drawn as one piece instead: the same points in the same places, so nothing looks different, only the number of
    /// things to draw goes down. The pieces are put together on another thread from the shapes' file, and the town's
    /// own shapes are put away while a piece stands in for them, so it costs no extra memory either.
    public static partial class ShapeShelf
    {
        static float FarSquare = 200, FarFrom = 250, FarBack = 190, FarFetch = 320, FarDrop = 130;
        /// Tests: joined from this far off, in squares this big. Only while there is no far view.
        public static void FarTry(float square, float from) { FarSquare = square; FarFrom = from; FarBack = from - 60; FarFetch = from + 70; FarDrop = from - 120; From[0] = from - 70; }
        public static bool FarGone => farRoot == null;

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
            public readonly List<MeshRenderer> Pieces = new List<MeshRenderer>(); public readonly List<MeshRenderer> Next = new List<MeshRenderer>(); public volatile int Pending = -1; public bool Busy, Built, Shown, Wanted, Gone, Hid; public volatile bool Broken; public int Check, Tier, Work, Ways = -1; public readonly List<Sides> Turned = new List<Sides>(), NextTurned = new List<Sides>(); public long Bytes, NextBytes;
            public float Away(Vector3 p) { float x = PocketPet.Num.Max(Low.x - p.x, p.x - High.x, 0), y = PocketPet.Num.Max(Low.y - p.y, p.y - High.y, 0), z = PocketPet.Num.Max(Low.z - p.z, p.z - High.z, 0); return Mathf.Sqrt(x * x + y * y + z * z); }
        }

        /// Points of one material, and everything of one makeup in a square: one shape with a part for each material. A phone hands
        /// out graphics memory in blocks of 16 KB, so thousands of small shapes would take far more than they hold.
        class Chunk { public int[] At; public Material Look; public byte[] V; public ushort[] I; public int Count, Turns; public Bounds Box; }
        class Piece { public Square Of; public Vector3 Mid; public float Size; public VertexAttributeDescriptor[] Points; public int Stride, Bytes; public readonly List<Chunk> Parts = new List<Chunk>(); }
        /// A piece of the far view whose walls are sorted by the way they face, so the ones that look away from you can stay out of the count.
        class Sides { public Mesh Of; public List<(int part, SubMeshDescriptor all, int[] at)> Parts; }
        const int PieceBytes = 1500000;         // about what goes to the graphics chip in one go
        /// How far off a square is at least, for each lighter make of it: what's under four tenths of a dot from there is left out of its
        /// piece, and it's put together again, finer, before you get any nearer.
        static readonly float[] From = { 180, 500, 600, 720, 860, 1030, 1240, 1500, 1850, 2300 }; const float Ahead = 160, Lens = 0.554f;
        public static readonly long[] FarTiers = new long[From.Length];
        /// What's smaller than this many dots from there isn't in a square's piece: the picture is drawn at three quarters of the screen's
        /// dots at most, so past a kilometer seven tenths of a dot is still half a dot. And a material a whole square has less of than Specks dots doesn't get a part of its own.
        static float Unseen(int tier) => From[tier] < 700 ? 0.5f : From[tier] < 1000 ? 0.6f : 0.7f; const float Specks = 8;
        /// Tests: how many parts were left out for that.
        public static int FarSpecks; public static readonly List<string> FarWhyBroken = new List<string>();
        static bool roomy;

        static readonly List<Square> squares = new List<Square>(); static readonly ConcurrentQueue<Piece> pieces = new ConcurrentQueue<Piece>();
        static BlockingCollection<Square> joining; static Dictionary<Transform, float> comes; static Transform farRoot; static bool farOn; static int farPlanned = -1;
        static readonly Dictionary<MeshRenderer, int> userOf = new Dictionary<MeshRenderer, int>();
        public static int FarPieces { get; private set; } public static int FarSquares { get; private set; } public static int FarShown { get; private set; } public static int FarHidden { get; private set; } public static long FarBytes { get; private set; } public static int FarBroken { get; private set; }
        public static bool FarReady => farOn && farPlanned < 0 && !farMore && squares.TrueForAll(s => !s.Busy); static bool farMore; static int farUsers;

        /// Up in a plane: join what's far off. Back on the ground: the town's own shapes come back first, then the joined ones go.
        public static void FarView(bool on)
        {
            if (Off || broken || !started || stands.Count == 0) return;
            farOn = on; if (on) Horizon.Off = true; if (!on && farPlanned >= 0) { farPlanned = -1; bySquare.Clear(); FarClear(); }      // down again before it was worked out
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
                sq.Low = Vector3.Min(sq.Low, p.Box.min); sq.High = Vector3.Max(sq.High, p.Box.max); sq.Of.Add(st); sq.Parts.Add((st, p, looks)); foreach (var m in looks) { Ink(m); if (!bothSides.ContainsKey(m)) { BothSides(m); if (inks.TryGetValue(m, out var ink) && ink != null) BothSides(ink.Look); } }
            }
            Kit.InkDry(); if (farPlanned < stands.Count) return;
            squares.AddRange(bySquare.Values); squares.RemoveAll(s => s.Of.Count < 3); bySquare.Clear(); farPlanned = -1; FarSquares = squares.Count;
            OutOfSight.More(squares.ConvertAll(s => (s.Low + s.High) / 2).ToArray(), squares.ConvertAll(s => (s.High - s.Low) / 2).ToArray(), (i, hid) => { if (i >= squares.Count) return; var s = squares[i]; s.Hid = hid; foreach (var r in s.Pieces) if (r != null) r.renderingLayerMask = hid ? 0u : 1u; });
        }

        /// Tests: why this is drawn on its own in the view from the air, and not in a joined piece.
        public static string FarWhy(MeshRenderer r, Vector3 eye)
        {
            if (r == null) { if (whySquare != null) return ""; } else if (farRoot != null && r.transform.IsChildOf(farRoot)) return "joined"; if (r != null && Beyond.Owns(r.transform)) return "past the edge";
            if (whySquare == null) { whySquare = new Dictionary<MeshRenderer, Square>(); foreach (var s in squares) foreach (var x in s.Of) if (x.R != null) whySquare[x.R] = s; whyStand = new Dictionary<MeshRenderer, Stand>(); foreach (var x in stands) if (x.R != null) whyStand[x.R] = x; }
            if (r == null) return "";
            if (whySquare.TryGetValue(r, out var sq)) { float a = sq.Away(eye); return sq.Broken ? "square given up" : sq.Shown ? "square shown?" : a < FarFrom ? "square too near" : "square not ready"; }
            if (r.GetComponentInParent<LODGroup>() != null) return "tree"; if (r.gameObject.layer != 0) return "layer " + r.gameObject.layer; if (!whyStand.TryGetValue(r, out var st)) return "not in the file"; if (!st.S.Saved) return "not saved"; if (r.HasPropertyBlock()) return "own colors";
            if (comes != null && Limit(r.transform, null, comes) > 0) return "comes and goes"; if (FarAway.Owns(r.transform)) return "far copy"; foreach (var m in r.sharedMaterials) if (m == null || m.renderQueue > 2500 || m == Trees.Material) return "see-through";
            var e = r.bounds.extents; return e.x > 260 || e.z > 260 ? "too big" : "other";
        }
        /// Tests: what stands within reach of your eye and isn't drawn though nothing stands in for it: no shape, switched off, or left out as out of sight.
        public static string FarHoles(Vector3 eye, float reach, out int holes)
        {
            FarWhyAgain(); FarWhy(stands.Count > 0 ? stands[0].R : null, eye); int bare = 0, off = 0; var say = new List<string>(); holes = 0;
            foreach (var st in stands)
            {
                var r = st.R; if (r == null || !Drawn(r) || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.gameObject.layer != 0) continue; var b = Reach.Bounds(r); if (b.SqrDistance(eye) > reach * reach || comes != null && Limit(r.transform, null, comes) > 0 || FarAway.Owns(r.transform) || whySquare.TryGetValue(r, out var q) && q.Shown) continue;
                bool no = !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null; if (no) bare++; else if (r.forceRenderingOff) off++; else continue; if (say.Count < 4) say.Add((r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name + " " + FarState(r, eye));
            }
            holes = bare + off; return holes == 0 ? "" : $"{bare} without a shape, {off} off: " + string.Join(" | ", say);
        }
        /// Tests: everything about how something is drawn from the air right now.
        public static string FarState(MeshRenderer r, Vector3 eye)
        {
            string s = FarWhy(r, eye) + (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? "" : ", NO SHAPE") + (r.forceRenderingOff ? ", OFF" : "") + (r.enabled ? "" : ", not enabled") + (r.gameObject.activeInHierarchy ? "" : ", not active") + (r.renderingLayerMask == 0 ? ", OUT OF SIGHT" : "") + ", layer " + r.gameObject.layer;
            if (userOf.TryGetValue(r, out int u) && u < users.Length) s += $", user {u} {(users[u].R == r ? "his" : "NOT HIS")} far {users[u].Far} within {users[u].Within:0}"; if (whyStand != null && whyStand.TryGetValue(r, out var st)) s += $", shape held {st.S.Mesh != null} coming {st.S.Coming} fixed {st.S.Fixed}";
            if (whySquare != null && whySquare.TryGetValue(r, out var q)) { int not = 0; string first = ""; foreach (var x in q.Of) if (x.R != null && x.S.Mesh == null && !x.S.Fixed) { not++; if (first == "") first = x.R.name; } s += $"; square {q.Low:0} {q.High:0} away {q.Away(eye):0} built {q.Built} shown {q.Shown} busy {q.Busy} broken {q.Broken} wanted {q.Wanted} pieces {q.Pieces.Count}, {not} of {q.Of.Count} without shape {first}"; }
            return s;
        }
        static Dictionary<MeshRenderer, Square> whySquare; static Dictionary<MeshRenderer, Stand> whyStand; public static void FarWhyAgain() { whySquare = null; whyStand = null; }

        static bool Drawn(MeshRenderer r) => r.enabled && r.gameObject.activeInHierarchy;

        static int TierAt(float seen) { int t = 0; while (t + 1 < From.Length && seen > From[t + 1] + Ahead) t++; return t; }

        static void FarTick(Vector3 eye, float lens, System.Diagnostics.Stopwatch clock)
        {
            if (farPlanned >= 0) { if (farOn) Plan(clock); return; }
            if (squares.Count == 0) return;
            // As many pieces to the graphics chip as fit in a small part of the frame.
            double spend = Mathf.Clamp(Time.unscaledDeltaTime * 100, 1.5f, 120); while (clock.Elapsed.TotalMilliseconds < spend && pieces.TryDequeue(out var got)) Raise(got);
            int shown = 0, hidden = 0, waitingFor = 0; Square next = null; float nextAway = 1e9f; float near = Mathf.Min(1.1f, Mathf.Tan(lens * 0.5f * Mathf.Deg2Rad) / Lens);      // through a long lens everything counts as nearer
            foreach (var s in squares)
            {
                if (s.Busy) { if (s.Broken) s.Busy = false; else if (s.Pending == 0) Take(s); else waitingFor++; }
                if (s.Broken && !s.Busy && !s.Shown && (s.Pieces.Count > 0 || s.Next.Count > 0)) Drop(s);
                float away = s.Away(eye);
                if (farOn && !s.Busy && !s.Broken && away > FarFrom * 0.8f)
                {
                    // The nearest first; a lighter one for what's fallen behind can wait.
                    int tier = TierAt(away * near); float turn = !s.Built || tier < s.Tier ? away : tier > s.Tier && away * near > From[s.Tier + 1] + Ahead + 200 ? away + 1e5f : 1e9f;
                    if (turn < nextAway) { next = s; nextAway = turn; s.Work = s.Built && tier < s.Tier ? TierAt(Mathf.Max(0, away * near - 200)) : tier; }      // on the way in, one made finer lasts a while
                }
                if (s.Turned.Count > 0 && s.Built) Face(s, eye);
                if (s.Shown) { shown++; hidden += s.Of.Count; }
                if (!s.Built || s.Broken && !s.Shown) continue;
                // Right over it, or on the ground again with the town's own shapes back: the joined ones go at once.
                if (!s.Shown && (!farOn || away < FarDrop)) { if (!s.Busy) Drop(s); continue; }
                if (!s.Shown) { if (farOn && away > FarFrom && Same(s, true)) Swap(s, true); continue; }
                // Something in it changed (a building went up, a sign was swapped): show the real thing from now on.
                // (also when a finer make of it went wrong), once all of it is back from the file: taken down before that, it left a hole.
                // On its way back already, that can wait: near by a shop swaps its painted windows for a room, and that's no reason to take the walls down early.
                if (!s.Broken && !s.Wanted && !Same(s, false)) { s.Broken = true; FarBroken++; }
                if (s.Broken) { if (!s.Wanted) { s.Wanted = true; Near(s, true); } if (AllHere(s) || away < FarDrop || away > 1000) Swap(s, false); continue; }
                bool want = away < FarFetch || !farOn && away < 1000; if (want != s.Wanted) { s.Wanted = want; Near(s, want); }
                if (away < FarBack || !farOn) if (!farOn && away >= 1000 || AllHere(s)) Swap(s, false);
            }
            farMore = next != null; FarShown = shown; FarHidden = hidden;
            if (next != null && waitingFor < 1) { next.Busy = true; next.Pending = -1; joining.Add(next); roomy = true; }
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
                if (r == null || !Drawn(r) || r.forceRenderingOff == all || r.sharedMaterial != looks[0] || ((Vector3)p.M.GetColumn(3) - r.transform.position).sqrMagnitude > 0.01f)
                {
                    if (!all && FarWhyBroken.Count < 20) FarWhyBroken.Add(r == null ? "something gone" : (r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name + (!Drawn(r) ? " not drawn" : r.forceRenderingOff == all ? " switched back on" : r.sharedMaterial != looks[0] ? " painted" : " moved")); return false;
                }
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
            s.Turned.Clear(); s.NextTurned.Clear(); Free(s.Pieces); Free(s.Next); FarBytes -= s.Bytes + s.NextBytes; if (s.Built) FarTiers[s.Tier] -= s.Bytes; s.Bytes = s.NextBytes = 0; s.Pending = -1; s.Built = false;
        }

        static void Free(List<MeshRenderer> l)
        {
            foreach (var r in l) if (r != null) { UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.Destroy(r.gameObject); }
            FarPieces -= l.Count; l.Clear();
        }

        /// The new pieces are all there: they take over from the ones that were, in the same frame.
        static void Take(Square s)
        {
            if (s.Built) FarTiers[s.Tier] -= s.Bytes; Free(s.Pieces); FarBytes -= s.Bytes; s.Pieces.AddRange(s.Next); s.Next.Clear(); s.Bytes = s.NextBytes; s.NextBytes = 0; s.Tier = s.Work; FarTiers[s.Tier] += s.Bytes;
            foreach (var r in s.Pieces) if (r != null) { r.enabled = s.Shown; if (s.Hid) r.renderingLayerMask = 0; } s.Turned.Clear(); s.Turned.AddRange(s.NextTurned); s.NextTurned.Clear(); s.Ways = -1; s.Built = true; s.Busy = false;
        }

        static void Raise(Piece p)
        {
            if (p.Of.Gone) { foreach (var c in p.Parts) { roomV.Give(c.V); roomI.Give(c.I); } return; }
            int points = 0, turns = 0; foreach (var c in p.Parts) { points += c.Count; turns += c.Turns; }
            int bytes = points * p.Stride + turns * 2, v = 0, t = 0; var box = p.Parts[0].Box; var looks = new Material[p.Parts.Count];
            var m = new Mesh { name = "Far view" }; m.SetVertexBufferParams(points, p.Points); m.SetIndexBufferParams(turns, IndexFormat.UInt16); var subs = new SubMeshDescriptor[p.Parts.Count]; Sides sides = null;
            for (int i = 0; i < p.Parts.Count; i++)
            {
                var c = p.Parts[i]; m.SetVertexBufferData(c.V, 0, v * p.Stride, c.Count * p.Stride, 0, Quiet); m.SetIndexBufferData(c.I, 0, t, c.Turns, Quiet); looks[i] = c.Look; box.Encapsulate(c.Box);
                int whole = c.At != null ? c.At[5] : c.Turns; if (c.At != null) { sides ??= new Sides { Of = m, Parts = new List<(int, SubMeshDescriptor, int[])>() }; sides.Parts.Add((i, new SubMeshDescriptor(t, whole) { baseVertex = v, firstVertex = v, vertexCount = c.Count, bounds = c.Box }, c.At)); }
                subs[i] = new SubMeshDescriptor(t, whole) { baseVertex = v, firstVertex = v, vertexCount = c.Count, bounds = c.Box }; v += c.Count; t += c.Turns; roomV.Give(c.V); roomI.Give(c.I);
            }
            m.SetSubMeshes(subs, Quiet); m.bounds = box; m.UploadMeshData(true);
            var go = new GameObject("Far town"); go.transform.SetParent(farRoot, false); if (p.Size > 0) { go.transform.localPosition = p.Mid; go.transform.localScale = Vector3.one * p.Size; } go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = looks; r.shadowCastingMode = ShadowCastingMode.Off; r.enabled = false;
            if (sides != null) p.Of.NextTurned.Add(sides); p.Of.Next.Add(r); FarPieces++; FarBytes += bytes; p.Of.NextBytes += bytes; Interlocked.Decrement(ref p.Of.Pending);
        }

        // ---------- Walls that face away ----------

        /// Whether the chip draws this from behind too. Asked where the far view is planned, read where it's put together.
        static readonly ConcurrentDictionary<Material, bool> bothSides = new ConcurrentDictionary<Material, bool>();
        static void BothSides(Material m) => bothSides[m] = !m.HasProperty("_Cull") || m.GetFloat("_Cull") != 2;
        /// Tests: draw the walls that face away as well. And whether a shape that's on the chip already may be told to draw less of itself.
        public static bool FarBothWays; public static bool? FarMayTurn { get; private set; }

        static bool MayTurn()
        {
            var m = new Mesh(); m.SetVertices(new[] { Vector3.zero, Vector3.up, Vector3.right, Vector3.one }); m.SetTriangles(new[] { 0, 1, 2, 1, 3, 2 }, 0); m.UploadMeshData(true); bool said = false; void Hear(string a, string b, LogType t) { if (t != LogType.Log) said = true; }
            Application.logMessageReceived += Hear; bool fine; try { m.SetSubMesh(0, new SubMeshDescriptor(3, 3) { vertexCount = 4 }, Quiet); var s = m.GetSubMesh(0); fine = s.indexStart == 3 && s.indexCount == 3; } catch (Exception) { fine = false; } Application.logMessageReceived -= Hear;
            UnityEngine.Object.Destroy(m); return fine && !said;
        }

        /// From north of a square nobody sees its south walls: of each part only the run of corners that could be seen is drawn.
        static void Face(Square s, Vector3 eye)
        {
            // How far past the wall you have to be: walls up to eight degrees off the compass count with it, and you may have moved on a little by the time it's drawn.
            float x = Mathf.Max(Mathf.Abs(eye.x - s.Low.x), Mathf.Abs(eye.x - s.High.x)) * 0.15f, z = Mathf.Max(Mathf.Abs(eye.z - s.Low.z), Mathf.Abs(eye.z - s.High.z)) * 0.15f, y = Mathf.Max(Mathf.Abs(eye.y - s.Low.y), Mathf.Abs(eye.y - s.High.y)) * 0.11f + 15;
            bool n = eye.z < s.Low.z - x - y, so = eye.z > s.High.z + x + y, e = eye.x < s.Low.x - z - y, w = eye.x > s.High.x + z + y; if (FarBothWays) n = so = e = w = false;
            // North, east, level, south, west, and then level, north and east once more: whatever you see of it is one run.
            int from = 0, to = 5; if (n && e) (from, to) = (2, 5); else if (n && w) (from, to) = (1, 4); else if (so && w) (from, to) = (0, 3); else if (so && e) (from, to) = (4, 7); else if (n) (from, to) = (1, 5); else if (w) (from, to) = (0, 4); else if (so) (from, to) = (4, 8); else if (e) (from, to) = (3, 7);
            int ways = from * 10 + to; if (ways == s.Ways) return; if (!(FarMayTurn ??= MayTurn())) return; s.Ways = ways;
            foreach (var t in s.Turned) foreach (var (part, all, at) in t.Parts) { var d = all; d.indexStart = all.indexStart + at[from]; d.indexCount = at[to] - at[from]; t.Of.SetSubMesh(part, d, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); }
        }

        static byte[] side = new byte[4096];
        /// Puts the corners in that order; nothing where hardly any of it is a wall.
        static int[] SortSides(Heap h)
        {
            if (h.T < 300 || !bothSides.TryGetValue(h.Look, out bool both) || both) return null; int n = h.T / 3; if (side.Length < n) side = new byte[n * 2]; var many = new int[5];
            Vector3 At(int i) { var p = MemoryMarshal.Cast<byte, short>(h.V.AsSpan(h.I[i] * h.Stride + h.Place, 8)); return new Vector3(p[0], p[1], p[2]); }
            for (int i = 0; i < n; i++)
            {
                var a = At(i * 3); var f = Vector3.Cross(At(i * 3 + 1) - a, At(i * 3 + 2) - a); float l = f.magnitude; byte k = 2;
                if (l > 0 && Mathf.Abs(f.y) < 0.1f * l) { if (f.z > 0.99f * l) k = 0; else if (f.x > 0.99f * l) k = 1; else if (f.z < -0.99f * l) k = 3; else if (f.x < -0.99f * l) k = 4; }
                side[i] = k; many[k]++;
            }
            if (n - many[2] < n * 0.15f) return null;
            var at = new int[9]; var order = new[] { 0, 1, 2, 3, 4, 2, 0, 1 }; for (int i = 0; i < 8; i++) at[i + 1] = at[i] + many[order[i]] * 3;
            var to = roomI.Take(at[8]); var put = new[] { at[0], at[1], at[2], at[3], at[4] };
            for (int i = 0; i < n; i++) { int k = put[side[i]]; to[k] = h.I[i * 3]; to[k + 1] = h.I[i * 3 + 1]; to[k + 2] = h.I[i * 3 + 2]; put[side[i]] = k + 3; }
            Array.Copy(to, at[2], to, at[5], at[3] - at[2]); Array.Copy(to, 0, to, at[6], at[2]); roomI.Give(h.I); h.I = to; h.T = at[8]; return at;
        }

        static void FarClear()
        {
            Horizon.Off = false; OutOfSight.More(null, null, null); joining.CompleteAdding(); joining = null;
            foreach (var s in squares) { s.Broken = s.Gone = true; Near(s, true); Free(s.Pieces); Free(s.Next); }
            squares.Clear(); userOf.Clear(); farUsers = 0; if (farRoot != null) UnityEngine.Object.Destroy(farRoot.gameObject); farRoot = null; FarPieces = FarShown = FarHidden = 0; FarBytes = 0; Array.Clear(FarTiers, 0, FarTiers.Length);
            while (pieces.TryDequeue(out _)) { } roomV.Clear(); roomI.Clear(); Kit.Slim(); MeshThin.Slim();      // the work lists a plane was built with go too
        }

        // ---------- On the other thread ----------

        /// Which of its lighter versions the engine itself would draw from where joined pieces begin (MeshThin): what's under half a dot
        /// of the screen there never shows, so it isn't copied either.
        static int Level(Shape s, Matrix4x4 m, float from)
        {
            if (s.Lods == null) return 0;
            float size = Mathf.Sqrt(Mathf.Max(m.GetColumn(0).sqrMagnitude, Mathf.Max(m.GetColumn(1).sqrMagnitude, m.GetColumn(2).sqrMagnitude))) * s.Box.extents.magnitude; if (size <= 0) return 0;
            int most = int.MaxValue; foreach (var part in s.Lods.Of) most = Mathf.Min(most, part.Length - 1);
            return Mathf.Clamp(Mathf.FloorToInt(s.Lods.Curve.lodSlope * Mathf.Log(from * MeshThin.Dot / (2 * size), 2) + s.Lods.Curve.lodBias), 0, most);
        }

        class Heap { public Material Look; public string Makeup; public VertexAttributeDescriptor[] Points; public int Stride, Place, N, T; public byte[] V; public ushort[] I; public Vector3 Low, High; }

        /// So little of it in the whole square that all of it together is a few dots from there.
        static bool Speck(Heap h, int tier, float size, float from)
        {
            if (tier == 0 || h.T > 6000) return false; float dot = MeshThin.Dot * from, enough = Specks * dot * dot * 2, all = 0, unit = size / 32767;
            Vector3 At(int i) { var p = MemoryMarshal.Cast<byte, short>(h.V.AsSpan(h.I[i] * h.Stride + h.Place, 8)); return new Vector3(p[0], p[1], p[2]) * unit; }
            for (int i = 0; i + 2 < h.T; i += 3) { var a = At(i); if ((all += Vector3.Cross(At(i + 1) - a, At(i + 2) - a).magnitude / 2) > enough) return false; }
            return true;
        }

        static string Makeup(VertexAttributeDescriptor[] a) { var s = ""; foreach (var d in a) s += (int)d.attribute + ":" + (int)d.format + "x" + d.dimension + " "; return s; }

        static void Join(BlockingCollection<Square> jobs)
        {
            FileStream f = null; var buf = new byte[1 << 20]; var map = new int[70000]; var keep = new bool[30000]; var mark = new int[70000]; int round = 0;
            foreach (var sq in jobs.GetConsumingEnumerable())
            {
                int made = 0, tier = sq.Work; const bool slimmer = true; float from0 = From[tier], see = Unseen(tier), unseen = see * MeshThin.Dot * from0; var mid = (sq.Low + sq.High) / 2; float size = 0; { var e = (sq.High - sq.Low) / 2; size = Mathf.Max(e.x, Mathf.Max(e.y, e.z)) + 0.5f; }
                var open = new Dictionary<string, Piece>(); var heaps = new Dictionary<(Material, string), Heap>();
                void Out(Heap h, bool more)
                {
                    if (h.T == 0) return; if (!more && Speck(h, tier, size, from0)) { Interlocked.Increment(ref FarSpecks); roomV.Give(h.V); roomI.Give(h.I); return; }
                    if (!open.TryGetValue(h.Makeup, out var p)) open[h.Makeup] = p = new Piece { Of = sq, Mid = mid, Size = slimmer ? size : 0, Points = h.Points, Stride = h.Stride };
                    int[] at = SortSides(h); p.Parts.Add(new Chunk { At = at, Look = h.Look, Count = h.N, Turns = h.T, V = h.V, I = h.I, Box = slimmer ? new Bounds(((h.Low + h.High) / 2 - mid) / size, (h.High - h.Low) / size) : new Bounds((h.Low + h.High) / 2, h.High - h.Low) }); p.Bytes += h.N * h.Stride + h.T * 2;
                    if (p.Bytes > PieceBytes) { made++; pieces.Enqueue(p); open.Remove(h.Makeup); }
                    h.N = h.T = 0; h.V = more ? roomV.Take(h.Stride * 1024) : null; h.I = more ? roomI.Take(4096) : null;
                }
                try
                {
                    sq.Pending = 1 << 20;        // counted down as they're raised, set right at the end
                    foreach (var (st, p, looks) in sq.Parts)
                    {
                        var M = p.M; float grown = Mathf.Sqrt(Mathf.Max(M.GetColumn(0).sqrMagnitude, Mathf.Max(M.GetColumn(1).sqrMagnitude, M.GetColumn(2).sqrMagnitude)));
                        if (slimmer && MeshThin.Size(st.S.Box.size) * grown < unseen) continue;
                        f ??= new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
                        if (buf.Length < p.Bytes) buf = new byte[p.Bytes + (p.Bytes >> 2)];
                        f.Position = p.At; int got = 0; while (got < p.Bytes) { int k = f.Read(buf, got, p.Bytes - got); if (k <= 0) break; got += k; }
                        if (got < p.Bytes) throw new IOException("short read");
                        if (map.Length < p.Points) { map = new int[p.Points * 2]; mark = new int[p.Points * 2]; }
                        var points = st.S.Points; string makeup = Makeup(points); int normal = -1, tangent = -1, off = 0, stride = 0, packed = 0, spot = -1; var slim = new List<VertexAttributeDescriptor>(points.Length); var runs = new List<(int from, int to, int bytes)>();
                        foreach (var a in points) { if (a.attribute == VertexAttribute.Normal) { normal = off; packed = Each(a.format); } if (a.attribute == VertexAttribute.Tangent) { tangent = off; if (normal >= 0 && Each(a.format) != packed) throw new InvalidDataException("mixed directions"); }
                            // From this far off a byte is plenty for each part of a direction.
                            bool way = a.attribute == VertexAttribute.Normal || a.attribute == VertexAttribute.Tangent; int wide = Wide(a);
                            // Where it is to a centimeter and no grain direction; past 500 m where on the picture in half the room too.
                            if (slimmer && a.attribute == VertexAttribute.Tangent) { off += wide; tangent = -1; continue; }
                            if (slimmer && a.attribute == VertexAttribute.Position) { slim.Add(new VertexAttributeDescriptor(a.attribute, VertexAttributeFormat.SNorm16, 4)); runs.Add((off, stride, 0)); stride += 8; off += wide; continue; }
                            if (tier > 0 && a.attribute == VertexAttribute.TexCoord0 && a.format == VertexAttributeFormat.Float32 && a.dimension == 2) { spot = off; slim.Add(new VertexAttributeDescriptor(a.attribute, VertexAttributeFormat.Float16, 2)); runs.Add((off, stride, 0)); stride += 4; off += wide; continue; }
                            slim.Add(way ? new VertexAttributeDescriptor(a.attribute, VertexAttributeFormat.SNorm8, 4) : a);
                            runs.Add((off, stride, way ? 0 : wide)); stride += way ? 4 : wide; off += wide; }
                        int place = 0; foreach (var (a, b, _) in runs) if (a == p.Offset) place = b;
                        bool moved = !(M.m00 == 1 && M.m11 == 1 && M.m22 == 1 && M.m01 == 0 && M.m02 == 0 && M.m10 == 0 && M.m12 == 0 && M.m20 == 0 && M.m21 == 0), flip = M.determinant < 0; var N = M.inverse.transpose;
                        int level = Level(st.S, M, from0 * see / 0.4f); bool kit = slimmer && (st.S.Name == Kit.KitMesh || st.S.Name == "fitting mesh");
                        for (int q = 0; q < st.S.Parts.Length; q++)
                        {
                            var part = st.S.Parts[q]; if (part.topology != MeshTopology.Triangles) continue; Ink_ ink = null; if (slimmer && tier >= InkFrom && normal >= 0 && (inks.TryGetValue(looks[q], out ink) && (ink == null || ink.Road && tier == 0 || ink.At == null && spot < 0))) ink = null;
                            var key = ink != null ? (ink.Look, "ink") : (looks[q], makeup); if (!heaps.TryGetValue(key, out var h)) heaps[key] = h = ink != null ? new Heap { Look = ink.Look, Makeup = "ink", Points = InkPoints, Stride = 16, Place = 0, V = roomV.Take(16 * 256), I = roomI.Take(1024) } : new Heap { Look = looks[q], Makeup = makeup, Points = slim.ToArray(), Stride = stride, Place = place, V = roomV.Take(stride * 256), I = roomI.Take(1024) };
                            round++;
                            int start = part.indexStart, end = start + part.indexCount; if (level > 0) { var light = st.S.Lods.Of[q][level]; start += (int)light.indexStart; end = start + (int)light.indexCount; }
                            int n0 = (end - start) / 3 * 3; if (keep.Length < n0 / 3) keep = new bool[n0]; if (kit) Thin(buf, p, part.baseVertex, start, n0, M, flip, unseen / grown, from0, see, keep);
                            for (int i = start; i + 2 < end; i += 3)
                            {
                                if (kit && !keep[(i - start) / 3]) continue;
                                if (h.N + 3 > 65000) { Out(h, true); round++; }
                                for (int c = 0; c < 3; c++)
                                {
                                    int at = i + (flip && c > 0 ? 3 - c : c), src = (p.Wide ? (int)MemoryMarshal.Read<uint>(buf.AsSpan(p.PointBytes + at * 4)) : MemoryMarshal.Read<ushort>(buf.AsSpan(p.PointBytes + at * 2))) + part.baseVertex;
                                    if (mark[src] != round)
                                    {
                                        mark[src] = round; map[src] = h.N; int to = h.N++ * h.Stride; if (h.V.Length < to + h.Stride) h.V = roomV.Grow(h.V);
                                        var v = h.V.AsSpan(to, h.Stride); var own = buf.AsSpan(src * p.Stride, p.Stride);
                                        int put = place; if (ink != null) { put = 0; Turn(own.Slice(normal), v.Slice(8, 4), N, packed, false, moved); var dot = ink.At ?? default; if (ink.At == null) { var uv = MemoryMarshal.Cast<byte, float>(own.Slice(spot, 8)); dot = new Vector2(uv[0], uv[1]); } var half = MemoryMarshal.Cast<byte, ushort>(v.Slice(12, 4)); half[0] = Mathf.FloatToHalf(dot.x); half[1] = Mathf.FloatToHalf(dot.y); }
                                        else foreach (var (a, b, n) in runs) if (slimmer && a == p.Offset) { } else if (a == spot) { var uv = MemoryMarshal.Cast<byte, float>(own.Slice(a, 8)); var half = MemoryMarshal.Cast<byte, ushort>(v.Slice(b, 4)); half[0] = Mathf.FloatToHalf(uv[0]); half[1] = Mathf.FloatToHalf(uv[1]); } else if (n > 0) own.Slice(a, n).CopyTo(v.Slice(b)); else Turn(own.Slice(a), v.Slice(b, 4), a == normal ? N : M, packed, a == tangent, moved);
                                        var xyz = MemoryMarshal.Cast<byte, float>(own.Slice(p.Offset, 12)); var w = M.MultiplyPoint3x4(new Vector3(xyz[0], xyz[1], xyz[2]));
                                        if (slimmer) { var at16 = MemoryMarshal.Cast<byte, short>(v.Slice(put, 8)); var d = (w - mid) * (32767 / size); at16[0] = Short(d.x); at16[1] = Short(d.y); at16[2] = Short(d.z); at16[3] = 32767; }
                                        else { var out3 = MemoryMarshal.Cast<byte, float>(v.Slice(place, 12)); out3[0] = w.x; out3[1] = w.y; out3[2] = w.z; }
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

        static short Short(float f) => (short)Mathf.Clamp(Mathf.RoundToInt(f), -32767, 32767);

        /// Which triangles of a kit's shape could still be seen from "from" meters: whole pieces thinner than "least" go, then the edges of
        /// flat things (a pane is a hundred times as wide as it's thick) and undersides nobody up there or down here can look at.
        static readonly List<(int a, int b, float size, float area, bool under)> faces = new List<(int, int, float, float, bool)>(); static readonly List<Vector3> near24 = new List<Vector3>();
        static void Thin(byte[] buf, Placed p, int first, int start, int n, Matrix4x4 M, bool flip, float least, float from, float see, bool[] keep)
        {
            int Src(int at) => (p.Wide ? (int)MemoryMarshal.Read<uint>(buf.AsSpan(p.PointBytes + at * 4)) : MemoryMarshal.Read<ushort>(buf.AsSpan(p.PointBytes + at * 2))) + first;
            Vector3 At(int src) { var f = MemoryMarshal.Cast<byte, float>(buf.AsSpan(src * p.Stride + p.Offset, 12)); return new Vector3(f[0], f[1], f[2]); }
            faces.Clear(); near24.Clear(); Vector3 lo = Vector3.one * 1e9f, hi = -lo; float grown = see * MeshThin.Dot * from / least;
            void Close()
            {
                if (faces.Count == 0) return; bool whole = MeshThin.Size(hi - lo) >= least; float all = 0, small = 0; foreach (var f in faces) { all += f.area; if (f.size < least) small += f.area; }
                bool edges = small < all * 0.12f; foreach (var f in faces) { bool yes = whole && !(edges && f.size < least) && !(faces.Count > 3 && f.under); for (int k = f.a; k < f.b; k += 3) keep[k / 3] = yes; }
                faces.Clear(); lo = Vector3.one * 1e9f; hi = -lo; near24.Clear();
            }
            for (int i = 0; i < n;)
            {
                int a0 = i, top = -1; Vector3 flo = Vector3.one * 1e9f, fhi = -flo; bool touches = false, under = true; float area = 0, high = -1e9f; int had = near24.Count;
                while (i < n)
                {
                    int a = Src(start + i), b = Src(start + i + 1), c = Src(start + i + 2); if (top >= 0 && a > top && b > top && c > top) break;
                    int was = top; top = Mathf.Max(top, Mathf.Max(a, Mathf.Max(b, c))); Vector3 A = At(a), B = At(b), C = At(c); area += Vector3.Cross(B - A, C - A).magnitude;
                    flo = Vector3.Min(flo, Vector3.Min(A, Vector3.Min(B, C))); fhi = Vector3.Max(fhi, Vector3.Max(A, Vector3.Max(B, C)));
                    if (!touches) for (int k = had - 1, stop = Mathf.Max(0, had - 24); k >= stop && !touches; k--) { var q = near24[k]; touches = a > was && (q - A).sqrMagnitude < 1e-8f || b > was && (q - B).sqrMagnitude < 1e-8f || c > was && (q - C).sqrMagnitude < 1e-8f; }
                    if (under) { Vector3 wa = M.MultiplyPoint3x4(A), wn = Vector3.Cross(M.MultiplyVector(B - A), M.MultiplyVector(C - A)) * (flip ? -1 : 1); high = Mathf.Max(high, wa.y); under = wn.y < -0.9f * wn.magnitude; }
                    near24.Add(A); near24.Add(B); near24.Add(C); i += 3;
                }
                if (a0 > 0 && !touches) { near24.RemoveRange(0, had); var rest = near24.ToArray(); Close(); near24.AddRange(rest); }
                float size = MeshThin.Size(fhi - flo); if (under) under = Mathf.Max(fhi.x - flo.x, Mathf.Max(fhi.y - flo.y, fhi.z - flo.z)) * grown * Mathf.Max(high, 1) < 0.4f * MeshThin.Dot * from * from;
                faces.Add((a0, i, size, area, under)); lo = Vector3.Min(lo, flo); hi = Vector3.Max(hi, fhi); if (near24.Count > 4000) near24.RemoveRange(0, near24.Count - 72);
            }
            Close();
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
