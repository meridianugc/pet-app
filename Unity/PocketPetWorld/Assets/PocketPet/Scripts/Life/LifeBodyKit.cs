using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Body kits at Row Motors Service: bolt-on parts built around whatever car you drive,
    /// sized from the car's own model so they sit on the body. Each category has a few styles;
    /// parts come in carbon, body color or an accent color.
    public partial class Life
    {
        static readonly (string name, string[] styles, int[] cost)[] KitParts =
        {
            ("Front", new[] { "Stock", "Lip splitter", "Race bumper + canards" }, new[] { 0, 900, 2200 }),
            ("Side skirts", new[] { "Stock", "Slim skirts", "Wide skirts + accent line" }, new[] { 0, 800, 1600 }),
            ("Fenders", new[] { "Stock", "Bolt-on flares", "Widebody" }, new[] { 0, 1500, 3800 }),
            ("Hood", new[] { "Stock", "Hood scoop", "Vented hood" }, new[] { 0, 700, 1200 }),
            ("Spoiler", new[] { "None", "Ducktail", "GT wing", "Swan-neck wing", "Big drag wing" }, new[] { 0, 500, 900, 1800, 2600 }),
            ("Exhaust", new[] { "Stock", "Dual tips", "Quad tips", "Center exit", "Side pipes" }, new[] { 0, 400, 800, 900, 1400 }),
            ("Rear", new[] { "Stock", "Diffuser", "Race diffuser + tow hook" }, new[] { 0, 700, 1300 }),
            ("Lights", new[] { "Stock", "Halo rings", "Light bar", "Halo + light bar" }, new[] { 0, 600, 700, 1200 }),
            ("Stripes", new[] { "None", "Racing stripes", "Side stripe", "Both" }, new[] { 0, 350, 300, 600 }),
            ("Roof", new[] { "Stock", "Roof scoop", "Roof spoiler" }, new[] { 0, 600, 500 }),
        };
        static readonly (string name, string hex)[] KitFinishes = { ("Carbon", "#1A1B20"), ("Body color", ""), ("Gold", "#E8B84A"), ("Red", "#D9302C"), ("White", "#F2F2F2"), ("Electric blue", "#3A8DFF") };

        void EnsureKit()
        {
            if (Save.kit == null || Save.kit.Length != KitParts.Length) { var k = new int[KitParts.Length]; if (Save.kit != null) Array.Copy(Save.kit, k, Mathf.Min(k.Length, Save.kit.Length)); Save.kit = k; }
            if (Save.carSpoiler && Save.kit[4] == 0) { Save.kit[4] = 2; Save.carSpoiler = false; }   // the old spoiler is the GT wing
        }

        void OpenBodyKit()
        {
            Hud.CloseModal();
            EnsureKit();
            var items = new List<(string, string, bool, Action)>();
            string far = CarAtBay ? null : "Drive your car here first";
            for (int i = 0; i < KitParts.Length; i++)
            {
                int k = i;
                items.Add((KitParts[i].name, far ?? KitStyleName(i, Save.kit[i]), far == null, () => OpenKitPart(k)));
            }
            items.Add(("Finish", far ?? KitFinishes[Mathf.Clamp(Save.kitFinish, 0, KitFinishes.Length - 1)].name, far == null, OpenKitFinish));
            Tiles("Body kit  ·  " + MyCar.Spec.Full, items, 4);
        }

        void OpenKitPart(int part)
        {
            Hud.CloseModal();
            var p = KitParts[part];
            var items = new List<(string, string, bool, Action)>();
            for (int s = 0; s < p.styles.Length; s++)
            {
                int st = s, cost = Shop(p.cost[s]);
                bool on = Save.kit[part] == s;
                items.Add((KitStyleName(part, s), on ? "Installed" : cost == 0 ? "Free" : "$" + cost.ToString("N0"), !on && CanBuy(Save, cost), () =>
                {
                    if (cost > 0) PayBusiness(cost, p.name);
                    Save.kit[part] = st;
                    ApplyMods(MyCar);
                    Burst(MyCar.transform.position + Vector3.up * 1.4f, Hud.Gold);
                    Sfx("impactTin_medium_001", 0.5f);
                    Hud.CloseModal(); OpenKitPart(part);
                }));
            }
            Tiles(p.name + "  ·  " + MyCar.Spec.Full, items, p.styles.Length > 3 ? 3 : p.styles.Length);
        }

        void OpenKitFinish()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            int cost = Shop(300);
            for (int f = 0; f < KitFinishes.Length; f++)
            {
                int ff = f;
                bool on = Save.kitFinish == f;
                items.Add((KitFinishes[f].name, on ? "Current" : "$" + cost, !on && CanBuy(Save, cost), () =>
                {
                    PayBusiness(cost, "Kit paint");
                    Save.kitFinish = ff;
                    ApplyMods(MyCar);
                    Hud.CloseModal(); OpenKitFinish();
                }));
            }
            Tiles("Body kit finish", items, 3);
        }

        /// The car's real shape, read from its meshes: roof/hood height along its length, body
        /// width low down, the lowest body point and where the wheels are.
        class CarShape
        {
            public const int N = 24;
            public float[] top = new float[N], side = new float[N], shoulder = new float[N];   // shoulder: the top of the fender line
            public float minZ, maxZ, minY, maxY, halfW;
            public readonly List<Vector3> wheels = new List<Vector3>();
            public float wheelR = 0.33f, wheelHalf;
            public bool ok;
            public List<Vector3> pts;
            int Bin(float z) => Mathf.Clamp(Mathf.FloorToInt((z - minZ) / Mathf.Max(0.01f, maxZ - minZ) * N), 0, N - 1);
            public float Top(float z) { float f = (z - minZ) / Mathf.Max(0.01f, maxZ - minZ) * N - 0.5f; int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, N - 1), j = Mathf.Min(N - 1, i + 1); return Mathf.Lerp(top[i], top[j], Mathf.Clamp01(f - i)); }
            public float Side(float z) => side[Bin(z)];
            public float Shoulder(float z) => shoulder[Bin(z)];
            public float Slope(float z) { float d = (maxZ - minZ) / N; return Mathf.Atan2(Top(z + d) - Top(z - d), 2 * d) * Mathf.Rad2Deg; }

            /// The underside of the bumper itself, which sits higher than the car's lowest point (sills, side pipes, a truck's axles).
            public float Under(bool nose)
            {
                float low = float.MaxValue;
                if (pts != null)
                    foreach (var q in pts)
                        if (Mathf.Abs(q.x) < halfW * 0.6f && (nose ? maxZ - q.z : q.z - minZ) < 0.3f) low = Mathf.Min(low, q.y);
                return low == float.MaxValue ? minY : low;
            }

            /// The outline of the nose (or tail) seen from above, between two heights: where the car ends at each x.
            public CarEdge End(bool nose, float yLo, float yHi)
            {
                const int M = 14;
                var o = new CarEdge { Dir = nose ? 1 : -1, Half = halfW, Z = new float[M + 1] };
                float far = nose ? maxZ : minZ, mid = (minZ + maxZ) / 2;
                for (int i = 0; i <= M; i++) o.Z[i] = float.NaN;
                if (pts != null)
                    foreach (var q in pts)
                    {
                        if (q.y < yLo || q.y > yHi || (q.z > mid) != nose) continue;
                        int i = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(q.x) / halfW * M), 0, M);
                        if (float.IsNaN(o.Z[i]) || (q.z - o.Z[i]) * o.Dir > 0) o.Z[i] = q.z;
                    }
                // Gaps take the nearest reading further in; the outline only ever falls back toward the corners.
                float last = float.NaN;
                for (int i = 0; i <= M && float.IsNaN(last); i++) last = o.Z[i];
                if (float.IsNaN(last)) last = far;
                for (int i = 0; i <= M; i++)
                {
                    if (float.IsNaN(o.Z[i]) || (o.Z[i] - last) * o.Dir > 0) o.Z[i] = last;
                    last = o.Z[i];
                }
                // Chrome bumpers and open noses leave the middle standing far out: don't let the parts dive in behind it.
                for (int i = 0; i <= M * 0.72f; i++) if ((o.Z[0] - o.Z[i]) * o.Dir > 0.25f) o.Z[i] = o.Z[0] - 0.25f * o.Dir;
                var soft = new float[M + 1];
                for (int i = 0; i <= M; i++) soft[i] = (o.Z[Mathf.Max(0, i - 1)] + 2 * o.Z[i] + o.Z[Mathf.Min(M, i + 1)]) / 4;
                o.Z = soft;
                return o;
            }
        }

        class CarEdge
        {
            public float[] Z; public int Dir; public float Half;
            public float At(float x) { float f = Mathf.Clamp01(Mathf.Abs(x) / Half) * (Z.Length - 1); int i = Mathf.Min(Z.Length - 2, Mathf.FloorToInt(f)); return Mathf.Lerp(Z[i], Z[i + 1], f - i); }
            /// Which way the car's skin faces here, seen from above.
            public Vector3 Out(float x) { float d = (At(x + 0.05f) - At(x - 0.05f)) / 0.1f; return new Vector3(-d * Dir, 0, Dir).normalized; }
            /// How far out a part can run before the corner turns down the side of the car.
            public float Reach(float want) { float x = Mathf.Min(want, Half); while (x > Half * 0.4f && Mathf.Abs(At(x) - At(0)) > 0.42f) x -= 0.02f; return x; }
        }

        /// A strip bent around the nose or tail: y0..y1 tall, standing "stand" proud of the skin and reaching "deep" back into it.
        static GameObject Bent(Transform root, CarEdge o, float half, float y0, float y1, float stand, float deep, Material m, string name)
        {
            const int N = 28;
            float c = PocketPet.Num.Min(0.02f, (y1 - y0) * 0.3f, (stand + deep) * 0.3f);
            // The section: distance out from the skin, height.
            var sec = new[] { new Vector2(-deep, y0), new Vector2(stand - c, y0), new Vector2(stand, y0 + c), new Vector2(stand, y1 - c), new Vector2(stand - c, y1), new Vector2(-deep, y1) };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            Vector3 P(int i, Vector2 q) { float x = Mathf.Lerp(-half, half, i / (float)N); var n = o.Out(x); return new Vector3(x, q.y, o.At(x)) + n * q.x; }
            void Tri(int a, int b, int d, Vector3 facing) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), facing) < 0) { tris.Add(a); tris.Add(d); tris.Add(b); } else { tris.Add(a); tris.Add(b); tris.Add(d); } }
            for (int k = 0; k + 1 < sec.Length; k++)
            {
                int from = v.Count;
                Vector2 a = sec[k], b = sec[k + 1], sn = new Vector2(b.y - a.y, a.x - b.x);   // points out of the section
                for (int i = 0; i <= N; i++) { v.Add(P(i, a)); v.Add(P(i, b)); float u = Mathf.Lerp(-half, half, i / (float)N); uv.Add(new Vector2(u, a.x + a.y)); uv.Add(new Vector2(u, b.x + b.y)); }
                for (int i = 0; i < N; i++)
                {
                    var face = o.Out(Mathf.Lerp(-half, half, (i + 0.5f) / N)) * sn.x + Vector3.up * sn.y;
                    int p = from + i * 2;
                    Tri(p, p + 1, p + 2, face); Tri(p + 1, p + 3, p + 2, face);
                }
            }
            foreach (var i in new[] { 0, N })
            {
                int from = v.Count;
                foreach (var q in sec) { v.Add(P(i, q)); uv.Add(q); }
                for (int k = 1; k + 1 < sec.Length; k++) Tri(from, from + k, from + k + 1, new Vector3(i == 0 ? -1 : 1, 0, 0));
            }
            var mesh = new Mesh { name = name }; kitShapes.Add(mesh);
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// Shapes made for one car's parts. They go when the parts do; the boxes and models parts share stay.
        static readonly HashSet<Mesh> kitShapes = new HashSet<Mesh>();
        static void Scrap(Transform parts)
        {
            foreach (var f in parts.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && kitShapes.Remove(f.sharedMesh)) Destroy(f.sharedMesh);
            Destroy(parts.gameObject);
        }

        static readonly Material[] carbonCache = new Material[2];
        /// Carbon fibre: a twill weave texture, so carbon parts read as carbon (not black paint) even on a black car.
        public static Material CarbonWeave(bool light)
        {
            int k = light ? 1 : 0;
            if (carbonCache[k] != null) return carbonCache[k];
            var a = Shapes.Hex(light ? "#3A3E48" : "#17181D"); var b = Shapes.Hex(light ? "#6A707E" : "#3A3D47");
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    bool warp = ((x / 4) + (y / 4)) % 2 == 0;
                    float shade = warp ? (x % 4) / 3f : (y % 4) / 3f;
                    tex.SetPixel(x, y, Color.Lerp(a, b, warp ? 0.35f + shade * 0.65f : shade * 0.5f));
                }
            tex.Apply();
            var m = new Material(Shapes.Mat(Color.white, 0.9f));
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(6, 6)); }
            m.mainTexture = tex; m.mainTextureScale = new Vector2(6, 6);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            return carbonCache[k] = m;
        }

        static CarShape ReadShape(Car c)
        {
            var sh = new CarShape();
            var verts = new List<Vector3>();
            var pts = new List<Vector3>();
            foreach (var mf in c.Body.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                if (m == null || mf.name.StartsWith("Look ")) continue;   // swapped rims, tire letters, the plate
                string n = mf.name.ToLowerInvariant();
                if (n.Contains("wheel"))
                {
                    var wb = Catalog.LocalBounds(c.transform, mf.transform);
                    sh.wheels.Add(wb.center); sh.wheelR = Mathf.Max(0.2f, wb.extents.y); sh.wheelHalf = Mathf.Max(sh.wheelHalf, Mathf.Min(0.2f, wb.extents.x));
                    continue;
                }
                if (KitLater.Readable(m)) m.GetVertices(verts);
                else { verts.Clear(); var b = m.bounds; for (int i = 0; i < 8; i++) verts.Add(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); }   // boxes added on
                foreach (var v in verts) pts.Add(c.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
            }
            if (pts.Count < 20) return sh;
            sh.minZ = sh.minY = sh.halfW = float.MaxValue; sh.maxZ = sh.maxY = float.MinValue; sh.halfW = 0;
            foreach (var q in pts) { sh.minZ = Mathf.Min(sh.minZ, q.z); sh.maxZ = Mathf.Max(sh.maxZ, q.z); sh.minY = Mathf.Min(sh.minY, q.y); sh.maxY = Mathf.Max(sh.maxY, q.y); sh.halfW = Mathf.Max(sh.halfW, Mathf.Abs(q.x)); }
            for (int i = 0; i < CarShape.N; i++) { sh.top[i] = sh.shoulder[i] = sh.minY; sh.side[i] = 0; }
            float low = sh.minY + (sh.maxY - sh.minY) * 0.4f;
            foreach (var q in pts)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt((q.z - sh.minZ) / Mathf.Max(0.01f, sh.maxZ - sh.minZ) * CarShape.N), 0, CarShape.N - 1);
                if (Mathf.Abs(q.x) < sh.halfW * 0.45f) sh.top[i] = Mathf.Max(sh.top[i], q.y);
                if (Mathf.Abs(q.x) > sh.halfW * 0.78f && q.y < sh.minY + (sh.maxY - sh.minY) * 0.72f) sh.shoulder[i] = Mathf.Max(sh.shoulder[i], q.y);
                if (q.y < low) sh.side[i] = Mathf.Max(sh.side[i], Mathf.Abs(q.x));
            }
            for (int i = 0; i < CarShape.N; i++) if (sh.side[i] <= 0) sh.side[i] = sh.halfW * 0.95f;
            sh.pts = pts;
            sh.ok = true;
            return sh;
        }

        /// One smooth fender swept over a wheel: it grows out of the body, rolls over into a lip and
        /// tucks back in behind the tire. Widebody ones are held on by a row of bolts.
        static void FlareArch(Transform root, Vector3 hub, float sx, float side, float outer, float r, float band, float bottom, Material m, Material bolts)
        {
            const int N = 40;
            float reach = Mathf.Acos(Mathf.Clamp((bottom - hub.y) / r, -0.6f, 0.6f));      // down to just above the sills
            var v = new List<Vector3>(); var tris = new List<int>();
            Vector3 Point(float a, float radius, float x) => new Vector3(sx * x, hub.y + Mathf.Cos(a) * radius, hub.z + Mathf.Sin(a) * radius);
            // How wide it stands at this point: full over the top, easing back into the body at both ends.
            float Out(float a) => Mathf.Lerp(side + 0.012f, outer, Mathf.SmoothStep(0, 1, Mathf.Clamp01((reach - Mathf.Abs(a)) / (reach * 0.45f))));
            void Strip(Func<float, Vector3>[] line, Func<float, Vector3> facing)
            {
                int from = v.Count, w = line.Length;
                for (int i = 0; i <= N; i++) { float a = Mathf.Lerp(-reach, reach, i / (float)N); foreach (var p in line) v.Add(p(a)); }
                for (int i = 0; i < N; i++)
                    for (int j = 0; j + 1 < w; j++)
                    {
                        int p = from + i * w + j, q = p + 1, s = p + w, u = s + 1;
                        bool flip = Vector3.Dot(Vector3.Cross(v[q] - v[p], v[s] - v[p]), facing(Mathf.Lerp(-reach, reach, (i + 0.5f) / N))) < 0;
                        if (flip) tris.AddRange(new[] { p, s, q, q, s, u }); else tris.AddRange(new[] { p, q, s, q, u, s });
                    }
            }
            Vector3 Up(float a) => new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
            Vector3 Away(float a) => new Vector3(sx, 0, 0) + Up(a) * 0.8f;
            Strip(new Func<float, Vector3>[]
            {
                a => Point(a, r + band - 0.07f, side - 0.09f), a => Point(a, r + band * 0.97f, side - 0.012f), a => Point(a, r + band * 0.7f, Mathf.Lerp(side, Out(a), 0.35f)),
                a => Point(a, r + band * 0.38f, Mathf.Lerp(side, Out(a), 0.78f)), a => Point(a, r + 0.022f, Out(a)),
            }, Away);
            Strip(new Func<float, Vector3>[] { a => Point(a, r + 0.022f, Out(a)), a => Point(a, r, Out(a) - 0.004f) }, a => new Vector3(sx, 0, 0));
            Strip(new Func<float, Vector3>[] { a => Point(a, r, Out(a) - 0.004f), a => Point(a, r, side - 0.12f) }, a => -Up(a));
            var mesh = new Mesh { name = "Flare" }; kitShapes.Add(mesh);
            mesh.SetVertices(v); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Flare", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (bolts == null) return;
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-reach, reach, (i + 0.75f) / 9.5f);
                var b = Shapes.RoundedBox(root, Point(a, r + band * 0.72f, Mathf.Lerp(side, Out(a), 0.35f) + 0.004f), Vector3.one * 0.024f, bolts, "Rivet", false, 0.011f);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// Builds the kit onto a car. Called from ApplyMods.
        void BuildKit(Car c)
        {
            EnsureKit();
            var old = c.transform.Find("Body kit"); if (old != null) Scrap(old);
            bool own = BlenderCar.Is(c.Spec.Kit);
            if (own) BlenderCar.ApplyKit(c, Save.kit, Save.carGlow);   // its own modeled lip, skirts, wings, diffuser, neon
            bool any = false; foreach (var v in Save.kit) if (v > 0) any = true;
            if (!any) return;
            var root = new GameObject("Body kit").transform;
            root.SetParent(c.transform, false);
            var sh = ReadShape(c);
            if (!sh.ok)
            {
                // No readable mesh: fall back to the overall box.
                var bb = Catalog.LocalBounds(c.transform, c.Body);
                sh.minZ = bb.min.z; sh.maxZ = bb.max.z; sh.minY = bb.min.y + 0.12f; sh.maxY = bb.max.y; sh.halfW = bb.extents.x * 0.92f;
                for (int i = 0; i < CarShape.N; i++)
                {
                    float t = i / (CarShape.N - 1f);
                    sh.top[i] = t > 0.3f && t < 0.75f ? bb.max.y : bb.min.y + bb.size.y * 0.62f;
                    sh.side[i] = sh.halfW;
                }
            }
            float L = sh.maxZ - sh.minZ, front = sh.maxZ, back = sh.minZ, cz = (front + back) / 2, y0 = sh.minY, roof = sh.maxY, w = sh.halfW * 2;
            string fin = KitFinishes[Mathf.Clamp(Save.kitFinish, 0, KitFinishes.Length - 1)].hex;
            Color kc = string.IsNullOrEmpty(fin) ? (string.IsNullOrEmpty(Save.carPaint) ? Shapes.Hex(c.Spec.Paint) : Shapes.Hex(Save.carPaint)) : Shapes.Hex(fin);
            var kit = Save.kitFinish == 0 ? null : Shapes.Mat(kc, 0.75f);
            Color paintC = string.IsNullOrEmpty(Save.carPaint) ? Shapes.Hex(c.Spec.Paint ?? "#808080") : Shapes.Hex(Save.carPaint);
            bool darkCar = paintC.r * 0.3f + paintC.g * 0.59f + paintC.b * 0.11f < 0.22f;
            var carbon = CarbonWeave(darkCar);   // a visible twill weave, lighter on dark paint so the parts never vanish into it
            if (kit == null) kit = carbon;
            var chrome = Shapes.Mat(Shapes.Hex("#C9CDD4"), 0.95f);
            var black = Shapes.Mat(Shapes.Hex("#0B0B0E"), 0.2f);
            var accent = Shapes.Glow(Save.kitFinish >= 2 ? kc : Shapes.Hex("#E8B84A"));
            GameObject Box(Vector3 at, Vector3 size, Material m, string n, float r = 0.02f) { var g = Shapes.RoundedBox(root, at, size, m, n, false, r); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
            float frontW = sh.Side(front - 0.15f), backW = sh.Side(back + 0.15f);
            // A Blender car's own modeled part covers only the first style of its category, and only if the model has it.
            // Bigger styles, and cars without that part, get the built parts, so every step looks different on the car.
            bool Modeled(string n) => own && BlenderCar.Part(c.Body, n) != null;
            float noseTop = sh.Top(front - 0.12f), tailTop = sh.Top(back + 0.12f);

            // Front: a splitter lip under the bumper, then a race bumper with an intake and canards.
            int fr = Save.kit[0];
            float fy = sh.Under(true), ry0 = sh.Under(false);
            var nose = sh.End(true, fy, fy + 0.36f); var tail = sh.End(false, ry0, ry0 + 0.36f);
            float noseW = nose.Reach(frontW * 0.98f), tailW = tail.Reach(backW * 0.9f);
            if (fr >= 1) Bent(root, nose, noseW, fy - 0.012f, fy + 0.023f, 0.07f, 0.2f, carbon, "Splitter");
            if (fr == 2)
            {
                float bh = Mathf.Min(0.24f, (noseTop - fy) * 0.45f);
                Bent(root, nose, noseW, fy + 0.02f, fy + 0.02f + bh, 0.03f, 0.08f, kit, "Bumper");
                Bent(root, nose, frontW * 0.45f, fy + 0.02f + bh * 0.22f, fy + 0.02f + bh * 0.78f, 0.036f, 0.02f, black, "Intake");
                foreach (var sx in new[] { -1f, 1f })
                {
                    float cx = noseW * 0.86f;
                    var cn = Box(new Vector3(sx * cx, fy + 0.02f + bh * 0.75f, nose.At(cx)) + nose.Out(sx * cx) * 0.05f, new Vector3(0.18f, 0.025f, 0.1f), carbon, "Canard", 0.008f);
                    cn.transform.localRotation = Quaternion.LookRotation(nose.Out(sx * cx)) * Quaternion.Euler(0, 0, sx * -12);
                }
            }
            // Side skirts sit on the rocker, between the wheels.
            int sk = Save.kit[1];
            float wf = sh.wheels.Count > 0 ? -999 : front - L * 0.2f, wr = sh.wheels.Count > 0 ? 999 : back + L * 0.2f;
            foreach (var wh in sh.wheels) { wf = Mathf.Max(wf, wh.z); wr = Mathf.Min(wr, wh.z); }
            float gap = sh.wheelR + 0.06f, skirtLen = Mathf.Max(0.4f, (wf - gap) - (wr + gap)), skirtZ = ((wf - gap) + (wr + gap)) / 2;
            // Always built (a modeled skirt alone was too slim to notice), standing proud of the sill with a bright trim
            // line along the top, so you can see them from the side even on dark paint.
            if (sk >= 1)
                foreach (var sx in new[] { -1f, 1f })
                {
                    float x = sh.Side(skirtZ) + (sk == 2 ? 0.05f : 0.035f), hgt = sk == 2 ? 0.16f : 0.13f, d = sk == 2 ? 0.1f : 0.07f;
                    Box(new Vector3(sx * x, y0 + 0.02f + hgt / 2, skirtZ), new Vector3(d, hgt, skirtLen), kit, "Skirt", 0.03f);
                    Box(new Vector3(sx * (x + d / 2 + 0.002f), y0 + 0.02f + hgt - 0.012f, skirtZ), new Vector3(0.008f, 0.012f, skirtLen * 0.97f), chrome, "Skirt trim", 0.004f);
                    if (sk == 2) Box(new Vector3(sx * (x + d / 2 + 0.004f), y0 + 0.05f, skirtZ), new Vector3(0.008f, 0.02f, skirtLen * 0.96f), accent, "Accent", 0.004f);
                }
            // Fender flares arch over each real wheel.
            int fe = Save.kit[2];
            if (fe >= 1)
                foreach (var wh in sh.wheels)
                {
                    float sx = Mathf.Sign(wh.x), side = sh.Side(wh.z), t = fe == 2 ? 0.12f : 0.07f;
                    FlareArch(root, wh, sx, side, Mathf.Max(side, Mathf.Abs(wh.x) + sh.wheelHalf * 0.8f) + t, sh.wheelR + 0.05f, Mathf.Clamp(sh.Shoulder(wh.z) - wh.y - sh.wheelR - 0.05f, 0.07f, fe == 2 ? 0.17f : 0.08f), y0 + 0.06f, fe == 2 ? kit : carbon, chrome);   // chrome bolts on both, so flares read against any paint
                }
            // Hood: scoop or vents lying on the real hood line.
            int ho = Save.kit[3];
            float hoodZ = front - L * 0.18f, hoodY = sh.Top(hoodZ), hoodTilt = -sh.Slope(hoodZ);
            if (ho == 1)
            {
                var sc = Box(new Vector3(0, hoodY + 0.035f, hoodZ), new Vector3(w * 0.28f, 0.07f, L * 0.16f), kit, "Scoop", 0.03f);
                sc.transform.localRotation = Quaternion.Euler(hoodTilt, 0, 0);
                var mo = Box(new Vector3(0, hoodY + 0.045f, hoodZ + L * 0.08f), new Vector3(w * 0.22f, 0.045f, 0.015f), black, "Scoop mouth", 0.008f);
                mo.transform.localRotation = Quaternion.Euler(hoodTilt, 0, 0);
            }
            if (ho == 2)
                for (int v = 0; v < 4; v++) foreach (var sx in new[] { -1f, 1f })
                    {
                        float z = hoodZ - 0.12f + v * 0.08f;
                        var vt = Box(new Vector3(sx * w * 0.17f, sh.Top(z) + 0.006f, z), new Vector3(w * 0.15f, 0.016f, 0.035f), carbon, "Vent", 0.004f);
                        vt.transform.localRotation = Quaternion.Euler(-sh.Slope(z), 0, 0);
                    }
            // Spoiler on the trunk lid (or the roof's trailing edge on hatchbacks and wagons).
            int sp = Save.kit[4];
            float deckZ = back + 0.18f, deck = sh.Top(deckZ);
            if (sp == 1 && !Modeled("Kit_Spoiler_Ducktail")) { var d = Box(new Vector3(0, deck + 0.025f, back + 0.06f), new Vector3(backW * 1.7f, 0.04f, 0.16f), kit, "Ducktail", 0.015f); d.transform.localRotation = Quaternion.Euler(-14, 0, 0); }
            if (sp >= 3 || (sp == 2 && !Modeled("Kit_Spoiler_GTWing")))
            {
                float wh = sp == 2 ? 0.2f : sp == 3 ? 0.32f : 0.4f, ww = sp == 4 ? backW * 2.05f : backW * 1.8f, wd = sp == 4 ? 0.42f : 0.32f;
                float wz = back + 0.2f;
                var wing = Box(new Vector3(0, deck + wh, wz), new Vector3(ww, 0.04f, wd), sp == 2 ? kit : carbon, "Wing", 0.018f);
                wing.transform.localRotation = Quaternion.Euler(-7, 0, 0);
                if (sp == 4) { var g = Box(new Vector3(0, deck + wh + 0.05f, wz - wd * 0.3f), new Vector3(ww, 0.03f, 0.14f), carbon, "Gurney", 0.008f); g.transform.localRotation = Quaternion.Euler(-16, 0, 0); }
                foreach (var sx in new[] { -1f, 1f })
                {
                    if (sp == 3) { var s = Box(new Vector3(sx * backW * 0.5f, deck + wh * 0.62f, wz - 0.02f), new Vector3(0.035f, wh * 0.8f, 0.07f), chrome, "Swan neck", 0.012f); s.transform.localRotation = Quaternion.Euler(-28, 0, 0); }
                    else Box(new Vector3(sx * backW * 0.55f, deck + wh / 2, wz), new Vector3(0.035f, wh, 0.09f), carbon, "Strut", 0.008f);
                    if (sp >= 3) Box(new Vector3(sx * ww / 2, deck + wh - 0.03f, wz), new Vector3(0.02f, 0.16f, wd + 0.05f), kit, "Endplate", 0.008f);
                }
            }
            // Exhaust tips poke out under the rear bumper.
            int ex = Save.kit[5];
            float tipY = Mathf.Max(y0 + 0.15f, ry0 + 0.04f);   // up where the rear camera sees them
            void Tip(float x, float r)
            {
                var t = Shapes.Cylinder(root, new Vector3(x, tipY, tail.At(x) + 0.01f), new Vector3(r * 1.15f, 0.08f, r * 1.15f), chrome, "Tip"); t.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var hole = Shapes.Cylinder(root, new Vector3(x, tipY, tail.At(x) - 0.072f), new Vector3(r * 0.85f, 0.006f, r * 0.85f), black, "Hole"); hole.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            if (ex == 1) { Tip(-backW * 0.62f, 0.09f); Tip(backW * 0.62f, 0.09f); }
            if (ex == 2) foreach (var x in new[] { -0.72f, -0.52f, 0.52f, 0.72f }) Tip(x * backW, 0.075f);
            if (ex == 3) { Tip(-0.07f, 0.1f); Tip(0.07f, 0.1f); }
            if (ex == 4) foreach (var sx in new[] { -1f, 1f }) { var pz = Shapes.Cylinder(root, new Vector3(sx * (sh.Side(skirtZ) + 0.1f), y0 + 0.1f, skirtZ), new Vector3(0.09f, skirtLen * 0.45f, 0.09f), chrome, "Side pipe"); pz.transform.localRotation = Quaternion.Euler(90, 0, 0); }
            // Rear diffuser with fins.
            int re = Save.kit[6];
            if (re >= 1)
            {
                Bent(root, tail, tailW * 0.9f, ry0 - 0.012f, ry0 + 0.023f, 0.05f, 0.21f, carbon, "Diffuser");
                int fins = re == 2 ? 3 : 2; float fh = re == 2 ? 0.11f : 0.08f;
                for (int f = -fins; f <= fins; f++) { float fx = f * tailW * 0.68f / fins; Box(new Vector3(fx, ry0 + 0.04f, tail.At(fx) + 0.04f), new Vector3(0.018f, fh, 0.22f), carbon, "Fin", 0.004f); }
                if (re == 2) { float hx = tailW * 0.6f; Box(new Vector3(hx, ry0 + 0.1f, tail.At(hx) - 0.04f), new Vector3(0.05f, 0.08f, 0.07f), Shapes.Mat(Shapes.Hex("#D9302C"), 0.6f), "Tow hook", 0.01f); }
            }
            // Lights: halo rings on the nose, a light bar on the roof.
            int li = Save.kit[7];
            if (li == 1 || li == 3)
                foreach (var sx in new[] { -1f, 1f })
                {
                    float hy = y0 + (noseTop - y0) * 0.72f;
                    var brow = sh.End(true, hy - 0.09f, hy + 0.09f);
                    float hx = sx * brow.Reach(frontW * 0.66f);
                    Vector3 outward = brow.Out(hx), at = new Vector3(hx, hy, brow.At(hx));
                    var turn = Quaternion.LookRotation(outward) * Quaternion.Euler(90, 0, 0);
                    var ring = Shapes.Cylinder(root, at + outward * 0.012f, new Vector3(0.11f, 0.012f, 0.11f), Shapes.Glow(Shapes.Hex("#DDF2FF")), "Halo");
                    ring.transform.localRotation = turn;
                    var inner = Shapes.Cylinder(root, at + outward * 0.02f, new Vector3(0.085f, 0.008f, 0.085f), black, "Halo inner");
                    inner.transform.localRotation = turn;
                }
            float roofZ = cz;
            for (int i = 0; i < CarShape.N; i++) if (Mathf.Approximately(sh.top[i], roof)) roofZ = sh.minZ + (i + 0.5f) / CarShape.N * L;
            if (li >= 2)
            {
                float lz = roofZ + 0.1f, ly = sh.Top(lz);
                Box(new Vector3(0, ly + 0.05f, lz), new Vector3(w * 0.62f, 0.06f, 0.08f), carbon, "Light bar body", 0.02f);
                Box(new Vector3(0, ly + 0.05f, lz + 0.041f), new Vector3(w * 0.58f, 0.04f, 0.005f), Shapes.Glow(Shapes.Hex("#FFF6D8")), "Light bar", 0.008f);
                foreach (var sx in new[] { -1f, 1f }) Box(new Vector3(sx * w * 0.28f, ly + 0.02f, lz), new Vector3(0.02f, 0.04f, 0.05f), carbon, "Bar foot", 0.005f);
            }
            // Stripes follow the body: short segments that hug the hood, roof and trunk.
            int stp = Save.kit[8];
            var stripe = Shapes.Mat(string.IsNullOrEmpty(fin) || Save.kitFinish == 0 ? Shapes.Hex("#F2F2F2") : kc, 0.5f);
            if (stp == 1 || stp == 3)
            {
                int segs = 18;
                for (int k = 0; k < segs; k++)
                {
                    float z = Mathf.Lerp(back + 0.06f, front - 0.06f, (k + 0.5f) / segs), seg = (L - 0.12f) / segs;
                    float y = sh.Top(z) + 0.006f, tilt = -sh.Slope(z), len = seg / Mathf.Max(0.3f, Mathf.Cos(tilt * Mathf.Deg2Rad)) + 0.01f;
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var st = Box(new Vector3(sx * w * 0.09f, y, z), new Vector3(w * 0.1f, 0.008f, len), stripe, "Stripe", 0.002f);
                        st.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
                    }
                }
            }
            if (stp >= 2)
                foreach (var sx in new[] { -1f, 1f })
                {
                    float sy = y0 + (sh.Top(cz) - y0) * 0.32f;
                    Box(new Vector3(sx * (sh.Side(cz) + 0.006f), sy, skirtZ), new Vector3(0.008f, 0.06f, skirtLen + sh.wheelR * 2.2f), stripe, "Side stripe", 0.002f);
                }
            // Roof: scoop or a roof spoiler at the trailing edge.
            int ro = Save.kit[9];
            if (ro == 1)
            {
                float rz = roofZ, ry = sh.Top(rz);
                Box(new Vector3(0, ry + 0.04f, rz), new Vector3(w * 0.2f, 0.08f, L * 0.13f), kit, "Roof scoop", 0.03f);
                Box(new Vector3(0, ry + 0.05f, rz + L * 0.065f), new Vector3(w * 0.16f, 0.05f, 0.012f), black, "Roof mouth", 0.006f);
            }
            if (ro == 2)
            {
                float rz = back + L * 0.3f;
                for (int i = 0; i < CarShape.N; i++) { float z = sh.minZ + (i + 0.5f) / CarShape.N * L; if (z < cz && sh.top[i] > roof - 0.06f) { rz = z; break; } }
                var rs = Box(new Vector3(0, sh.Top(rz) + 0.015f, rz - 0.06f), new Vector3(w * 0.66f, 0.03f, 0.18f), kit, "Roof spoiler", 0.012f);
                rs.transform.localRotation = Quaternion.Euler(-10, 0, 0);
            }
        }

        // Screenshots: a full kit in the service bay, front and back, the menu, then at night with neon.
        System.Collections.IEnumerator KitShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.money = 90000; Save.minute = 13 * 60;
            SaveCar();
            UnblockCar();
            Save.carClaimed = true;
            Save.carPaint = Paints[2].hex; Save.carGlow = Glows[0].hex; Save.nitrous = 1;
            Save.kit = new[] { 2, 2, 2, 2, 3, 2, 2, 3, 1, 1 }; Save.kitFinish = 0;
            RebuildCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            You.Place(bayThing.Stand, 270);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 140, 14, 7.5f);
            yield return snap("230-kit-front", 2f);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 35, 12, 6f);
            yield return snap("231-kit-rear", 1.5f);
            OpenBodyKit();
            yield return snap("232-kit-menu", 1.2f);
            OpenKitPart(4);
            yield return snap("233-kit-wings", 1.2f);
            Hud.CloseModal();
            Save.kit = new[] { 1, 1, 1, 1, 1, 1, 1, 1, 2, 0 }; Save.kitFinish = 2; Save.carPaint = Paints[5].hex;
            ApplyMods(MyCar);
            Save.minute = 22 * 60;
            Cam(BayAt + new Vector3(0, 0.4f, 0), 210, 12, 7f);
            yield return snap("234-kit-night", 2f);
            // Tipsy after a few drinks.
            Save.buzz = 4f; CameraRig.Woozy = 0.85f;
            Cam(BayAt + new Vector3(0, 0.6f, 0), 170, 10, 6f);
            yield return snap("235-tipsy", 1.5f);
            Save.buzz = 0; CameraRig.Woozy = 0;
            yield return CapyShots(snap);
        }

        // Screenshots: the Blender-modeled Kaze R-Spec GT on its dealer stall, then kitted out in the bay, day and night.
        System.Collections.IEnumerator TunerShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60;
            int idx = Array.FindIndex(Car.Lineup, m => m.Kit == "bl-tuner-r");
            if (idx >= 0 && idx < Town.Showroom.Count)
            {
                var st = Town.Showroom[idx].position;
                Cam(st + new Vector3(0, 0.6f, 0), 225, 12, 7.5f);
                yield return snap("320-tuner-dealer", 2.5f);
                Cam(st + new Vector3(0, 0.6f, 0), 45, 10, 7f);
                yield return snap("321-tuner-dealer-rear", 1.5f);
            }
            // The whole lot from above, day and night (checks every model's roof and hood).
            if (Town.Showroom.Count > 8)
            {
                var mid = Town.Showroom[8].position;
                Cam(mid + new Vector3(2, 0.5f, 0), 250, 38, 16f);
                yield return snap("329-lot-above", 2f);
                Save.minute = 23 * 60;
                yield return snap("330-lot-night", 2.5f);
                Save.minute = 13 * 60;
            }
            Save.money = 90000;
            SaveCar();
            UnblockCar();
            if (idx >= 0) Save.car = idx;
            Save.carClaimed = true;
            Save.carPaint = ""; Save.carGlow = "#2F7BFF"; Save.nitrous = 1;
            Save.kit = new[] { 1, 1, 0, 0, 2, 0, 1, 0, 0, 0 }; Save.kitFinish = 0;
            RebuildCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            You.Place(bayThing.Stand, 270);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 140, 12, 7f);
            yield return snap("322-tuner-kit-front", 2f);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 35, 10, 6.5f);
            yield return snap("323-tuner-kit-rear", 1.5f);
            Cam(BayAt + new Vector3(0, 0.45f, 0), 95, 4, 6f);
            yield return snap("324-tuner-side", 1.5f);
            Save.minute = 22 * 60;
            MyCar.SetLights(true);
            Cam(BayAt + new Vector3(0, 0.4f, 0), 160, 8, 6.5f);
            yield return snap("325-tuner-night", 2.5f);
            MyCar.SetLights(false);
            Save.minute = 13 * 60;
            // The service fleet, remodeled: cruiser, taxi, van, box truck and the Phantom, side by side.
            var row = new GameObject("Fleet shot");
            var kits = new[] { "police", "taxi", "van", "delivery", "race" };
            var at = BayAt + new Vector3(0, 0, 9);
            for (int i = 0; i < kits.Length; i++)
                Catalog.Spawn(row.transform, new[] { kits[i] }, at + new Vector3((i - 2) * 3.4f, 0, 0), 200, kits[i] == "delivery" ? new Vector3(2.3f, 0, 5.4f) : kits[i] == "van" ? new Vector3(2.1f, 0, 5f) : new Vector3(2.0f, 0, 4.4f), true, kits[i]);
            Cam(at + new Vector3(0, 0.8f, 0), 200, 14, 15f);
            yield return snap("326-fleet", 2.5f);
            Cam(at + new Vector3(6.8f, 0.6f, 0), 230, 10, 7f);
            yield return snap("327-phantom", 1.5f);
            Cam(at + new Vector3(-6.8f, 0.6f, 0), 160, 10, 7f);
            yield return snap("328-police", 1.5f);
            Destroy(row);
        }
    }
}
