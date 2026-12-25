using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A capybara built from lofted, fur-textured meshes: barrel body, deep blunt muzzle, small round
    /// ears, glossy eyes that blink, whiskers, webbed feet. It grazes with a chewing jaw, wanders on a
    /// slow diagonal gait, sits on its haunches, flops down to nap, and swims low in the pond.
    /// Babies trail their mom. Some carry a little bird or a yuzu on their head.
    public class Capybara : MonoBehaviour
    {
        enum State { Graze, Walk, Sit, Lie, Swim }

        public Vector2 PondCenter, PondSize;
        public Capybara Mom;            // babies follow her
        public Transform Player;        // they glance at you when you're close
        public Thing Spot;

        Transform body, head, jaw, earL, earR, eyeL, eyeR;
        readonly Transform[] legs = new Transform[4];   // FL, FR, RL, RR
        State state = State.Graze;
        float stateLeft, phase, blinkAt, flickAt, flickT, chew, speed, sink, sitT, lieT, headPitch, headYaw;
        Vector3 target;
        bool baby;

        static Material fur, furDark, black, nose, pink;

        // ---------- Build ----------

        public static Capybara Make(Transform parent, Vector3 at, float size, Vector2 pondCenter, Vector2 pondSize, string extra = null)
        {
            var go = new GameObject("Capybara");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            go.transform.localScale = Vector3.one * size;
            var c = go.AddComponent<Capybara>();
            c.PondCenter = pondCenter; c.PondSize = pondSize;
            c.baby = size < 0.7f;
            c.Build(extra);
            c.Pick();
            return c;
        }

        static void Materials()
        {
            if (fur != null) return;
            fur = FurMat(false);
            furDark = FurMat(true);
            black = Shapes.Mat(Shapes.Hex("#120D0A"), 0.92f);
            nose = Shapes.Mat(Shapes.Hex("#2A1C16"), 0.55f);
            pink = Shapes.Mat(Shapes.Hex("#6B4134"), 0.3f);
        }

        /// Fur: strands that run along the body (high frequency around, low along), a darker
        /// reddish back fading to a tawny belly, and a matching normal map so light catches the strands.
        static Material FurMat(bool dark)
        {
            const int W = 128, H = 256;
            var albedo = new Texture2D(W, H, TextureFormat.RGBA32, true);
            var normal = new Texture2D(W, H, TextureFormat.RGBA32, true, true);
            var height = new float[W * H];
            var back = Shapes.Hex(dark ? "#4E3220" : "#6A4529");
            var side = Shapes.Hex(dark ? "#64432B" : "#8A5E3B");
            var belly = Shapes.Hex(dark ? "#7C5A3E" : "#A9825A");
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    // Strands: stretched noise, a little wavy, plus fine grain.
                    float wave = Mathf.Sin(v * 18f + u * 6f) * 0.015f;
                    float s1 = Mathf.PerlinNoise((u + wave) * 64f, v * 5f);
                    float s2 = Mathf.PerlinNoise((u + wave) * 150f + 7.1f, v * 11f + 3.3f);
                    float grain = Hash(x, y) * 0.5f;
                    float h = s1 * 0.55f + s2 * 0.35f + grain * 0.1f;
                    height[y * W + x] = h;
                    // Around the body: u = 0.5 is the spine, 0/1 the belly.
                    float top = 1f - Mathf.Abs(u - 0.5f) * 2f;
                    var baseCol = top > 0.5f ? Color.Lerp(side, back, (top - 0.5f) * 2f) : Color.Lerp(belly, side, top * 2f);
                    float patch = Mathf.PerlinNoise(u * 5f + 11f, v * 3f);
                    var col = baseCol * (0.78f + h * 0.38f + (patch - 0.5f) * 0.12f);
                    // Grizzled tips: a few lighter hairs.
                    if (s2 > 0.72f) col = Color.Lerp(col, belly * 1.15f, 0.35f);
                    col.a = 1;
                    albedo.SetPixel(x, y, col);
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float hx = height[y * W + (x + 1) % W] - height[y * W + (x + W - 1) % W];
                    float hy = height[((y + 1) % H) * W + x] - height[((y + H - 1) % H) * W + x];
                    var n = new Vector3(-hx * 2.2f, -hy * 0.8f, 1f).normalized;
                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1));
                }
            albedo.wrapMode = normal.wrapMode = TextureWrapMode.Repeat;
            albedo.filterMode = normal.filterMode = FilterMode.Trilinear;
            albedo.anisoLevel = 2;
            albedo.Apply(true, true);
            normal.Apply(true, true);
            var m = new Material(Shapes.Mat(Color.white, 0.12f));
            m.name = dark ? "Capybara fur dark" : "Capybara fur";
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
            m.mainTexture = albedo;
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 0.7f); m.EnableKeyword("_NORMALMAP"); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
            return m;
        }

        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h & 0xFFFF) / 65535f;
        }

        /// A tube through rings (z, half width, half height, y offset, squareness). Squareness 2 is an
        /// ellipse; higher numbers square it off (the capybara's boxy muzzle). Ends are capped.
        static GameObject Loft(Transform parent, string name, Material mat, float vTile, params (float z, float a, float b, float y, float n)[] rings)
        {
            const int N = 28;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float len = rings[rings.Length - 1].z - rings[0].z;
            for (int r = 0; r < rings.Length; r++)
            {
                var g = rings[r];
                for (int i = 0; i <= N; i++)
                {
                    float th = i / (float)N * Mathf.PI * 2f;
                    float s = Mathf.Sin(th), c = Mathf.Cos(th);
                    float e = 2f / g.n;
                    float x = g.a * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e);
                    float y = -g.b * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e);
                    verts.Add(new Vector3(x, g.y + y, g.z));
                    uvs.Add(new Vector2(i / (float)N, (g.z - rings[0].z) / Mathf.Max(0.01f, len) * vTile));
                }
            }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < N; i++)
                {
                    int a = r * (N + 1) + i, b = a + N + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            // Caps.
            for (int end = 0; end < 2; end++)
            {
                var g = rings[end == 0 ? 0 : rings.Length - 1];
                int ci = verts.Count;
                verts.Add(new Vector3(0, g.y, g.z)); uvs.Add(new Vector2(0.5f, end * vTile));
                int ring = end == 0 ? 0 : (rings.Length - 1) * (N + 1);
                for (int i = 0; i < N; i++)
                {
                    if (end == 0) { tris.Add(ci); tris.Add(ring + i); tris.Add(ring + i + 1); }
                    else { tris.Add(ci); tris.Add(ring + i + 1); tris.Add(ring + i); }
                }
            }
            tris.Reverse();   // wind outward
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            // Smooth the seam where the ring wraps around.
            var nrm = mesh.normals;
            for (int r = 0; r < rings.Length; r++)
            {
                int a = r * (N + 1), b = a + N;
                var avg = (nrm[a] + nrm[b]).normalized; nrm[a] = nrm[b] = avg;
            }
            mesh.normals = nrm;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Blob(Transform p, Vector3 at, Vector3 scale, Material m, string name)
        {
            var g = Shapes.Ball(p, at, 1f, m, name);
            g.transform.localScale = scale;
            return g;
        }

        void Build(string extra)
        {
            Materials();
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);

            // Barrel body: rounded rump (no tail), deep chest, short thick neck.
            Loft(body, "Torso", fur, 2.2f,
                (-0.60f, 0.02f, 0.02f, 0.41f, 2f),
                (-0.585f, 0.11f, 0.12f, 0.41f, 2f),
                (-0.55f, 0.18f, 0.20f, 0.41f, 2.2f),
                (-0.48f, 0.235f, 0.255f, 0.415f, 2.3f),
                (-0.36f, 0.27f, 0.28f, 0.42f, 2.4f),
                (-0.18f, 0.275f, 0.285f, 0.43f, 2.4f),
                (0.02f, 0.26f, 0.275f, 0.435f, 2.3f),
                (0.18f, 0.225f, 0.25f, 0.45f, 2.2f),
                (0.30f, 0.18f, 0.215f, 0.475f, 2.2f),
                (0.40f, 0.145f, 0.18f, 0.51f, 2.1f),
                (0.46f, 0.12f, 0.15f, 0.54f, 2f));
            // Haunches and shoulders give the body its lumpy, muscly outline.
            foreach (var sx in new[] { -1f, 1f })
            {
                Blob(body, new Vector3(sx * 0.13f, 0.38f, -0.36f), new Vector3(0.22f, 0.3f, 0.34f), fur, "Haunch");
                Blob(body, new Vector3(sx * 0.11f, 0.4f, 0.2f), new Vector3(0.2f, 0.26f, 0.24f), fur, "Shoulder");
            }

            // Head, angled down from the neck.
            head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 0.56f, 0.40f);
            head.localScale = Vector3.one * (baby ? 1.3f : 1.18f);   // big blocky head; babies even more so
            Loft(head, "Skull", fur, 1.2f,
                (-0.04f, 0.05f, 0.06f, 0.0f, 2f),
                (0.00f, 0.115f, 0.145f, 0.0f, 2.2f),
                (0.08f, 0.13f, 0.15f, 0.01f, 2.4f),
                (0.17f, 0.122f, 0.14f, 0.0f, 2.8f),
                (0.26f, 0.108f, 0.125f, -0.01f, 3.2f),
                (0.34f, 0.098f, 0.112f, -0.015f, 3.6f),
                (0.40f, 0.09f, 0.10f, -0.02f, 3.6f),
                (0.435f, 0.075f, 0.08f, -0.02f, 3f),
                (0.455f, 0.04f, 0.045f, -0.02f, 2.4f),
                (0.462f, 0.01f, 0.01f, -0.02f, 2f));
            // Lower jaw that chews.
            jaw = new GameObject("Jaw").transform;
            jaw.SetParent(head, false);
            jaw.localPosition = new Vector3(0, -0.09f, 0.20f);
            Loft(jaw, "Chin", furDark, 1f,
                (-0.08f, 0.02f, 0.02f, 0f, 2f),
                (-0.04f, 0.075f, 0.045f, 0f, 2.5f),
                (0.08f, 0.07f, 0.04f, 0f, 3f),
                (0.20f, 0.055f, 0.03f, 0.005f, 3f),
                (0.235f, 0.02f, 0.015f, 0.005f, 2f));
            // Split upper lip, nostrils on top of the snout, whiskers.
            Blob(head, new Vector3(0, -0.075f, 0.445f), new Vector3(0.012f, 0.035f, 0.02f), nose, "Lip line");
            foreach (var sx in new[] { -1f, 1f })
            {
                Blob(head, new Vector3(sx * 0.032f, 0.055f, 0.425f), new Vector3(0.026f, 0.012f, 0.03f), nose, "Nostril");
                for (int w = 0; w < 3; w++)
                {
                    var wh = Shapes.Cylinder(head, new Vector3(sx * 0.105f, -0.025f + w * 0.018f, 0.37f + w * 0.012f), new Vector3(0.003f, 0.045f, 0.003f), black, "Whisker");
                    wh.transform.localRotation = Quaternion.Euler(0, sx * (12 + w * 8), sx * -(78 + w * 6));
                    wh.transform.localPosition += new Vector3(sx * 0.04f, 0, 0);
                }
                // Eyes sit high and far back, like a hippo's.
                var eye = new GameObject("Eye").transform;
                eye.SetParent(head, false);
                eye.localPosition = new Vector3(sx * 0.112f, 0.075f, 0.13f);
                Blob(eye, new Vector3(sx * 0.004f, 0, 0), new Vector3(0.028f, 0.04f, 0.04f), furDark, "Lid");
                Blob(eye, new Vector3(sx * 0.009f, 0, 0.002f), new Vector3(0.02f, 0.03f, 0.033f), black, "Eyeball");
                Blob(eye, new Vector3(sx * 0.018f, 0.008f, 0.01f), Vector3.one * 0.007f, Shapes.Glow(Color.white), "Shine");
                if (sx < 0) eyeL = eye; else eyeR = eye;
                // Small round ears high on the head.
                var ear = new GameObject("Ear").transform;
                ear.SetParent(head, false);
                ear.localPosition = new Vector3(sx * 0.085f, 0.15f, 0.02f);
                ear.localRotation = Quaternion.Euler(-10, sx * 25, sx * -20);
                Blob(ear, Vector3.zero, new Vector3(0.06f, 0.07f, 0.03f), furDark, "Ear");
                Blob(ear, new Vector3(0, 0.002f, 0.009f), new Vector3(0.04f, 0.05f, 0.012f), pink, "Inner ear");
                if (sx < 0) earL = ear; else earR = ear;
            }

            // Legs: short, thick, with webbed four-toed front feet and three-toed back feet.
            var hips = new[] { new Vector3(-0.15f, 0.33f, 0.22f), new Vector3(0.15f, 0.33f, 0.22f), new Vector3(-0.17f, 0.34f, -0.36f), new Vector3(0.17f, 0.34f, -0.36f) };
            for (int i = 0; i < 4; i++)
            {
                var hip = new GameObject(i < 2 ? "Front leg" : "Back leg").transform;
                hip.SetParent(body, false);
                hip.localPosition = hips[i];
                legs[i] = hip;
                float L = hips[i].y;
                var bone = new GameObject("Bone").transform;
                bone.SetParent(hip, false);
                bone.localRotation = Quaternion.Euler(90, 0, 0);
                Loft(bone, "Leg", i < 2 ? fur : furDark, 1f,
                    (0f, 0.075f, 0.085f, 0f, 2f),
                    (L * 0.35f, 0.06f, 0.065f, 0f, 2f),
                    (L * 0.6f, 0.042f, 0.046f, 0.005f, 2f),
                    (L * 0.88f, 0.038f, 0.042f, 0.008f, 2f),
                    (L * 0.97f, 0.04f, 0.03f, 0.01f, 2f));
                var foot = new GameObject("Foot").transform;
                foot.SetParent(hip, false);
                foot.localPosition = new Vector3(0, -L + 0.015f, 0.03f);
                Blob(foot, Vector3.zero, new Vector3(0.075f, 0.03f, 0.09f), furDark, "Pad");
                int toes = i < 2 ? 4 : 3;
                for (int t = 0; t < toes; t++)
                {
                    float tx = (t - (toes - 1) / 2f) * 0.022f;
                    Blob(foot, new Vector3(tx, -0.004f, 0.05f), new Vector3(0.02f, 0.018f, 0.035f), nose, "Toe");
                }
            }

            // Little extras: a bird resting on its head, or a yuzu balanced up there.
            if (extra == "bird")
            {
                var b = new GameObject("Bird").transform;
                b.SetParent(head, false);
                b.localPosition = new Vector3(0, 0.17f, 0.12f);
                var orange = Shapes.Mat(Shapes.Hex("#E38B2C"), 0.4f);
                Blob(b, new Vector3(0, 0.03f, 0), new Vector3(0.05f, 0.05f, 0.07f), orange, "Bird body");
                Blob(b, new Vector3(0, 0.065f, 0.03f), Vector3.one * 0.038f, Shapes.Mat(Shapes.Hex("#3B2A20"), 0.4f), "Bird head");
                Blob(b, new Vector3(0, 0.062f, 0.055f), new Vector3(0.01f, 0.008f, 0.02f), Shapes.Mat(Shapes.Hex("#E6C34A"), 0.5f), "Beak");
                Blob(b, new Vector3(0, 0.035f, -0.05f), new Vector3(0.03f, 0.012f, 0.05f), Shapes.Mat(Shapes.Hex("#3B2A20"), 0.4f), "Tail");
            }
            else if (extra == "yuzu")
            {
                var y = Shapes.Ball(head, new Vector3(0, 0.19f, 0.08f), 0.075f, Shapes.Mat(Shapes.Hex("#F2B321"), 0.55f), "Yuzu");
                Blob(y.transform, new Vector3(0, 0.5f, 0), new Vector3(0.12f, 0.12f, 0.12f), Shapes.Mat(Shapes.Hex("#3E7A2C"), 0.4f), "Leaf");
            }

            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.42f, 0.05f); col.size = new Vector3(0.6f, 0.75f, 1.35f);
            blinkAt = Time.time + Random.Range(1f, 5f);
            flickAt = Time.time + Random.Range(2f, 8f);
            phase = Random.value * 10f;
        }

        // ---------- Behavior ----------

        bool InPond(Vector3 p)
        {
            var q = new Vector2(p.x - PondCenter.x, p.z - PondCenter.y);
            q.x /= PondSize.x; q.y /= PondSize.y;
            return q.sqrMagnitude < 1f;
        }

        Vector3 Around(float inner, float outer)
        {
            float a = Random.Range(0, Mathf.PI * 2), r = Random.Range(inner, outer);
            return new Vector3(PondCenter.x + Mathf.Cos(a) * (PondSize.x + r), 0, PondCenter.y + Mathf.Sin(a) * (PondSize.y + r));
        }

        void Pick()
        {
            if (Mom != null)
            {
                // Babies stay close to mom and copy what she does.
                state = Mom.state == State.Swim ? State.Swim : Mom.state == State.Lie ? State.Lie : State.Walk;
                stateLeft = Random.Range(2f, 4f);
                return;
            }
            float r = Random.value;
            if (InPond(transform.position))
            {
                // In the water they paddle around a while, then climb out.
                if (r < 0.6f) { state = State.Swim; target = PondPoint(); stateLeft = Random.Range(10f, 20f); }
                else { state = State.Walk; target = Around(0.6f, 2.5f); stateLeft = 30; }
                return;
            }
            if (r < 0.35f) { state = State.Graze; stateLeft = Random.Range(8f, 16f); }
            else if (r < 0.62f) { state = State.Walk; target = Around(0.8f, 6.5f); stateLeft = 30; }
            else if (r < 0.75f) { state = State.Sit; stateLeft = Random.Range(8f, 14f); }
            else if (r < 0.88f) { state = State.Lie; stateLeft = Random.Range(14f, 26f); }
            else { state = State.Swim; target = PondPoint(); stateLeft = 40; }
        }

        Vector3 PondPoint()
        {
            float a = Random.Range(0, Mathf.PI * 2), r = Random.Range(0.25f, 0.7f);
            return new Vector3(PondCenter.x + Mathf.Cos(a) * PondSize.x * r, 0, PondCenter.y + Mathf.Sin(a) * PondSize.y * r);
        }

        void Update()
        {
            using var part = FrameParts.In("capybaras");
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var cam = Camera.main;
            bool near = cam == null || (cam.transform.position - transform.position).sqrMagnitude < 140f * 140f;
            if (!near) return;

            stateLeft -= dt;
            if (stateLeft <= 0) Pick();
            if (Mom != null) target = Mom.transform.position + Mom.transform.rotation * new Vector3(baby ? (GetInstanceID() % 2 == 0 ? 0.5f : -0.5f) : 0, 0, -0.9f - (GetInstanceID() % 3) * 0.35f);

            // Someone close by: stop and watch them.
            bool watching = Player != null && (Player.position - transform.position).sqrMagnitude < 3.2f * 3.2f;

            float want = 0;
            if (state == State.Walk || state == State.Swim || Mom != null)
            {
                var to = target - transform.position; to.y = 0;
                float dist = to.magnitude;
                if (dist > (Mom != null ? 0.35f : 0.3f) && !(watching && Mom == null))
                {
                    want = state == State.Swim ? 0.38f : Mom != null ? Mathf.Clamp(dist * 0.6f, 0.2f, 0.9f) : 0.42f;
                    var face = Quaternion.LookRotation(to);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, face, (state == State.Swim ? 30f : 55f) * dt);
                }
                else if (Mom == null && state == State.Walk) { state = State.Graze; stateLeft = Random.Range(6f, 12f); }
            }
            speed = Mathf.MoveTowards(speed, want, dt * 0.8f);
            var pos = transform.position + transform.forward * speed * dt;
            // Land creatures don't wander into the pond unless they mean to swim.
            if (state != State.Swim && Mom == null && InPond(pos) && !InPond(transform.position)) { speed = 0; pos = transform.position; Pick(); }
            transform.position = new Vector3(pos.x, 0, pos.z);

            bool water = InPond(transform.position);
            sink = Mathf.MoveTowards(sink, water ? 0.3f : 0f, dt * 0.35f);
            sitT = Mathf.MoveTowards(sitT, state == State.Sit && !water ? 1 : 0, dt * 1.2f);
            lieT = Mathf.MoveTowards(lieT, state == State.Lie && !water && speed < 0.05f ? 1 : 0, dt * 0.9f);

            // Gait: diagonal pairs swing together; the body rolls and bobs a touch with each step.
            phase += dt * (speed * 9f + (water ? speed * 6f : 0));
            float s = Mathf.Sin(phase), swing = Mathf.Clamp01(speed / 0.4f);
            float bob = Mathf.Abs(Mathf.Cos(phase)) * 0.012f * swing;
            float breathe = Mathf.Sin(Time.time * 1.6f + GetInstanceID()) * 0.004f;
            body.localPosition = new Vector3(0, -sink - lieT * 0.2f - sitT * 0.05f + bob + breathe, 0);
            body.localRotation = Quaternion.Euler(-sitT * 22f + Mathf.Sin(phase * 2f) * 0.6f * swing, 0, s * 1.6f * swing);
            for (int i = 0; i < 4; i++)
            {
                float sign = (i == 0 || i == 3) ? 1 : -1;
                float a = sign * s * (water ? 34f : 24f) * swing;
                bool back = i >= 2;
                float fold = lieT * (back ? -95f : 85f) + (back ? -sitT * 75f : sitT * 18f);
                legs[i].localRotation = Quaternion.Euler(a + fold, 0, 0);
            }

            // Head: down to graze, up and looking at you when you're near, gentle bob while walking.
            float pitchWant = state == State.Graze && !watching ? 38f : lieT > 0.5f ? 4f : water ? -12f : sitT > 0.5f ? -14f : 4f;
            float yawWant = 0;
            if (watching)
            {
                var local = transform.InverseTransformPoint(Player.position);
                yawWant = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -50f, 50f);
                pitchWant = -6f;
            }
            else if (state != State.Walk) yawWant = Mathf.Sin(Time.time * 0.23f + phase) * 18f;
            headPitch = Mathf.Lerp(headPitch, pitchWant + Mathf.Sin(phase * 2f) * 2.5f * swing, dt * 2.5f);
            headYaw = Mathf.Lerp(headYaw, yawWant, dt * 2.2f);
            head.localRotation = Quaternion.Euler(headPitch + 16f, headYaw, 0);

            // Chewing: a steady sideways grind while grazing, slower otherwise.
            bool chewing = state == State.Graze || (state == State.Sit && Mathf.Sin(Time.time * 0.3f) > 0.3f);
            chew += dt * (chewing ? 7f : 0f);
            jaw.localRotation = Quaternion.Euler(chewing ? 4f + Mathf.Sin(chew) * 4f : 0, chewing ? Mathf.Sin(chew * 0.5f) * 4f : 0, 0);

            // Blinks (slow, sleepy ones when lying down) and ear flicks.
            if (Time.time > blinkAt)
            {
                float closed = lieT > 0.8f ? 2.5f : 0.14f;
                if (Time.time > blinkAt + closed) blinkAt = Time.time + Random.Range(2.5f, 6f);
                float t = Mathf.Clamp01((Time.time - blinkAt) / closed);
                float lid = lieT > 0.8f ? 0.25f : 1f - Mathf.Sin(t * Mathf.PI) * 0.92f;
                eyeL.localScale = eyeR.localScale = new Vector3(1, lid, 1);
            }
            else eyeL.localScale = eyeR.localScale = Vector3.one;
            if (Time.time > flickAt) { flickT = 0.25f; flickAt = Time.time + Random.Range(3f, 9f); }
            flickT = Mathf.Max(0, flickT - dt);
            float flick = Mathf.Sin(flickT * 40f) * 22f * (flickT > 0 ? 1 : 0);
            earL.localRotation = Quaternion.Euler(-10 + flick, -25, 20);
            earR.localRotation = Quaternion.Euler(-10 - flick * 0.4f, 25, -20);

        }

        /// Being petted: it stops, leans into it and closes its eyes.
        public void Petted()
        {
            state = State.Sit; stateLeft = 12f; speed = 0;
            blinkAt = Time.time; flickAt = Time.time + 0.4f;
        }
    }
}
