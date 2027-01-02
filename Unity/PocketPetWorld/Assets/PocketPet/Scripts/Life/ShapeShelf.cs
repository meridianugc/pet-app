using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Keeps the town's shapes in a file on the phone and only holds the ones the camera could draw from where
    /// it is. A shape is put away once it's farther off than the camera ever draws something of its size
    /// (Reach's distances, or the end of the view for big things), and fetched again well before it comes back in
    /// range, so nothing you can see ever changes: every shape comes back exactly as it was, bit for bit.
    ///
    /// MeshPack.Finish hands each shape over while the world is built (Take). Once the town stands, Open finds out
    /// who draws which one. The file stays from launch to launch; only shapes it doesn't have yet get written.
    public static partial class ShapeShelf
    {
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        const int Smallest = 6000;                  // bytes: anything less isn't worth the trip
        const long FullFile = 1400L << 20;          // old shapes pile up in the file as the game changes: start over past this
        const int Slices = 16;                      // everything gets looked at once in this many frames
        const float Early = 60, Late = 130;         // meters past what's visible: fetched within, put away beyond

        /// On while the world is being built.
        public static bool Taking;
        /// The tour that reads shapes back needs them all.
        public static bool Off;

        class Shape
        {
            public Mesh Mesh; public string Name; public VertexAttributeDescriptor[] Points; public SubMeshDescriptor[] Parts;
            public int Count, Indexes, PointBytes, IndexBytes; public bool Wide; public Bounds Box; public MeshThin.Lods Lods;
            public Hash128 Key; public long At = -1; public volatile bool Written; public Shape Twin;
            public int First, Users; public bool Fixed, Coming, Placed, Small;
            public int Bytes => PointBytes + IndexBytes;
            public bool Saved => Written || Twin != null && Twin.Written;
        }

        struct User { public MeshFilter F; public MeshRenderer R; public Transform T; public Vector3 At, Mid, Half; public int Layer; public float Shadow, Within; public bool Far; }

        static readonly Dictionary<Mesh, Shape> taken = new Dictionary<Mesh, Shape>();
        static readonly List<Shape> shapes = new List<Shape>();
        static User[] users = new User[0];
        /// Shapes that come and go with the town. Something built later (a room, a garage abroad) can't share one:
        /// nobody would fetch it there, and it would stand empty.
        static readonly HashSet<Mesh> shelved = new HashSet<Mesh>();
        public static bool Shelved(Mesh m) => shelved.Contains(m);

        // ---------- The file ----------

        static readonly Dictionary<Hash128, long> places = new Dictionary<Hash128, long>();
        /// Shapes first seen this launch: one that looks the same waits for the first to be written.
        static readonly Dictionary<Hash128, Shape> fresh = new Dictionary<Hash128, Shape>();
        static readonly BlockingCollection<(Shape s, NativeArray<byte> data)> toWrite = new BlockingCollection<(Shape, NativeArray<byte>)>();
        static readonly BlockingCollection<(Shape s, NativeArray<byte> data)> toRead = new BlockingCollection<(Shape, NativeArray<byte>)>();
        static readonly ConcurrentQueue<(Shape s, NativeArray<byte> data, bool ok)> ready = new ConcurrentQueue<(Shape, NativeArray<byte>, bool)>();
        static string path; static long end, waiting; static volatile bool broken; static bool started;
        static int written;

        static string List => path + ".list";

        static void Start()
        {
            started = true;
            path = Path.Combine(Application.temporaryCachePath, "shapes.bin");
            try
            {
                if (File.Exists(List) && File.Exists(path))
                    using (var r = new BinaryReader(File.OpenRead(List)))
                    {
                        long size = r.ReadInt64(); int n = r.ReadInt32();
                        if (size <= FullFile && size <= new FileInfo(path).Length)
                        {
                            for (int i = 0; i < n; i++) { var key = Hash128.Parse(r.ReadString()); places[key] = r.ReadInt64(); }
                            end = size;
                        }
                    }
            }
            catch (Exception) { places.Clear(); end = 0; }
            // Starting over: the old list mustn't outlive what it lists.
            if (end == 0) try { File.Delete(List); } catch (Exception) { }
            new Thread(Writer) { IsBackground = true, Name = "Shapes out" }.Start();
            for (int i = 0; i < 2; i++) new Thread(Reader) { IsBackground = true, Name = "Shapes in" }.Start();
        }

        static void Writer()
        {
            FileStream f = null;
            foreach (var (s, data) in toWrite.GetConsumingEnumerable())
            {
                if (s == null) { try { f?.Flush(true); } catch (Exception) { broken = true; } SaveList(); continue; }
                try
                {
                    if (!broken)
                    {
                        f ??= new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite, 1 << 16);
                        f.Position = s.At; f.Write(data.AsReadOnlySpan()); f.Flush();
                        s.Written = true; written++;
                    }
                }
                catch (Exception) { broken = true; }        // no room on the phone: the rest simply stays in memory
                data.Dispose();
                Interlocked.Add(ref waiting, -s.Bytes);
            }
        }

        static KeyValuePair<Hash128, long>[] listed; static long listedEnd;

        static void SaveList()
        {
            if (broken || listed == null) return;
            try
            {
                using (var w = new BinaryWriter(File.Create(List + ".new")))
                {
                    w.Write(listedEnd); w.Write(listed.Length);
                    foreach (var kv in listed) { w.Write(kv.Key.ToString()); w.Write(kv.Value); }
                }
                if (File.Exists(List)) File.Delete(List);
                File.Move(List + ".new", List);
            }
            catch (Exception) { }
            listed = null;
        }

        static void Reader()
        {
            FileStream f = null;
            foreach (var (s, data) in toRead.GetConsumingEnumerable())
            {
                bool ok = false;
                try
                {
                    f ??= new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
                    f.Position = s.At; var span = data.AsSpan(); int got = 0;
                    while (got < span.Length) { int n = f.Read(span.Slice(got)); if (n <= 0) break; got += n; }
                    ok = got == span.Length;
                }
                catch (Exception) { f?.Dispose(); f = null; }
                ready.Enqueue((s, data, ok));
            }
        }

        // ---------- While the world is built ----------

        /// A finished shape, just before its readable copy goes.
        public static void Take(Mesh m)
        {
            if (!Taking || Off || broken || m == null || !m.isReadable || m.vertexBufferCount != 1 || m.blendShapeCount > 0 || m.HasVertexAttribute(VertexAttribute.BlendIndices) || taken.ContainsKey(m)) return;
            if (!started) Start();
            // Most are small ones that stay in memory: known from their size alone, before anything is made for them.
            if (m.lodCount <= 1 && m.bounds.size.magnitude < Reach.Big)
            {
                long corners = 0; for (int i = 0; i < m.subMeshCount; i++) corners += m.GetIndexCount(i);
                if ((long)m.vertexCount * m.GetVertexBufferStride(0) + corners * (m.indexFormat == IndexFormat.UInt32 ? 4 : 2) < Smallest) return;
            }
            var s = new Shape { Mesh = m, Name = m.name, Points = m.GetVertexAttributes(), Count = m.vertexCount, Wide = m.indexFormat == IndexFormat.UInt32, Box = m.bounds, Lods = MeshThin.Of(m), Parts = new SubMeshDescriptor[m.subMeshCount] };
            for (int i = 0; i < s.Parts.Length; i++) s.Parts[i] = m.GetSubMesh(i);
            NativeArray<byte> all;
            using (var data = Mesh.AcquireReadOnlyMeshData(m))
            {
                var points = data[0].GetVertexData<byte>(0); var indexes = data[0].GetIndexData<byte>();
                s.PointBytes = points.Length; s.IndexBytes = indexes.Length; s.Indexes = indexes.Length / (s.Wide ? 4 : 2);
                // Small ones stay in memory; big flat ones among them still go in the file, for the view from the air (ShapeShelfFar).
                if (s.Bytes < Smallest) { if (s.Box.size.magnitude < Reach.Big) return; s.Small = true; }
                if (!s.Small) PerfLog.ComesAndGoes(s.PointBytes, s.IndexBytes);
                all = new NativeArray<byte>(s.Bytes, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                NativeArray<byte>.Copy(points, 0, all, 0, points.Length); NativeArray<byte>.Copy(indexes, 0, all, points.Length, indexes.Length);
            }
            s.Key = Hash128.Compute(all);
            taken[m] = s;
            if (!Keep(s, all)) all.Dispose();
        }

        /// Whether a shape of so many bytes is kept here at all: small ones that aren't big things stay in memory.
        public static bool Wants(int bytes, Bounds box) => bytes >= Smallest || box.size.magnitude >= Reach.Big;

        /// The same for one worked out on another core: its bytes are there already. True when they're the shelf's from now on.
        public static bool Take(Mesh m, KitLater.Piece p)
        {
            if (!Taking || Off || broken || !p.Keyed || taken.ContainsKey(m)) return false; if (!started) Start();
            // Its name as it was made: whoever copies it has given it another since, and that is how Open knows.
            var s = new Shape { Mesh = m, Name = Kit.KitMesh, Points = m.GetVertexAttributes(), Count = p.Points, Box = m.bounds, Lods = MeshThin.Of(m), Parts = new[] { m.GetSubMesh(0) }, IndexBytes = p.Corners * 2, Indexes = p.Corners, Key = p.Key };
            s.PointBytes = p.All.Length - s.IndexBytes; if (s.Bytes < Smallest) s.Small = true; else PerfLog.ComesAndGoes(s.PointBytes, s.IndexBytes);
            taken[m] = s; return Keep(s, p.All);
        }

        static bool Keep(Shape s, NativeArray<byte> all)
        {
            if (places.TryGetValue(s.Key, out s.At)) { if (!fresh.TryGetValue(s.Key, out s.Twin)) s.Written = true; return false; }
            s.At = end; end += s.Bytes; places[s.Key] = s.At; fresh[s.Key] = s;
            // Never more than a little waiting its turn.
            long slow = Launch.Now; while (Interlocked.Read(ref waiting) > 48 << 20 && !broken) Thread.Sleep(1); Launch.Job("waiting for the file", slow);
            Interlocked.Add(ref waiting, s.Bytes); toWrite.Add((s, all)); return true;
        }

        /// The town stands and is sorted by size: find everything that draws each shape.
        public static void Open(Transform root, Dictionary<Transform, float> within)
        {
            KitLater.All(); Taking = false;
            if (Off || !started) return;
            listedEnd = end; listed = new KeyValuePair<Hash128, long>[places.Count]; int at = 0;
            foreach (var kv in places) listed[at++] = kv;
            toWrite.Add((null, default));

            comes = within; var of = new Dictionary<Shape, List<User>>(); var why = new Dictionary<string, long>();
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = f.sharedMesh;
                if (m == null || !taken.TryGetValue(m, out var s)) { Loose(f, m); continue; }
                if (s.Small) { var sr = f.GetComponent<MeshRenderer>(); if (sr != null && Hidden(f.transform, root, within) == null) stands.Add(new Stand { S = s, R = sr }); continue; }
                if (!of.TryGetValue(s, out var l)) of[s] = l = new List<User>();
                var r = f.GetComponent<MeshRenderer>(); string no = r == null ? "not drawn" : m.name != s.Name ? "used for copies" : Hidden(f.transform, root, within);
                if (r != null && (no == null || !no.StartsWith("off"))) stands.Add(new Stand { S = s, R = r });
                if (no != null) { if (!s.Fixed) { s.Fixed = true; why.TryGetValue(no, out long w); why[no] = w + s.Bytes; } continue; }
                var b = Reach.Bounds(r);
                l.Add(new User { F = f, R = r, T = f.transform, At = f.transform.position, Mid = b.center, Half = b.extents, Layer = f.gameObject.layer, Shadow = r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ? ShadowSeen(f.gameObject.layer, b.size.y) : 0, Within = Limit(f.transform, root, within) });
            }
            var flat = new List<User>(); long all = 0;
            foreach (var kv in of)
            {
                var s = kv.Key; if (s.Fixed || kv.Value.Count == 0 || kv.Value.Count > 24) continue;
                s.First = flat.Count; s.Users = kv.Value.Count; flat.AddRange(kv.Value); shapes.Add(s); shelved.Add(s.Mesh); all += s.Bytes;
            }
            users = flat.ToArray(); Held = Total = all; taken.Clear(); taken.TrimExcess(); fresh.Clear(); fresh.TrimExcess();
            var text = new System.Text.StringBuilder(); var most = new List<KeyValuePair<string, long>>(why); most.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < most.Count && i < 12; i++) text.Append(", ").Append(most[i].Key).Append(' ').Append(most[i].Value >> 20).Append(" MB");
            Debug.Log("[PocketPet] Town shapes: " + shapes.Count + " shapes, " + (all >> 20) + " MB, can come and go; " + Kit.FineTriangles / 1000 + "k of " + Kit.AllTriangles / 1000 + "k kit triangles are fine; file " + (end >> 20) + " MB, " + written + " written so far. Staying put" + text);
        }

        static float Limit(Transform t, Transform root, Dictionary<Transform, float> within)
        {
            for (; t != null && t != root; t = t.parent) if (within.TryGetValue(t, out float d)) return d;
            return 0;
        }

        /// Something that only casts a shadow matters no farther off than shadows are drawn (Lighting.SetReach, 190 m at
        /// most), plus how far its own can fall with the sun low.
        static float ShadowSeen(int layer, float tall) => (Reach.Shadows[layer] > 0 ? Reach.Shadows[layer] : 190) + tall * 6;

        static readonly string[] Swapped = { "near", "far", "block", "shops", "close up", "room", "circuit" };

        /// Switched-off things can be patterns that get copied later, which must keep their shape. Only the parts
        /// of the town known to switch on and off by distance count as places.
        static string Hidden(Transform t, Transform root, Dictionary<Transform, float> within)
        {
            for (; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf)
                {
                    if (within.ContainsKey(t)) return null;
                    foreach (var w in Swapped) if (t.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return null;
                    return "off: " + t.name;
                }
            return null;
        }

        // ---------- While you play ----------

        public static long Total { get; private set; }
        public static long Held { get; private set; }
        /// Shapes that should already have been there when they were fetched.
        public static int TooLate { get; private set; }
        /// Tests: fetch everything, to lay a picture beside one with only what's in range.
        public static bool Everything;
        /// Tests: how much of what stands in one part of the map (x and z) is held, and the biggest pieces that are.
        public static (long held, long all, string big) Weigh(Rect part)
        {
            long held = 0, all = 0; var most = new List<(int bytes, string who)>();
            foreach (var s in shapes)
            {
                bool here = false; for (int i = 0; i < s.Users && !here; i++) { var m = users[s.First + i].Mid; here = part.Contains(new Vector2(m.x, m.z)); }
                if (!here) continue; all += s.Bytes; if (s.Mesh == null) continue; held += s.Bytes; var u = users[s.First]; most.Add((s.Bytes, (u.T != null ? u.T.name : "gone") + " " + (s.Bytes >> 10) + " KB at " + u.Mid.ToString("0") + " size " + (u.Half * 2).ToString("0") + " layer " + u.Layer));
            }
            most.Sort((a, b) => b.bytes.CompareTo(a.bytes)); if (most.Count > 8) most.RemoveRange(8, most.Count - 8);
            return (held, all, string.Join("; ", most.ConvertAll(m => m.who)));
        }
        /// For the log.
        public static string Word => Total == 0 ? "" : ", town shapes " + (Held >> 20) + " of " + (Total >> 20) + " MB";

        static readonly Camera[] cams = new Camera[16];
        struct Eye { public Vector3 At, Ahead; public float Zoom, Far, Wide, Cone; public bool Sizes; }
        static readonly Eye[] eyes = new Eye[16]; static int eyeCount;
        /// Where the camera cut from and to: the shapes there stay for a while, because a cut (the drag strip's finish,
        /// a cutscene) mostly goes back, and getting them again held the game for a tenth of a second.
        static readonly List<(Vector3 at, float until)> spots = new List<(Vector3, float)>();
        const float Remember = 90;

        static void Spot(Vector3 at)
        {
            spots.RemoveAll(s => (s.at - at).sqrMagnitude < 60 * 60);
            spots.Add((at, Time.unscaledTime + Remember));
            while (spots.Count > (PerfLog.OlderPhone ? 1 : 2)) spots.RemoveAt(0);
        }

        static int slice; static Vector3 last; static bool any; static float speed;
        static readonly List<(float d, Shape s)> wanted = new List<(float, Shape)>();
        static readonly Comparison<(float d, Shape s)> Nearest = (a, b) => a.d.CompareTo(b.d);

        /// Every frame, after the camera has moved. still: you're in a room far from the map, so the street stays as you left it.
        public static void Tick(Camera cam, bool still)
        {
            if (shapes.Count == 0 || cam == null || Hold) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var at = cam.transform.position;
            float moved = any ? (at - last).magnitude : 1e6f, dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            if (still)
            {
                if (Away) Empty(); else Refill();
                Bring(clock, back.Count > 0 ? 4 : 2); return;
            }
            back.Clear();       // out on the map again: the look around below asks for what's needed
            if (farOn || squares.Count > 0) FarTick(at, cam.fieldOfView, clock);
            bool jump = moved > 40;
            // In a plane you see kilometres, and holding all of that for a cut is a good part of the town.
            if (farOn) spots.Clear(); else if (jump) { if (any) Spot(last); Spot(at); }
            last = at; any = true;
            if (jump) speed = 0; else speed = Mathf.Max(Mathf.Min(moved / dt, 300), speed - 40 * dt);
            Look(cam);
            wanted.Clear();
            int from = jump ? 0 : shapes.Count * slice / Slices, to = jump ? shapes.Count : shapes.Count * (slice + 1) / Slices;
            slice = (slice + 1) % Slices;
            float soon = Early + speed * 1.2f; int gone = 0, lateWas = TooLate;
            for (int i = from; i < to; i++)
            {
                var s = shapes[i]; if (s.Fixed) continue;
                float past = Everything ? 0 : Past(s);
                if (s.Mesh != null) { if (past > soon + Late - Early && s.Saved && !s.Coming && gone < (jump ? 0 : 60)) { PutAway(s); gone++; } }
                else if (!s.Coming && past < soon) wanted.Add((past, s));
            }
            // The nearest first, and only so much on its way at a time: asking for half the town at once held it all in
            // memory twice, and that much room stayed taken for good. What's left over is asked for again next time round.
            wanted.Sort(Nearest); int next = 0, left = 0;
            void Ask() { for (; next < wanted.Count && coming < MostComing; next++) { var (past, s) = wanted[next]; if (past <= 0 && !jump) TooLate++; Fetch(s); left++; } }
            Ask();
            // The view reached farther all at once (a new end of the view, a longer lens): say so in the log.
            if (TooLate - lateWas > 20) Debug.Log("[PocketPet] " + (TooLate - lateWas) + " town shapes late at " + at + ", moved " + moved.ToString("0.0") + " m, view ends at " + cam.farClipPlane + ", lens " + cam.fieldOfView.ToString("0") + ", zoom " + Reach.Zoom.ToString("0.00") + ", nearest " + Closest().ToString("0") + " m inside");
            if (!jump) { Bring(clock, Hurry ? 24 : wanted.Count > 60 ? 4 : 2); return; }
            // Somewhere else all of a sudden: get most of what's around before the first picture of it.
            int got = 0;
            while (left > 0 && clock.ElapsedMilliseconds < 90) { int n = Bring(clock, 90); left -= n; got += n; if (n == 0) Thread.Sleep(1); else Ask(); }
            if (wanted.Count > 0) PerfLog.Did("fetched " + got + " of " + wanted.Count + " town shapes");
        }

        /// On while the player is deep underground, with seconds of riding between them and the first view of the town:
        /// all of it is put away, and what was there comes back on the way up.
        public static bool Away;
        static readonly List<Shape> back = new List<Shape>();

        /// Nobody sees the picture right now: a frame may take longer, the town is back sooner.
        public static bool Hurry;

        /// Nothing left on its way from the file. Wait for it behind a curtain when somebody comes back to the town.
        public static bool Settled => coming == 0 && back.Count == 0;

        static void Empty()
        {
            int from = shapes.Count * slice / Slices, to = shapes.Count * (slice + 1) / Slices, gone = 0;
            for (int i = from; i < to && gone < 40; i++)
            {
                var s = shapes[i]; if (s.Fixed || s.Coming || s.Mesh == null || !s.Saved) continue;
                PutAway(s); gone++;
                if (s.Mesh == null) back.Add(s);
            }
            if (gone < 40) slice = (slice + 1) % Slices;
        }

        /// The game opens in another land: the whole town goes at once instead of over the first seconds, before that land is built.
        /// (On the phone both together held 3.06 GB for a moment.) What's still on its way to the file goes later, as always.
        public static bool Hold;      // the camera still stands at home for a picture nobody sees: don't get it all again
        public static int EmptyNow()
        {
            int gone = 0;
            foreach (var s in shapes) { if (s.Fixed || s.Coming || s.Mesh == null || !s.Saved) continue; PutAway(s); if (s.Mesh == null) gone++; }
            return gone;
        }

        static void Refill()
        {
            while (back.Count > 0 && coming < MostComing)
            {
                var s = back[back.Count - 1]; back.RemoveAt(back.Count - 1);
                if (s.Mesh == null && !s.Coming) Fetch(s);
            }
        }

        static float Closest() { float d = 0; foreach (var w in wanted) d = Mathf.Max(d, -w.d); return d; }

        static void Look(Camera main)
        {
            eyeCount = 0;
            int n = Camera.GetAllCameras(cams.Length >= Camera.allCamerasCount ? cams : new Camera[Camera.allCamerasCount]);
            bool had = false;
            for (int i = 0; i < n && i < cams.Length; i++) { if (cams[i] == null) continue; if (cams[i] == main) had = true; AddEye(cams[i], cams[i] == main); cams[i] = null; }
            if (!had) AddEye(main, true);
            spots.RemoveAll(s => Time.unscaledTime > s.until);
            foreach (var (at, _) in spots)
            {
                if (eyeCount == 0 || eyeCount >= eyes.Length || (at - main.transform.position).sqrMagnitude > 1500 * 1500) continue;
                float wide = 1 / Mathf.Max(Mathf.Cos(Mathf.Atan(Mathf.Tan(29 * Mathf.Deg2Rad) * Mathf.Sqrt(1 + main.aspect * main.aspect))), 0.2f);
                eyes[eyeCount++] = new Eye { At = at, Ahead = Vector3.forward, Far = main.farClipPlane * wide, Wide = wide, Sizes = true, Zoom = 1, Cone = -1 };
            }
        }

        static void AddEye(Camera c, bool main)
        {
            if (eyeCount >= eyes.Length || !main && c.orthographic) return;
            var t = c.transform; float half = c.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float edge = Mathf.Atan(Mathf.Tan(half) * Mathf.Sqrt(1 + c.aspect * c.aspect)), corner = edge + 0.25f;
            // The camera measures how far straight ahead something is, so in the corners of the picture it shows things from farther off.
            // Always as if with the driving lens (58), so getting in the car doesn't suddenly show farther than what's loaded.
            float lens = Mathf.Atan(Mathf.Tan(Mathf.Max(c.fieldOfView, 58) * 0.5f * Mathf.Deg2Rad) * Mathf.Sqrt(1 + c.aspect * c.aspect));
            float wide = 1 / Mathf.Max(Mathf.Cos(main ? lens : edge), 0.2f);
            eyes[eyeCount++] = new Eye { At = t.position, Ahead = t.forward, Far = c.farClipPlane * wide, Wide = wide, Sizes = main, Zoom = main ? Reach.Zoom : 1, Cone = corner < 1.4f ? Mathf.Cos(corner) : -1 };
        }

        /// How many meters past the farthest it's ever drawn from the nearest camera is. Below zero: it can be in the picture.
        static float Past(Shape s)
        {
            float best = 1e9f; bool alive = false;
            for (int u = s.First; u < s.First + s.Users; u++)
            {
                ref var w = ref users[u];
                if (w.F == null) continue;
                alive = true;
                if ((w.T.position - w.At).sqrMagnitude > 0.3f) { s.Fixed = true; if (s.Mesh == null && !s.Coming) Fetch(s); return 0; }   // it moves: always there from now on
                for (int e = 0; e < eyeCount; e++)
                {
                    ref var eye = ref eyes[e];
                    var to = w.Mid - eye.At;
                    float x = Mathf.Max(Mathf.Abs(to.x) - w.Half.x, 0), y = Mathf.Max(Mathf.Abs(to.y) - w.Half.y, 0), z = Mathf.Max(Mathf.Abs(to.z) - w.Half.z, 0);
                    float d = Mathf.Sqrt(x * x + y * y + z * z), seen = eye.Far, plain = eye.Far;
                    if (eye.Sizes) { float size = Reach.Seen(w.Layer) * eye.Wide; seen = Mathf.Min(seen, size); plain = Mathf.Min(plain, size / eye.Zoom); }
                    if (w.Shadow > 0) seen = plain = w.Shadow; else if (w.Far) seen = plain = Mathf.Min(seen, FarFrom);
                    float past = d - seen;
                    if (w.Within > 0) past = Mathf.Max(past, Mathf.Sqrt(x * x + z * z) - w.Within);
                    // Through a scope small things show from far off, but only the ones it's pointed at.
                    if (eye.Zoom > 1.3f && past < best && d > plain)
                    {
                        float wide = w.Half.magnitude, along = Vector3.Dot(to, eye.Ahead), len = to.magnitude;
                        if (len > wide && along < len * eye.Cone - wide) past = Mathf.Max(past, d - plain);
                    }
                    if (past < best) best = past;
                }
            }
            if (!alive) { s.Fixed = true; return 0; }       // torn down since
            return best;
        }

        const long MostComing = 40 << 20; static long coming;
        static void Fetch(Shape s) { s.Coming = true; coming += s.Bytes; toRead.Add((s, new NativeArray<byte>(s.Bytes, Allocator.Persistent, NativeArrayOptions.UninitializedMemory))); }

        static void PutAway(Shape s)
        {
            for (int u = s.First; u < s.First + s.Users; u++)
            {
                ref var w = ref users[u]; if (w.F == null) continue;
                // Given a different shape since: leave this one alone.
                if (w.F.sharedMesh != s.Mesh) { s.Fixed = true; return; }
            }
            for (int u = s.First; u < s.First + s.Users; u++)
            {
                ref var w = ref users[u]; if (w.F == null) continue;
                if (!s.Placed && w.R != null) w.R.localBounds = s.Box;      // still knows how big it is without its shape
                w.F.sharedMesh = null;
            }
            s.Placed = true;
            UnityEngine.Object.Destroy(s.Mesh); s.Mesh = null; Held -= s.Bytes;
        }

        /// Turns what came off the file back into shapes, for so many milliseconds.
        static int Bring(System.Diagnostics.Stopwatch clock, double until)
        {
            int n = 0;
            while (clock.Elapsed.TotalMilliseconds < until && ready.TryDequeue(out var got))
            {
                var (s, data, ok) = got; n++;
                s.Coming = false; coming -= s.Bytes;
                if (ok)
                {
                    var m = new Mesh { name = s.Name };
                    m.SetVertexBufferParams(s.Count, s.Points);
                    m.SetVertexBufferData(data, 0, 0, s.PointBytes, 0, Quiet);
                    m.SetIndexBufferParams(s.Indexes, s.Wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
                    var indexes = data.GetSubArray(s.PointBytes, s.IndexBytes);
                    if (s.Wide) m.SetIndexBufferData(indexes.Reinterpret<uint>(1), 0, 0, s.Indexes, Quiet); else m.SetIndexBufferData(indexes.Reinterpret<ushort>(1), 0, 0, s.Indexes, Quiet);
                    m.subMeshCount = s.Parts.Length;
                    for (int i = 0; i < s.Parts.Length; i++) m.SetSubMesh(i, s.Parts[i], Quiet);
                    m.bounds = s.Box; MeshThin.Put(m, s.Lods);
                    PerfLog.ComesAndGoes(s.PointBytes, s.IndexBytes); m.bounds = s.Box; m.UploadMeshData(true);
                    s.Mesh = m; Held += s.Bytes;
                    for (int u = s.First; u < s.First + s.Users; u++) if (users[u].F != null) users[u].F.sharedMesh = m;
                }
                data.Dispose();
            }
            return n;
        }
    }
}
