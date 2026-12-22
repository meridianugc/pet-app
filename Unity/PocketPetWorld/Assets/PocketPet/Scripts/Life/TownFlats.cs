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

        static readonly Material Grime = Shapes.Mat(Shapes.Hex("#6E6A62"), 0.1f);
        static readonly Material Board = Shapes.Mat(Shapes.Hex("#8A6A45"), 0.05f);
        static readonly Material Char = Shapes.Mat(Shapes.Hex("#26221F"), 0.15f);
        static readonly Material Rust = Shapes.Mat(Shapes.Hex("#7A4A2E"), 0.1f);
        static readonly Material Jersey = Shapes.Mat(Shapes.Hex("#BDB8AE"), 0.15f);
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
            Map.Add((FlatsArea, Shapes.Hex("#8B7D63"), 1));
            string[] rows = { "building-type-a", "building-type-c", "building-type-f", "building-type-k", "building-type-b", "building-type-h", "building-type-d" };
            int k = 0;
            // Row houses along both sides of each street, with gaps for vacant lots.
            foreach (var (z, front) in new[] { (-101.5f, Vector3.back), (-122.5f, Vector3.forward), (-151f, Vector3.back), (-169f, Vector3.forward), (-197f, Vector3.back) })
            {
                for (float x = 186; x <= 280; x += 11)
                {
                    if (Mathf.Abs(x - 230) < 9 || Mathf.Abs(x - FlatsEast) < 8) continue;
                    k++;
                    var at = V(x, 0, z);
                    if (k % 5 == 2) { VacantLot(at, front); continue; }
                    if (k % 9 == 4 && z == -169f) continue;   // room for the motel
                    var b = Building(new[] { rows[k % rows.Length], "building-type-a" }, at, front, V(8, 7, 8), "Row house");
                    Weather(b, k);
                    Boards(at, front, 9, k);
                    var wallSpot = at + front * 4.8f + Vector3.Cross(Vector3.up, front) * ((k % 2 == 0 ? 1 : -1) * 2.2f);
                    FlatsWalls.Add(wallSpot);
                    if (k % 4 == 0) TrashPile(at + front * 4.4f + Vector3.Cross(Vector3.up, front) * -3.2f);
                }
            }
            Motel(V(258, 0, -176));
            // Burned-out cars by the curb.
            foreach (var (at, yaw) in new[] { (V(196, 0, -117.6f), 90f), (V(252, 0, -106.4f), 270f), (V(214, 0, -164.3f), 92f), (V(276, 0, -155.6f), 268f), (V(236.2f, 0, -140), 4f) })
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

        void Boards(Vector3 at, Vector3 front, float width, int k)
        {
            // Plywood over some windows and a stripe of spray paint.
            var right = Vector3.Cross(Vector3.up, front);
            var face = at + front * 4.05f;
            float yaw = Quaternion.LookRotation(front).eulerAngles.y;
            for (int i = -1; i <= 1; i++)
            {
                if ((i + k) % 2 == 0) continue;
                var b = Shapes.Box(root, face + right * (i * 2.8f) + Vector3.up * (1.9f + (k % 2) * 2.6f), V(1.6f, 1.2f, 0.06f), Board, "Boards");
                b.transform.rotation = Quaternion.Euler(0, yaw, (i * 7 + k * 3) % 9 - 4);
            }
            var tag = Shapes.Box(root, face + right * ((k % 3 - 1) * 2.2f) + Vector3.up * 0.9f, V(2.4f, 0.5f, 0.04f), Shapes.Mat(Shapes.Hex(k % 3 == 0 ? "#D9527A" : k % 3 == 1 ? "#45B6A8" : "#E6A43A"), 0.2f), "Graffiti");
            tag.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        void VacantLot(Vector3 at, Vector3 front)
        {
            var right = Vector3.Cross(Vector3.up, front);
            Look.Ground(root, new Rect(at.x - 4.8f, at.z - 4.2f, 9.6f, 8.4f), 0.004f, Look.Dirt(0.6f), "Vacant lot");
            ChainLink(at + front * 4.2f - right * 4.6f, at + front * 4.2f + right * 4.6f);
            TrashPile(at - front * 1.5f + right * 2.0f);
            TrashPile(at + right * -2.5f);
            Catalog.Spawn(root, new[] { "dumpster" }, at - front * 2.6f - right * 2.8f, Quaternion.LookRotation(front).eulerAngles.y, V(1.8f, 1.4f, 1.1f), true, "Dumpster");
        }

        /// Dirty, faded paint: darker and browner than the same house in Maple.
        static void Weather(GameObject b, int k)
        {
            var tint = Color.Lerp(new Color(0.62f, 0.57f, 0.52f), new Color(0.55f, 0.55f, 0.58f), (k % 3) / 2f);
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                foreach (var m in mats)
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                    else if (m.HasProperty("_Color")) m.color = m.color * tint;
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
                }
                r.materials = mats;
            }
        }

        static Material SeeThrough(Color c)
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

        void ChainLink(Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude; var dir = d / len;
            var mesh = SeeThrough(new Color(0.62f, 0.64f, 0.68f, 0.28f));
            for (float s = 0; s <= len + 0.01f; s += 1.3f)
                Shapes.Cylinder(root, a + dir * s + Vector3.up * 1.1f, V(0.05f, 1.1f, 0.05f), Rust, "Fence post");
            var panel = Shapes.Box(root, (a + b) / 2 + Vector3.up * 1.05f, V(0.03f, 1.9f, len), mesh, "Chain-link");
            panel.transform.rotation = Quaternion.LookRotation(dir);
            panel.transform.localScale = V(0.03f, 1.9f, len);
            var top = Shapes.Box(root, (a + b) / 2 + Vector3.up * 2.0f, V(0.06f, 0.06f, len), Rust, "Rail");
            top.transform.rotation = Quaternion.LookRotation(dir);
            var min = Vector3.Min(a, b); var max = Vector3.Max(a, b);
            Solids.Add(new Rect(min.x - 0.1f, min.z - 0.1f, max.x - min.x + 0.2f, max.z - min.z + 0.2f));
        }

        void TrashPile(Vector3 at)
        {
            var bag = Shapes.Mat(Shapes.Hex("#22252B"), 0.55f);
            for (int i = 0; i < 4; i++)
            {
                float s = 0.45f + (i % 2) * 0.15f;
                Shapes.Ball(root, at + V(Mathf.Sin(i * 2.1f) * 0.5f, s * 0.42f, Mathf.Cos(i * 1.7f) * 0.45f), s, bag, "Trash bag");
            }
            Shapes.Box(root, at + V(0.7f, 0.18f, -0.4f), V(0.5f, 0.36f, 0.4f), Shapes.Mat(Shapes.Hex("#9C7B55"), 0.1f), "Box");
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
            var wall = Shapes.Mat(Shapes.Hex("#B9A888"), 0.1f);
            var door = Shapes.Mat(Shapes.Hex("#4B6B8A"), 0.2f);
            // Two-story row of rooms facing Hillcrest, with a walkway and rail upstairs.
            Shapes.Box(g, V(0, 2.8f, -3), V(20, 5.6f, 6), wall, "Rooms");
            Shapes.Box(g, V(0, 5.75f, -2.6f), V(20.6f, 0.3f, 7.2f), Grime, "Roof");
            Shapes.Box(g, V(0, 2.8f, 0.6f), V(20, 0.2f, 1.6f), Grime, "Walkway");
            Shapes.Box(g, V(0, 3.4f, 1.35f), V(20, 0.08f, 0.08f), Rust, "Rail");
            for (int i = 0; i < 6; i++)
            {
                float x = -8.2f + i * 3.3f;
                Shapes.Box(g, V(x, 1.05f, 0.02f), V(0.95f, 2.1f, 0.06f), door, "Door");
                Shapes.Box(g, V(x, 3.95f, 0.02f), V(0.95f, 2.1f, 0.06f), door, "Door");
                Shapes.Box(g, V(x + 1.3f, 1.6f, 0.02f), V(1.1f, 0.8f, 0.05f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#FFD58A" : "#3A3F4A")), "Window");
            }
            // The tall sign with half its letters out.
            Shapes.Box(g, V(11.5f, 3.5f, 1.5f), V(0.3f, 7, 0.3f), Pole, "Sign pole");
            Sign(at + V(11.5f, 7.4f, 1.5f), 180, "STARL TE MOTEL", "#8E2F4A", 4.2f, 1.2f);
            var neon = new GameObject("Neon").AddComponent<Light>();
            neon.transform.SetParent(g, false);
            neon.transform.localPosition = V(11.5f, 6.8f, 2.6f);
            neon.type = LightType.Point; neon.range = 10; neon.intensity = 1.6f; neon.color = Shapes.Hex("#FF4F7B"); neon.shadows = LightShadows.None;
            FlatsLights.Add(neon);
            Solids.Add(new Rect(at.x - 10, at.z - 6, 20, 6.2f));
            Map.Add((new Rect(at.x - 10, at.z - 6, 20, 6.2f), MapBlock, 3));
            for (int i = 0; i < 3; i++) FlatsWalls.Add(at + V(-6 + i * 6, 0, 0.9f));
        }
    }
}
