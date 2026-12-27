using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Route 9 (a divided highway along the east side, with exits at Maple Lane, Downtown
    /// Avenue, Hillcrest Road and Willow Circle) and the Flats past it: a rundown part of
    /// town with boarded-up row houses, the Starlite Motel, vacant lots behind chain-link,
    /// burned-out cars, trash and streetlights that barely work.
    public partial class Town
    {
        public const float HighwayX = 170, FlatsEast = 290;
        public static readonly Rect FlatsArea = new Rect(HighwayX + 8, -214, FlatsEast - HighwayX, 108);
        public readonly List<Light> FlatsLights = new List<Light>();
        public readonly List<Vector3> FlatsWalls = new List<Vector3>();   // spots against walls (for people sitting)
        public readonly List<(Vector3 a, Vector3 b)> FlatsBeats = new List<(Vector3, Vector3)>();   // sidewalk stretches to pace

        static readonly Material Grime = Surf.Get("concrete", "#6E6A62");
        static readonly Material Board = Surf.Get("timber", "#8A6A45");
        static readonly Material Char = Shapes.Mat(Shapes.Hex("#26221F"), 0.15f);
        static readonly Material Rust = Surf.Get("corrugated", "#7A4A2E");
        static readonly Material Jersey = Surf.Get("concrete", "#BDB8AE");
        static readonly Material SignGreen = Shapes.Mat(Shapes.Hex("#1F6B45"), 0.3f);

        // ---------- Route 9 ----------

        void Highway()
        {
            // A concrete divider down the middle, broken only at the exits.
            var exits = Nodes.FindAll(n => n.V != null && n.V.Name == "Route 9");
            exits.Sort((a, b) => a.P.z.CompareTo(b.P.z));
            for (int i = 0; i + 1 < exits.Count; i++)
            {
                float z0 = exits[i].P.z + 8, z1 = exits[i + 1].P.z - 8;
                if (z1 - z0 < 2) continue;
                foreach (var (f0, f1) in FlatParts(exits[i].V, z0, z1))   // the hills carry their own barrier
                {
                    if (f1 - f0 < 0.5f) continue;
                    Shapes.Box(root, V(HighwayX, 0.4f, (f0 + f1) / 2), V(0.5f, 0.8f, f1 - f0), Jersey, "Divider");
                    AddGroundMedian(exits[i].V, f0, f1, 0.25f, new Rect(HighwayX - 0.3f, f0, 0.6f, f1 - f0));
                }
            }
            // Big green exit signs on gantries before each exit, both directions.
            int k = 1;
            foreach (var n in exits)
            {
                string name = n.H.Name;
                foreach (int dir in new[] { -1, 1 })
                {
                    float z = n.P.z + dir * 22;
                    if (z > LoopN - 14 || z < LoopS + 14) continue;
                    // Not with a post in the road next to it (the Loop 1 service road).
                    for (int i = 0; i < 8 && (PostOnRoad(HighwayX - 8.2f, z) || PostOnRoad(HighwayX + 8.2f, z)); i++) z += dir * 2;
                    var g = new GameObject("Exit gantry").transform;
                    g.SetParent(root, false);
                    g.position = V(HighwayX, 0, z);
                    Shapes.Box(g, V(-8.2f, 3.2f, 0), V(0.3f, 6.4f, 0.3f), Pole, "Post");
                    Shapes.Box(g, V(8.2f, 3.2f, 0), V(0.3f, 6.4f, 0.3f), Pole, "Post");
                    Shapes.Box(g, V(0, 6.2f, 0), V(16.6f, 0.35f, 0.35f), Pole, "Beam");
                    Sign(V(HighwayX + dir * 3.4f, 5.2f, z), dir > 0 ? 180 : 0, "EXIT " + k + "  " + name, "#1F6B45", 6.4f, 1.3f);
                    Solids.Add(new Rect(HighwayX - 8.4f, z - 0.2f, 0.4f, 0.4f));
                    Solids.Add(new Rect(HighwayX + 8.0f, z - 0.2f, 0.4f, 0.4f));
                }
                k++;
            }
            Sign(V(HighwayX + 10, 2.4f, -40), 270, "ROUTE 9", "#2D6CDF", 3.2f, 1.2f);
            Pins.Add((new Vector2(HighwayX, -90), Shapes.Hex("#2D6CDF"), "Route 9"));
        }

        // ---------- The Flats ----------

        void Flats()
        {
            // Patchy dirt and dead grass instead of lawn.
            Look.Ground(root, FlatsArea, -0.006f, Look.Dirt(0.4f), "Flats ground");
            Look.Ground(root, new Rect(FlatsArea.xMin, FlatsArea.yMax, FlatsArea.width, 17.5f), -0.006f, Look.Dirt(0.4f), "Flats ground");     // the yards north of Downtown Avenue
            Map.Add((FlatsArea, Shapes.Hex("#8B7D63"), 1));
            FlatsHouses();      // TownHoods.cs
            Motel(V(258, 0, -176));
            // Burned-out cars by the curb.
            foreach (var (at, yaw) in new[] { (V(196, 0, -117.6f), 90f), (V(246.5f, 0, -106.4f), 270f), (V(214, 0, -164.3f), 92f), (V(276, 0, -155.6f), 268f), (V(236.2f, 0, -140), 4f) })
                BurnedCar(at, yaw);
            // Sidewalk beats for the people who pace.
            FlatsBeats.Add((V(186, 0, -106.6f), V(222, 0, -106.6f)));
            FlatsBeats.Add((V(238, 0, -117.4f), V(282, 0, -117.4f)));
            FlatsBeats.Add((V(186, 0, -164.6f), V(222, 0, -164.6f)));
            FlatsBeats.Add((V(225.4f, 0, -125), V(225.4f, 0, -155)));
            FlatsBeats.Add((V(238, 0, -201.4f), V(282, 0, -201.4f)));
            // Old chain-link along the highway side.
            ChainLink(V(HighwayX + 9.5f, 0, -120), V(HighwayX + 9.5f, 0, -152));
            ChainLink(V(HighwayX + 9.5f, 0, -168), V(HighwayX + 9.5f, 0, -198));
            Sign(V(HighwayX + 12, 2.2f, -108.2f), 180, "THE FLATS", "#5A4E44", 3.4f, 1.0f);
        }

        void VacantLot(Vector3 at, Vector3 front)
        {
            var right = Vector3.Cross(Vector3.up, front);
            Look.Ground(root, new Rect(at.x - 4.8f, at.z - 4.2f, 9.6f, 8.4f), 0.004f, Look.Dirt(0.6f), "Vacant lot");
            ChainLink(at + front * 4.2f - right * 4.6f, at + front * 4.2f + right * 4.6f);
            TrashPile(at - front * 1.5f + right * 2.0f);
            TrashPile(at + right * -2.5f);
            Catalog.Spawn(root, new[] { "dumpster" }, at - front * 2.6f - right * 2.8f, Quaternion.LookRotation(front).eulerAngles.y, V(1.8f, 1.4f, 1.1f), true, "Dumpster"); Dumpsters.Add(at - front * 2.6f - right * 2.8f);
        }

        internal static Material SeeThrough(Color c)
        {
            var m = Shapes.Mat(c, 0.3f);
            m = new Material(m);
            m.color = c;
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            return m;
        }

        static Material wireMesh;
        /// Diamonds of wire with nothing between them, eight to a tile.
        internal static Material WireMesh
        {
            get
            {
                if (wireMesh != null) return wireMesh;
                const int n = 256, cell = 32; var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int p = (x + y) % cell, q = (x - y + n) % cell; float near = Mathf.Min(Mathf.Min(p, cell - p), Mathf.Min(q, cell - q));
                        float a = Mathf.Clamp01(1.9f - near * 0.75f); byte g = (byte)(150 - near * 22);
                        px[y * n + x] = new Color32(g, g, (byte)(g + 4), (byte)(a * 255));
                    }
                var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Chain-link", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
                t.SetPixels32(px); t.Apply(true, true);
                wireMesh = SeeThrough(Color.white); wireMesh.SetTexture("_BaseMap", t);
                return wireMesh;
            }
        }

        void ChainLink(Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude; var dir = d / len; var up = Vector3.up;
            var kit = new Kit { Chart = true };
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f));
            for (int i = 0; i <= n; i++) { var q = a + d * (i / (float)n); kit.Tube(Rust, q, q + up * 2.05f, 0.03f, 7); kit.Dome(Rust, q + up * 2.05f, 0.04f, 0.04f, 7, 2); }
            kit.Tube(Rust, a + up * 2.0f, b + up * 2.0f, 0.022f, 6); kit.Tube(Rust, a + up * 0.12f, b + up * 0.12f, 0.008f, 4);
            var t = new Vector2(len / 0.62f, 2.0f / 0.62f); var low = up * 0.05f; var high = up * 2.0f;
            kit.Quad(WireMesh, a + low, a + high, b + high, b + low, Vector2.zero, new Vector2(0, t.y), t, new Vector2(t.x, 0));
            kit.Quad(WireMesh, b + low, b + high, a + high, a + low, Vector2.zero, new Vector2(0, t.y), t, new Vector2(t.x, 0));
            kit.Build(root, "Chain-link", false, true);
            var min = Vector3.Min(a, b); var max = Vector3.Max(a, b);
            Solids.Add(new Rect(min.x - 0.1f, min.z - 0.1f, max.x - min.x + 0.2f, max.z - min.z + 0.2f));
        }

        void TrashPile(Vector3 at)
        {
            var kit = new Kit { Chart = true }; var bag = Pt("#1E2126", 0.55f); var card = Surf.Get("timber", "#A98A62", 0.3f);
            for (int i = 0; i < 5; i++)
            {
                float r = 0.24f + i % 3 * 0.05f; var p = at + V(Mathf.Sin(i * 2.1f) * 0.5f, 0, Mathf.Cos(i * 1.7f) * 0.45f);
                kit.Dome(bag, p, r, r * 1.5f, 9, 4); kit.Cyl(bag, p + Vector3.up * r * 1.42f, 0.03f, 0.1f, 6, true, 0.5f, 0.07f);
            }
            kit.Box(card, at + V(0.75f, 0.19f, -0.4f), V(0.5f, 0.38f, 0.42f), Quaternion.Euler(0, 24, 0), Vector2.one * 0.5f, true); kit.Box(card, at + V(0.7f, 0.46f, -0.42f), V(0.36f, 0.16f, 0.3f), Quaternion.Euler(0, -12, 4), Vector2.one * 0.5f, true);
            for (int i = 0; i < 6; i++) kit.Cyl(Pt(i % 2 == 0 ? "#4F6B3E" : "#7A5230", 0.7f), at + V(Mathf.Cos(i * 2.6f) * 0.95f, 0, Mathf.Sin(i * 2.6f) * 0.85f), 0.035f, 0.2f, 7, true, 0.5f, 0.015f);
            kit.Build(root, "Trash", true, true);
        }

        void BurnedCar(Vector3 at, float yaw)
        {
            var car = Catalog.Spawn(root, new[] { "sedan", "hatchback-sports" }, at, yaw, V(1.9f, 1.4f, 4.2f), true, "Burned car");
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = i % 2 == 0 ? Char : Rust;
                r.sharedMaterials = mats;
            }
            var q = Quaternion.Euler(0, yaw, 0);
            var c = q * V(1, 0, 2.2f);
            Solids.Add(new Rect(at.x - Mathf.Abs(c.x), at.z - Mathf.Abs(c.z), Mathf.Abs(c.x) * 2, Mathf.Abs(c.z) * 2));
        }

        void Motel(Vector3 at)
        {
            var g = new GameObject("Starlite Motel").transform;
            g.SetParent(root, false);
            g.position = at;
            MotelRooms(at);     // TownHoods.cs
            Sign(at + V(9.67f, 7.9f, 7.64f), 0, "STARL TE MOTEL", "#8E2F4A", 4.2f, 1.2f);
            Sign(at + V(9.67f, 7.9f, 7.40f), 180, "STARL TE MOTEL", "#8E2F4A", 4.2f, 1.2f);
            var neon = new GameObject("Neon").AddComponent<Light>();
            neon.transform.SetParent(g, false);
            neon.transform.localPosition = V(9.6f, 6.9f, 8.4f);
            neon.type = LightType.Point; neon.range = 10; neon.intensity = 1.6f; neon.color = Shapes.Hex("#FF4F7B"); neon.shadows = LightShadows.None;
            FlatsLights.Add(neon);
            for (int i = 0; i < 3; i++) FlatsWalls.Add(at + V(-6 + i * 6, 0, 0.9f));
        }
    }
}
