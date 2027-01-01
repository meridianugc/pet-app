using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Pinecrest, the snowy mountain town west of Maple City. Pinecrest Pass leaves Stack Road
    /// heading west, switches back up the face of the ridge, crosses the summit through a snow
    /// shed and winds down into the valley. The Old Logging Road is the dirt back way in from
    /// the dunes. In the valley: Main Street (log shops, the diner, the general store, the fire
    /// station, string lights), homes, the Timber Lodge and Crystal Lake.
    public partial class Town
    {
        public const float PineLakeZ = 150, PineMainZ = 300, PineNorthZ = 440, PineAveX = -1100, ElkX = -1270, LodgeX = -1440, PineMainW = 10;
        public static Vector3 PineDinerDoor, PineStoreDoor, PineLodgeDoor, PineFireDoor;
        public static float PineDinerYaw, PineStoreYaw;
        public readonly List<Renderer> ChainLights = new List<Renderer>();
        public static readonly Vector3 PineDock = new Vector3(-1360, 0, 104);

        static readonly Material PineSnow = Surf.Get("snow", "#D8DFE9", 1, true);
        static readonly Material PineStone = Surf.Get("ashlar", "#8A8580");
        static readonly Material PineConcrete = Surf.Get("concrete", "#B8B4AC");
        static readonly Material PineTrim = Surf.Get("timber", "#3A2A1E");
        static readonly Material PineGlass = Shapes.Mat(Shapes.Hex("#2B3440"), 0.9f);
        static readonly Material PineRail = Shapes.Mat(Shapes.Hex("#9AA1A8"), 0.6f);
        Transform pineRoot;

        // ---------- Roads ----------

        void PinecrestRoads()
        {
            PathRoads(Mtn.Pass, 12, true);
            PathRoads(Mtn.Logging, 7, false);
            Roads.Add(new Road { Name = "Lakeshore Drive", Horizontal = true, At = PineLakeZ, From = LodgeX, To = -1060, Width = 9 });
            Roads.Add(new Road { Name = "Pinecrest Main St", Horizontal = true, At = PineMainZ, From = LodgeX, To = PineAveX, Width = PineMainW });
            Roads.Add(new Road { Name = "North Road", Horizontal = true, At = PineNorthZ, From = LodgeX, To = PineAveX, Width = 8 });
            Roads.Add(new Road { Name = "Pine Avenue", Horizontal = false, At = PineAveX, From = PineLakeZ, To = PineNorthZ, Width = 8 });
            Roads.Add(new Road { Name = "Elk Street", Horizontal = false, At = ElkX, From = PineLakeZ, To = PineNorthZ, Width = 8 });
            Roads.Add(new Road { Name = "Lodge Road", Horizontal = false, At = LodgeX, From = PineLakeZ, To = PineNorthZ, Width = 8 });
        }

        /// One straight town road per leg of a mountain road, so traffic and the map handle it like any other.
        void PathRoads(Mtn.Path p, float width, bool highway)
        {
            foreach (var (a, b) in Legs(p))
            {
                bool h = Mathf.Abs(a.y - b.y) < 0.01f;
                Roads.Add(new Road
                {
                    Name = p.Name, Horizontal = h, At = h ? a.y : a.x, Width = width, Highway = highway, Mountain = true,
                    From = h ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y), To = h ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y),
                });
            }
        }

        /// The straight legs of a mountain road (corners that don't turn are merged).
        public static List<(Vector2 a, Vector2 b)> Legs(Mtn.Path p)
        {
            var legs = new List<(Vector2, Vector2)>();
            var start = p.P[0];
            for (int i = 1; i < p.P.Length; i++)
            {
                if (i < p.P.Length - 1)
                {
                    var d0 = (p.P[i] - p.P[i - 1]).normalized; var d1 = (p.P[i + 1] - p.P[i]).normalized;
                    if (Vector2.Dot(d0, d1) > 0.99f) continue;
                }
                legs.Add((start, p.P[i]));
                start = p.P[i];
            }
            return legs;
        }

        // ---------- Mesh building ----------

        class MB
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<int> T = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                foreach (var p in new[] { a, b, c, d }) U.Add(new Vector2(p.x, p.z) / 2f);
                // Across the diagonals, so a quad folded into a triangle still gets a normal.
                var n = Vector3.Cross(c - a, d - b).normalized;
                if (n.y < 0 && Mathf.Abs(n.y) > 0.5f) n = -n;
                for (int k = 0; k < 4; k++) N.Add(n);
                // Wind so the face points along n.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) >= 0) { T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3); }
                else { T.Add(i); T.Add(i + 2); T.Add(i + 1); T.Add(i); T.Add(i + 3); T.Add(i + 2); }
            }

            /// An upright face (both sides drawn).
            public void Wall(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = V.Count;
                var n = Vector3.Cross(b - a, d - a).normalized;
                foreach (var p in new[] { a, b, c, d }) { V.Add(p); U.Add(new Vector2(p.x + p.z, p.y) / 2f); N.Add(n); }
                foreach (var p in new[] { a, b, c, d }) { V.Add(p); U.Add(new Vector2(p.x + p.z, p.y) / 2f); N.Add(-n); }
                T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i + 4, i + 6, i + 5, i + 4, i + 7, i + 6 });
            }

            public void Box(Vector3 c, Vector3 s)
            {
                var h = s / 2;
                Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up);
                Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), Vector3.left);
                Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right);
                Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back);
                Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), Vector3.forward);
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                U.Add(new Vector2(0, 0)); U.Add(new Vector2(0, 1)); U.Add(new Vector2(1, 1)); U.Add(new Vector2(1, 0));
                for (int k = 0; k < 4; k++) N.Add(n);
                T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            /// A cone (pine tier): base ring at y0, tip at y1.
            public void Cone(Vector3 at, float r, float y0, float y1, int sides, float twist)
            {
                int i0 = V.Count;
                var tip = at + Vector3.up * y1;
                for (int k = 0; k < sides; k++)
                {
                    float a0 = twist + k * Mathf.PI * 2 / sides, a1 = twist + (k + 1) * Mathf.PI * 2 / sides;
                    var p0 = at + new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r);
                    var p1 = at + new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r);
                    var n = Vector3.Cross(tip - p0, p1 - p0).normalized;
                    if (n.y < 0) n = -n;
                    int i = V.Count;
                    V.Add(p0); V.Add(tip); V.Add(p1);
                    U.Add(Vector2.zero); U.Add(Vector2.up); U.Add(Vector2.right);
                    N.Add(n); N.Add(Vector3.up); N.Add(n);
                    T.AddRange(new[] { i, i + 1, i + 2 });
                    if (Vector3.Dot(Vector3.Cross(tip - p0, p1 - p0), n) < 0) { T[T.Count - 2] = i + 2; T[T.Count - 1] = i + 1; }
                }
            }
        }

        GameObject Emit(MB mb, Material m, string name, bool shadows = false, Transform parent = null, bool live = false)
        {
            if (mb.V.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            if (live) MeshPack.Live.Add(mesh);
            if (live) MeshPack.Plain(mesh, mb.V, mb.N, mb.U, mb.T);
            else { mesh.SetVertices(mb.V); mesh.SetUVs(0, mb.U); mesh.SetNormals(mb.N); mesh.SetTriangles(mb.T, 0); }
            mesh.RecalculateBounds(); MeshPack.Early(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : pineRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        // ---------- Build ----------

        void Pinecrest()
        {
            Mtn.Build();
            pineRoot = new GameObject("Pinecrest").transform;
            pineRoot.SetParent(root, false);
            Launch.Did("Pinecrest heights");
            Launch.Run(MountainGround);
            foreach (var p in Mtn.Paths) MountainRoad(p);
            Launch.Did("mountain roads");
            Launch.Run(SnowShed, Lookouts, PassSigns, CrystalLake, PineTown, PinecrestMountain, PinecrestBiz, Forest);
            // The map: snow country, the valley and the lake.
            Map.Add((Rect.MinMaxRect(World.xMin, Mtn.South, Mtn.East, Mtn.NorthEnd), Shapes.Hex("#A9BACA"), 1));
            Map.Add((Rect.MinMaxRect(Mtn.Valley.xMin + 10, Mtn.Valley.yMin + 10, Mtn.Valley.xMax, Mtn.Valley.yMax - 10), Shapes.Hex("#BCCAD8"), 1));
            Map.Add((Rect.MinMaxRect(Mtn.LakeC.x - Mtn.LakeR.x * 0.85f, Mtn.LakeC.y - Mtn.LakeR.y * 0.85f, Mtn.LakeC.x + Mtn.LakeR.x * 0.85f, Mtn.LakeC.y + Mtn.LakeR.y * 0.85f), MapWater, 4));
            Pins.Add((new Vector2(-1270, PineMainZ), Shapes.Hex("#3E7A5A"), "Pinecrest"));
            Pins.Add((new Vector2(-850, 430), Shapes.Hex("#6B7B8C"), "Pinecrest Pass summit"));
        }

        // ---------- Ground ----------

        /// Woods grow here: low enough, not too steep, and in the forest's patches.
        static bool Woods(float x, float z, float h, float slope) =>
            h < 88 + 22 * Mathf.PerlinNoise(x / 90f, z / 90f) && slope < 0.8f && Mathf.PerlinNoise(x / 70f + 5, z / 70f + 2) > 0.36f && z > -600;

        static float Grain(float x, float z) => Mathf.PerlinNoise(x * 0.05f, z * 0.05f) * 0.05f + Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 0.03f;

        /// Snow, woods floor or bare rock, by height and steepness.
        static Color SnowColor(float x, float z, float h, float s, float n)
        {
            var snow = new Color(0.90f + n, 0.92f + n, 0.955f + n * 0.5f);
            var shade = new Color(0.80f + n, 0.84f + n, 0.88f + n);
            // Rock lies in tilted beds: bands that follow the height, bent a little, with snow on the ledges.
            float bed = h * 0.21f + x * 0.012f + Mathf.PerlinNoise(x * 0.021f + 9, z * 0.021f) * 5, band = Mathf.PerlinNoise(bed, 3.3f) * 0.65f + Mathf.PerlinNoise(bed * 2.3f, x * 0.02f + z * 0.02f) * 0.35f, crack = Mathf.PerlinNoise(x * 0.16f + z * 0.05f, z * 0.16f - x * 0.05f);
            var rock = Color.Lerp(new Color(0.27f, 0.27f, 0.295f), new Color(0.55f, 0.525f, 0.49f), Mathf.Clamp01((band - 0.22f) * 1.9f)) * (0.84f + 0.32f * crack);
            float ledge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.72f, Mathf.PerlinNoise(bed * 0.95f + 40, crack * 0.7f))) * Mathf.InverseLerp(2.4f, 1.1f, s);
            rock = Color.Lerp(rock, snow, ledge * 0.72f);
            var c = Woods(x, z, h, s) && !Mtn.Valley.Contains(new Vector2(x, z)) ? shade : snow;
            c = Color.Lerp(c, rock, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1.2f, s)));
            // Wind-scoured rock bands up high.
            if (h > 70) c = Color.Lerp(c, rock, 0.35f * Mathf.Clamp01((Mathf.PerlinNoise(x / 25f, z / 25f) - 0.55f) * 4) * Mathf.Clamp01(s * 2));
            return c;
        }

        /// For the mountains past the edge of the map (Beyond): the same paint, turning to grass by green.
        internal static bool PineLand(float x, float z, float h, float slope) => h > 4 && Woods(x, z, h, slope);
        internal static Material SnowOver(Texture2D paint, Rect area)
        {
            var m = SnowGround(paint, area); if (m != null) return m;
            m = new Material(Shapes.Mat(Color.white, 0.12f)) { mainTexture = paint }; m.mainTextureScale = new Vector2(2 / area.width, 2 / area.height); m.mainTextureOffset = new Vector2(-area.xMin / area.width, -area.yMin / area.height); return m;
        }
        internal static Color32 SnowPaint(float x, float z, float h, float s, float green, bool field = false)
        {
            float n = Grain(x, z); var c = SnowColor(x, z, h, s, n);
            if (field) { c = Color.Lerp(c, new Color(0.40f + n, 0.49f + n, 0.25f), green); green = 0; }       // the pastures at the foot of the mountains
            c = Color.Lerp(c, new Color(0.43f + n, 0.6f + n, 0.36f), Mathf.Max(green, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-560, -640, z))));
            var l = c.linear * SnowDay; return snowReal ? (Color32)new Color(l.r / (2 * SnowR), l.g / (2 * SnowG), l.b / (2 * SnowB)) : (Color32)l;
        }
        static bool snowReal;

        Material MountainMat()
        {
            const int W = 1536, H = 2228; bool real = snowReal = Surf.Get("snow", (Color?)null, 1, true) != null;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[W * H];
            var f = Mtn.Field;
            Mtn.Grid(0, 0);   // makes the height grid first; every row below only reads it
            // Painted by the other cores while the rest of the world is built; Life picks it up at the end (MountainPainted).
            painting = (tex, px, System.Threading.Tasks.Task.Run(() => System.Threading.Tasks.Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    float x = f.xMin + (i + 0.5f) / W * f.width, z = f.yMin + (j + 0.5f) / H * f.height;
                    float h = Mtn.Grid(x, z), s = Mtn.Slope(x, z);
                    float n = Grain(x, z); var c = SnowColor(x, z, h, s, n);
                    // The groomed runs: bright corduroy, and the packed sled trail.
                    if (x < -1440 && x > -1720 && z > 160 && z < 470 && Mtn.Groomed(x, z, 1.5f))
                        c = new Color(0.955f + n * 0.4f, 0.965f + n * 0.4f, 0.985f) * (0.975f + 0.025f * Mathf.Sin((x + z * 0.3f) * 3.1f));
                    else if (Mtn.OnSled(x, z, 0.8f)) c = new Color(0.86f + n, 0.87f + n, 0.89f + n);
                    // Grass where the foothills run down to the coast.
                    c = Color.Lerp(c, new Color(0.43f + n, 0.6f + n, 0.36f), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-560, -640, z)));
                    var l = c.linear * SnowDay; px[j * W + i] = real ? new Color(l.r / (2 * SnowR), l.g / (2 * SnowG), l.b / (2 * SnowB)) : l;
                }
            })));
            if (real) { var ground = SnowGround(tex, f); if (ground != null) return ground; }
            var m = Shapes.Mat(Color.white, 0.12f);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            return m;
        }

        (Texture2D tex, Color32[] px, System.Threading.Tasks.Task done) painting;

        /// The last of the building: the mountains' picture goes onto the graphics chip.
        public void MountainPainted()
        {
            if (painting.done == null) return;
            long t = Launch.Now; painting.done.Wait(); Launch.Job("waiting for mountain paint", t);
            painting.tex.SetPixels32(painting.px); painting.tex.Apply(true, true); painting = default;
        }

        void MountainGround()
        {
            var mat = MountainMat();
            // A fine mesh inside the world, a coarse one for the backdrop peaks past its edge.
            Chunks(Rect.MinMaxRect(World.xMin, Mtn.Field.yMin, Mtn.East, Mtn.NearN), 5, 121, mat, true);
            Chunks(Rect.MinMaxRect(Mtn.Field.xMin, Mtn.Field.yMin, World.xMin + 5, Mtn.Field.yMax), 12, 180, mat, false);
            RockOverMouths(mat); RockFace(PrisonBasin, 46);
            if (Mtn.NearN < Mtn.Field.yMax) Chunks(Rect.MinMaxRect(World.xMin, Mtn.NearN - 5, Mtn.East, Mtn.Field.yMax), 12, 180, mat, false);
        }

        void Chunks(Rect area, float step, float size, Material mat, bool roads)
        {
            var f = Mtn.Field; bool snowy = mat.name == "Mountain snow";
            for (float cx = area.xMin; cx < area.xMax - 0.1f; cx += size)
                for (float cz = area.yMin; cz < area.yMax - 0.1f; cz += size)
                {
                    float x1 = Mathf.Min(cx + size, area.xMax), z1 = Mathf.Min(cz + size, area.yMax);
                    int nx = Mathf.CeilToInt((x1 - cx) / step) + 1, nz = Mathf.CeilToInt((z1 - cz) / step) + 1;
                    var v = new Vector3[nx * nz]; var uv = new Vector2[nx * nz]; var nr = new Vector3[nx * nz]; var tan = new Vector4[nx * nz];
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            float x = Mathf.Min(cx + i * step, x1), z = Mathf.Min(cz + j * step, z1);
                            float y = Mtn.Grid(x, z);
                            // Tuck the ground just under the road surfaces.
                            if (roads && Mtn.OnPath(x, z, 1.0f) != null) y -= 0.25f;
                            // Flat ground sits a little under the town's streets and sidewalks.
                            y += Mathf.Abs(y) < 0.05f ? -0.03f : 0.006f;
                            v[i * nz + j] = new Vector3(x, y, z);
                            uv[i * nz + j] = snowy ? new Vector2(x, z) / 2 : new Vector2((x - f.xMin) / f.width, (z - f.yMin) / f.height); tan[i * nz + j] = new Vector4(1, 0, 0, -1);
                            float dx = Mtn.Grid(x + 2, z) - Mtn.Grid(x - 2, z), dz = Mtn.Grid(x, z + 2) - Mtn.Grid(x, z - 2);
                            nr[i * nz + j] = new Vector3(-dx / 4, 1, -dz / 4).normalized;
                        }
                    var tris = new List<int>((nx - 1) * (nz - 1) * 6); var cut = Basement.All.FindAll(b => b.Cut.Overlaps(Rect.MinMaxRect(cx, cz, x1, z1)));
                    var ev = new List<Vector3>(); var eu = new List<Vector2>(); var en = new List<Vector3>(); var et = new List<Vector4>();
                    for (int i = 0; i + 1 < nx; i++)
                        for (int j = 0; j + 1 < nz; j++)
                        {
                            int a = i * nz + j, b = (i + 1) * nz + j, c = (i + 1) * nz + j + 1, d = i * nz + j + 1;
                            // A tunnel mouth opens here: leave a hole (the portal's face covers its edges).
                            if (roads && Mtn.PortalHole((v[a].x + v[c].x) / 2, (v[a].z + v[c].z) / 2)) continue;
                            var cell = Rect.MinMaxRect(v[a].x, v[a].z, v[c].x, v[c].z);
                            if (roads && cut.Exists(q => q.Cut.Overlaps(cell)))
                            {
                                // The open cut of a garage ramp: only what's left of this square round it.
                                var left = new List<Rect> { cell }; foreach (var q in cut) left = Basement.Without(left, q.Cut);
                                foreach (var bit in left)
                                {
                                    int at = v.Length + ev.Count;
                                    foreach (var p in new[] { new Vector2(bit.xMin, bit.yMin), new Vector2(bit.xMin, bit.yMax), new Vector2(bit.xMax, bit.yMax), new Vector2(bit.xMax, bit.yMin) })
                                    {
                                        float s = Mathf.InverseLerp(cell.xMin, cell.xMax, p.x), t = Mathf.InverseLerp(cell.yMin, cell.yMax, p.y);
                                        ev.Add(new Vector3(p.x, Mathf.Lerp(Mathf.Lerp(v[a].y, v[b].y, s), Mathf.Lerp(v[d].y, v[c].y, s), t), p.y)); eu.Add(new Vector2(Mathf.Lerp(uv[a].x, uv[c].x, s), Mathf.Lerp(uv[a].y, uv[c].y, t))); en.Add(nr[a]); et.Add(tan[a]);
                                    }
                                    tris.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
                                }
                                continue;
                            }
                            tris.Add(a); tris.Add(d); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(b);
                        }
                    if (ev.Count > 0) { v = v.Concat(ev).ToArray(); uv = uv.Concat(eu).ToArray(); nr = nr.Concat(en).ToArray(); tan = tan.Concat(et).ToArray(); }
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, normals = nr, tangents = tan, triangles = tris.ToArray() };
                    mesh.RecalculateBounds(); MeshPack.Early(mesh);
                    var go = new GameObject("Mountains");
                    go.transform.SetParent(pineRoot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        // ---------- The pass and the logging road ----------

        static Vector3 OnRoad(Vector2 p, float lift) => new Vector3(p.x, Mtn.H(p.x, p.y) + lift, p.y);

        void MountainRoad(Mtn.Path p)
        {
            var surface = new MB(); var white = new MB(); var yellow = new MB(); var bank = new MB(); var posts = new MB(); var reflect = new MB();
            var legs = Legs(p);
            float half = p.Half;
            for (int k = 0; k < legs.Count; k++)
            {
                var (a, b) = legs[k];
                var dir = (b - a).normalized; var right = new Vector2(dir.y, -dir.x);
                float len = (b - a).magnitude;
                float s0 = k > 0 ? half : p.StartInset, s1 = k < legs.Count - 1 ? len - half : len - p.EndInset;
                // The road surface, in 2 m steps so it follows the grade.
                Strip(surface, a, dir, right, 0, half * 2, s0, s1, 0.05f, 2);
                // The corner square where this leg turns into the next.
                if (k > 0)
                {
                    const int G = 4;
                    for (int i = 0; i < G; i++)
                        for (int j = 0; j < G; j++)
                        {
                            Vector2 P(int u, int w) => a + new Vector2(-half + u * half * 2 / G, -half + w * half * 2 / G);
                            surface.Quad(OnRoad(P(i, j), 0.05f), OnRoad(P(i, j + 1), 0.05f), OnRoad(P(i + 1, j + 1), 0.05f), OnRoad(P(i + 1, j), 0.05f));
                        }
                }
                if (!p.Dirt)
                {
                    // Double yellow down the middle, dashed lane lines, white edge lines.
                    Strip(yellow, a, dir, right, -0.14f, 0.12f, s0 + 1, s1 - 1, 0.07f, 4);
                    Strip(yellow, a, dir, right, 0.14f, 0.12f, s0 + 1, s1 - 1, 0.07f, 4);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Strip(white, a, dir, right, side * (half - 0.35f), 0.15f, s0 + 1, s1 - 1, 0.07f, 4);
                        for (float s = s0 + 2; s + 3 < s1 - 1; s += 9) Strip(white, a, dir, right, side * half / 2, 0.13f, s, s + 3, 0.07f, 3);
                    }
                }
                // Plowed snowbanks along both edges, and marker posts.
                foreach (int side in new[] { -1, 1 })
                {
                    for (float s = s0 + 1; s + 2 <= s1 - 1; s += 2)
                    {
                        var c0 = a + dir * s; var c1 = a + dir * (s + 2);
                        if (NearPad(c0 + right * side * (half + 2)) || NearPad(c1 + right * side * (half + 2))) continue;
                        var foot = c0 + right * side * (half + 1); if (Basement.Driveway(foot.x, foot.y, 1) || Basement.Driveway(foot.x + dir.x * 2, foot.y + dir.y * 2, 1)) continue;   // the way down to a garage
                        if (p.Name == "Pinecrest Pass" && Mathf.Abs(c0.y - 430) < 1 && c0.x < -795 && c0.x > -905) continue;   // in the snow shed
                        if (p.Name == "Pinecrest Pass" && side > 0 == (right.y > 0) && Mathf.Abs(c0.y - 400) < 1 && Mathf.Abs(c0.x - StripRoadX) < 9) continue;   // the dragway gate
                        if (p.Name == "Pinecrest Pass" && side > 0 != (right.y > 0) && Mathf.Abs(c0.y - 400) < 1 && Mathf.Abs(c0.x - DriftGateX) < 9) continue;   // the drift park gate
                        if (p.Name == "Pinecrest Pass" && Mathf.Abs(c0.y - 400) < 1 && (side > 0 == (right.y > 0) ? Mathf.Abs(c0.x - LegendsDoorX) < 6 : Mathf.Abs(c0.x - IronDoorX) < 5.5f)) continue;   // the drives into Legends and Iron Horse
                        float n0 = Mathf.PerlinNoise(c0.x * 0.2f, c0.y * 0.2f) * 0.35f, n1 = Mathf.PerlinNoise(c1.x * 0.2f, c1.y * 0.2f) * 0.35f;
                        var in0 = OnRoad(c0 + right * side * (half + 0.1f), 0.05f); var in1 = OnRoad(c1 + right * side * (half + 0.1f), 0.05f);
                        var top0 = OnRoad(c0 + right * side * (half + 0.9f), 0.35f + n0); var top1 = OnRoad(c1 + right * side * (half + 0.9f), 0.35f + n1);
                        top0.y = Mathf.Max(top0.y, Mtn.Grid(top0.x, top0.z) + 0.3f); top1.y = Mathf.Max(top1.y, Mtn.Grid(top1.x, top1.z) + 0.3f);
                        var o0p = c0 + right * side * (half + 2.3f); var o1p = c1 + right * side * (half + 2.3f);
                        var out0 = new Vector3(o0p.x, Mtn.Grid(o0p.x, o0p.y) + 0.02f, o0p.y); var out1 = new Vector3(o1p.x, Mtn.Grid(o1p.x, o1p.y) + 0.02f, o1p.y);
                        bank.Quad(in0, top0, top1, in1);
                        bank.Quad(top0, out0, out1, top1);
                    }
                    if (p.Dirt) continue;
                    for (float s = s0 + 8; s < s1 - 4; s += 32)
                    {
                        var c = a + dir * s + right * side * (half + 0.6f);
                        if (NearPad(c)) continue;
                        var at = OnRoad(c, 0);
                        posts.Box(at + Vector3.up * 0.55f, new Vector3(0.12f, 1.1f, 0.12f));
                        reflect.Box(at + Vector3.up * 0.95f + new Vector3(dir.x, 0, dir.y) * -0.07f * side, new Vector3(0.14f, 0.16f, 0.14f));
                    }
                }
            }
            Emit(surface, p.Dirt ? Shapes.Mat(Shapes.Hex(p.Name == "Runaway Truck Ramp" ? "#9C8E7A" : "#8C7355"), 0.05f) : Look.Asphalt(), p.Name, false);
            Emit(white, White, "Road lines");
            Emit(yellow, Yellow, "Center line");
            Emit(bank, PineSnow, "Snowbanks");
            Emit(posts, White, "Marker posts");
            Emit(reflect, Shapes.Glow(Shapes.Hex("#FF9F43")), "Reflectors");
        }

        static bool NearPad(Vector2 p)
        {
            foreach (var (r, _) in Mtn.Pads)
            {
                var g = r; g.xMin -= 3; g.yMin -= 3; g.xMax += 3; g.yMax += 3;
                if (g.Contains(p)) return true;
            }
            return false;
        }

        /// A strip along a leg at a sideways offset, following the ground.
        static void Strip(MB mb, Vector2 a, Vector2 dir, Vector2 right, float off, float width, float s0, float s1, float lift, float step)
        {
            if (s1 <= s0) return;
            float w = width / 2;
            for (float s = s0; s < s1 - 0.01f; s += step)
            {
                float e = Mathf.Min(s + step, s1);
                var c0 = a + dir * s + right * off; var c1 = a + dir * e + right * off;
                mb.Quad(OnRoad(c0 - right * w, lift), OnRoad(c0 + right * w, lift), OnRoad(c1 + right * w, lift), OnRoad(c1 - right * w, lift));
            }
        }

        /// The summit snow shed: a concrete roof over the road, a wall on the uphill side and
        /// columns on the valley side, lit inside.
        void SnowShed()
        {
            const float Z = 430, X0 = -900, X1 = -800, Sec = 10;
            var g = new GameObject("Snow shed").transform; g.SetParent(pineRoot, false);
            var lamp = Shapes.Glow(Shapes.Hex("#FFE2A8"));
            for (float x = X0 + Sec / 2; x < X1; x += Sec)
            {
                float h = Mtn.H(x, Z);
                Shapes.Box(g, V(x, h + 6.9f, Z), V(Sec + 0.05f, 0.6f, 16), PineConcrete, "Shed roof");
                Shapes.Box(g, V(x, h + 7.3f, Z + 0.4f), V(Sec + 0.05f, 0.3f, 15.6f), PineSnow, "Snow on the roof");
                Shapes.Box(g, V(x, h + 3.4f, Z + 7.3f), V(Sec + 0.05f, 7.4f, 0.9f), PineConcrete, "Shed wall");
                Solids.Add(Rect.MinMaxRect(x - Sec / 2, Z + 6.8f, x + Sec / 2, Z + 7.8f));
                Shapes.Box(g, V(x, h + 6.5f, Z), V(1.6f, 0.12f, 0.5f), lamp, "Shed light");
                foreach (float cx in x + Sec / 2 >= X1 - 0.1f ? new[] { x - Sec / 2, x + Sec / 2 } : new[] { x - Sec / 2 })
                {
                    float ch = Mtn.H(cx, Z);
                    Shapes.Box(g, V(cx, ch + 3.4f, Z - 7.3f), V(0.9f, 7.0f, 0.9f), PineConcrete, "Shed column");
                    Solids.Add(new Rect(cx - 0.5f, Z - 7.8f, 1, 1));
                }
            }
            float he = Mtn.H(X1, Z);
            Sign(V(X1 + 0.4f, he + 5.9f, Z), 90, "PINECREST PASS  ·  SUMMIT  ·  ELEV 7,240 FT", "#2F6B4F", 11, 1.1f, g);
            float hw = Mtn.H(X0, Z);
            Sign(V(X0 - 0.4f, hw + 5.9f, Z), 270, "PINECREST PASS  ·  SUMMIT  ·  ELEV 7,240 FT", "#2F6B4F", 11, 1.1f, g);
        }

        /// The hairpin lookout and the Pinecrest Overlook: paved pull-outs with rails and a viewer.
        void Lookouts()
        {
            var names = new[] { "HAIRPIN LOOKOUT  ·  ELEV 6,100 FT", "PINECREST OVERLOOK" };
            // The rails go on the sides away from the road.
            var open = new[] { "n", "e" };
            for (int i = 0; i < Mtn.Pads.Count; i++)
            {
                var (r, h) = Mtn.Pads[i];
                var pave = new MB();
                pave.Quad(V(r.xMin, h + 0.05f, r.yMin), V(r.xMin, h + 0.05f, r.yMax), V(r.xMax, h + 0.05f, r.yMax), V(r.xMax, h + 0.05f, r.yMin));
                Emit(pave, Look.Asphalt(), "Lookout");
                var g = new GameObject("Lookout rails").transform; g.SetParent(pineRoot, false);
                void Rail(Vector3 a, Vector3 b)
                {
                    var c = (a + b) / 2; var d = b - a;
                    bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
                    Shapes.Box(g, c + V(0, 1.0f, 0), alongX ? V(d.magnitude, 0.12f, 0.12f) : V(0.12f, 0.12f, d.magnitude), PineRail, "Rail");
                    Shapes.Box(g, c + V(0, 0.55f, 0), alongX ? V(d.magnitude, 0.08f, 0.08f) : V(0.08f, 0.08f, d.magnitude), PineRail, "Rail");
                    for (float t = 0; t <= d.magnitude; t += 3) Shapes.Box(g, a + d.normalized * t + V(0, 0.55f, 0), V(0.14f, 1.1f, 0.14f), PineTrim, "Rail post");
                    Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.2f, Mathf.Min(a.z, b.z) - 0.2f, Mathf.Max(a.x, b.x) + 0.2f, Mathf.Max(a.z, b.z) + 0.2f));
                }
                Vector3 C(float x, float z) => V(x, h + 0.05f, z);
                if (open[i] != "s") Rail(C(r.xMin, r.yMin), C(r.xMax, r.yMin));
                if (open[i] != "n") Rail(C(r.xMin, r.yMax), C(r.xMax, r.yMax));
                if (open[i] != "w") Rail(C(r.xMin, r.yMin), C(r.xMin, r.yMax));
                if (open[i] != "e") Rail(C(r.xMax, r.yMin), C(r.xMax, r.yMax));
                // A coin viewer at the far rail and a sign.
                var view = i == 0 ? C(r.center.x, r.yMin + 1.2f) : C(r.xMin + 1.2f, r.center.y);
                Shapes.Cylinder(g, view + V(0, 0.55f, 0), V(0.12f, 0.55f, 0.12f), PineTrim, "Viewer stand");
                Shapes.RoundedBox(g, view + V(0, 1.3f, 0), V(0.5f, 0.32f, 0.36f), Shapes.Mat(Shapes.Hex("#2F6B4F"), 0.5f), "Viewer", false, 0.08f);
                var signAt = i == 0 ? C(r.xMin + 3, r.yMax - 1.5f) : C(r.xMax - 1.5f, r.yMax - 3);
                Sign(signAt + V(0, 2.2f, 0), i == 0 ? 0 : 90, names[i], "#5A3E2B", 6.5f, 0.9f, g);
                Shapes.Box(g, signAt + V(-0.9f, 1.1f, 0), V(0.14f, 2.2f, 0.14f), PineTrim, "Sign post");
                Shapes.Box(g, signAt + V(0.9f, 1.1f, 0), V(0.14f, 2.2f, 0.14f), PineTrim, "Sign post");
                Parking.Add(r);
            }
        }

        void PassSigns()
        {
            var g = new GameObject("Pass signs").transform; g.SetParent(pineRoot, false);
            void Post(Vector3 at, float yaw, string text, string color, float w, float hgt)
            {
                Sign(at + V(0, 2.4f, 0), yaw, text, color, w, hgt, g);
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                Shapes.Box(g, at + side * (w / 2 - 0.4f) + V(0, 1.2f, 0), V(0.14f, 2.4f, 0.14f), PineRail, "Sign post");
                Shapes.Box(g, at - side * (w / 2 - 0.4f) + V(0, 1.2f, 0), V(0.14f, 2.4f, 0.14f), PineRail, "Sign post");
                Solids.Add(new Rect(at.x - 0.4f, at.z - 0.4f, 0.8f, 0.8f));
            }
            // Leaving the city: the chains sign with flashing beacons.
            var chains = V(-505, 0, 400 - 8.5f);
            Post(chains, 90, "PINECREST PASS  ·  CHAINS REQUIRED WHEN FLASHING", "#1F5E3A", 7, 1.6f);
            foreach (int s in new[] { -1, 1 })
            {
                var b = Shapes.Ball(g, chains + V(0.3f, 3.6f, s * 2.6f), 0.36f, Shapes.Glow(Shapes.Hex("#FFB020")), "Beacon");
                ChainLights.Add(b.GetComponent<Renderer>());
            }
            Post(OnRoad(new Vector2(-600, 400 - 8.5f), 0), 90, "STEEP GRADE  ·  8%  ·  NEXT 4 MILES", "#D9A21B", 5, 1.2f);
            Post(OnRoad(new Vector2(-640 + 8.5f, 262), 0), 0, "SHARP CURVE  ·  15 MPH", "#D9A21B", 4, 1.1f);
            Post(OnRoad(new Vector2(-780 - 8.5f, 395), 0), 180, "SHARP CURVE  ·  15 MPH", "#D9A21B", 4, 1.1f);
            Post(OnRoad(new Vector2(-920 + 8.5f, 85), 0), 0, "RUNAWAY TRUCK RAMP  ·  RIGHT", "#D9A21B", 5, 1.2f);
            Post(OnRoad(new Vector2(-920 - 8.5f, 380), 0), 180, "TRUCKS USE LOW GEAR", "#D9A21B", 4.5f, 1.1f);
            Post(V(-1051, 0, 118), 180, "WELCOME TO PINECREST  ·  EST. 1889  ·  ELEV 6,900 FT", "#5A3E2B", 7, 1.6f);
            Post(V(-498, 0, -160 + 6), 90, "OLD LOGGING ROAD  ·  PINECREST 6 MI", "#5A3E2B", 5.5f, 1.2f);
            // Barrels at the top of the truck ramp.
            var ramp = Mtn.Paths[2];
            var end = ramp.P[1];
            for (int i = -1; i <= 1; i++)
            {
                var at = OnRoad(end + new Vector2(i * 1.6f, 1.2f), 0);
                Shapes.Cylinder(g, at + V(0, 0.55f, 0), V(0.6f, 0.55f, 0.6f), Shapes.Mat(Shapes.Hex("#F2C230"), 0.3f), "Sand barrel");
            }
        }

        // ---------- Crystal Lake ----------

        void CrystalLake()
        {
            var g = new GameObject("Crystal Lake").transform; g.SetParent(pineRoot, false);
            var c = Mtn.LakeC; var rr = Mtn.LakeR;
            // The water, an ice rim around it, and the beach of packed snow.
            var water = new MB(); var ice = new MB();
            const int Seg = 56;
            for (int i = 0; i < Seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / Seg, a1 = (i + 1) * Mathf.PI * 2 / Seg;
                Vector3 E(float a, float k, float y) => V(c.x + Mathf.Cos(a) * rr.x * k, y, c.y + Mathf.Sin(a) * rr.y * k);
                water.Quad(E(a0, 0, Mtn.LakeY), E(a0, 0.86f, Mtn.LakeY), E(a1, 0.86f, Mtn.LakeY), E(a1, 0, Mtn.LakeY));
                ice.Quad(E(a0, 0.84f, Mtn.LakeY + 0.02f), E(a0, 0.97f, Mtn.LakeY + 0.02f), E(a1, 0.97f, Mtn.LakeY + 0.02f), E(a1, 0.84f, Mtn.LakeY + 0.02f));
            }
            Emit(water, Surf.Water("#1F5468", 0.5f), "Lake water", false, g);
            Emit(ice, Shapes.Mat(Shapes.Hex("#DDEBF3"), 0.7f), "Shore ice", false, g);
            // You can't walk out onto the water, except along the dock.
            float dx0 = PineDock.x - 1.4f, dx1 = PineDock.x + 1.4f, dockEnd = Mtn.LakeC.y + 30;
            for (float x = c.x - rr.x; x < c.x + rr.x; x += 4)
            {
                float xm = Mathf.Clamp(x + 2, c.x - rr.x + 0.1f, c.x + rr.x - 0.1f);
                float hz = rr.y * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((xm - c.x) / rr.x, 2))) - 1.0f;
                if (hz <= 0) continue;
                float x1 = Mathf.Min(x + 4, c.x + rr.x);
                if (x1 <= dx0 || x >= dx1) { Solids.Add(Rect.MinMaxRect(x, c.y - hz, x1, c.y + hz)); continue; }
                if (x < dx0) Solids.Add(Rect.MinMaxRect(x, c.y - hz, dx0, c.y + hz));
                if (x1 > dx1) Solids.Add(Rect.MinMaxRect(dx1, c.y - hz, x1, c.y + hz));
                Solids.Add(Rect.MinMaxRect(Mathf.Max(x, dx0), c.y - hz, Mathf.Min(x1, dx1), dockEnd - 0.3f));
            }
            // The dock out from the north shore.
            float dz1 = c.y + rr.y + 4;
            LakeShore(dockEnd, dz1, V(PineDock.x + 7, 0, c.y + rr.y + 4.5f)); Solids.Add(new Rect(PineDock.x + 6, c.y + rr.y + 2.2f, 2, 4.6f));
            var house = V(PineDock.x - 14, 0, c.y + rr.y + 9);
            LogBuilding(house, 180, 9, 7, 3.6f, "#6B4A33", "#2F4F3E", 0, null, null);
            for (int i = 0; i < 4; i++)
            {
                var at = V(c.x - 44 + i * 26, 0, c.y + rr.y + 8);
                if (Mathf.Abs(at.x - PineDock.x) < 8 || Mathf.Abs(at.x - house.x) < 8) continue;
                Bench(g, at, 180);
            }
        }

        void Bench(Transform g, Vector3 at, float yaw)
        {
            var b = new GameObject("Bench").transform; b.SetParent(g, false);
            b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
            var k = new Kit { Chart = true }; LogBench(new Pen(k, 0, 0, 180)); k.Build(b, "Log bench", true, true);
            Solids.Add(new Rect(at.x - 0.9f, at.z - 0.3f, 1.8f, 0.6f));
        }

        // ---------- The town ----------

        // Main Street, west to east: (name, width). The gap between two shops is 3 m.
        static readonly (string name, float w)[] PineNorthWest = { ("Pinecrest General Store", 18), ("Summit Books", 15), ("Alpine Bakery", 16), ("Elk Horn Saloon", 18), ("Bear Paw Pharmacy", 14), ("Glacier Gallery", 15), ("Juniper & Wool", 18), ("Powder House Skis", 18) };
        static readonly (string name, float w)[] PineNorthEast = { ("Mountain Mercantile", 18), ("Pinecrest Outfitters", 18), ("Trailhead Coffee", 14), ("Antler Antiques", 15), ("Pinecrest Fire Dept.", 24), ("Silver Screen Cinema", 19), ("Hearthside Inn", 24) };
        static readonly (string name, float w)[] PineSouthWest = { ("Black Bear Brewing Co.", 18), ("Copper Kettle Fondue", 15), ("Snowcap Sweets", 16), ("Pinecrest Post Office", 18), ("Ridge Realty", 14), ("Lantern Toys", 18), ("Old Hearth Ironworks", 16), ("Frost & Fern Florist", 17) };
        static readonly (string name, float w)[] PineSouthEast = { ("Pine Cone Diner", 18), ("Woodsmoke BBQ", 16), ("Basecamp Barbers", 17), ("Mountain Mutual Bank", 18), ("Pinecrest Town Hall", 18) };
        static readonly string[] PineWalls = { "#7A5236", "#8C5E3C", "#6B4A33", "#9E3B2F", "#3E6B4F", "#D8CBB0", "#5E6B78" };
        static readonly string[] PineRoofs = { "#2F4F3E", "#8B2E2A", "#3C434E", "#4A3A2E" };

        void PineTown()
        {
            PutTownLot("Pinecrest", V(ElkX - 4 - Sidewalk - 0.4f, 0, 370), 270);      // the car dealership on Elk Street
            float walk = PineMainW / 2 + Sidewalk + 0.3f;
            // Main Street: shops on both sides, west and east of Elk Street.
            ShopRow(LodgeX + 7.6f, PineMainZ + walk, 180, PineNorthWest);
            ShopRow(ElkX + 7.6f, PineMainZ + walk, 180, PineNorthEast);
            ShopRow(LodgeX + 7.6f, PineMainZ - walk, 0, PineSouthWest);
            ShopRow(ElkX + 7.6f, PineMainZ - walk, 0, PineSouthEast);
            // Homes: facing the lake along Lakeshore Drive, and both sides of North Road.
            int k = 0;
            foreach (var (x0, x1) in new[] { (LodgeX + 8f, ElkX - 8f), (ElkX + 8f, PineAveX - 8f) })
            {
                for (float x = x0 + 9; x < x1 - 8; x += 25, k++)
                {
                    if (Mathf.Abs(x - Mtn.Logging.P[Mtn.Logging.P.Length - 1].x) < 12) continue;
                    LogBuilding(V(x, 0, PineLakeZ + 4.5f + Sidewalk + 4), 180, 12, 10, 4.2f, PineWalls[k % PineWalls.Length], PineRoofs[k % PineRoofs.Length], 0, null, null);
                }
                for (float x = x0 + 12; x < x1 - 8; x += 25, k++)
                    pineNorthHomes.Add(LogBuilding(V(x, 0, PineNorthZ - 4 - Sidewalk - 4), 0, 12, 10, 4.2f, PineWalls[(k + 3) % PineWalls.Length], PineRoofs[(k + 1) % PineRoofs.Length], 0, null, null));
                for (float x = x0 + 8; x < x1 - 8; x += 22, k++)
                { AFrame(V(x, 0, PineNorthZ + 4 + Sidewalk + 4), 180, PineWalls[(k + 5) % PineWalls.Length]); pineAFrames.Add(V(x, 0, PineNorthZ + 4 + Sidewalk + 4)); }
            }
            // The Timber Lodge on the lake, east of the logging road.
            float lodgeFront = PineLakeZ - 4.5f - Sidewalk - 3.2f;
            LogBuilding(V(-1172, 0, lodgeFront), 0, 64, 24, 11, "#6B4A33", "#2F4F3E", 3, "TIMBER LODGE", "#2F4F3E");
            PineLodgeDoor = V(-1172, 0, lodgeFront + 3.4f);
            PineStreet();
            // Pines through the blocks between the shops and the homes.
            var rng = new System.Random(41);
            foreach (var (z0, z1) in new[] { (PineLakeZ + 26f, PineMainZ - 27f), (PineMainZ + 27f, PineNorthZ - 22f) })
                for (int i = 0; i < 26; i++)
                {
                    float x = LodgeX + 12 + (float)rng.NextDouble() * (PineAveX - LodgeX - 24), z = z0 + (float)rng.NextDouble() * (z1 - z0);
                    if (Mathf.Abs(x - ElkX) < 10 || x > PineSquare.xMin - 4 && z > PineSquare.yMin - 5 && z < PineMainZ) continue;
                    TownFir(V(x, 0, z), 7 + (float)rng.NextDouble() * 6);
                }
            // And between the houses, two or three to a yard.
            foreach (var b in pineBlocks.ToArray())
                if (b.Foot.width > 6 && b.Foot.width < 13.5f && Mathf.Abs(b.At.z - PineMainZ) > 60 && b.G.position.y < 1 && b.G.position.x > LodgeX && b.G.position.x < PineAveX && b.At.z > PineLakeZ)
                    foreach (var o in new[] { V(b.Foot.width / 2 + 3.6f, 0, 1.5f), V(-b.Foot.width / 2 - 4.2f, 0, -3), V(3, 0, b.At.z > PineNorthZ ? 9.5f : -9.5f) })
                        TownFir(b.At + o, 6.5f + (float)rng.NextDouble() * 6);
            // People out walking around the blocks.
            float hw = 4 + 0.8f, mw = PineMainW / 2 + 0.8f, lw = 4.5f + 0.8f;
            ExtraWalks.Add(new List<Vector3> { V(LodgeX + hw, 0, PineMainZ - mw), V(ElkX - hw, 0, PineMainZ - mw), V(ElkX - hw, 0, PineLakeZ + lw), V(LodgeX + hw, 0, PineLakeZ + lw) });
            ExtraWalks.Add(new List<Vector3> { V(ElkX + hw, 0, PineMainZ - mw), V(PineAveX - hw, 0, PineMainZ - mw), V(PineAveX - hw, 0, PineLakeZ + lw), V(ElkX + hw, 0, PineLakeZ + lw) });
            ExtraWalks.Add(new List<Vector3> { V(LodgeX + hw, 0, PineNorthZ - hw), V(ElkX - hw, 0, PineNorthZ - hw), V(ElkX - hw, 0, PineMainZ + mw), V(LodgeX + hw, 0, PineMainZ + mw) });
            ExtraWalks.Add(new List<Vector3> { V(ElkX + hw, 0, PineNorthZ - hw), V(PineAveX - hw, 0, PineNorthZ - hw), V(PineAveX - hw, 0, PineMainZ + mw), V(ElkX + hw, 0, PineMainZ + mw) });
            ExtraWalks.Add(new List<Vector3> { V(LodgeX + 6, 0, PineLakeZ - lw), V(-1290, 0, PineLakeZ - lw), V(PineDock.x + 3, 0, Mtn.LakeC.y + Mtn.LakeR.y + 5.5f), V(PineDock.x - 24, 0, Mtn.LakeC.y + Mtn.LakeR.y + 5.5f) });
        }

        void ShopRow(float x, float frontZ, float yaw, (string name, float w)[] shops)
        {
            foreach (var (name, w) in shops)
            {
                var front = V(x + w / 2, 0, frontZ + (yaw > 90 ? 2.4f : -2.4f));
                var door = LogBuilding(front, yaw, w, 14, 7.2f, "#8C5E3C", "#3C434E", name == "Pinecrest Fire Dept." ? 2 : 1, name, null);
                if (name == "Pine Cone Diner") { PineDinerDoor = door; PineDinerYaw = yaw + 180; }
                if (name == "Pinecrest General Store") { PineStoreDoor = door; PineStoreYaw = yaw + 180; }
                if (name == "Pinecrest Fire Dept.") PineFireDoor = door;
                if (name == "Pinecrest Outfitters") SetSite("outfit", door - Quaternion.Euler(0, yaw, 0) * V(0, 0, 3.3f), yaw + 180);
                if (name == "Black Bear Brewing Co.") SetSite("blackbear", door - Quaternion.Euler(0, yaw, 0) * V(0, 0, 3.3f), yaw + 180);
                if (name == "Silver Screen Cinema") SetSite("cinema", door - Quaternion.Euler(0, yaw, 0) * V(0, 0, 3.3f), yaw + 180);
                x += w + 3;
            }
        }

        // ---------- The woods ----------

        /// Thousands of snowy pines, built into a few big meshes so they cost little to draw.
        void Forest()
        {
            var green = Shapes.Mat(Shapes.Hex("#2E5A3E"), 0.1f);
            var dark = Shapes.Mat(Shapes.Hex("#24473A"), 0.1f);
            var bark = Shapes.Mat(Shapes.Hex("#4A3426"), 0.1f);
            var rng = new System.Random(7);
            const float Chunk = 220;
            for (float cx = Mtn.Field.xMin; cx < Mtn.East; cx += Chunk)
                for (float cz = Mtn.Field.yMin; cz < Mtn.Field.yMax; cz += Chunk)
                {
                    var a = new MB(); var b = new MB(); var snow = new MB(); var trunk = new MB();
                    bool inside = cx + Chunk > World.xMin && cz < 860;   // beyond that nobody gets close: the lighter trees
                    float step = inside ? 11 : 18;
                    var patch = new FirPatch[9]; FirPatch At(Vector3 p) { int k = Mathf.Clamp((int)((p.x - cx) * 3 / Chunk), 0, 2) * 3 + Mathf.Clamp((int)((p.z - cz) * 3 / Chunk), 0, 2); return patch[k] ??= new FirPatch(); }
                    for (float x = cx; x < Mathf.Min(cx + Chunk, Mtn.East - 25); x += step)
                        for (float z = cz; z < Mathf.Min(cz + Chunk, Mtn.Field.yMax); z += step)
                        {
                            float px = x + (float)rng.NextDouble() * step * 0.9f, pz = z + (float)rng.NextDouble() * step * 0.9f;
                            float h = Mtn.Grid(px, pz), s = Mtn.Slope(px, pz);
                            if (!Woods(px, pz, h, s)) continue;
                            var v2 = new Vector2(px, pz);
                            var vin = Mtn.Valley; vin.xMin += 30; vin.yMin += 30; vin.xMax -= 30; vin.yMax -= 30;
                            if (vin.Contains(v2)) continue;
                            if (Mtn.InLake(px, pz, 14)) continue;
                            if (MountainClear(px, pz)) continue;
                            if (Mtn.OnPath(px, pz, 7) != null || NearPad(v2)) continue;
                            if (Mtn.Valley.Contains(v2) && OnRoad(v2.x, v2.y, 6)) continue;
                            float th = 7 + (float)rng.NextDouble() * 8, r = th * (0.28f + (float)rng.NextDouble() * 0.06f);
                            var at = new Vector3(px, h - 0.2f, pz);
                            float tw = (float)rng.NextDouble() * 6;
                            // The beltway's deck runs along the foot of the mountains here, 12 m up: no crowns through it.
                            if (px > Mtn.East - 28 && pz > -480 && pz < 490) { rng.Next(2); continue; }
                            trunk.Cone(at, 0.35f, 0, th * 0.35f, 5, tw);
                            if (inside)
                            {
                                rng.Next(2); PlantFir(At(at), at, th, r, tw);
                                if (Mtn.Valley.Contains(v2)) Solids.Add(new Rect(px - 0.5f, pz - 0.5f, 1, 1));
                                continue;
                            }
                            var tier = rng.Next(2) == 0 ? a : b;
                            tier.Cone(at, r, th * 0.18f, th * 0.72f, 7, tw);
                            tier.Cone(at, r * 0.72f, th * 0.45f, th, 7, tw + 0.3f);
                            snow.Cone(at, r * 0.42f, th * 0.74f, th + 0.12f, 7, tw + 0.3f);
                            if (Mtn.Valley.Contains(v2)) Solids.Add(new Rect(px - 0.5f, pz - 0.5f, 1, 1));
                        }
                    foreach (var (at, tall) in pineTown)
                    {
                        if (at.x < cx || at.x >= cx + Chunk || at.z < cz || at.z >= cz + Chunk) continue;
                        float tw = at.x * 1.7f + at.z, r = tall * 0.29f; trunk.Cone(at, 0.35f, 0, tall * 0.35f, 5, tw); PlantFir(At(at), at, tall, r, tw);
                    }
                    for (int k = 0; k < 9; k++) if (patch[k] != null) { patch[k].Green = Emit(patch[k].G, k % 2 == 0 ? green : dark, "Pines", true, null, true)?.GetComponent<MeshFilter>().sharedMesh; patch[k].Snow = Emit(patch[k].S, PineSnow, "Snow on the pines", false, null, true)?.GetComponent<MeshFilter>().sharedMesh; patch[k].G = patch[k].S = null; }
                    Emit(a, green, "Pines", inside);
                    Emit(b, dark, "Pines", inside);
                    Emit(snow, PineSnow, "Snow on the pines");
                    Emit(trunk, bark, "Pine trunks");
                }
        }

        bool OnRoad(float x, float z, float pad)
        {
            var q = new Vector2(x, z);
            foreach (var r in Roads)
            {
                var a = r.Area; a.xMin -= pad; a.yMin -= pad; a.xMax += pad; a.yMax += pad;
                if (a.Contains(q)) return true;
            }
            return false;
        }
    }
}
