using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Everything a gunshot leaves in the world: muzzle flash, tracer, smoke, dust, sparks, flying chips and glass,
    /// spent cases, dropped magazines, and the marks that stay on walls and cars. All of it is made once and used
    /// again (nothing is created per shot), every kind has a fixed limit, and every mark comes out of one small
    /// shared picture (Tex/marks.png).
    public class Bullets : MonoBehaviour
    {
        public enum Kind { Stone, Metal, Glass, Wood, Soft }

        const int WorldMarks = 120, CarMarks = 20, CarsMarked = 8, Shots = 12, Flashes = 4, Mags = 4;

        static Bullets me;
        static Bullets I { get { if (me == null) { me = new GameObject("Bullets").AddComponent<Bullets>(); me.SetUp(); } return me; } }

        // ---------- Marks ----------

        /// A sheet of little squares in one mesh. When it's full the oldest is used again.
        internal class Sheet
        {
            public GameObject Go;
            public int Count;
            readonly Vector3[] at; readonly Vector2[] uv; readonly Color32[] tint;
            readonly Mesh mesh;
            readonly int most;
            int next;

            public Sheet(Transform parent, Material mat, int most, string name)
            {
                this.most = most;
                Go = new GameObject(name); Go.transform.SetParent(parent, false);
                at = new Vector3[most * 4]; uv = new Vector2[most * 4]; tint = new Color32[most * 4];
                var corner = new Vector2[most * 4]; var tris = new int[most * 6];
                for (int i = 0; i < most; i++)
                {
                    corner[i * 4] = new Vector2(-1, -1); corner[i * 4 + 1] = new Vector2(1, -1); corner[i * 4 + 2] = new Vector2(1, 1); corner[i * 4 + 3] = new Vector2(-1, 1);
                    int t = i * 6, v = i * 4;
                    tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
                }
                mesh = new Mesh { name = "Marks" }; mesh.MarkDynamic();
                mesh.vertices = at; mesh.uv = uv; mesh.uv2 = corner; mesh.colors32 = tint; mesh.triangles = tris;
                Go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = Go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }

            /// Point and normal in the sheet's own space.
            public void Add(Vector3 p, Vector3 n, Vector3 up, float size, Rect tile, bool mirror, Color32 color)
            {
                var right = Vector3.Cross(up, n);
                if (right.sqrMagnitude < 0.02f) right = Vector3.Cross(Vector3.forward, n);
                right.Normalize(); var top = Vector3.Cross(n, right).normalized;
                var turn = Quaternion.AngleAxis(Random.Range(-16f, 16f), n);
                right = turn * right * size / 2; top = turn * top * size / 2;
                int v = next * 4; next = (next + 1) % most; Count = Mathf.Min(Count + 1, most);
                at[v] = p - right - top; at[v + 1] = p + right - top; at[v + 2] = p + right + top; at[v + 3] = p - right + top;
                float a = mirror ? tile.xMax : tile.xMin, b = mirror ? tile.xMin : tile.xMax;
                uv[v] = new Vector2(a, tile.yMin); uv[v + 1] = new Vector2(b, tile.yMin); uv[v + 2] = new Vector2(b, tile.yMax); uv[v + 3] = new Vector2(a, tile.yMax);
                for (int i = 0; i < 4; i++) tint[v + i] = color;
                mesh.vertices = at; mesh.uv = uv; mesh.colors32 = tint; mesh.RecalculateBounds();
            }

            /// A long or wide one, laid exactly along up.
            public void Lay(Vector3 p, Vector3 n, Vector3 up, float wide, float tall, Rect tile, bool mirror, Color32 color)
            {
                var top = Vector3.ProjectOnPlane(up, n);
                if (top.sqrMagnitude < 1e-4f) top = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.forward);
                top.Normalize(); var right = Vector3.Cross(top, n) * wide / 2; top *= tall / 2;
                int v = next * 4; next = (next + 1) % most; Count = Mathf.Min(Count + 1, most);
                at[v] = p - right - top; at[v + 1] = p + right - top; at[v + 2] = p + right + top; at[v + 3] = p - right + top;
                float a = mirror ? tile.xMax : tile.xMin, b = mirror ? tile.xMin : tile.xMax;
                uv[v] = new Vector2(a, tile.yMin); uv[v + 1] = new Vector2(b, tile.yMin); uv[v + 2] = new Vector2(b, tile.yMax); uv[v + 3] = new Vector2(a, tile.yMax);
                for (int i = 0; i < 4; i++) tint[v + i] = color;
                dirty = true;
            }

            bool dirty;
            /// Sends what was laid down this frame to the graphics chip, once.
            public void Flush() { if (!dirty || mesh == null) return; dirty = false; mesh.vertices = at; mesh.uv = uv; mesh.colors32 = tint; mesh.RecalculateBounds(); }

            public void Clear() { System.Array.Clear(at, 0, at.Length); mesh.vertices = at; next = Count = 0; }
            public void Drop() { if (Go != null) Destroy(Go); if (mesh != null) Destroy(mesh); }
        }

        class CarSheets { public Car Car; public Sheet Shade, Glass; public int[] Broken = new int[4]; }

        Material shade, glass, glow;
        Sheet walls, panes;
        readonly List<CarSheets> cars = new List<CarSheets>();
        Vector3 marksAt;

        static Rect Tile(int x, int y, int w = 1) { const float E = 0.004f; return new Rect(x * 0.25f + E, 1 - (y + w) * 0.25f + E, w * 0.25f - E * 2, w * 0.25f - E * 2); }

        // ---------- Set up ----------

        ParticleSystem dust, sparks, chips, shards, shells, hulls, smoke;
        Transform groundPlane;
        readonly List<(GameObject go, float until)> flashes = new List<(GameObject, float)>();
        readonly List<(LineRenderer line, float until)> tracers = new List<(LineRenderer, float)>();
        readonly List<(Transform t, Vector3 v, Vector3 spin, float until, float floor)> mags = new List<(Transform, Vector3, Vector3, float, float)>();
        Mesh flashMesh;
        Light flashLight;
        float lightUntil;
        int nextFlash, nextTracer, nextMag;

        void SetUp()
        {
            var shader = Resources.Load<Shader>("PocketPet/Mark");
            var map = Resources.Load<Texture2D>("PocketPet/Tex/marks");
            Material Make(int mode, int src, int dst)
            {
                var m = shader != null ? new Material(shader) : new Material(Resources.Load<Material>("PocketPet/Particle"));
                m.name = "Marks " + mode; m.SetTexture("_BaseMap", map); m.SetFloat("_Mode", mode); m.SetFloat("_Src", src); m.SetFloat("_Dst", dst);
                return m;
            }
            shade = Make(0, (int)BlendMode.DstColor, (int)BlendMode.SrcColor);
            glass = Make(1, (int)BlendMode.SrcAlpha, (int)BlendMode.OneMinusSrcAlpha);
            glow = Make(2, (int)BlendMode.One, (int)BlendMode.One); glow.renderQueue = 3050;
            walls = new Sheet(transform, shade, WorldMarks, "Bullet holes");
            panes = new Sheet(transform, glass, 40, "Cracked glass");

            groundPlane = new GameObject("Ground").transform; groundPlane.SetParent(transform, false);
            var soft = Resources.Load<Material>("PocketPet/Blood"); var bright = Resources.Load<Material>("PocketPet/Particle");
            dust = Loose("Dust", soft, 90, 0.05f); smoke = Loose("Gun smoke", soft, 60, -0.06f);
            foreach (var p in new[] { dust, smoke })
            {
                var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.35f, 1, 1.6f));
                Fade(p); var drag = p.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.12f; drag.limit = 0.3f;
            }
            sparks = Loose("Sparks", bright, 90, 0.9f);
            var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.035f; sr.lengthScale = 1; Fade(sparks);
            chips = Solid("Chips", Shapes.Mat(Shapes.Hex("#8E8678"), 0.05f), Pebble(new Vector3(1, 0.7f, 0.8f)), 80, 0.3f);
            shards = Solid("Glass bits", Shapes.Mat(Shapes.Hex("#B9D3D6"), 0.95f), Pebble(new Vector3(1, 0.08f, 1.3f)), 120, 0.25f);
            shells = Solid("Shells", Shapes.Mat(Shapes.Hex("#C9973F"), 0.75f), Can(0.5f, 2.6f), 60, 0.42f);
            hulls = Solid("Shotgun shells", Shapes.Mat(Shapes.Hex("#A8231C"), 0.45f), Can(0.5f, 2.9f), 16, 0.35f);

            flashMesh = FlashMesh();
            for (int i = 0; i < Flashes; i++)
            {
                var go = new GameObject("Flash"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = flashMesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false); flashes.Add((go, 0));
            }
            flashLight = new GameObject("Flash light").AddComponent<Light>(); flashLight.transform.SetParent(transform, false);
            flashLight.type = LightType.Point; flashLight.range = 7; flashLight.color = Shapes.Hex("#FFB35A"); flashLight.shadows = LightShadows.None; flashLight.enabled = false;
            var trace = Shapes.Glow(Shapes.Hex("#FFE2A0"));
            for (int i = 0; i < Shots; i++)
            {
                var lr = new GameObject("Tracer").AddComponent<LineRenderer>(); lr.transform.SetParent(transform, false);
                lr.sharedMaterial = trace; lr.positionCount = 2; lr.startWidth = lr.endWidth = 0.01f; lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false;
                tracers.Add((lr, 0));
            }
            for (int i = 0; i < Mags; i++)
            {
                var m = Shapes.RoundedBox(transform, Vector3.zero, new Vector3(0.024f, 0.13f, 0.036f), Shapes.Mat(Shapes.Hex("#1B1C1F"), 0.5f), "Empty magazine", false, 0.004f);
                m.SetActive(false); mags.Add((m.transform, Vector3.zero, Vector3.zero, 0, 0));
            }
        }

        ParticleSystem Loose(string name, Material mat, int most, float gravity)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.loop = true; main.playOnAwake = false; main.maxParticles = most; main.gravityModifier = gravity; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0;
            var em = p.emission; em.enabled = false;
            var shape = p.shape; shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            p.Play();
            return p;
        }

        static void Fade(ParticleSystem p)
        {
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.75f, 0.35f), new GradientAlphaKey(0, 1) });
            var c = p.colorOverLifetime; c.enabled = true; c.color = g;
        }

        /// Little solid things that fall, bounce on the ground and lie there.
        ParticleSystem Solid(string name, Material mat, Mesh mesh, int most, float bounce)
        {
            var p = Loose(name, mat, most, 1);
            var main = p.main; main.startRotation3D = true;
            var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.alignment = ParticleSystemRenderSpace.World; r.receiveShadows = true;
            var hit = p.collision; hit.enabled = true; hit.type = ParticleSystemCollisionType.Planes; hit.SetPlane(0, groundPlane); hit.bounce = bounce; hit.dampen = 0.45f; hit.radiusScale = 0.3f;
            var spin = p.rotationBySpeed; spin.enabled = true; spin.separateAxes = true; spin.range = new Vector2(0.1f, 3);
            var turn = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 11)); spin.x = turn; spin.y = turn; spin.z = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Constant(0, 1, 0));
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.92f, 1), new Keyframe(1, 0)));
            return p;
        }

        static Mesh Pebble(Vector3 s)
        {
            var v = new[] { new Vector3(0, 0.6f, 0), new Vector3(0.5f, 0, 0.35f), new Vector3(-0.45f, 0.05f, 0.4f), new Vector3(-0.3f, -0.1f, -0.5f), new Vector3(0.45f, 0.08f, -0.4f), new Vector3(0, -0.45f, 0) };
            int[] f = { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };
            var p = new Vector3[f.Length]; var t = new int[f.Length];
            for (int i = 0; i < f.Length; i++) { p[i] = Vector3.Scale(v[f[i]], s); t[i] = i; }
            var m = new Mesh { name = "Bit", vertices = p, triangles = t }; m.RecalculateNormals(); return m;
        }

        static Mesh Can(float r, float h)
        {
            const int N = 8; var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; Vector3 A = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), B = new Vector3(Mathf.Cos(b) * r, 0, Mathf.Sin(b) * r), H = Vector3.up * h / 2;
                int k = v.Count; v.AddRange(new[] { A - H, A + H, B + H, B - H, -H, A - H, B - H, H, B + H, A + H });
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k + 4, k + 5, k + 6, k + 7, k + 8, k + 9 });
            }
            var m = new Mesh { name = "Case" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
        }

        /// One star facing you and two long ones along the barrel.
        static Mesh FlashMesh()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            void Quad(Vector3 o, Vector3 x, Vector3 y, Rect r)
            {
                int k = v.Count; v.AddRange(new[] { o - x - y, o + x - y, o + x + y, o - x + y }); uv.AddRange(new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) });
                for (int i = 0; i < 4; i++) { uv2.Add(Vector2.zero); c.Add(Color.white); }
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            Quad(Vector3.forward * 0.02f, Vector3.right * 0.5f, Vector3.up * 0.5f, Tile(3, 2));
            Quad(Vector3.forward * 0.38f, Vector3.forward * 0.6f, Vector3.up * 0.24f, Tile(2, 2)); Quad(Vector3.forward * 0.38f, Vector3.forward * 0.6f, Vector3.right * 0.24f, Tile(2, 3));
            var m = new Mesh { name = "Flash" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // ---------- Firing ----------

        public static void Floor(float y) { if (me != null) me.groundPlane.position = new Vector3(0, y + 0.012f, 0); }

        /// The flash, a lick of smoke and the streak of the bullet.
        public static void Fired(Vector3 from, Vector3 to, float size, bool quiet, int streaks = 1, float spread = 0)
        {
            var b = I; var dir = to - from; float len = dir.magnitude; if (len < 0.05f) return; dir /= len;
            if (!quiet)
            {
                WarLight.Flash(from + dir * 0.4f, 6, 5 * size, 0.05f);
                var f = b.flashes[b.nextFlash];
                f.go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, Random.Range(0f, 360f)));
                f.go.transform.localScale = Vector3.one * size * Random.Range(0.8f, 1.2f); f.go.SetActive(true);
                b.flashes[b.nextFlash] = (f.go, Time.time + 0.045f); b.nextFlash = (b.nextFlash + 1) % Flashes;
                b.flashLight.transform.position = from + dir * 0.25f; b.flashLight.intensity = 5 * size; b.flashLight.enabled = true; b.lightUntil = Time.time + 0.05f;
            }
            Puff(b.smoke, from + dir * 0.06f, dir * 0.9f + Vector3.up * 0.15f, 0.10f, 0.7f, new Color(0.75f, 0.75f, 0.75f, 0.16f), quiet ? 1 : 2, 0.35f);
            for (int i = 0; i < streaks; i++)
            {
                if (len < 2.5f) break;
                var line = b.tracers[b.nextTracer].line;
                var end = i == 0 ? to : to + Random.insideUnitSphere * spread * len;
                // Only a stretch of the way shows, somewhere along it, like a real round caught by the eye.
                float a = Random.Range(0.02f, 0.5f), z = Mathf.Min(1, a + Random.Range(2.5f, 5f) / len);
                Vector3 tail = Vector3.Lerp(from, end, a), head = Vector3.Lerp(from, end, z);
                // A hairline at any distance: nothing right in front of the view, and the same width on screen.
                var cam = Camera.main; if (cam == null) break;
                float da = (tail - cam.transform.position).magnitude, dz = (head - cam.transform.position).magnitude;
                if (Mathf.Min(da, dz) < 1.8f) continue;
                float thin = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.0032f;
                line.startWidth = Mathf.Min(0.012f, da * thin * 0.3f); line.endWidth = Mathf.Min(0.03f, dz * thin);
                line.SetPosition(0, tail); line.SetPosition(1, head); line.enabled = true;
                b.tracers[b.nextTracer] = (line, Time.time + 0.035f); b.nextTracer = (b.nextTracer + 1) % Shots;
            }
        }

        static void Puff(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color color, int n, float loose)
        {
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                e.position = at; e.velocity = v * Random.Range(0.5f, 1.2f) + Random.insideUnitSphere * loose; e.startSize = size * Random.Range(0.7f, 1.4f); e.startLifetime = life * Random.Range(0.7f, 1.3f); e.startColor = color; e.rotation = Random.Range(0f, 360f);
                p.Emit(e, 1);
            }
        }

        static void Throw(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, int n, float loose)
        {
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                e.position = at; e.velocity = v * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * loose; e.startSize = size * Random.Range(0.6f, 1.5f); e.startLifetime = life * Random.Range(0.8f, 1.2f); e.startColor = Color.white; e.rotation3D = Random.insideUnitSphere * 360;
                p.Emit(e, 1);
            }
        }

        /// A spent case out of the side of the gun.
        public static void Case(Vector3 at, Vector3 right, bool shotgun)
        {
            var b = I; Throw(shotgun ? b.hulls : b.shells, at, right * 2.1f + Vector3.up * 1.6f, shotgun ? 0.021f : 0.0105f, 9, 1, 0.35f);
        }

        public static void Magazine(Vector3 at, Quaternion turn, Vector3 v, float floor)
        {
            var b = I; var m = b.mags[b.nextMag]; m.t.SetPositionAndRotation(at, turn); m.t.gameObject.SetActive(true);
            b.mags[b.nextMag] = (m.t, v, Random.insideUnitSphere * 260, Time.time + 25, floor + 0.018f); b.nextMag = (b.nextMag + 1) % Mags;
        }

        // ---------- Landing ----------

        /// What flies off where a bullet lands. Shows at once; the mark itself comes from Mark.
        public static void Burst(Vector3 at, Vector3 n, Vector3 dir, Kind kind, float power, Color? tint = null)
        {
            var b = I; var back = Vector3.Reflect(dir, n) * 0.6f + n; float k = Mathf.Clamp(power, 0.6f, 2);
            switch (kind)
            {
                case Kind.Metal:
                    Puff(b.sparks, at, back * 3.2f, 0.028f, 0.24f, new Color(1, 0.75f, 0.35f, 1), Mathf.RoundToInt(9 * k), 2.2f);
                    Puff(b.dust, at, n * 0.5f, 0.09f, 0.4f, new Color(0.6f, 0.6f, 0.6f, 0.25f), 1, 0.2f);
                    break;
                case Kind.Glass:
                    Throw(b.shards, at, back * 1.2f + dir * 0.6f, 0.022f, 7, Mathf.RoundToInt(12 * k), 1.1f);
                    Puff(b.dust, at, n * 0.6f, 0.10f, 0.4f, new Color(0.9f, 0.95f, 0.96f, 0.35f), 2, 0.3f);
                    break;
                case Kind.Soft:
                    Puff(b.dust, at, n * 1.4f, 0.12f, 0.55f, tint ?? new Color(0.36f, 0.29f, 0.2f, 0.55f), 4, 0.4f);
                    break;
                default:
                    Puff(b.dust, at, n * 1.5f, 0.16f * k, 0.85f, tint ?? new Color(0.66f, 0.62f, 0.56f, 0.5f), 5, 0.45f);
                    Throw(b.chips, at, back * 1.7f, 0.016f * k, 5, Mathf.RoundToInt(5 * k), 1);
                    if (Random.value < 0.3f) Puff(b.sparks, at, back * 3, 0.022f, 0.18f, new Color(1, 0.8f, 0.45f, 1), 3, 1.5f);
                    break;
            }
        }

        static readonly Dictionary<Transform, Sheet> worn = new Dictionary<Transform, Sheet>();
        /// A mark on something that moves, given in the space of turn: it hangs under on, and goes when that goes.
        public static void MarkOn(Transform on, Transform turn, Vector3 at, Vector3 n, float size)
        {
            var b = I; if (!worn.TryGetValue(on, out var s) || s.Go == null) { foreach (var k in new List<Transform>(worn.Keys)) if (k == null) worn.Remove(k); s = worn[on] = new Sheet(on, b.shade, 14, "Dents"); s.Go.transform.SetPositionAndRotation(turn.position, turn.rotation); var big = on.lossyScale; s.Go.transform.localScale = new Vector3(1 / big.x, 1 / big.y, 1 / big.z); }
            s.Add(at + n * 0.002f, n, Vector3.up, size, Tile(Random.Range(0, 4), 1), Random.value < 0.5f, new Color32(255, 255, 255, 255));
        }

        /// Leaves the mark: on a wall or the ground, or stuck to a car so it drives off with it.
        public static void Mark(Vector3 at, Vector3 n, Kind kind, float power, Car car = null)
        {
            var b = I; bool pane = kind == Kind.Glass; float k = Mathf.Lerp(0.85f, 1.35f, Mathf.InverseLerp(0.7f, 2.4f, power));
            float size = pane ? (car != null ? Random.Range(0.42f, 0.62f) : Random.Range(0.6f, 1.05f)) : kind == Kind.Metal ? Random.Range(0.13f, 0.17f) * k : Random.Range(0.15f, 0.24f) * k;
            var tile = pane ? Tile(0, 2, 2) : Tile(Random.Range(0, 4), kind == Kind.Metal ? 1 : 0); var color = new Color32(255, 255, 255, 255);
            if (car != null)
            {
                var s = b.cars.Find(x => x.Car == car);
                if (s == null)
                {
                    b.cars.RemoveAll(x => { if (x.Car != null) return false; x.Shade.Drop(); x.Glass.Drop(); return true; });
                    if (b.cars.Count >= CarsMarked) { b.cars[0].Shade.Drop(); b.cars[0].Glass.Drop(); b.cars.RemoveAt(0); }
                    s = new CarSheets { Car = car, Shade = new Sheet(car.Body, b.shade, CarMarks, "Bullet holes"), Glass = new Sheet(car.Body, b.glass, 8, "Cracked glass") };
                    b.cars.Add(s);
                }
                var t = car.Body;
                (pane ? s.Glass : s.Shade).Add(t.InverseTransformPoint(at), t.InverseTransformDirection(n), t.InverseTransformDirection(Vector3.up), size, tile, Random.value < 0.5f, color);
                return;
            }
            if ((b.marksAt - at).sqrMagnitude > 200 * 200) { b.walls.Clear(); b.panes.Clear(); }
            b.marksAt = at;
            (pane ? b.panes : b.walls).Add(at, n, Vector3.up, size, tile, Random.value < 0.5f, color);
        }

        /// How many marks are up right now (for the test tour).
        public static int Marks { get { if (me == null) return 0; int n = me.walls.Count + me.panes.Count; foreach (var c in me.cars) n += c.Shade.Count + c.Glass.Count; return n; } }

        void Update()
        {
            using var part = FrameParts.In("bullets");
            float now = Time.time, dt = Time.deltaTime;
            foreach (var f in flashes) if (f.go.activeSelf && now > f.until) f.go.SetActive(false);
            foreach (var t in tracers) if (t.line.enabled && now > t.until) t.line.enabled = false;
            if (flashLight.enabled && now > lightUntil) flashLight.enabled = false;
            for (int i = 0; i < mags.Count; i++)
            {
                var m = mags[i]; if (!m.t.gameObject.activeSelf) continue;
                if (now > m.until) { m.t.gameObject.SetActive(false); continue; }
                if (m.v == Vector3.zero) continue;
                m.v.y -= 9.8f * dt; var p = m.t.position + m.v * dt; m.t.rotation = Quaternion.Euler(m.spin * dt) * m.t.rotation;
                if (p.y < m.floor)
                {
                    p.y = m.floor;
                    if (m.v.y < -1) m.v = new Vector3(m.v.x * 0.4f, -m.v.y * 0.25f, m.v.z * 0.4f);
                    else { m.v = Vector3.zero; m.t.rotation = Quaternion.Euler(0, m.t.eulerAngles.y, 90); }
                }
                m.t.position = p; mags[i] = m;
            }
        }
    }
}
