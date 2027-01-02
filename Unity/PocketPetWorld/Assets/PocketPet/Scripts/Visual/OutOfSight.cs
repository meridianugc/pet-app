using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PocketPet
{
    /// Leaves out what stands wholly behind something else. On the streets round home the chip worked through up to three
    /// million triangles a picture, more than half of them for things hundreds of meters off behind the houses in front
    /// (TestFlight 494: 24 to 30 pictures a second there, hot after two minutes). After each picture a very small copy of its
    /// depth is read back: for every 16 x 16 dots, the farthest thing in them. Another core looks up each part of the town in
    /// it, and only what lies behind all of its squares is left out of the next pictures. It goes by what was really drawn,
    /// so hills, bridges and houses all count, and a gap of one dot is a gap.
    /// The answer is a few pictures old, so each square only hides things as long as what's in it can't have moved aside.
    /// Left out means a rendering layer of none: the shadows are still cast, and nobody else's switches are touched.
    public static class OutOfSight
    {
        /// Its tour shows the same pictures with and without (Jan 1): 6,532 to 3,953 draws on Main Street.
        public const bool Shipped = true;
        public static bool On = Shipped;
        /// How many parts are left out now, of how many it knows; and how often everything was brought back at once.
        public static int Hidden => hiddenCount;
        public static int Known => parts.Count;
        public static int Cleared { get; private set; }
        public static string Word => !On ? ", out of sight off" : ", out of sight " + hiddenCount + " of " + parts.Count + (moreMid != null ? ", far squares " + moreCount + " of " + moreMid.Length : "") + (votes == 0 ? " (no way up yet)" : flipped ? " (flipped)" : "") + (Cleared > 0 ? ", back " + Cleared + " times" : "");

        const int Tile = 16;
        const float Most = 9;               // meters your eye can be from where the look was made
        const float Near = 30;              // closer than this nothing is left out
        const float Loose = 0.5f;           // meters, for what the forecast of your eye gets wrong and for things that move a little

        class Part { public MeshRenderer R; public Transform T; public Vector3 Mid, Half, At; public Quaternion Turn; public uint Mask; public bool Hid, Moves; }
        static readonly List<Part> parts = new List<Part>();
        static Vector3[] mid = new Vector3[0], half = new Vector3[0];        // the same again for the other core
        static bool[] hid = new bool[0];
        static MeshFilter[] found; static int foundAt;
        static int hiddenCount, turnAt, checkAt, layers;

        // ---------- The small copy of the depth ----------

        static RTHandle small; static Material mat; static int pass = -1; static bool broken, flipped; static int votes;
        class Look { public Matrix4x4 VP; public Vector3 Eye, Ahead, Right, Up; public float Zoom; public int W, H, FullW, FullH; public float[] Far; public float When; }
        static readonly Look[] looks = { new Look(), new Look(), new Look() }; static int ticket;     // taken in turns: nothing new to clean up each picture
        static bool waiting; static float askedAt; static int askedFrame;
        static volatile Look ready;
        static bool answered; static Vector3 usedEye; static float usedZoom;
        static Camera cam;

        /// The town stands: everything drawn in it that could be left out. Gone through bit by bit while you play.
        public static void Open(Transform root, Camera camera)
        {
            Clear(); parts.Clear(); mid = new Vector3[0]; half = new Vector3[0]; hid = new bool[0]; turnAt = checkAt = layers = Cleared = 0;
            cam = camera; found = root.GetComponentsInChildren<MeshFilter>(true); foundAt = 0;
            RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.beginCameraRendering += Begin;
        }

        static void Gather()
        {
            if (found == null) return;
            for (int n = 0; n < 400 && foundAt < found.Length; n++, foundAt++)
            {
                var f = found[foundAt]; if (f == null || !f.TryGetComponent<MeshRenderer>(out var r) || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.renderingLayerMask == 0) continue;
                var b = Reach.Bounds(r); if (b.extents.sqrMagnitude < 0.01f || b.extents.x > 250 || b.extents.z > 250) continue;
                layers |= 1 << r.gameObject.layer; var t = f.transform; parts.Add(new Part { R = r, T = t, Mid = b.center, Half = b.extents, At = t.position, Turn = t.rotation, Mask = r.renderingLayerMask });
            }
            if (foundAt < found.Length) return;
            found = null; mid = new Vector3[parts.Count]; half = new Vector3[parts.Count]; hid = new bool[parts.Count]; layer = new byte[parts.Count];
            for (int i = 0; i < parts.Count; i++) { mid[i] = parts[i].Mid; half[i] = parts[i].Half; layer[i] = (byte)(parts[i].R != null ? parts[i].R.gameObject.layer : 0); }
        }

        // The joined squares of the far view: as few as a few hundred boxes, looked at every time.
        static Vector3[] moreMid, moreHalf; static bool[] moreHid, moreNow; static Action<int, bool> moreSet; static int moreCount;
        /// Boxes that somebody else draws: set is told when one of them is behind something, and when it isn't any more. Nothing: they're gone.
        public static void More(Vector3[] middles, Vector3[] halves, Action<int, bool> set) { Clear(); moreMid = middles; moreHalf = halves; moreSet = set; moreHid = middles != null ? new bool[middles.Length] : null; moreCount = 0; }
        static void ShowMore() { if (moreCount == 0 || moreHid == null) return; for (int i = 0; i < moreHid.Length; i++) if (moreHid[i]) { moreHid[i] = false; moreSet(i, false); } moreCount = 0; }

        /// Everything is drawn again, now.
        public static void Clear()
        {
            stamp++; ShowMore();
            if (hiddenCount == 0) return;
            foreach (var p in parts) if (p.Hid) { p.Hid = false; if (p.R != null) p.R.renderingLayerMask = p.Mask; }
            Array.Clear(hid, 0, hid.Length); hiddenCount = 0; Cleared++;
        }

        // Why things stay drawn, for the test: too far anyway, near, not wholly in view, large, seen; behind something; then how often a look was asked for, came, was gone through, counted.
        static readonly int[] why = new int[12]; static Look lastLook;
        public static string Why()
        {
            int moves = 0; foreach (var p in parts) if (p.Moves) moves++;
            var s = $"too far {why[0]}, near {why[1]}, not wholly in view {why[2]}, large {why[3]}, seen {why[4]}, behind {why[5]}; looks asked {why[6]}, came {why[7]}, gone through {why[8]}, counted {why[9]}, errors {why[10]}, too fast {why[11]}; {moves} move, way up {votes}, ready {ready != null}, working {work != null}, waiting {waiting}, pause {pauseUntil - Time.frameCount}, {cam.fieldOfView:0} wide";
            Array.Clear(why, 0, why.Length); return s;
        }
        /// The small depth as rows of meters, the top row first, and how far each square hides.
        public static string Map()
        {
            var l = lastLook; if (l == null || l.Far == null) return "no look yet"; var b = new System.Text.StringBuilder($"{l.W} x {l.H} of {l.FullW} x {l.FullH}\n");
            for (int y = l.H - 1; y >= 0; y -= 2) { for (int x = 0; x < l.W; x += 4) { int i = (flipped ? l.H - 1 - y : y) * l.W + x; b.Append($"{Mathf.Min(l.Far[i], 9999):0}/{(safe.Length > y * l.W + x ? Mathf.Min(safe[y * l.W + x], 9999) : -1):0} "); } b.Append('\n'); }
            return b.ToString();
        }

        static int stamp;       // answers from before a Clear don't count

        /// Every camera, just before it looks for what to draw.
        static void Begin(ScriptableRenderContext context, Camera which)
        {
            if (hiddenCount + moreCount == 0 || cam == null) return;
            var at = which.transform.position;
            if (which == cam)
            {
                // A cut, or a picture taken from somewhere else: the answer is about another view.
                if (!answered || (at - usedEye).magnitude > Most + 0.5f || Zoom(cam) / usedZoom > 1.25f) Clear();
                return;
            }
            if (which.orthographic || which.cameraType != CameraType.Game || (which.cullingMask & layers) == 0 || (at - cam.transform.position).sqrMagnitude > 2500 * 2500) return;
            // What's left out is always in front of you: a mirror looking back never sees it.
            if (Vector3.Dot(which.transform.forward, cam.transform.forward) < -0.5f) return;
            Clear(); pauseUntil = Time.frameCount + 2;
        }

        static int pauseUntil;
        static float Zoom(Camera c) => 1 / Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);

        // ---------- Once a frame ----------

        static Vector3 eyeWas; static int reachAt = -999;
        static Task work; static readonly List<int> hide = new List<int>(), show = new List<int>(); static int workStamp; static Look workLook;

        /// After the camera has moved. away: the town isn't what you're looking at.
        public static void Tick(bool away)
        {
            if (cam == null) return;
            Gather();
            var eye = cam.transform.position; float dt = Mathf.Max(Time.deltaTime, 0.001f), went = (eye - eyeWas).magnitude;
            var pace = went > 5 ? Vector3.zero : (eye - eyeWas) / dt; eyeWas = eye;
            if (!On || away || found != null || broken || cam.fieldOfView < 25) { Clear(); Settle(); ready = null; return; }
            Settle();
            Recheck();
            if (Hold || Time.frameCount < pauseUntil) return;
            var look = ready; if (look == null || work != null) return;
            ready = null;
            // Where your eye is now, seen from where the look was made, and where it will be when the next answer takes its place.
            Vector3 now = eye - look.Eye, then = now + pace * Mathf.Min(dt * 5, 0.25f);
            if (now.magnitude > Most || then.magnitude > Most) { why[11]++; Clear(); return; }
            if (Time.frameCount - reachAt > 120) { reachAt = Time.frameCount; var d = cam.layerCullDistances; for (int i = 0; i < 32; i++) reach[i] = (d[i] > 0 ? d[i] : cam.farClipPlane) * 1.1f; }
            why[8]++; lastLook = look; workStamp = stamp; workLook = look; int from = turnAt, count = mid.Length == 0 ? 0 : Mathf.Max(mid.Length / 6, 1); turnAt = mid.Length == 0 ? 0 : (turnAt + count) % mid.Length;
            bool flip = flipped; Vector3[] ms = moreMid, hs = moreHalf; var res = ms != null ? moreNow = new bool[ms.Length] : null; work = Task.Run(() => Judge(look, now, then, from, count, flip, ms, hs, res));
        }

        static void Settle()
        {
            if (work == null || !work.IsCompleted) return;
            var done = work; work = null;
            if (done.Status != TaskStatus.RanToCompletion) { broken = true; Clear(); Debug.LogError("[PocketPet] OutOfSight: " + done.Exception?.GetBaseException()); return; }
            if (workStamp != stamp || !On) return;
            why[9]++; answered = true; usedEye = workLook.Eye; usedZoom = workLook.Zoom;
            foreach (int i in show) Show(i);
            if (moreHid != null && moreNow != null && moreNow.Length == moreHid.Length) for (int i = 0; i < moreHid.Length; i++) if (moreHid[i] != moreNow[i]) { moreHid[i] = moreNow[i]; moreCount += moreNow[i] ? 1 : -1; moreSet(i, moreNow[i]); }
            foreach (int i in hide)
            {
                var p = parts[i]; if (p.Hid || p.Moves || p.R == null) continue;
                if (Moved(p) || Changed(p)) { p.Moves = true; continue; }
                p.Hid = hid[i] = true; hiddenCount++; p.Mask = p.R.renderingLayerMask; p.R.renderingLayerMask = 0;
            }
        }

        static void Show(int i) { var p = parts[i]; if (!p.Hid) return; p.Hid = hid[i] = false; hiddenCount--; if (p.R != null) p.R.renderingLayerMask = p.Mask; }
        static bool Moved(Part p)
        {
            if (p.T == null || p.R == null) return true;
            p.T.GetPositionAndRotation(out var at, out var turn); return (at - p.At).sqrMagnitude > 0.01f || Mathf.Abs(Quaternion.Dot(turn, p.Turn)) < 0.9999f;
        }
        /// It has another shape or size than when the town was built: a door replaced, a wall raised. On the ShapeShelf it has none.
        static bool Changed(Part p) { var b = p.R.bounds; return b.extents.sqrMagnitude > 1e-6f && p.R.gameObject.activeInHierarchy && ((b.center - p.Mid).sqrMagnitude > 0.04f || (b.extents - p.Half).sqrMagnitude > 0.04f); }

        /// A few of the ones left out, each frame: one that has started to move is drawn from then on.
        static void Recheck()
        {
            if (hiddenCount == 0) return;
            for (int n = 0, seen = 0; n < parts.Count && n < 1500 && seen < 250; n++)
            {
                checkAt = (checkAt + 1) % parts.Count; if (!hid[checkAt]) continue; seen++;
                if (Moved(parts[checkAt])) { parts[checkAt].Moves = true; Show(checkAt); }
            }
        }

        // ---------- On another core ----------

        static float[] turned = new float[0], safe = new float[0]; static readonly float[] reach = new float[32]; static byte[] layer = new byte[0];

        /// Only numbers in here. All the ones left out are looked at again each time, the rest by turns.
        static void Judge(Look l, Vector3 now, Vector3 then, int from, int count, bool flip, Vector3[] ms, Vector3[] hs, bool[] res)
        {
            int w = l.W, h = l.H; var far = l.Far;
            if (turned.Length != far.Length) { turned = new float[far.Length]; safe = new float[far.Length]; }
            if (flip) { for (int y = 0; y < h; y++) Array.Copy(far, y * w, turned, (h - 1 - y) * w, w); far = turned; }
            // When your eye moves, near things slide over far ones: each square can come to stand over what its neighbors showed,
            // the further the nearer its own things are. Going straight on they slide outward, hardly at all in the middle.
            // So each square takes the farthest of all squares it may have slid from.
            var right = l.Right; var up = l.Up; var ahead = l.Ahead;
            float nx = Vector3.Dot(now, right), ny = Vector3.Dot(now, up), nz = Vector3.Dot(now, ahead), tx = Vector3.Dot(then, right), ty = Vector3.Dot(then, up), tz = Vector3.Dot(then, ahead);
            float per = l.Zoom * l.FullH / (2f * Tile), midX = l.FullW / (2f * Tile), midY = l.FullH / (2f * Tile);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; float z = far[i] > 0.5f ? far[i] : 0.5f; float px = x + 0.5f - midX, py = y + 0.5f - midY;
                float sx = Math.Abs(nx * per - px * nz), ox = Math.Abs(tx * per - px * tz), sy = Math.Abs(ny * per - py * nz), oy = Math.Abs(ty * per - py * tz);
                float give = Loose * per; int ax = (int)Math.Ceiling(((sx > ox ? sx : ox) + give) / z), ay = (int)Math.Ceiling(((sy > oy ? sy : oy) + give) / z);
                if (ax > 12 || ay > 12) { safe[i] = float.MaxValue; continue; }
                int x0 = x - ax, x1 = x + ax, y0 = y - ay, y1 = y + ay; if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 >= w) x1 = w - 1; if (y1 >= h) y1 = h - 1;
                float m = 0; for (int q = y0; q <= y1; q++) for (int o = q * w + x0, e = q * w + x1; o <= e; o++) if (far[o] > m) m = far[o];
                safe[i] = m;
            }
            float moved = Math.Max(now.magnitude, then.magnitude);
            hide.Clear(); show.Clear();
            for (int i = 0; i < hid.Length; i++) if (hid[i] && !Behind(l, i, moved)) show.Add(i);
            for (int n = 0; n < count; n++) { int i = (from + n) % mid.Length; if (!hid[i] && Behind(l, i, moved + 0.3f)) hide.Add(i); }
            if (res != null) for (int i = 0; i < res.Length; i++) res[i] = Behind(l, ms[i], hs[i], reach[0], 2500, moved + 0.3f);
        }

        static bool Behind(Look l, int i, float moved) => Behind(l, mid[i], half[i], reach[layer[i]], 900, moved);
        static bool Behind(Look l, Vector3 c, Vector3 e, float until, int most, float moved)
        {
            float tx = c.x - l.Eye.x, ty = c.y - l.Eye.y, tz = c.z - l.Eye.z;
            // Too far off to be drawn at all: nothing to save.
            if (tx * tx + ty * ty + tz * tz > until * until) { why[0]++; return false; }
            float size = Math.Abs(l.Ahead.x) * e.x + Math.Abs(l.Ahead.y) * e.y + Math.Abs(l.Ahead.z) * e.z, front = tx * l.Ahead.x + ty * l.Ahead.y + tz * l.Ahead.z - size;
            if (front < Near) { why[1]++; return false; }
            float x0 = 9, x1 = -9, y0 = 9, y1 = -9; ref var m = ref l.VP;
            for (int k = 0; k < 8; k++)
            {
                float x = c.x + ((k & 1) == 0 ? -e.x : e.x), y = c.y + ((k & 2) == 0 ? -e.y : e.y), z = c.z + ((k & 4) == 0 ? -e.z : e.z), w = 1 / (m.m30 * x + m.m31 * y + m.m32 * z + m.m33);
                float px = (m.m00 * x + m.m01 * y + m.m02 * z + m.m03) * w, py = (m.m10 * x + m.m11 * y + m.m12 * z + m.m13) * w;
                if (px < x0) x0 = px; if (px > x1) x1 = px; if (py < y0) y0 = py; if (py > y1) y1 = py;
            }
            // Only what was wholly in that picture: whatever comes in at the edge is drawn.
            if (x0 < -1 || x1 > 1 || y0 < -1 || y1 > 1) { why[2]++; return false; }
            float fx = l.FullW / (2f * Tile), fy = l.FullH / (2f * Tile), own = l.Zoom * l.FullH / (2f * Tile) * (moved + 0.2f) / front + 0.1f;
            int a = (int)Math.Floor((x0 + 1) * fx - own), b = (int)Math.Floor((x1 + 1) * fx + own), s = (int)Math.Floor((y0 + 1) * fy - own), n = (int)Math.Floor((y1 + 1) * fy + own);
            if (a < 0 || s < 0 || b >= l.W || n >= l.H || (b - a + 1) * (n - s + 1) > most) { why[3]++; return false; }
            float limit = front * 0.99f - Loose;
            for (int y = s; y <= n; y++) for (int x = a; x <= b; x++) if (safe[y * l.W + x] >= limit) { why[4]++; return false; }
            why[5]++; return true;
        }

        // ---------- Reading the depth back ----------

        class Step { public TextureHandle From; public Material Mat; public int Pass; }
        class Read { public TextureHandle From; }

        /// From OnePass, once everything is drawn and the depth is there.
        public static void Record(RenderGraph graph, TextureHandle depth, RTHandle size, UniversalCameraData view, Material with)
        {
            if (!On || Hold || broken || size == null || size.rt == null || cam == null || view.camera != cam || found != null || parts.Count == 0) return;
            // An answer that never comes: asked again. By time and by pictures, as a test machine takes a second for each.
            if (waiting && (Time.unscaledTime - askedAt < 1 || Time.frameCount - askedFrame < 30) || ready != null) return;
            if (!SystemInfo.supportsAsyncGPUReadback) { broken = true; return; }
            if (mat != with) { mat = with; pass = with.FindPass("Farthest"); if (pass < 0) { broken = true; return; } }
            int fullW = size.rt.width, fullH = size.rt.height, w = (fullW + Tile - 1) / Tile, h = (fullH + Tile - 1) / Tile; if (w < 4 || h < 4) return;
            if (small == null || small.rt == null || small.rt.width != w || small.rt.height != h) { small?.Release(); small = RTHandles.Alloc(w, h, GraphicsFormat.R32_SFloat, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Clamp, name: "Farthest"); }
            var c = view.camera; var look = looks[++ticket % looks.Length]; if (look == workLook && work != null) return;
            look.VP = view.GetProjectionMatrix() * view.GetViewMatrix(); look.Eye = c.transform.position; look.Ahead = c.transform.forward; look.Right = c.transform.right; look.Up = c.transform.up; look.Zoom = Zoom(c); look.W = w; look.H = h; look.FullW = fullW; look.FullH = fullH; look.When = Time.time;
            why[6]++; waiting = true; askedAt = Time.unscaledTime; askedFrame = Time.frameCount; int mine = ticket; var to = graph.ImportTexture(small);
            using (var builder = graph.AddRasterRenderPass<Step>("Farthest", out var step))
            {
                step.From = depth; step.Mat = mat; step.Pass = pass; builder.UseTexture(depth); builder.SetRenderAttachment(to, 0, AccessFlags.WriteAll); builder.AllowPassCulling(false);
                builder.SetRenderFunc((Step s, RasterGraphContext go) => Blitter.BlitTexture(go.cmd, s.From, new Vector4(1, 1, 0, 0), s.Mat, s.Pass));
            }
            using (var builder = graph.AddUnsafePass<Read>("Read the farthest", out var read))
            {
                read.From = to; builder.UseTexture(to); builder.AllowPassCulling(false);
                builder.SetRenderFunc((Read r, UnsafeGraphContext go) => CommandBufferHelpers.GetNativeCommandBuffer(go.cmd).RequestAsyncReadback(r.From, done => Got(done, look, mine)));
            }
        }

        static void Got(AsyncGPUReadbackRequest done, Look look, int mine)
        {
            if (mine != ticket) return; waiting = false; why[7]++;
            if (done.hasError) { why[10]++; return; }
            var data = done.GetData<float>(); int w = look.W, h = look.H, all = w * h; if (data.Length < all) { broken = true; return; }
            if (look.Far == null || look.Far.Length != all) look.Far = new float[all];
            NativeArray<float>.Copy(data, 0, look.Far, 0, all);
            // The ground is nearer than the sky. Nothing is left out until a few looks agree which way up the rows come back.
            if (look.Ahead.y > -0.5f && look.Ahead.y < 0.3f)
            {
                float low = 0, high = 0; for (int x = 0; x < w * (h / 4); x++) { low += Mathf.Min(look.Far[x], 500); high += Mathf.Min(look.Far[all - 1 - x], 500); }
                if (Mathf.Abs(high - low) > w * (h / 4) * 5f) votes = Mathf.Clamp(votes + (high > low ? 1 : -1), -20, 20);
                bool want = votes < 0; if (want != flipped && votes != 0) { flipped = want; Clear(); }
            }
            if (Mathf.Abs(votes) >= 4) ready = look;
        }

        // ---------- For the test tour ----------

        /// Stops looking, so the same picture can be drawn with and without what's left out.
        public static bool Hold;
        static readonly List<int> kept = new List<int>();
        public static void ShowAll() { kept.Clear(); for (int i = 0; i < hid.Length; i++) if (hid[i] && parts[i].R != null) { kept.Add(i); parts[i].R.renderingLayerMask = parts[i].Mask; } }
        public static void HideAgain() { foreach (int i in kept) if (hid[i] && parts[i].R != null) parts[i].R.renderingLayerMask = 0; }
    }
}
