using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PocketPet
{
    /// The deeper looks a car can have, saved with the car. Every number is a choice from the
    /// tables in LifeCustom (0 = the way it left the factory), so an old save reads as stock.
    [Serializable]
    public class CarLook
    {
        public int finish, livery, liveryColor, roof, hood, head, tail, glowMode;
        public int wheelColor, wheelSize, letters, spacer;
        public int height, camber, seats, smoke, horn, engine;
        public string plate = "", number = "";

        public CarLook Copy() => JsonUtility.FromJson<CarLook>(JsonUtility.ToJson(this));
        public string Key => JsonUtility.ToJson(this);
        public static CarLook Of(CarLook k) => k != null ? k.Copy() : new CarLook();
    }

    /// Everything the customize screen changes on one car's model: remembers the factory meshes and
    /// materials, so any choice can be undone and nothing leaks when the car goes away.
    public class CarDress : MonoBehaviour
    {
        class WheelKit { public MeshFilter Filter; public Mesh Factory, Cut; public Vector3 Home; public Transform Rim, Ink; public float RimR, Face; public string Now = ""; }

        Car car;
        readonly Dictionary<Transform, WheelKit> wheels = new Dictionary<Transform, WheelKit>();
        float lifted;
        MeshFilter body;
        MeshRenderer bodyR;
        Mesh bodyFactory, bodyCut;
        MeshFilter wing; Mesh wingFactory, wingCut;   // the factory wing, a separate piece so a new spoiler can replace it
        Material paintMat, plainMat;
        Texture2D wrap;
        string wrapKey = "", cutKey = "";
        readonly Dictionary<Renderer, Material[]> cabin = new Dictionary<Renderer, Material[]>();
        Transform plate;
        Bounds glass;
        float bodyMinZ, bodyMaxZ, bodyMinY, bodyMaxY, bodyW, roofZ0, roofZ1;
        bool hasRoof, measured;

        public static CarDress On(Car c)
        {
            var d = c.GetComponent<CarDress>();
            if (d == null) { d = c.gameObject.AddComponent<CarDress>(); d.car = c; }
            return d;
        }

        void OnDestroy()
        {
            foreach (var w in wheels.Values) if (w.Cut != null) Destroy(w.Cut);
            if (bodyCut != null) Destroy(bodyCut);
            if (wingCut != null) Destroy(wingCut);
            if (wrap != null) Destroy(wrap);
            if (paintMat != null) Destroy(paintMat);
            if (plainMat != null) Destroy(plainMat);
        }

        static string Bare(Material m) => m == null ? "" : m.name.Split(' ')[0].Split('#')[0].Split('.')[0];

        // ---------- Stance and wheels ----------

        /// How high it sits, how far the wheels lean and stick out, and which wheels and tires are on.
        public void Shape(float height, float camber, float spacer, string rimDesign, float rimSize, string ink, Color inkColor)
        {
            var bodyT = car.Body;
            if (!Mathf.Approximately(height, lifted))
            {
                var up = bodyT.up * (height - lifted);
                var moved = new HashSet<Transform>();
                foreach (var t in bodyT.GetComponentsInChildren<Transform>(true))
                {
                    if (t == bodyT || t.name.StartsWith("Look ") || InWheel(t)) continue;
                    if (t.GetComponent<Renderer>() == null && !t.name.StartsWith("Anchor_")) continue;
                    bool ridesAlong = false;
                    for (var p = t.parent; p != null && p != bodyT; p = p.parent) if (moved.Contains(p)) { ridesAlong = true; break; }
                    if (ridesAlong) continue;
                    t.position += up; moved.Add(t);
                }
                lifted = height; measured = false;
            }
            car.SetCamber(0);          // measure the wheels standing straight
            foreach (var w in car.Wheels)
            {
                if (w == null) continue;
                if (!wheels.TryGetValue(w, out var k))
                {
                    var mf = w.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !KitLater.Readable(mf.sharedMesh)) continue;
                    k = new WheelKit { Filter = mf, Factory = mf.sharedMesh, Home = w.localPosition };
                    Measure(w, k);
                    wheels[w] = k;
                }
                w.localPosition = k.Home;
                float sx = Mathf.Sign(bodyT.InverseTransformPoint(w.position).x);
                w.position += bodyT.right * sx * spacer;
                Wheel(w, k, sx, rimDesign, rimSize, ink, inkColor);
            }
            car.SetCamber(camber);
        }

        /// How far the outer face of the rim stands from the hub, for the wheel nearest a point in the car's space.
        public float RimFace(Vector3 at)
        {
            float best = 9, face = 0.12f;
            foreach (var p in wheels)
            {
                if (p.Key == null) continue;
                float d = (car.transform.InverseTransformPoint(p.Key.position) - at).sqrMagnitude;
                if (d < best) { best = d; face = p.Value.Face; }
            }
            return face;
        }

        bool InWheel(Transform t)
        {
            for (; t != null && t != car.Body; t = t.parent) if (car.Wheels.Contains(t)) return true;
            return false;
        }

        float tireR = 0.33f;
        void Measure(Transform w, WheelKit k)
        {
            var mats = w.GetComponent<Renderer>().sharedMaterials;
            var v = k.Factory.vertices;
            var c = car.Body.InverseTransformPoint(w.position);   // the pivot is the hub
            float sx = Mathf.Sign(c.x), rim = 0, face = 0; tireR = 0;
            for (int s = 0; s < k.Factory.subMeshCount && s < mats.Length; s++)
            {
                bool isRim = Bare(mats[s]) == "Rim";
                foreach (int i in k.Factory.GetTriangles(s))
                {
                    var p = car.Body.InverseTransformPoint(w.TransformPoint(v[i])) - c;
                    float r = new Vector2(p.y, p.z).magnitude;
                    tireR = Mathf.Max(tireR, r);
                    if (isRim) { rim = Mathf.Max(rim, r); face = Mathf.Max(face, p.x * sx); }
                }
            }
            k.RimR = rim > 0.05f ? rim / 1.02f : tireR * 0.72f;
            k.Face = face > 0.01f ? face : 0.12f;
        }

        void Wheel(Transform w, WheelKit k, float sx, string design, float size, string ink, Color inkColor)
        {
            string key = design + size + ink + ColorUtility.ToHtmlStringRGB(inkColor);
            if (k.Now == key) return;
            k.Now = key;
            if (k.Rim != null) { Destroy(k.Rim.gameObject); k.Rim = null; }
            if (k.Ink != null) { Destroy(k.Ink.gameObject); k.Ink = null; }
            if (k.Cut != null) { Destroy(k.Cut); k.Cut = null; }
            k.Filter.sharedMesh = k.Factory;
            float rr = Mathf.Min(k.RimR * size, tireR * (string.IsNullOrEmpty(ink) ? 0.87f : 0.8f));   // lettering needs a taller sidewall
            bool resized = Mathf.Abs(rr - k.RimR) > 0.002f;
            var mats = w.GetComponent<Renderer>().sharedMaterials;
            var center = w.position;
            Vector3 outward = car.Body.right * sx, up = car.Body.up;
            if (design != null || resized)
            {
                var m = MeshPack.Copy(k.Factory);
                if (design != null)
                {
                    for (int s = 0; s < m.subMeshCount && s < mats.Length; s++)
                    {
                        string n = Bare(mats[s]);
                        if (n != "Tire" && n != "Accent" && n != "Disc" && n != "Caliper") m.SetTriangles(new int[0], s);
                    }
                }
                else
                {
                    // Bigger factory wheels: grow everything inside the tire around the axle.
                    var v = m.vertices;
                    var grow = new HashSet<int>();
                    for (int s = 0; s < m.subMeshCount && s < mats.Length; s++)
                    {
                        string n = Bare(mats[s]);
                        if (n == "Tire" || n == "Accent") continue;
                        foreach (int i in m.GetTriangles(s)) grow.Add(i);
                    }
                    var axle = w.InverseTransformDirection(outward).normalized;
                    var mid = w.InverseTransformPoint(center);
                    float f = rr / k.RimR;
                    foreach (int i in grow) { var q = v[i] - mid; var along = axle * Vector3.Dot(q, axle); v[i] = mid + along * 1.04f + (q - along) * f; }
                    m.vertices = v;
                }
                k.Cut = m;
                k.Filter.sharedMesh = m;
            }
            var face = center + outward * (k.Face - 0.008f + (resized && rr > k.RimR ? 0.006f : 0));
            if (design != null) k.Rim = Bolt("Rim_" + design, "Look rim", w, face, outward, up, rr, null);
            if (!string.IsNullOrEmpty(ink))
            {
                float mid = (rr + tireR) / 2 - tireR * 0.012f;
                k.Ink = Bolt("Tire_" + ink, "Look tire ink", w, face + outward * 0.016f, outward, up, mid, Shapes.Mat(inkColor, 0.2f));
            }
        }

        static GameObject rimPack;
        static Transform Bolt(string part, string name, Transform w, Vector3 at, Vector3 outward, Vector3 up, float radius, Material m)
        {
            if (rimPack == null) rimPack = Resources.Load<GameObject>("Packs/Vehicles/bl-rims");
            var src = rimPack != null ? BlenderCar.Part(rimPack.transform, part) : null;
            if (src == null) return null;
            var t = Instantiate(src.gameObject).transform;
            t.name = name;
            var turn = t.rotation; var own = t.lossyScale;
            t.SetParent(w, true);
            t.SetPositionAndRotation(at, Quaternion.LookRotation(outward, up) * turn);
            float s = w.lossyScale.x;
            t.localScale = new Vector3(own.x * radius / s, own.y * radius / s, own.z / s);
            var r = t.GetComponent<Renderer>();
            if (m != null) r.sharedMaterial = m; else BlenderCar.SetPaint(t.gameObject, null);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // ---------- Paint, finish and wraps ----------

        public class PaintJob
        {
            public Color Paint, Second, Roof, Hood;
            public bool RoofOn, HoodOn, RoofCarbon, HoodCarbon;
            public float Smooth = 0.82f, Metal = 0.55f;
            public int Flip;           // 0 none, 1 pearl, 2 two-tone color shift, 3 full rainbow
            public int Livery;
            public string Number = "";
        }

        bool FindBody()
        {
            if (body != null) return true;
            foreach (var mf in car.Body.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name == "Body" && mf.sharedMesh != null && KitLater.Readable(mf.sharedMesh)) { body = mf; break; }
            if (body == null) return false;
            bodyR = body.GetComponent<MeshRenderer>();
            bodyFactory = body.sharedMesh;
            var w = BlenderCar.Part(car.Body, "StockWing");
            wing = w != null ? w.GetComponent<MeshFilter>() : null;
            if (wing != null && (wing.sharedMesh == null || !KitLater.Readable(wing.sharedMesh))) wing = null;
            if (wing != null) wingFactory = wing.sharedMesh;
            return true;
        }

        /// The car's outline: where the roof, the glass and the nose are.
        void MeasureBody()
        {
            if (measured) return;
            measured = true;
            var t = body.transform;
            var v = bodyFactory.vertices; var n = bodyFactory.normals;
            bodyMinZ = bodyMinY = 99; bodyMaxZ = bodyMaxY = -99; bodyW = 0;
            var paint = new HashSet<int>();
            var mats = bodyR.sharedMaterials;
            for (int s = 0; s < bodyFactory.subMeshCount && s < mats.Length; s++) if (Bare(mats[s]) == "Paint") foreach (int i in bodyFactory.GetTriangles(s)) paint.Add(i);
            foreach (int i in paint)
            {
                var p = car.Body.InverseTransformPoint(t.TransformPoint(v[i]));
                bodyMinZ = Mathf.Min(bodyMinZ, p.z); bodyMaxZ = Mathf.Max(bodyMaxZ, p.z); bodyMinY = Mathf.Min(bodyMinY, p.y); bodyMaxY = Mathf.Max(bodyMaxY, p.y); bodyW = Mathf.Max(bodyW, Mathf.Abs(p.x));
            }
            glass = new Bounds(new Vector3(0, bodyMaxY - 0.2f, 0), new Vector3(1, 0.4f, 1.6f));
            var g = BlenderCar.Part(car.Body, "Glass");
            var gm = g != null ? g.GetComponent<MeshFilter>() : null;
            if (gm != null && gm.sharedMesh != null && KitLater.Readable(gm.sharedMesh))
            {
                bool first = true;
                foreach (var q in gm.sharedMesh.vertices) { var p = car.Body.InverseTransformPoint(g.TransformPoint(q)); if (first) { glass = new Bounds(p, Vector3.zero); first = false; } else glass.Encapsulate(p); }
            }
            roofZ0 = 99; roofZ1 = -99;
            foreach (int i in paint)
            {
                var p = car.Body.InverseTransformPoint(t.TransformPoint(v[i]));
                if (p.y < glass.max.y - 0.05f || car.Body.InverseTransformDirection(t.TransformDirection(n[i])).y < 0.8f || Mathf.Abs(p.x) > 0.45f) continue;
                roofZ0 = Mathf.Min(roofZ0, p.z); roofZ1 = Mathf.Max(roofZ1, p.z);
            }
            hasRoof = roofZ1 - roofZ0 > 0.3f;
        }

        public bool HasRoof { get { if (!FindBody()) return false; MeasureBody(); return hasRoof; } }

        public void Paint(PaintJob j)
        {
            if (!FindBody()) return;
            MeasureBody();
            bool wrapped = j.Livery > 0 || (j.RoofOn && hasRoof) || j.HoodOn;
            bool flip = j.Flip > 0 && !wrapped;
            string cut = wrapped ? "wrap" + (j.Livery > 0) + lifted.ToString("0.000") : flip ? "flip" : "";
            if (cut != cutKey)
            {
                cutKey = cut;
                if (bodyCut != null) Destroy(bodyCut);
                bodyCut = wrapped ? Unfold(j.Livery > 0) : flip ? ByNormal(body, bodyFactory) : null;
                body.sharedMesh = bodyCut != null ? bodyCut : bodyFactory;
                if (wing != null)
                {
                    if (wingCut != null) Destroy(wingCut);
                    wingCut = flip ? ByNormal(wing, wingFactory) : null;
                    wing.sharedMesh = wingCut != null ? wingCut : wingFactory;
                }
            }
            string tex = wrapped ? "w" + ColorUtility.ToHtmlStringRGB(j.Paint) + ColorUtility.ToHtmlStringRGB(j.Second) + j.Livery + j.Number + j.RoofOn + j.RoofCarbon + ColorUtility.ToHtmlStringRGB(j.Roof) + j.HoodOn + j.HoodCarbon + ColorUtility.ToHtmlStringRGB(j.Hood)
                : flip ? "f" + j.Flip + ColorUtility.ToHtmlStringRGB(j.Paint) : "";
            if (tex != wrapKey)
            {
                wrapKey = tex;
                if (wrap != null) Destroy(wrap);
                wrap = wrapped ? DrawWrap(j) : flip ? DrawFlip(j) : null;
            }
            // Body panels wear the wrap; mirrors, bumper lips and wings wear the same paint without it (color shift covers the wing too).
            if (paintMat != null) Destroy(paintMat);
            if (plainMat != null) Destroy(plainMat);
            plainMat = Coat(j.Paint, j);
            paintMat = Coat(wrap != null ? Color.white : j.Paint, j);
            if (wrap != null && paintMat.HasProperty("_BaseMap")) paintMat.SetTexture("_BaseMap", wrap);
            foreach (var r in car.Body.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == null || Bare(mats[i]) == "Paint") { mats[i] = r == bodyR || (flip && wing != null && r.transform == wing.transform) ? paintMat : plainMat; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
            shift = flip ? j.Flip : 0;
        }

        static Material Coat(Color c, PaintJob j)
        {
            var m = new Material(Shapes.Mat(c, j.Smooth)) { name = "Paint" };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", j.Metal);
            return m;
        }

        // Color-shift paint slides through its colors as you walk or drive around the car.
        int shift;
        void LateUpdate()
        {
            using var part = FrameParts.In("car paint");
            if (shift == 0 || paintMat == null) return;
            var cam = Camera.main; if (cam == null) return;
            var to = car.Body.InverseTransformDirection((cam.transform.position - car.transform.position).normalized);
            float k = Mathf.Atan2(to.x, to.z) / Mathf.PI * 0.35f + to.y * 0.5f;
            paintMat.SetTextureOffset("_BaseMap", new Vector2(k, 0));
        }

        /// Texture coordinates from which way each bit of the body faces.
        Mesh ByNormal(MeshFilter part, Mesh factory)
        {
            var m = Instantiate(factory);
            var n = m.normals; var uv = new Vector2[n.Length];
            for (int i = 0; i < n.Length; i++)
            {
                var d = car.Body.InverseTransformDirection(part.transform.TransformDirection(n[i])).normalized;
                uv[i] = new Vector2(d.y * 0.32f + d.z * 0.22f + Mathf.Abs(d.x) * 0.12f, 0.5f);
            }
            m.uv = uv;
            return m;
        }

        Texture2D DrawFlip(PaintJob j)
        {
            const int N = 256;
            var t = new Texture2D(N, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            Color.RGBToHSV(j.Paint, out float h, out float s, out float v);
            var px = new Color[N * 2];
            for (int i = 0; i < N; i++)
            {
                float a = 0.5f - 0.5f * Mathf.Cos(i * 2 * Mathf.PI / N);   // out and back, so it never jumps
                Color c = j.Flip == 1 ? Color.Lerp(j.Paint, Color.Lerp(Color.HSVToRGB(Mathf.Repeat(h + 0.08f, 1), s * 0.6f, 1), Color.white, 0.35f), a * 0.55f)
                    : j.Flip == 2 ? Color.HSVToRGB(Mathf.Repeat(h + a * 0.38f, 1), Mathf.Max(s, 0.75f), Mathf.Max(v, 0.55f))
                    : Color.HSVToRGB(i / (float)N, 0.72f, 0.95f);
                px[i] = px[N + i] = c;
            }
            t.SetPixels(px); t.Apply(false);
            return t;
        }

        // The wrap is one picture: right side, left side, then the car from above (which also runs down the nose and tail).
        const int Size = 1024, SideRows = 300, TopRow = 600;

        Mesh Unfold(bool overStripes)
        {
            var t = body.transform;
            var mats = bodyR.sharedMaterials;
            var v = bodyFactory.vertices; var n = bodyFactory.normals;
            int count = v.Length;
            var at = new Vector3[count];
            for (int i = 0; i < count; i++) at[i] = car.Body.InverseTransformPoint(t.TransformPoint(v[i]));
            var nv = new List<Vector3>(v); var nn = new List<Vector3>(n);
            var uv = new List<Vector2>(new Vector2[count]);
            var seen = new Dictionary<int, int>();
            var used = new bool[count];
            float L = bodyMaxZ - bodyMinZ, H = bodyMaxY - bodyMinY, W = bodyW * 2;
            int Vert(int i, int region)
            {
                int key = i * 3 + region;
                if (seen.TryGetValue(key, out int at0)) return at0;
                int k = i;
                if (used[i]) { k = nv.Count; nv.Add(v[i]); nn.Add(n[i]); uv.Add(default); }
                used[i] = true;
                float u = Mathf.Clamp01((at[i].z - bodyMinZ) / L);
                float y = region < 2 ? (region * SideRows + 2 + Mathf.Clamp01((at[i].y - bodyMinY) / H) * (SideRows - 4)) / Size
                    : (TopRow + 2 + Mathf.Clamp01((at[i].x + bodyW) / W) * (Size - TopRow - 4)) / Size;
                uv[k] = new Vector2(u, y);
                seen[key] = k;
                return k;
            }
            int paintSub = -1;
            for (int s = 0; s < bodyFactory.subMeshCount && s < mats.Length; s++) if (Bare(mats[s]) == "Paint") { paintSub = s; break; }
            var skin = new List<int>();
            var m = MeshPack.Copy(bodyFactory);
            for (int s = 0; s < bodyFactory.subMeshCount && s < mats.Length; s++)
            {
                string b = Bare(mats[s]);
                bool stripes = overStripes && (b == "Stripe" || b == "StripeDark");
                if (b != "Paint" && !stripes) continue;
                var tris = bodyFactory.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = at[tris[i]], fn = Vector3.Cross(at[tris[i + 1]] - a, at[tris[i + 2]] - a).normalized;
                    int region = Mathf.Abs(fn.x) > 0.68f ? (a.x > 0 ? 0 : 1) : 2;
                    skin.Add(Vert(tris[i], region)); skin.Add(Vert(tris[i + 1], region)); skin.Add(Vert(tris[i + 2], region));
                }
                if (s != paintSub) m.SetTriangles(new int[0], s);
            }
            if (paintSub < 0) return m;
            var keep = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++) keep.Add(s == paintSub ? null : m.GetTriangles(s));
            m.Clear();
            m.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(nv); m.SetNormals(nn); m.SetUVs(0, uv);
            m.subMeshCount = keep.Count;
            for (int s = 0; s < keep.Count; s++) { if (s == paintSub) m.SetTriangles(skin, s); else m.SetTriangles(keep[s], s); }
            m.RecalculateBounds();
            return m;
        }

        Texture2D DrawWrap(PaintJob j)
        {
            var px = new Color32[Size * Size];
            float L = bodyMaxZ - bodyMinZ, H = bodyMaxY - bodyMinY, W = bodyW * 2;
            float pillar = glass.min.y + 0.03f - bodyMinY, gz0 = glass.min.z, gz1 = glass.max.z;
            float hood0 = gz1 + 0.05f, hood1 = bodyMaxZ - 0.16f, hoodW = W * 0.36f, minZ = bodyMinZ, r0 = roofZ0, r1 = roofZ1;
            bool roof = j.RoofOn && hasRoof;
            var art = new Livery(j.Livery, j.Paint, j.Second, j.Number, L, H, W);
            Parallel.For(0, Size, row =>
            {
                int region = row < SideRows ? 0 : row < TopRow ? 1 : 2;
                float q = region < 2 ? Mathf.Clamp01((row - region * SideRows - 2f) / (SideRows - 4)) * H : (Mathf.Clamp01((row - TopRow - 2f) / (Size - TopRow - 4)) - 0.5f) * W;
                for (int i = 0; i < Size; i++)
                {
                    float z = (i + 0.5f) / Size * L, nose = L - z, wz = z + minZ;
                    Color c = art.At(region, nose, q);
                    if (region < 2) { if (roof && q > pillar && wz > gz0 - 0.1f && wz < gz1 + 0.05f) c = j.RoofCarbon ? Livery.Weave(nose, q) : j.Roof; }
                    else
                    {
                        if (roof && wz > r0 - 0.04f && wz < r1 + 0.04f) c = j.RoofCarbon ? Livery.Weave(nose, q) : j.Roof;
                        if (j.HoodOn && wz > hood0 && wz < hood1 && Mathf.Abs(q) < hoodW - 0.06f * Mathf.Max(0, (wz - hood0) / (hood1 - hood0))) c = j.HoodCarbon ? Livery.Weave(nose, q) : j.Hood;
                    }
                    px[row * Size + i] = c;
                }
            });
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        // ---------- Cabin and plate ----------

        public void Seats(Color? seat, Color? trim)
        {
            foreach (var r in car.Body.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != "Interior") continue;
                if (!cabin.TryGetValue(r, out var was)) { if (seat == null) continue; cabin[r] = was = r.sharedMaterials; }
                var mats = (Material[])was.Clone();
                if (seat.HasValue)
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string b = Bare(mats[i]);
                        if (b == "Seat") mats[i] = Shapes.Mat(seat.Value, 0.35f);
                        else if (b == "SeatAccent") mats[i] = Shapes.Mat(trim ?? seat.Value * 0.7f, 0.35f);
                    }
                r.sharedMaterials = mats;
            }
        }

        public bool HasPlate => FindPlate() != null;
        Transform FindPlate() => BlenderCar.Part(car.Body, "Anchor_Plate");

        public void Plate(string text)
        {
            if (plate != null) { plate.gameObject.SetActive(false); Destroy(plate.gameObject); plate = null; }
            var a = FindPlate();
            if (a == null || string.IsNullOrEmpty(text)) return;
            plate = new GameObject("Look plate").transform;
            plate.SetParent(car.Body, false);
            plate.SetPositionAndRotation(a.position - car.Body.forward * 0.02f, car.Body.rotation);
            Shapes.RoundedBox(plate, Vector3.zero, new Vector3(0.40f, 0.14f, 0.012f), Shapes.Mat(Shapes.Hex("#F1F2F4"), 0.5f), "Look plate board", false, 0.012f).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var canvas = new GameObject("Look plate text", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvas.transform;
            rt.SetParent(plate, false);
            rt.sizeDelta = new Vector2(400, 140); rt.localScale = Vector3.one * 0.001f; rt.localPosition = new Vector3(0, 0, -0.0085f);
            var l = Ui.Label("Plate", rt, text, Mathf.Min(96, Mathf.RoundToInt(372 / (text.Length * 0.68f))), Shapes.Hex("#16307A"), true);
            Ui.Stretch(l.rectTransform, 14, 14, 8, 8);
            l.horizontalOverflow = HorizontalWrapMode.Overflow; l.verticalOverflow = VerticalWrapMode.Overflow;   // always one line
        }
    }

    /// Wrap designs, worked out in meters on the car so edges stay sharp: nose = distance back from
    /// the nose, q = height off the sill on the sides, or distance from the center line on top.
    public class Livery
    {
        readonly int kind; readonly Color a, b, dark, light; readonly string number; readonly float L, H, W;

        public static readonly string[] Names = { "None", "Le Mans stripes", "Offset stripe", "Hockey stripe", "Two-tone", "Race number", "Endurance racer", "Hot rod flames", "Woodland camo", "Digital camo", "Tiger", "Carbon wrap", "Checkered fade", "Paint splatter", "Heritage tri-stripe", "Lightning", "Sakura", "Hex tech", "Slash", "Galaxy" };
        public static readonly int[] Cost = { 0, 900, 700, 600, 1100, 800, 2400, 2200, 1900, 2100, 2000, 3800, 1500, 1700, 1300, 1600, 2300, 2500, 1200, 3200 };

        public Livery(int kind, Color paint, Color second, string number, float l, float h, float w)
        {
            this.kind = kind; a = paint; b = second; this.number = string.IsNullOrEmpty(number) ? "23" : number; L = l; H = h; W = w;
            dark = Color.Lerp(paint, Color.black, 0.45f); light = Color.Lerp(paint, second, 0.45f);
            dark.a = light.a = a.a = b.a = 1;
        }

        const float Soft = 0.004f;
        static float In(float d) => Mathf.Clamp01(0.5f - d / (2 * Soft));            // 1 inside, 0 outside, a hair of blur on the edge
        static float Band(float x, float lo, float hi) => In(Mathf.Max(lo - x, x - hi));
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974711); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; } }
        static float Noise(float x, float y, int s)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = Smooth(x - ix), fy = Smooth(y - iy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy, s), Hash(ix + 1, iy, s), fx), Mathf.Lerp(Hash(ix, iy + 1, s), Hash(ix + 1, iy + 1, s), fx), fy);
        }
        static float Rough(float x, float y, int s) => Noise(x, y, s) * 0.6f + Noise(x * 2.1f, y * 2.1f, s + 7) * 0.28f + Noise(x * 4.3f, y * 4.3f, s + 13) * 0.12f;

        static readonly Color WeaveA = new Color(0.085f, 0.09f, 0.1f), WeaveB = new Color(0.2f, 0.21f, 0.235f);
        public static Color Weave(float x, float y)
        {
            const float S = 0.02f;
            int i = (int)Math.Floor(x / S), k = (int)Math.Floor(y / S);
            float u = x / S - i, v = y / S - k;
            bool over = (((i + k) % 4) + 4) % 4 < 2;
            float sheen = over ? 1 - Mathf.Abs(u * 2 - 1) : 1 - Mathf.Abs(v * 2 - 1);
            return Color.Lerp(WeaveA, WeaveB, over ? 0.35f + 0.65f * sheen : 0.25f * sheen);
        }

        // Digits as strokes in a box 0.6 wide and 1 tall.
        static readonly Vector2[][] Digits =
        {
            new[] { P(.08f, .1f), P(.08f, .9f), P(.52f, .9f), P(.52f, .1f), P(.08f, .1f) }, new[] { P(.14f, .74f), P(.34f, .92f), P(.34f, .08f) },
            new[] { P(.08f, .78f), P(.18f, .92f), P(.44f, .92f), P(.52f, .8f), P(.5f, .6f), P(.08f, .08f), P(.54f, .08f) }, new[] { P(.08f, .92f), P(.52f, .92f), P(.28f, .56f), P(.52f, .46f), P(.52f, .16f), P(.42f, .08f), P(.08f, .08f) },
            new[] { P(.42f, .08f), P(.42f, .92f), P(.06f, .32f), P(.56f, .32f) }, new[] { P(.52f, .92f), P(.1f, .92f), P(.1f, .54f), P(.44f, .56f), P(.53f, .44f), P(.52f, .16f), P(.42f, .08f), P(.08f, .08f) },
            new[] { P(.46f, .92f), P(.2f, .92f), P(.08f, .7f), P(.08f, .08f), P(.52f, .08f), P(.52f, .5f), P(.08f, .5f) }, new[] { P(.06f, .92f), P(.54f, .92f), P(.24f, .08f) },
            new[] { P(.1f, .08f), P(.1f, .92f), P(.5f, .92f), P(.5f, .5f), P(.1f, .5f), P(.1f, .08f), P(.5f, .08f), P(.5f, .5f) }, new[] { P(.14f, .08f), P(.4f, .08f), P(.52f, .3f), P(.52f, .92f), P(.08f, .92f), P(.08f, .5f), P(.52f, .5f) },
        };
        static Vector2 P(float x, float y) => new Vector2(x, y);
        static float Seg(Vector2 p, Vector2 u, Vector2 v) { var d = v - u; float t = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); return (p - u - d * t).magnitude; }

        /// How far a point is from the number, drawn size tall around the middle.
        float NumberAt(float x, float y, float size)
        {
            float w = number.Length * 0.7f - 0.1f, best = 9;
            float px = x / size + w / 2, py = y / size + 0.5f;
            for (int k = 0; k < number.Length; k++)
            {
                int n = number[k] - '0'; if (n < 0 || n > 9) continue;
                var p = new Vector2(px - k * 0.7f, py);
                if (p.x < -0.2f || p.x > 0.8f) continue;
                var s = Digits[n];
                for (int i = 0; i + 1 < s.Length; i++) best = Mathf.Min(best, Seg(p, s[i], s[i + 1]));
            }
            return (best - 0.075f) * size;
        }

        Color Roundel(Color c, int region, float nose, float q, float at, float center, float r)
        {
            float dx = nose - at, dy = q - center;
            float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
            if (d > 0.03f) return c;
            c = Color.Lerp(c, Color.black, In(d - 0.014f));
            c = Color.Lerp(c, Color.white, In(d));
            // Reads the right way round: forward is to the right on the right side, to the left on the left; from the front on the hood.
            float nx = region == 0 ? -dx : region == 1 ? dx : -dy, ny = region == 2 ? -dx : dy;
            return Color.Lerp(c, Color.black, In(NumberAt(nx, ny, r * 1.15f)));
        }

        public Color At(int region, float nose, float q)
        {
            bool side = region < 2;
            float x = Mathf.Abs(q);
            Color c = a;
            switch (kind)
            {
                case 1: return side ? a : Color.Lerp(a, b, Band(x, 0.07f, 0.3f));
                case 2: return side ? a : Color.Lerp(a, b, Mathf.Max(Band(q, 0.2f, 0.52f), Band(q, 0.56f, 0.6f)));
                case 3:
                    if (!side) return a;
                    { float lo = H * 0.46f, w = 0.03f + 0.13f * Smooth((nose - L * 0.45f) / (L * 0.5f)); return Color.Lerp(a, b, Mathf.Max(Band(q, lo, lo + w) * In(0.45f - nose), Band(q, lo - 0.045f, lo - 0.025f) * In(0.45f - nose))); }
                case 4: return side ? Color.Lerp(Color.Lerp(a, b, In(q - H * 0.44f)), Color.Lerp(b, Color.white, 0.5f), Band(q, H * 0.44f + 0.015f, H * 0.44f + 0.035f)) : a;
                case 5: return side ? Roundel(a, region, nose, q, L * 0.52f, H * 0.37f, 0.2f) : Roundel(a, region, nose, q, L * 0.17f, 0, 0.27f);
                case 6:
                    if (side)
                    {
                        float mid = H * 0.36f + 0.1f * Smooth((nose - 0.3f) / (L * 0.8f)), hw = 0.1f + 0.05f * Smooth(nose / L);
                        c = Color.Lerp(c, Color.Lerp(b, Color.black, 0.65f), Band(q, mid - hw - 0.03f, mid + hw + 0.03f)); c = Color.Lerp(c, b, Band(q, mid - hw, mid + hw));
                        return Roundel(c, region, nose, q, L * 0.5f, H * 0.37f, 0.2f);
                    }
                    c = Color.Lerp(c, Color.Lerp(b, Color.black, 0.65f), Band(x, 0, 0.31f)); c = Color.Lerp(c, b, Band(x, 0, 0.28f));
                    return Roundel(c, region, nose, q, L * 0.16f, 0, 0.24f);
                case 7:
                {
                    // Tongues of fire licking back from the nose: each layer reaches a little less far.
                    float t = side ? q * 7.5f : (x + 0.1f) * 6.2f;
                    float bend = Mathf.Sin(nose * 3.4f + t * 0.4f) * 0.45f;
                    float cell = t + bend; int k = (int)Math.Floor(cell); float f = Mathf.Abs(cell - k - 0.5f) * 2;
                    float reach = (0.95f + 0.95f * Hash(k, side ? 3 : 5, 1)) * (1 - f * f * 0.72f);
                    Color red = new Color(0.78f, 0.08f, 0.04f), org = new Color(1f, 0.42f, 0.04f), yel = new Color(1f, 0.85f, 0.2f);
                    c = Color.Lerp(c, red, In((nose - reach) * 0.5f)); c = Color.Lerp(c, org, In((nose - reach * 0.86f) * 0.5f));
                    return Color.Lerp(c, yel, Smooth((reach * 0.72f - nose) * 2.2f));
                }
                case 8:
                {
                    float u = nose * 2.1f, v = (side ? q : q + 9) * 2.6f; float n1 = Rough(u, v, 11), n2 = Rough(u + 5, v + 3, 29), n3 = Rough(u + 11, v, 43);
                    if (n1 > 0.55f) c = light; if (n2 > 0.58f) c = b; if (n3 > 0.62f) c = dark; return c;
                }
                case 9:
                {
                    const float S = 0.035f; float u = (float)Math.Floor(nose / S) * S * 2.6f, v = (float)Math.Floor((side ? q : q + 9) / S) * S * 3.2f;
                    float n1 = Rough(u, v, 5), n2 = Rough(u + 3, v + 8, 17), n3 = Rough(u * 1.4f + 9, v * 1.4f, 31);
                    if (n1 > 0.54f) c = light; if (n2 > 0.57f) c = b; if (n3 > 0.62f) c = dark; return c;
                }
                case 10:
                {
                    float t = nose * 5.2f + Rough(nose * 1.6f, (side ? q : x) * 3, 9) * 2.6f, w = side ? Mathf.Sin(Mathf.Clamp01(q / H) * Mathf.PI) : 1 - Mathf.Clamp01(x / (W * 0.5f)) * 0.5f;
                    float f = Mathf.Abs(t - (float)Math.Floor(t) - 0.5f) * 2;
                    return Color.Lerp(a, b, In((f - 0.52f * w) * 0.1f));
                }
                case 11: return Weave(nose, q);
                case 12:
                {
                    const float S = 0.13f; int i = (int)Math.Floor(nose / S), k = (int)Math.Floor((side ? q : q + 9.1f) / S);
                    float fade = Mathf.Clamp01((nose - L * 0.45f) / (L * 0.4f)); if (((i + k) & 1) == 0) return a;
                    float du = Mathf.Abs(nose / S - i - 0.5f) * 2, dv = Mathf.Abs((side ? q : q + 9.1f) / S - k - 0.5f) * 2;
                    return Color.Lerp(a, b, In((Mathf.Max(du, dv) - fade * 1.02f) * S * 0.5f));
                }
                case 13:
                {
                    float qq = side ? q : q + 4;
                    float blob = Splat(nose, qq, 0.42f, 3), blob2 = Splat(nose + 3, qq, 0.2f, 8);
                    c = Color.Lerp(c, b, In(blob)); return Color.Lerp(c, light, In(blob2));
                }
                case 14:
                {
                    Color s1 = new Color(0.36f, 0.72f, 0.92f), s2 = new Color(0.07f, 0.13f, 0.38f), s3 = new Color(0.84f, 0.09f, 0.13f);
                    float t = side ? q - H * 0.33f - 0.12f * Smooth((nose - L * 0.3f) / (L * 0.6f)) : q - 0.1f;
                    c = Color.Lerp(c, s1, Band(t, 0, 0.075f)); c = Color.Lerp(c, s2, Band(t, 0.085f, 0.16f)); return Color.Lerp(c, s3, Band(t, 0.17f, 0.245f));
                }
                case 15:
                {
                    float t = nose * 1.7f, k = t - (float)Math.Floor(t), zig = (k < 0.55f ? k / 0.55f : 1 - (k - 0.55f) / 0.45f) * 0.2f;
                    float mid = side ? H * 0.34f + zig : zig - 0.1f, w = 0.035f + 0.05f * Smooth(1 - nose / L);
                    float y = side ? q : q;
                    c = Color.Lerp(c, Color.Lerp(b, Color.white, 0.6f), Band(y, mid - w - 0.016f, mid + w + 0.016f)); return Color.Lerp(c, b, Band(y, mid - w, mid + w));
                }
                case 16:
                {
                    // Cherry blossoms drifting back along the car, five petals each.
                    float d = Petals(nose, side ? q : q + 5, 0.34f, 2, out float heart);
                    float fade = Mathf.Clamp01((nose - L * 0.08f) / (L * 0.3f));
                    c = Color.Lerp(a, dark, 0.35f * Smooth((nose - L * 0.4f) / (L * 0.5f)));
                    c = Color.Lerp(c, Color.Lerp(new Color(1f, 0.62f, 0.77f), new Color(1f, 0.9f, 0.94f), Mathf.Clamp01(-d * 16)), In(d) * (fade > 0.2f ? 1 : 0));
                    return Color.Lerp(c, new Color(0.86f, 0.16f, 0.36f), In(heart) * (fade > 0.2f ? 1 : 0));
                }
                case 17:
                {
                    float S = 0.15f, px = nose / S, py = (side ? q : q + 6) / S * 1.1547f; int rowI = (int)Math.Floor(py); float ox = (rowI & 1) * 0.5f;
                    float bx = px - ox - (float)Math.Floor(px - ox) - 0.5f, by = py - rowI - 0.5f;
                    float hx = Mathf.Max(Mathf.Abs(bx), Mathf.Abs(bx) * 0.5f + Mathf.Abs(by) * 0.75f);
                    float on = Hash((int)Math.Floor(px - ox), rowI, side ? 4 : 6), grow = Smooth((nose - L * 0.15f) / (L * 0.8f));
                    c = Color.Lerp(a, on < grow * 0.75f ? (on < grow * 0.35f ? b : light) : a, In((hx - 0.45f) * S));
                    return c;
                }
                case 18:
                {
                    float t = nose - (side ? q * 0.9f : x * 0.7f + 0.2f);
                    c = Color.Lerp(c, b, In(L * 0.56f - t)); c = Color.Lerp(c, Color.Lerp(b, Color.white, 0.7f), Band(t, L * 0.56f - 0.1f, L * 0.56f - 0.05f)); return Color.Lerp(c, b, Band(t, L * 0.56f - 0.2f, L * 0.56f - 0.16f));
                }
                case 19:
                {
                    float qq = side ? q : q + 7; float n = Rough(nose * 1.3f, qq * 1.6f, 3), m = Rough(nose * 1.1f + 7, qq * 1.4f + 2, 21);
                    c = Color.Lerp(new Color(0.02f, 0.02f, 0.07f), new Color(0.36f, 0.1f, 0.62f), Smooth((n - 0.38f) * 3)); c = Color.Lerp(c, new Color(0.08f, 0.5f, 0.86f), Smooth((m - 0.5f) * 3.4f) * 0.8f); c = Color.Lerp(c, new Color(1f, 0.45f, 0.75f), Smooth((n * m - 0.33f) * 6) * 0.8f);
                    const float S = 0.045f; int i = (int)Math.Floor(nose / S), k = (int)Math.Floor(qq / S);
                    if (Hash(i, k, 77) > 0.8f) { float dx = nose / S - i - 0.2f - 0.6f * Hash(i, k, 78), dy = qq / S - k - 0.2f - 0.6f * Hash(i, k, 79); float r = 0.05f + 0.12f * Hash(i, k, 80); c = Color.Lerp(c, Color.white, Mathf.Clamp01((r - Mathf.Sqrt(dx * dx + dy * dy)) * 9)); }
                    return c;
                }
            }
            return c;
        }

        static float Splat(float x, float y, float cell, int seed)
        {
            int ix = (int)Math.Floor(x / cell), iy = (int)Math.Floor(y / cell); float best = 9;
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++)
                {
                    float cx = (ix + i + Hash(ix + i, iy + k, seed)) * cell, cy = (iy + k + Hash(ix + i, iy + k, seed + 1)) * cell, r = cell * (0.08f + 0.26f * Hash(ix + i, iy + k, seed + 2));
                    float dx = x - cx, dy = y - cy, ang = Mathf.Atan2(dy, dx), wob = 1 + 0.28f * Mathf.Sin(ang * 7 + ix) + 0.2f * Mathf.Sin(ang * 11 + iy * 2);
                    best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy) - r * wob);
                }
            return best;
        }

        static float Petals(float x, float y, float cell, int seed, out float heart)
        {
            int ix = (int)Math.Floor(x / cell), iy = (int)Math.Floor(y / cell); float best = 9; heart = 9;
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++)
                {
                    float cx = (ix + i + 0.2f + 0.6f * Hash(ix + i, iy + k, seed)) * cell, cy = (iy + k + 0.2f + 0.6f * Hash(ix + i, iy + k, seed + 1)) * cell, r = cell * (0.12f + 0.26f * Hash(ix + i, iy + k, seed + 2));
                    float dx = x - cx, dy = y - cy, ang = Mathf.Atan2(dy, dx) + ix * 1.7f + iy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = r * (0.62f + 0.38f * Mathf.Abs(Mathf.Cos(ang * 2.5f)));
                    best = Mathf.Min(best, d - edge); heart = Mathf.Min(heart, d - r * 0.18f);
                }
            return best;
        }

        static readonly Dictionary<string, Sprite> swatches = new Dictionary<string, Sprite>();

        /// The shop closed: its swatches go, or every color ever tried on would stay in memory.
        public static void Forget() => Forget(swatches);
        public static void Forget(Dictionary<string, Sprite> drawn)
        {
            foreach (var s in drawn.Values) if (s != null) { UnityEngine.Object.Destroy(s.texture); UnityEngine.Object.Destroy(s); }
            drawn.Clear();
        }

        /// A rounded swatch of the design in your own colors, for its card.
        public static Sprite Swatch(int kind, Color paint, Color second, string number)
        {
            string key = kind + ColorUtility.ToHtmlStringRGB(paint) + ColorUtility.ToHtmlStringRGB(second) + number;
            if (swatches.TryGetValue(key, out var s) && s != null) return s;
            const int Wd = 224, Hi = 168;
            var art = new Livery(kind, paint, second, number, 4.5f, 1.2f, 1.9f);
            bool top = kind == 1 || kind == 2;
            var px = new Color32[Wd * Hi];
            Parallel.For(0, Hi, y =>
            {
                for (int x = 0; x < Wd; x++)
                {
                    float u = x / (float)Wd, v = y / (float)Hi;
                    Color c = top ? art.At(2, u * 1.6f, (v - 0.5f) * 1.2f) : kind == 7 ? art.At(1, u * 1.7f, v * 1.2f) : art.At(1, 1.5f + u * 1.6f, v * 1.2f);
                    float dx = Mathf.Max(0, Mathf.Abs(x - Wd / 2f) - (Wd / 2f - 22)), dy = Mathf.Max(0, Mathf.Abs(y - Hi / 2f) - (Hi / 2f - 22));
                    c = Color.Lerp(c, Color.white, 0.16f * Mathf.Clamp01(1 - Mathf.Abs(v - 0.8f) * 6));
                    c.a = Mathf.Clamp01(21.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * Wd + x] = c;
                }
            });
            var t = new Texture2D(Wd, Hi, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(false, true);
            s = Sprite.Create(t, new Rect(0, 0, Wd, Hi), new Vector2(0.5f, 0.5f), 100);
            swatches[key] = s;
            return s;
        }
    }

    /// Underglow that breathes, chases or runs through the rainbow.
    public class GlowFx : MonoBehaviour
    {
        public int Mode; public Color Tone;
        Renderer tube; Light lamp; Material own;

        public void Begin(int mode, Color tone, Renderer tubes, Light light)
        {
            Mode = mode; Tone = tone; tube = tubes; lamp = light;
            if (own == null) own = new Material(Shapes.Glow(tone));
            Shapes.SetColor(own, tone);
            if (tube != null && mode > 0) tube.sharedMaterial = own;
            enabled = mode > 0;
        }

        void Update()
        {
            using var part = FrameParts.In("car glow");
            float t = Time.time; Color c = Tone; float k = 1;
            if (Mode == 1) k = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f));
            else if (Mode == 2) k = Mathf.Repeat(t * 2.2f, 1) < 0.14f || Mathf.Abs(Mathf.Repeat(t * 2.2f, 1) - 0.28f) < 0.07f ? 1 : 0.12f;
            else c = Color.HSVToRGB(Mathf.Repeat(t * 0.18f, 1), 0.85f, 1);
            Shapes.SetColor(own, c * k);
            if (lamp != null) { lamp.color = c; lamp.intensity = 2.4f * k; }
        }

        void OnDestroy() { if (own != null) Destroy(own); }
    }
}
