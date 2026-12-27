using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cedar Cottage: a Pacific Northwest cottage at the end of Cedar Lane, north of Loop 1 and
    /// across town from Maple Lane. Sage shingle siding, white trim, a steep cedar roof, a deep
    /// front porch, window boxes, a picket fence with a rose arbor, raised garden beds, a lily
    /// pond and tall firs all around.
    public partial class Town
    {
        public const float CedarX = -40, CedarEnd = 176;
        public static readonly Rect CottageLot = Rect.MinMaxRect(-60, 178, -20, 214);
        public static readonly Rect CottageFoot = Rect.MinMaxRect(-46, 193, -34, 203);
        public static readonly Vector3 CottageDoor = new Vector3(-40, 0, 192.9f);
        public static readonly Vector3 CottageStand = new Vector3(-40, 0, 189.6f);
        public static readonly Vector3 CottageGate = new Vector3(-40, 0, 179.2f);
        public static readonly Vector3[] CottageBeds = { new Vector3(-53.5f, 0, 186), new Vector3(-53.5f, 0, 190.5f), new Vector3(-26.5f, 0, 186), new Vector3(-26.5f, 0, 190.5f) };
        public static readonly Vector3 CottageSwing = new Vector3(-43.6f, 0, 191.2f);
        public static readonly Vector3 CottagePond = new Vector3(-27f, 0, 205f);
        public static readonly Vector3 CottageGreenhouse = new Vector3(-53f, 0, 205f);
        public readonly List<Renderer> CottageWindows = new List<Renderer>();
        public GameObject CottageLights, CottageSwingSet, CottageGreen, CottageFlowers;
        /// The greenhouse stops you only once it's there.
        public static Rect GreenhouseFoot => new Rect(CottageGreenhouse.x - 2, CottageGreenhouse.z - 1.5f, 4, 3);
        readonly List<Light> cottageLamps = new List<Light>();

        void CottageRoads()
        {
            Roads.Add(new Road { Name = "Cedar Lane", Horizontal = false, At = CedarX, From = LoopN, To = CedarEnd, Width = 7 });
        }

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);

        /// A flat triangle (both sides), for gable ends.
        static void Tri(Transform p, Vector3 a, Vector3 b, Vector3 c, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            var mesh = new Mesh();
            mesh.vertices = new[] { a, b, c, a, c, b };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.zero, Vector2.up, Vector2.right };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        void CottageLand()
        {
            var g = new GameObject("Cedar Cottage").transform;
            g.SetParent(root, false);
            var lot = CottageLot;
            Look.Ground(g, lot, 0.006f, Look.Lawn(0.5f), "Cottage lawn");
            Map.Add((lot, Shapes.Hex("#7FB07A"), 2));
            Pins.Add((new Vector2(CedarX, 196), Shapes.Hex("#E98BB0"), "Cedar Cottage"));
            var rng = new System.Random(4242);

            var siding = M("#8FA38C", 0.18f);        // sage shingle
            var sidingDark = M("#7E937B", 0.18f);
            var trim = M("#F6F3EC", 0.4f);
            var roof = M("#4A4440", 0.12f);           // weathered cedar shake, dark
            var roofEdge = M("#3A3532", 0.1f);
            var stone = M("#8E8A84", 0.1f);
            var stoneDark = M("#6F6B66", 0.1f);
            var deck = Look.Wood("#A9825C", 1);
            var door = M("#C9707A", 0.45f);           // dusty rose Dutch door
            var brass = M("#C9A34A", 0.85f);
            var glass = M("#CFE3EE", 0.95f);
            var f = CottageFoot;
            float wallH = 3.1f, cx = f.center.x, z0 = f.yMin, z1 = f.yMax, x0 = f.xMin, x1 = f.xMax;

            // Stone foundation and lap siding (stacked boards with shadow lines).
            Shapes.Box(g, V(cx, 0.25f, f.center.y), V(f.width + 0.3f, 0.5f, f.height + 0.3f), stone, "Foundation");
            for (int i = 0; i < 12; i++) Shapes.Box(g, V(x0 + 0.6f + (float)rng.NextDouble() * (f.width - 1.2f), 0.18f + (float)rng.NextDouble() * 0.2f, z0 - 0.16f), V(0.4f + (float)rng.NextDouble() * 0.4f, 0.14f, 0.04f), stoneDark, "Stone");
            Shapes.Box(g, V(cx, 0.5f + wallH / 2, f.center.y), V(f.width, wallH, f.height), siding, "Walls", true);
            for (float y = 0.62f; y < 0.5f + wallH; y += 0.24f)
            {
                Shapes.Box(g, V(cx, y, z0 - 0.015f), V(f.width + 0.02f, 0.03f, 0.03f), sidingDark, "Lap");
                Shapes.Box(g, V(cx, y, z1 + 0.015f), V(f.width + 0.02f, 0.03f, 0.03f), sidingDark, "Lap");
                Shapes.Box(g, V(x0 - 0.015f, y, f.center.y), V(0.03f, 0.03f, f.height + 0.02f), sidingDark, "Lap");
                Shapes.Box(g, V(x1 + 0.015f, y, f.center.y), V(0.03f, 0.03f, f.height + 0.02f), sidingDark, "Lap");
            }
            // Corner boards.
            foreach (var x in new[] { x0, x1 }) foreach (var z in new[] { z0, z1 }) Shapes.Box(g, V(x, 0.5f + wallH / 2, z), V(0.18f, wallH, 0.18f), trim, "Corner board");
            Solids.Add(Rect.MinMaxRect(x0 - 0.2f, z0 - 0.2f, x1 + 0.2f, z1 + 0.2f));

            // Steep gable roof, ridge running front to back, with deep eaves and a front gable end.
            float rise = 3.4f, half = f.width / 2 + 0.55f, top = 0.5f + wallH;
            float slope = Mathf.Atan2(rise, f.width / 2) * Mathf.Rad2Deg, len = Mathf.Sqrt(half * half + (rise * half / (f.width / 2)) * (rise * half / (f.width / 2)));
            foreach (var s in new[] { -1f, 1f })
            {
                var panel = Shapes.Box(g, V(cx + s * f.width / 4 + s * 0.05f, top + rise / 2 - 0.12f, f.center.y), V(len, 0.16f, f.height + 1.3f), roof, "Roof");
                panel.transform.rotation = Quaternion.Euler(0, 0, -s * slope);
                // Shake courses: thin ridges across the slope.
                for (int k = 1; k < 9; k++)
                {
                    float t = k / 9f;
                    var c = Shapes.Box(g, V(cx + s * (f.width / 2 + 0.5f) * (1 - t), top + rise * t - 0.02f, f.center.y), V(0.05f, 0.05f, f.height + 1.3f), roofEdge, "Shakes");
                    c.transform.rotation = Quaternion.Euler(0, 0, -s * slope);
                }
            }
            Shapes.Box(g, V(cx, top + rise + 0.02f, f.center.y), V(0.22f, 0.16f, f.height + 1.35f), roofEdge, "Ridge cap");
            foreach (var (z, n) in new[] { (z0 - 0.02f, "Front gable"), (z1 + 0.02f, "Back gable") })
            {
                Tri(g, V(x0, top, z), V(x1, top, z), V(cx, top + rise, z), siding, n);
                // Shingled gable: little scalloped rows.
                for (float y = top + 0.3f; y < top + rise - 0.4f; y += 0.3f)
                {
                    float w = f.width * (1 - (y - top) / rise);
                    Shapes.Box(g, V(cx, y, z + (z < f.center.y ? -0.02f : 0.02f)), V(w - 0.2f, 0.025f, 0.03f), sidingDark, "Gable course");
                }
                // Fascia boards along the gable.
                foreach (var s in new[] { -1f, 1f })
                {
                    var fb = Shapes.Box(g, V(cx + s * f.width / 4 + s * 0.15f, top + rise / 2 - 0.05f, z + (z < f.center.y ? -0.06f : 0.06f)), V(len, 0.18f, 0.08f), trim, "Fascia");
                    fb.transform.rotation = Quaternion.Euler(0, 0, -s * slope);
                }
            }
            // A round attic window in the front gable.
            var oculus = Shapes.Cylinder(g, V(cx, top + rise * 0.42f, z0 - 0.06f), V(0.8f, 0.03f, 0.8f), trim, "Attic window frame");
            oculus.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ocg = Shapes.Cylinder(g, V(cx, top + rise * 0.42f, z0 - 0.08f), V(0.62f, 0.02f, 0.62f), glass, "Attic window");
            ocg.transform.rotation = Quaternion.Euler(90, 0, 0);
            CottageWindows.Add(ocg.GetComponent<Renderer>());

            // Stone chimney on the west side.
            Shapes.Box(g, V(x0 - 0.45f, 3.3f, f.center.y + 1.5f), V(0.9f, 6.6f, 1.2f), stone, "Chimney");
            Shapes.Box(g, V(x0 - 0.45f, 6.68f, f.center.y + 1.5f), V(1.05f, 0.16f, 1.35f), stoneDark, "Chimney cap");
            for (int i = 0; i < 16; i++) Shapes.Box(g, V(x0 - 0.92f, 0.4f + i * 0.38f, f.center.y + 1.5f + ((i % 2) - 0.5f) * 0.3f), V(0.04f, 0.12f, 0.5f), stoneDark, "Chimney stone");

            // Windows: white frames, divided panes, flower boxes below the front ones.
            void Window(Vector3 at, float yaw, float w, float h, bool box)
            {
                var wg = new GameObject("Window").transform;
                wg.SetParent(g, false); wg.position = at; wg.rotation = Quaternion.Euler(0, yaw, 0);
                Shapes.Box(wg, Vector3.zero, V(w + 0.22f, h + 0.22f, 0.08f), trim, "Frame");
                var pane = Shapes.Box(wg, V(0, 0, -0.03f), V(w, h, 0.04f), glass, "Glass");
                CottageWindows.Add(pane.GetComponent<Renderer>());
                Shapes.Box(wg, V(0, 0, -0.06f), V(0.05f, h, 0.03f), trim, "Muntin");
                Shapes.Box(wg, V(0, 0, -0.06f), V(w, 0.05f, 0.03f), trim, "Muntin");
                Shapes.Box(wg, V(0, -h / 2 - 0.15f, -0.08f), V(w + 0.4f, 0.07f, 0.16f), trim, "Sill");
                foreach (var sx in new[] { -1f, 1f }) Shapes.Box(wg, V(sx * (w / 2 + 0.32f), 0, -0.02f), V(0.34f, h + 0.1f, 0.04f), M("#5E7A6B", 0.3f), "Shutter");
                if (!box) return;
                Shapes.Box(wg, V(0, -h / 2 - 0.38f, -0.2f), V(w + 0.2f, 0.3f, 0.32f), M("#6B8E6B", 0.3f), "Flower box");
                for (int i = 0; i < 6; i++)
                {
                    var col = new[] { "#F2A7C3", "#FFFFFF", "#E85D8A", "#B48CE0", "#F6D06E", "#FF8C69" }[i];
                    Shapes.Ball(wg, V(-w / 2 + 0.05f + i * (w / 5.5f), -h / 2 - 0.16f, -0.22f), 0.16f, M(col, 0.2f), "Bloom");
                }
                Shapes.Ball(wg, V(-w / 2 + 0.1f, -h / 2 - 0.32f, -0.4f), 0.14f, M("#4E8A4A", 0.2f), "Trailing ivy");
                Shapes.Ball(wg, V(w / 2 - 0.1f, -h / 2 - 0.36f, -0.4f), 0.12f, M("#4E8A4A", 0.2f), "Trailing ivy");
            }
            Window(V(x0 + 2.1f, 2.1f, z0 - 0.05f), 0, 1.2f, 1.3f, true);
            Window(V(x1 - 2.1f, 2.1f, z0 - 0.05f), 0, 1.2f, 1.3f, true);
            Window(V(x0 - 0.05f, 2.1f, z0 + 3.2f), 90, 1.0f, 1.2f, false);
            Window(V(x1 + 0.05f, 2.1f, z0 + 3.0f), 270, 1.0f, 1.2f, false);
            Window(V(x1 + 0.05f, 2.1f, z0 + 7.0f), 270, 1.0f, 1.2f, false);
            Window(V(x0 + 3, 2.1f, z1 + 0.05f), 180, 1.0f, 1.2f, false);
            Window(V(x1 - 3, 2.1f, z1 + 0.05f), 180, 1.0f, 1.2f, false);

            // Front door: dusty rose Dutch door with a little window, brass knob, lanterns either side.
            Shapes.Box(g, V(cx, 1.6f, z0 - 0.04f), V(1.35f, 2.35f, 0.1f), trim, "Door frame");
            Shapes.Box(g, V(cx, 1.03f, z0 - 0.09f), V(1.05f, 1.06f, 0.08f), door, "Door lower");
            Shapes.Box(g, V(cx, 2.15f, z0 - 0.09f), V(1.05f, 1.06f, 0.08f), door, "Door upper");
            Shapes.Box(g, V(cx, 1.59f, z0 - 0.12f), V(1.08f, 0.06f, 0.06f), trim, "Door ledge");
            var dw = Shapes.Box(g, V(cx, 2.25f, z0 - 0.14f), V(0.5f, 0.5f, 0.02f), glass, "Door window");
            CottageWindows.Add(dw.GetComponent<Renderer>());
            Shapes.Ball(g, V(cx + 0.38f, 1.5f, z0 - 0.16f), 0.08f, brass, "Knob");
            foreach (var sx in new[] { -1f, 1f })
            {
                Shapes.Box(g, V(cx + sx * 1.0f, 2.3f, z0 - 0.14f), V(0.2f, 0.34f, 0.2f), M("#2E2E2E", 0.6f), "Lantern");
                var lg = Shapes.Box(g, V(cx + sx * 1.0f, 2.3f, z0 - 0.16f), V(0.14f, 0.24f, 0.14f), Shapes.Glow(Shapes.Hex("#FFD89A")), "Lantern glow");
                var l = new GameObject("Porch light").AddComponent<Light>();
                l.transform.SetParent(g, false); l.transform.position = V(cx + sx * 1.0f, 2.2f, z0 - 0.6f);
                l.type = LightType.Point; l.range = 6; l.intensity = 0; l.color = Shapes.Hex("#FFD89A");
                cottageLamps.Add(l);
            }

            // Deep front porch with turned white columns, a railing, and a little porch gable.
            float pz0 = z0 - 2.6f;
            Shapes.Box(g, V(cx, 0.4f, (pz0 + z0) / 2), V(f.width - 1.0f, 0.2f, z0 - pz0), deck, "Porch deck");
            for (int i = 0; i < 3; i++) Shapes.Box(g, V(cx, 0.1f + i * 0.1f - 0.1f, pz0 - 0.25f - i * 0.3f + 0.3f), V(2.4f, 0.12f, 0.32f), deck, "Step");
            float ph = 2.9f;
            foreach (var x in new[] { x0 + 0.7f, cx - 1.6f, cx + 1.6f, x1 - 0.7f })
            {
                Shapes.Cylinder(g, V(x, 0.5f + ph / 2, pz0 + 0.2f), V(0.22f, ph / 2, 0.22f), trim, "Column");
                Shapes.Box(g, V(x, 0.6f, pz0 + 0.2f), V(0.34f, 0.2f, 0.34f), trim, "Column base");
                Shapes.Box(g, V(x, 0.5f + ph - 0.05f, pz0 + 0.2f), V(0.34f, 0.12f, 0.34f), trim, "Capital");
            }
            foreach (var (a, b) in new[] { (x0 + 0.7f, cx - 1.6f), (cx + 1.6f, x1 - 0.7f) })
            {
                Shapes.Box(g, V((a + b) / 2, 1.35f, pz0 + 0.2f), V(b - a, 0.08f, 0.12f), trim, "Rail");
                Shapes.Box(g, V((a + b) / 2, 0.62f, pz0 + 0.2f), V(b - a, 0.06f, 0.1f), trim, "Rail");
                for (float x = a + 0.2f; x < b - 0.1f; x += 0.2f) Shapes.Box(g, V(x, 0.98f, pz0 + 0.2f), V(0.05f, 0.7f, 0.05f), trim, "Baluster");
            }
            Shapes.Box(g, V(cx, 0.5f + ph + 0.12f, pz0 + 0.2f), V(f.width - 0.6f, 0.24f, 0.3f), trim, "Porch beam");
            var proof = Shapes.Box(g, V(cx, 0.5f + ph + 0.45f, (pz0 + z0) / 2 - 0.1f), V(f.width - 0.2f, 0.14f, z0 - pz0 + 0.8f), roof, "Porch roof");
            proof.transform.rotation = Quaternion.Euler(-14, 0, 0);
            Solids.Add(Rect.MinMaxRect(x0 + 0.4f, pz0, cx - 1.4f, pz0 + 0.4f));
            Solids.Add(Rect.MinMaxRect(cx + 1.4f, pz0, x1 - 0.4f, pz0 + 0.4f));
            // Potted ferns and a welcome mat.
            foreach (var x in new[] { cx - 1.25f, cx + 1.25f })
            {
                Shapes.Cylinder(g, V(x, 0.7f, pz0 + 0.6f), V(0.5f, 0.22f, 0.5f), M("#B5654A", 0.2f), "Pot");
                Catalog.Spawn(g, new[] { "Fern_1", "Plant_1" }, V(x, 0.9f, pz0 + 0.6f), x * 40, V(0.9f, 0.8f, 0.9f), true, "Fern");
            }
            Shapes.Box(g, V(cx, 0.51f, z0 - 0.5f), V(1.1f, 0.02f, 0.6f), M("#C9A77A", 0.05f), "Welcome mat");

            // The porch swing (an upgrade).
            CottageSwingSet = new GameObject("Porch swing");
            CottageSwingSet.transform.SetParent(g, false);
            var sw = CottageSwingSet.transform;
            Shapes.Box(sw, V(CottageSwing.x, 0.95f, CottageSwing.z), V(1.6f, 0.08f, 0.55f), Look.Wood("#F1EDE4", 1), "Swing seat");
            Shapes.Box(sw, V(CottageSwing.x, 1.25f, CottageSwing.z + 0.25f), V(1.6f, 0.55f, 0.06f), Look.Wood("#F1EDE4", 1), "Swing back");
            foreach (var sx in new[] { -0.75f, 0.75f }) Shapes.Box(sw, V(CottageSwing.x + sx, 2.15f, CottageSwing.z), V(0.025f, 2.3f, 0.025f), M("#888888", 0.7f), "Chain");
            Shapes.Box(sw, V(CottageSwing.x - 0.4f, 1.05f, CottageSwing.z), V(0.45f, 0.14f, 0.35f), M("#E9A8B8", 0.1f), "Cushion");
            Shapes.Box(sw, V(CottageSwing.x + 0.4f, 1.05f, CottageSwing.z), V(0.45f, 0.14f, 0.35f), M("#A8C8E9", 0.1f), "Cushion");

            // Stepping-stone path from the gate to the porch.
            for (float z = CottageGate.z + 1.2f; z < pz0 - 0.6f; z += 1.05f)
            {
                var st = Shapes.Cylinder(g, V(cx + Mathf.Sin(z * 0.7f) * 0.35f, 0.02f, z), V(0.95f, 0.02f, 0.75f), stone, "Stepping stone");
                st.transform.rotation = Quaternion.Euler(0, z * 37, 0);
            }

            // White picket fence around the lot, with a rose arbor over the gate.
            var picket = M("#F7F5EF", 0.3f);
            void Fence(Vector3 a, Vector3 b)
            {
                var d = b - a; float L = d.magnitude; var dir = d / L;
                var mid = (a + b) / 2;
                var r1 = Shapes.Box(g, mid + Vector3.up * 0.75f, V(0.05f, 0.07f, L), picket, "Fence rail"); r1.transform.rotation = Quaternion.LookRotation(dir);
                var r2 = Shapes.Box(g, mid + Vector3.up * 0.35f, V(0.05f, 0.07f, L), picket, "Fence rail"); r2.transform.rotation = Quaternion.LookRotation(dir);
                for (float s = 0.1f; s < L; s += 0.22f)
                {
                    var p = a + dir * s;
                    var pk = Shapes.Box(g, p + Vector3.up * 0.5f, V(0.09f, 1.0f, 0.03f), picket, "Picket");
                    pk.transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up));
                    var tip = Shapes.Box(g, p + Vector3.up * 1.02f, V(0.065f, 0.065f, 0.03f), picket, "Picket tip");
                    tip.transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)) * Quaternion.Euler(0, 0, 45);
                }
                var pr = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.1f, Mathf.Min(a.z, b.z) - 0.1f, Mathf.Max(a.x, b.x) + 0.1f, Mathf.Max(a.z, b.z) + 0.1f);
                Solids.Add(pr);
            }
            float fz = lot.yMin + 0.3f;
            Fence(V(lot.xMin + 0.3f, 0, fz), V(CottageGate.x - 1.0f, 0, fz));
            Fence(V(CottageGate.x + 1.0f, 0, fz), V(lot.xMax - 0.3f, 0, fz));
            Fence(V(lot.xMin + 0.3f, 0, fz), V(lot.xMin + 0.3f, 0, lot.yMax - 0.3f));
            Fence(V(lot.xMax - 0.3f, 0, fz), V(lot.xMax - 0.3f, 0, lot.yMax - 0.3f));
            Fence(V(lot.xMin + 0.3f, 0, lot.yMax - 0.3f), V(lot.xMax - 0.3f, 0, lot.yMax - 0.3f));
            // Arbor: two posts and an arch of roses.
            foreach (var sx in new[] { -0.95f, 0.95f }) Shapes.Box(g, V(CottageGate.x + sx, 1.15f, fz), V(0.14f, 2.3f, 0.14f), picket, "Arbor post");
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * i / 10f;
                var at = V(CottageGate.x - Mathf.Cos(a) * 0.95f, 2.3f + Mathf.Sin(a) * 0.55f, fz);
                Shapes.Box(g, at, V(0.12f, 0.12f, 0.3f), picket, "Arch");
            }
            CottageFlowers = new GameObject("Rose arbor").transform.gameObject;
            CottageFlowers.transform.SetParent(g, false);
            for (int i = 0; i < 26; i++)
            {
                float a = Mathf.PI * (float)rng.NextDouble();
                var at = V(CottageGate.x - Mathf.Cos(a) * 1.0f, 2.3f + Mathf.Sin(a) * 0.6f + (float)rng.NextDouble() * 0.1f, fz + ((float)rng.NextDouble() - 0.5f) * 0.3f);
                if (i % 7 == 0) at = V(CottageGate.x + (i % 2 == 0 ? -1 : 1) * 0.98f, 0.6f + (float)rng.NextDouble() * 1.5f, fz + 0.1f);
                Shapes.Ball(CottageFlowers.transform, at, 0.12f + (float)rng.NextDouble() * 0.06f, M(i % 3 == 0 ? "#3E7A3A" : i % 3 == 1 ? "#E8789B" : "#F3B4C8", 0.2f), "Rose");
            }
            Shapes.Box(g, V(CottageGate.x - 1.6f, 0.65f, fz - 0.3f), V(0.1f, 1.3f, 0.1f), picket, "Mailbox post");
            Shapes.RoundedBox(g, V(CottageGate.x - 1.6f, 1.35f, fz - 0.3f), V(0.3f, 0.3f, 0.5f), M("#5E7A6B", 0.4f), "Mailbox", false, 0.1f);
            Sign(V(CottageGate.x + 1.9f, 1.15f, fz - 0.15f), 0, "Cedar Cottage", "#6B8E6B", 1.6f, 0.36f, g);

            // Raised garden beds (the planting itself lives with the gardening code).
            foreach (var b in CottageBeds)
            {
                Shapes.Box(g, b + Vector3.up * 0.22f, V(2.6f, 0.44f, 1.3f), Look.Wood("#8A6A45", 1), "Raised bed");
                Shapes.Box(g, b + Vector3.up * 0.45f, V(2.4f, 0.03f, 1.1f), Look.Dirt(0.5f), "Soil");
                Solids.Add(new Rect(b.x - 1.3f, b.z - 0.65f, 2.6f, 1.3f));
            }

            // Greenhouse (an upgrade): white frame, glass panes, pots and seedlings inside.
            CottageGreen = new GameObject("Greenhouse");
            CottageGreen.transform.SetParent(g, false);
            var gh = CottageGreen.transform; var gc = CottageGreenhouse;
            var gglass = Shapes.Mat(new Color(0.85f, 0.95f, 1f, 1f), 0.95f);
            Shapes.Box(gh, gc + V(0, 1.1f, 0), V(4f, 2.2f, 3f), gglass, "Glass box");
            foreach (var sx in new[] { -1f, 1f })
            {
                var r = Shapes.Box(gh, gc + V(sx * 1.0f, 2.62f, 0), V(2.25f, 0.05f, 3.05f), gglass, "Glass roof");
                r.transform.rotation = Quaternion.Euler(0, 0, -sx * 25);
            }
            for (float x = -2; x <= 2.01f; x += 1) foreach (var z in new[] { -1.5f, 1.5f }) Shapes.Box(gh, gc + V(x, 1.1f, z), V(0.06f, 2.2f, 0.06f), picket, "Frame");
            Shapes.Box(gh, gc + V(0, 3.1f, 0), V(0.08f, 0.08f, 3.05f), picket, "Ridge");
            Shapes.Box(gh, gc + V(0, 0.45f, 0.9f), V(3.4f, 0.9f, 0.6f), Look.Wood("#8A6A45", 1), "Potting bench");
            for (int i = 0; i < 7; i++)
            {
                var pp = gc + V(-1.5f + i * 0.5f, 0.98f, 0.9f);
                Shapes.Cylinder(gh, pp, V(0.22f, 0.09f, 0.22f), M("#B5654A", 0.2f), "Pot");
                Shapes.Ball(gh, pp + V(0, 0.16f, 0), 0.22f, M(i % 2 == 0 ? "#5DA04F" : "#7DBF5E", 0.2f), "Seedling");
            }

            // Lily pond with stones, a cattail clump and lily pads.
            var pc = CottagePond;
            var pond = Shapes.Cylinder(g, pc + V(0, 0.03f, 0), V(5.5f, 0.02f, 3.8f), M("#4A8FA8", 0.85f), "Pond");
            Shapes.Cylinder(g, pc + V(0, 0.015f, 0), V(6.3f, 0.015f, 4.6f), stone, "Pond rim");
            for (int i = 0; i < 8; i++) Shapes.Cylinder(g, pc + V(Mathf.Cos(i * 0.9f) * 1.6f, 0.05f, Mathf.Sin(i * 1.3f) * 1.0f), V(0.45f, 0.01f, 0.45f), M("#4F8A43", 0.3f), "Lily pad");
            Shapes.Ball(g, pc + V(0.5f, 0.09f, 0.2f), 0.14f, M("#F7C6D6", 0.3f), "Lily");
            Shapes.Ball(g, pc + V(-1.1f, 0.09f, -0.4f), 0.12f, M("#FFFFFF", 0.3f), "Lily");
            for (int i = 0; i < 9; i++) Catalog.Spawn(g, new[] { "Rock_Medium_" + (1 + i % 3), "Rock_Medium_1" }, pc + V(Mathf.Cos(i * 0.7f) * 3.0f, -0.1f, Mathf.Sin(i * 0.7f) * 2.1f), i * 40, V(0.6f, 0.4f, 0.6f), true, "Pond stone");
            Solids.Add(new Rect(pc.x - 2.9f, pc.z - 1.9f, 5.8f, 3.8f));
            // A birdbath and a bench by the pond.
            Shapes.Cylinder(g, pc + V(-4.2f, 0.45f, -2.6f), V(0.18f, 0.45f, 0.18f), stone, "Birdbath stem");
            Shapes.Cylinder(g, pc + V(-4.2f, 0.95f, -2.6f), V(0.8f, 0.06f, 0.8f), stone, "Birdbath bowl");
            Shapes.Cylinder(g, pc + V(-4.2f, 0.99f, -2.6f), V(0.62f, 0.01f, 0.62f), M("#7FC1D6", 0.9f), "Birdbath water");

            // Hydrangeas along the foundation, ferns and foxgloves in the shade.
            for (int i = 0; i < 9; i++)
            {
                float x = x0 + 0.6f + i * (f.width - 1.2f) / 8f;
                if (Mathf.Abs(x - cx) < 2.2f) continue;
                Hydrangea(g, V(x, 0, pz0 - 0.9f), i % 2 == 0 ? "#8FB4E8" : "#E8A6C8");
            }
            foreach (var z in new[] { z0 + 1.5f, z0 + 4.5f, z0 + 7.5f })
            {
                Hydrangea(g, V(x1 + 1.0f, 0, z), "#B9A0E0");
                Catalog.Spawn(g, new[] { "Fern_1" }, V(x0 - 1.4f, 0, z + 1), z * 13, V(1.2f, 1.0f, 1.2f), true, "Fern");
            }
            for (int i = 0; i < 10; i++)
            {
                var fp = V(lot.xMin + 2 + (float)rng.NextDouble() * 6, 0, lot.yMin + 15 + (float)rng.NextDouble() * 18);
                Catalog.Spawn(g, new[] { i % 2 == 0 ? "Flower_3_Group" : "Flower_4_Group", "Bush_Common_Flowers" }, fp, i * 33, V(1.0f, 1.0f, 1.0f), true, "Wildflowers");
            }

            // String lights from the porch out to posts by the beds (an upgrade).
            CottageLights = new GameObject("String lights");
            CottageLights.transform.SetParent(g, false);
            var lt = CottageLights.transform;
            var bulb = Shapes.Glow(Shapes.Hex("#FFE3A8"));
            var posts = new[] { V(lot.xMin + 3, 0, 183), V(lot.xMax - 3, 0, 183) };
            foreach (var p in posts) Shapes.Box(lt, p + V(0, 1.6f, 0), V(0.12f, 3.2f, 0.12f), Look.Wood("#6E5236", 1), "Light post");
            foreach (var (a, b) in new[] { (posts[0] + V(0, 3.1f, 0), V(x0 + 0.7f, 3.4f, pz0 + 0.2f)), (posts[1] + V(0, 3.1f, 0), V(x1 - 0.7f, 3.4f, pz0 + 0.2f)), (posts[0] + V(0, 3.1f, 0), posts[1] + V(0, 3.1f, 0)) })
                for (int i = 0; i <= 14; i++)
                {
                    float t = i / 14f;
                    var p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.55f;
                    Shapes.Ball(lt, p, 0.09f, bulb, "Bulb");
                }

            // Tall Douglas firs and cedars all around: the Washington look.
            for (int i = 0; i < 34; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = 22 + (float)rng.NextDouble() * 26;
                var p = V(lot.center.x + Mathf.Cos(a) * r, 0, lot.center.y + Mathf.Sin(a) * r * 0.9f);
                if (Mathf.Abs(p.x - CedarX) < 7 && p.z < lot.yMin + 2) continue;   // keep the lane clear
                if (p.z < LoopN + 14) continue;
                float h = 11 + (float)rng.NextDouble() * 8;
                Catalog.Spawn(g, new[] { "Pine_" + (1 + i % 5), "Pine_1" }, p, (float)rng.NextDouble() * 360, V(h * 0.42f, h, h * 0.42f), true, "Fir");
                Solids.Add(new Rect(p.x - 0.6f, p.z - 0.6f, 1.2f, 1.2f));
            }
            // A few firs and ferns lining Cedar Lane.
            for (float z = LoopN + 16; z < CedarEnd - 4; z += 9)
                foreach (var sx in new[] { -1f, 1f })
                {
                    var p = V(CedarX + sx * (9 + (z * 7 % 5)), 0, z);
                    float h = 10 + (z * 13 % 7);
                    Catalog.Spawn(g, new[] { "Pine_" + (1 + (int)(z + sx * 3 + 10) % 5), "Pine_2" }, p, z * 31, V(h * 0.4f, h, h * 0.4f), true, "Fir");
                    Catalog.Spawn(g, new[] { "Fern_1" }, p + V(-sx * 2.5f, 0, 1.5f), z * 17, V(1.4f, 1.1f, 1.4f), true, "Fern");
                }
            Sign(V(CedarX + 5.5f, 2.6f, LoopN + 11), 180, "CEDAR LANE", "#3F6B4A", 3.2f, 0.7f, g);
            Shapes.Box(g, V(CedarX + 5.5f, 1.2f, LoopN + 11), V(0.14f, 2.4f, 0.14f), Pole, "Sign post");
        }

        void Hydrangea(Transform g, Vector3 at, string hex)
        {
            Catalog.Spawn(g, new[] { "Bush_Common" }, at, at.x * 20, V(1.3f, 0.9f, 1.3f), true, "Hydrangea bush");
            var m = M(hex, 0.15f);
            for (int i = 0; i < 6; i++)
                Shapes.Ball(g, at + V(Mathf.Cos(i * 1.05f) * 0.42f, 0.75f + (i % 2) * 0.15f, Mathf.Sin(i * 1.05f) * 0.42f), 0.36f, m, "Bloom");
        }

        /// Windows glow warm at night; porch lanterns come on.
        public void CottageNight(float dark, bool lightsOn)
        {
            var c = Color.Lerp(Shapes.Hex("#CFE3EE"), Shapes.Hex("#FFC97A"), dark);
            foreach (var r in CottageWindows) if (r != null) Shapes.SetColor(r.material, c);
            foreach (var l in cottageLamps) if (l != null) l.intensity = dark * 1.6f;
            if (CottageLights != null && CottageLights.activeSelf != lightsOn) CottageLights.SetActive(lightsOn);
        }
    }
}
