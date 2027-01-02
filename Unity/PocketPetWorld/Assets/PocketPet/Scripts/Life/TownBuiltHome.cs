using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a home you built looks like, and where you can walk in it: made from its drawing (HomePlan) in one go, every time a
    /// piece changes. Each level is its own group, with its roof apart, so the building screen can lift them off.
    public partial class Town
    {
        // ---------- What the pieces can be made of ----------

        public struct Finish { public string Name, Set, Hex; public float Zoom; public Finish(string name, string set, string hex, float zoom = 1) { Name = name; Set = set; Hex = hex; Zoom = zoom; } }
        public static readonly Finish[] HomeClad =
        {
            new Finish("White stucco", "stucco", "#F1EEE7"), new Finish("Charcoal stucco", "stucco", "#3B3E43"), new Finish("Warm cedar", "siding", "#A8703F"), new Finish("Concrete", "concrete", "#B4B1AA"),
            new Finish("Limestone", "slabs", "#D9CDB4"), new Finish("Dark brick", "brick", "#5A443C"), new Finish("Sand stucco", "stucco", "#D3BE9C"), new Finish("Black timber", "siding", "#2A2826"),
        };
        public static readonly Finish[] HomePaint =
        {
            new Finish("White", "plaster", "#F3F0E9"), new Finish("Warm white", "plaster", "#EADFCB"), new Finish("Greige", "plaster", "#CFC5B6"), new Finish("Sage", "plaster", "#A9B79C"),
            new Finish("Deep blue", "plaster", "#34495E"), new Finish("Terracotta", "plaster", "#BE7A5A"), new Finish("Charcoal", "plaster", "#45484C"), new Finish("Blush", "plaster", "#E3C4B8"),
        };
        public static readonly Finish[] HomeFloors =
        {
            new Finish("Oak planks", "planks", "#C49A66"), new Finish("Walnut planks", "planks", "#6E4A30"), new Finish("White marble", "marble", "#EFECE6"), new Finish("Polished concrete", "concrete", "#A9A9A6"),
            new Finish("Light tile", "tile", "#D9D5CC"), new Finish("Terrazzo", "terrazzo", "#D5CFC3"), new Finish("Teak deck", "planks", "#A5794C"), new Finish("Stone slabs", "slabs", "#BDB5A4"),
        };
        public static readonly (string name, string hex)[] HomeFrames = { ("Black", "#1E1F22"), ("White", "#ECEBE6"), ("Bronze", "#5B4632") };
        public static readonly (string name, string hex)[] HomeLeaves = { ("Walnut", "#6B4329"), ("Black", "#232427"), ("White", "#EDEBE5"), ("Red", "#8E2F27"), ("Oak", "#B98A55"), ("Sea blue", "#2E566B") };
        public static readonly string[] HomeRoofs = { "Wide eaves", "Parapet", "Floating roof" };
        static Material Of(Finish f) => Sf(f.Set, f.Hex, f.Zoom) ?? Pt(f.Hex);
        static Finish Pick(Finish[] a, int i) => a[Mathf.Clamp(i, 0, a.Length - 1)];

        /// A door leaf that moves by itself when somebody walks up.
        public class HomeLeaf { public Transform T; public Vector3 Shut, Slide; public Quaternion Turn; public float Swing, Open, Side; public Vector3 At; public Vector3 Out; public int Level; public bool Wide, Heavy; }

        /// The house standing on a lot: its shapes, doors and lamps. Origin: the middle of the lot's street side, z away from the street.
        public class BuiltLook
        {
            public Transform Root; public Vessel V; public readonly Transform[] Floor = new Transform[HomePlan.Levels], Cap = new Transform[HomePlan.Levels];
            public readonly HomeLift[] Lifts = new HomeLift[HomePlan.Levels]; public readonly Thing[] Calls = new Thing[HomePlan.Levels];
            public readonly List<HomeLeaf> Leaves = new List<HomeLeaf>(); public readonly List<Light> Lamps = new List<Light>(); public readonly List<Rect> Solids = new List<Rect>(); public int Triangles; public readonly Thing[] Fixes = new Thing[VaultUp.All.Length]; public Thing Board;
        }

        /// Puts it up under `parent` (which stands at the lot's origin, turned with it).
        public static BuiltLook BuildHome(Transform parent, HomePlan p, string name, Vector3 origin, float yaw, bool photo = false)
        {
            var look = new BuiltLook { V = new Vessel("home-" + name, name, origin, yaw, 0) { House = true } };
            look.Root = new GameObject("Built home").transform; look.Root.SetParent(parent, false);
            for (int l = 0; l < HomePlan.Levels; l++) { new HomeMaker(p, look, l).Make(); }
            if (p.Deep) HomeMaker.Inner(p, look, photo); else if (!photo) HomeMaker.Yard(p, look);
            return look;
        }

        /// The ready-made house on its own, for the preview tool and its walk test: the street at z 0.
        public static BuiltLook HomePreview(Transform root)
        {
            var p = new HomePlan(52, 80); p.Starter(); p.Ramp = 48; p.Lift = new BuiltLift { x = 22, z = 45, t = 0 }; p.Clean(); var g = Basement.UnderLot(0, "built0", "Maple Lane", Vector3.zero, 0, 26, p.X(47), p.X(24), 0); Basement.All.Add(g); I.LotLawn(Rect.MinMaxRect(-13, 0, 13, 40), root); I.BuiltGarage(g, root); BasementView.Of(g).Hall.SetActive(true); BasementView.Of(g).Cab.gameObject.SetActive(true); return BuildHome(root, p, "preview", Vector3.zero, 0);
        }

        // ---------- The lots ----------

        public struct LotPlot { public string Key, Name; public Vector3 At; public float Yaw; public int NX, NZ, Price; public Rect Area; }
        /// Open lots you can buy and build on. At: the middle of the side along the sidewalk; Yaw: which way the lot runs back from it.
        public static readonly LotPlot[] HomeLotPlots = { new LotPlot { Key = "maple", Name = "Maple Lane", At = new Vector3(380, 0, -6.2f), Yaw = 0, NX = 52, NZ = 80, Price = HomePlan.LotPrice, Area = Rect.MinMaxRect(367, -6.2f, 393, 33.8f) } };

        /// Keeps the lots open while the town goes up, and puts them on the map.
        void HomeLots() { foreach (var p in HomeLotPlots) { foreach (var r in Solids) if (r.Overlaps(p.Area)) Debug.Log("[home] something stands on the lot at " + p.Name + ": " + r); Map.Add((p.Area, Shapes.Hex("#8FBF7F"), 2)); Pins.Add((p.Area.center, Shapes.Hex("#FFD166"), "Build your own home")); } }

        /// Takes shapes off the map for good.
        public static void LetGo(GameObject go) => TakeIn(go);
        public static Material Tinted(Color c) { var m = new Material(Pane) { name = "Tint" }; Shapes.SetColor(m, c); return m; }

        /// The same see-through color in any light: no shadow on it, and the sun doesn't flash in it.
        public static Material FlatTint(Color c) { var t = Resources.Load<Material>("PocketPet/Blood"); if (t == null) return Tinted(c); var m = new Material(t) { name = "Flat tint", mainTexture = null }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null); Shapes.SetColor(m, c); return m; }

        /// The board by the sidewalk, and string round the lot while it's empty.
        public Thing HomeSign(Transform g, string id, bool owned, bool empty, float wide, float deep, int price)
        {
            var k = new Kit { Chart = true }; var post = Sf("timber", "#8A6A48"); var face = Pt(owned ? "#23405C" : "#F4F1EA", 0.3f); var rim = Pt("#2A2C30", 0.4f); float x = wide / 2 - 2, z = 0.75f;
            foreach (float s in new[] { -0.85f, 0.85f }) Slab(k, post, x + s - 0.05f, x + s + 0.05f, 0, 2.05f, z - 0.05f, z + 0.05f); Slab(k, rim, x - 0.98f, x + 0.98f, 0.92f, 2.0f, z - 0.075f, z - 0.045f, true); Slab(k, face, x - 0.93f, x + 0.93f, 0.97f, 1.95f, z - 0.085f, z - 0.07f, true);
            if (owned)
            {
                // A blueprint: a floor plan in white lines.
                var ink = Pt("#DCE9F5", 0.3f); void L(float a0, float b0, float a1, float b1) => Slab(k, ink, x + Mathf.Min(a0, a1) - 0.006f, x + Mathf.Max(a0, a1) + 0.006f, Mathf.Min(b0, b1) - 0.006f, Mathf.Max(b0, b1) + 0.006f, z - 0.09f, z - 0.084f, true); L(-0.7f, 1.12f, 0.7f, 1.12f); L(-0.7f, 1.62f, 0.7f, 1.62f); L(-0.7f, 1.12f, -0.7f, 1.62f); L(0.7f, 1.12f, 0.7f, 1.62f); L(-0.15f, 1.12f, -0.15f, 1.4f); L(-0.7f, 1.4f, -0.3f, 1.4f); L(0.25f, 1.3f, 0.7f, 1.3f); L(0.25f, 1.12f, 0.25f, 1.3f);
            }
            if (empty)
            {
                var stake = Sf("timber", "#C9A877"); var tape = Pt("#F2703A", 0.3f); var line = Pt("#F4F1EA", 0.3f); var c = new[] { V(-wide / 2 + 0.3f, 0, 0.3f), V(wide / 2 - 0.3f, 0, 0.3f), V(wide / 2 - 0.3f, 0, deep - 0.3f), V(-wide / 2 + 0.3f, 0, deep - 0.3f) };
                for (int i = 0; i < 4; i++) { Vector3 a = c[i], b = c[(i + 1) % 4]; int n = Mathf.RoundToInt((b - a).magnitude / 6); for (int j = 0; j < n; j++) { var p = Vector3.Lerp(a, b, j / (float)n); if (Mathf.Abs(p.x - x) < 1.3f && p.z < 1) continue; k.Block(stake, p, new Vector3(0.05f, 0.7f, 0.05f)); k.Block(tape, p + Vector3.up * 0.6f, new Vector3(0.056f, 0.07f, 0.056f)); } k.Tube(line, a + Vector3.up * 0.55f, b + Vector3.up * 0.55f, 0.006f, 4, false); }
            }
            k.Build(g, "Board", true, true); Letters(g, V(x, owned ? 1.8f : 1.66f, z - 0.092f), owned ? "YOUR LOT" : "BUILD YOUR HOME", owned ? Color.white : Shapes.Hex("#23405C"), 1.7f, 0.26f); if (!owned) { Letters(g, V(x, 1.38f, z - 0.092f), "85 x 130 FT LOT", Shapes.Hex("#4A4F57"), 1.6f, 0.18f); Letters(g, V(x, 1.13f, z - 0.092f), "$" + price.ToString("N0"), Shapes.Hex("#C2552B"), 1.5f, 0.24f); }
            return MainThing(g, id, owned ? "Your lot" : "Lot for sale", V(x, 1.3f, z), new Vector3(2.1f, 1.6f, 0.4f), V(x, 0, z - 1.35f), g.eulerAngles.y);
        }

        /// Thin lines every meter while you're building.
        public static Transform HomeGrid(Transform on, int nx, int nz, int front = HomePlan.Front)
        {
            var g = new GameObject("Grid").transform; g.SetParent(on, false); var k = new Kit(); var line = Tinted(new Color(1, 1, 1, 0.22f)); var edge = Tinted(new Color(1, 0.82f, 0.4f, 0.75f)); const float C = HomePlan.Cell; float X(int i) => (i - nx / 2f) * C; int s = HomePlan.Side, f = front;
            void L(Material m, float x0, float x1, float z0, float z1) => k.Quad(m, V(x0, 0, z0), V(x0, 0, z1), V(x1, 0, z1), V(x1, 0, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            for (int x = s; x <= nx - s; x += 2) L(line, X(x) - 0.012f, X(x) + 0.012f, f * C, (nz - s) * C); for (int z = f; z <= nz - s; z += 2) L(line, X(s), X(nx - s), z * C - 0.012f, z * C + 0.012f);
            foreach (int x in new[] { s, nx - s }) L(edge, X(x) - 0.04f, X(x) + 0.04f, f * C, (nz - s) * C); foreach (int z in new[] { f, nz - s }) L(edge, X(s), X(nx - s), z * C - 0.04f, z * C + 0.04f); k.Build(g, "Lines", false, true); return g;
        }

        /// Where you can build, seen from anywhere: a thick bright line on the grass with posts at the corners and a low see-through curtain, and all the rest darker.
        public static Transform HomeLotLine(Transform on, int nx, int nz, int front = HomePlan.Front)
        {
            var g = new GameObject("Lot line").transform; g.SetParent(on, false); var k = new Kit(); var line = Shapes.Glow(Shapes.Hex("#FFD02E")); var veil = FlatTint(new Color(1, 0.82f, 0.2f, 0.3f)); var dark = FlatTint(new Color(0.01f, 0.02f, 0.06f, 0.6f)); const float C = HomePlan.Cell, W = 0.16f, Far = 90; float x0 = (HomePlan.Side - nx / 2f) * C, x1 = -x0, z0 = front * C, z1 = (nz - HomePlan.Side) * C;
            void Lay(Material m, float a0, float a1, float b0, float b1, float y) => k.Quad(m, V(a0, y, b0), V(a0, y, b1), V(a1, y, b1), V(a1, y, b0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            Lay(dark, x0 - Far, x1 + Far, z0 - Far, z0, 0.3f); Lay(dark, x0 - Far, x1 + Far, z1, z1 + Far, 0.3f); Lay(dark, x0 - Far, x0, z0, z1, 0.3f); Lay(dark, x1, x1 + Far, z0, z1, 0.3f);
            void Bar(float a0, float a1, float b0, float b1, float h, Material m) => k.Block(m, V((a0 + a1) / 2, 0, (b0 + b1) / 2), V(a1 - a0, h, b1 - b0)); Bar(x0 - W, x1 + W, z0 - W, z0 + W, 0.32f, line); Bar(x0 - W, x1 + W, z1 - W, z1 + W, 0.32f, line); Bar(x0 - W, x0 + W, z0, z1, 0.32f, line); Bar(x1 - W, x1 + W, z0, z1, 0.32f, line);
            Bar(x0, x1, z0 - 0.02f, z0 + 0.02f, 1.1f, veil); Bar(x0, x1, z1 - 0.02f, z1 + 0.02f, 1.1f, veil); Bar(x0 - 0.02f, x0 + 0.02f, z0, z1, 1.1f, veil); Bar(x1 - 0.02f, x1 + 0.02f, z0, z1, 1.1f, veil); foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) Bar(x - 0.2f, x + 0.2f, z - 0.2f, z + 0.2f, 1.5f, line);
            k.Build(g, "Line", false, true); return g;
        }

        /// A model for a photo: turned so its street side looks at the camera.
        public static GameObject HomeModel(Transform on, HomePlan p, bool roof)
        {
            var g = new GameObject("Model"); g.transform.SetParent(on, false); g.transform.localRotation = Quaternion.Euler(0, 180, 0); var look = BuildHome(g.transform, p, "photo", Vector3.zero, 0, true); if (!roof) foreach (var c in look.Cap) c.gameObject.SetActive(false); foreach (var l in look.Lamps) l.gameObject.SetActive(false); return g;
        }
        /// A piece of wall or floor in one finish.
        public static GameObject HomeSample(Transform on, int what, int i, bool deep = false)
        {
            var g = new GameObject("Sample"); g.transform.SetParent(on, false); var k = new Kit(); var m = deep ? Sheen(Pick(what == 2 ? VaultFloors : VaultWalls, i)) : Of(Pick(what == 0 ? HomeClad : what == 1 ? HomePaint : HomeFloors, i)); if (what == 2) Slab(k, m, -1.1f, 1.1f, 0, 0.12f, -1.1f, 1.1f, true); else { Slab(k, m, -1.2f, 1.2f, 0, 2, -0.12f, 0.12f, true); Slab(k, m, 1.0f, 1.2f, 0, 2, 0.12f, 1.3f, true); } k.Build(g.transform, "Panel", false, true); return g;
        }

        class HomeMaker
        {
            const float T = HomePlan.T, C = HomePlan.Cell, Thick = HomePlan.Thick, Rail = 1.02f;
            readonly HomePlan p; readonly BuiltLook look; readonly int l; readonly float F, N, Ceil; Kit K = new Kit { Chart = true }, Glass = new Kit(), Cap = new Kit { Chart = true };
            Transform on, cap; readonly Material white, trim, band, soffit, lit, dark;

            public HomeMaker(HomePlan plan, BuiltLook into, int level)
            {
                p = plan; look = into; l = level; F = HomePlan.FloorY(l); N = HomePlan.FloorY(l + 1); Ceil = N - Thick;
                white = Sf("plaster", "#F4F1EA"); trim = Pt("#EFEDE6", 0.4f); band = Pt(p.Roof == 2 ? "#2B2C2F" : "#E9E6DE", 0.35f); soffit = Sf("planks", "#B07F4E"); lit = Shapes.Glow(Shapes.Hex("#FFF1D6")); dark = Pt("#26272A", 0.45f);
                if (p.Deep) { white = Pt("#121418", 0.4f); trim = Pt("#0E1013", 0.6f); lit = Shapes.Glow(VaultGlow(p.Lamp < 0 ? 0 : p.Glow)); dark = Pt("#101215", 0.5f); }
                on = look.Floor[l] = new GameObject("Level " + (l + 1)).transform; on.SetParent(look.Root, false); cap = look.Cap[l] = new GameObject("Roof " + (l + 1)).transform; cap.SetParent(look.Root, false);
            }

            float X(float g) => p.X(g); float Z(float g) => p.Z(g);
            static void Box(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => Slab(k, m, Mathf.Min(x0, x1), Mathf.Max(x0, x1), y0, y1, Mathf.Min(z0, z1), Mathf.Max(z0, z1), under);
            /// A box along a wall line: `at` across it, u along it, both in meters.
            static void Bar(Kit k, Material m, bool z, float at0, float at1, float u0, float u1, float y0, float y1, bool under = true) { if (z) Box(k, m, at0, at1, y0, y1, u0, u1, under); else Box(k, m, u0, u1, y0, y1, at0, at1, under); }
            void Stop(bool z, float at0, float at1, float u0, float u1, float y0, float y1) => look.V.Blocks.Add(new Vessel.Block { R = z ? Rect.MinMaxRect(at0, u0, at1, u1) : Rect.MinMaxRect(u0, at0, u1, at1), Y0 = y0, Y1 = y1 });

            /// One upright face on the line `at`, looking to the low (-1) or high (1) side.
            static void Face(Kit k, Material m, bool z, float at, int dir, float u0, float u1, float y0, float y1)
            {
                if (u1 - u0 < 0.002f || y1 - y0 < 0.002f) return; Vector2 U(float a, float b) => new Vector2(a, b) * 0.5f;
                if (z) { if (dir < 0) k.Quad(m, V(at, y0, u1), V(at, y1, u1), V(at, y1, u0), V(at, y0, u0), U(-u1, y0), U(-u1, y1), U(-u0, y1), U(-u0, y0)); else k.Quad(m, V(at, y0, u0), V(at, y1, u0), V(at, y1, u1), V(at, y0, u1), U(u0, y0), U(u0, y1), U(u1, y1), U(u1, y0)); }
                else { if (dir < 0) k.Quad(m, V(u0, y0, at), V(u0, y1, at), V(u1, y1, at), V(u1, y0, at), U(u0, y0), U(u0, y1), U(u1, y1), U(u1, y0)); else k.Quad(m, V(u1, y0, at), V(u1, y1, at), V(u0, y1, at), V(u0, y0, at), U(-u1, y0), U(-u1, y1), U(-u0, y1), U(-u0, y0)); }
            }
            static void Up(Kit k, Material m, Rect r, float y) => k.Quad(m, V(r.xMin, y, r.yMin), V(r.xMin, y, r.yMax), V(r.xMax, y, r.yMax), V(r.xMax, y, r.yMin), new Vector2(r.xMin, r.yMin) / 2, new Vector2(r.xMin, r.yMax) / 2, new Vector2(r.xMax, r.yMax) / 2, new Vector2(r.xMax, r.yMin) / 2);
            static void Down(Kit k, Material m, Rect r, float y) => k.Quad(m, V(r.xMin, y, r.yMax), V(r.xMin, y, r.yMin), V(r.xMax, y, r.yMin), V(r.xMax, y, r.yMax), new Vector2(r.xMin, r.yMax) / 2, new Vector2(r.xMin, r.yMin) / 2, new Vector2(r.xMax, r.yMin) / 2, new Vector2(r.xMax, r.yMax) / 2);
            Rect M(RectInt r) => Rect.MinMaxRect(X(r.xMin), Z(r.yMin), X(r.xMax), Z(r.yMax));
            /// The wall line `at` and a place along it, in meters.
            float A(bool z, int at) => z ? X(at) : Z(at); float U(bool z, float u) => z ? Z(u) : X(u);

            public void Make()
            {
                if (p.Deep) { if (l > 0) return; DeepFloors(); foreach (var (r, _) in p.Areas((x, z) => p.Inside(0, x, z) ? 1 : 0)) { Down(Cap, white, M(r), Ceil); look.V.Roofs.Add(new Vessel.Block { R = M(r), Y0 = Ceil, Y1 = N }); } foreach (var (z, at, a, b) in p.Runs(l)) Wall(z, at, a, b); Posts(); if (p.Lift != null && p.LiftAt[l]) Elevator(p.Lift); DeepLights(); Finish(); return; }
                Floors(); Roofs(); Bands(); foreach (var (z, at, a, b) in p.Runs(l)) Wall(z, at, a, b); Posts(); Rails(); foreach (var s in p.Stairs) if (s.l == l) Stair(s); if (p.Lift != null && p.LiftAt[l]) Elevator(p.Lift); Lights(); Finish();
            }
            void Finish()
            {
                foreach (var k in new[] { K, Cap }) look.Triangles += k.Verts / 2;
                if (K.Verts > 0) K.Build(on, "Rooms", true, true); if (Glass.Verts > 0) Glass.Build(on, "Glass", false, true); if (Cap.Verts > 0) Cap.Build(cap, "Roof", true, true);
            }

            // ---------- Floors, ceilings, the roof ----------

            void Floors()
            {
                foreach (var (r, v) in p.Areas((x, z) => p.HasFloor(l, x, z) ? p.Slab[l, x, z] : 0)) { Up(K, Of(Pick(HomeFloors, v - 1)), M(r), F); }
                foreach (var (r, _) in p.Areas((x, z) => p.HasFloor(l, x, z) ? 1 : 0)) look.V.Floors.Add(new Vessel.Floor { R = M(r), Y0 = F });
                if (l > 0) foreach (var (r, v) in p.Areas((x, z) => !p.HasFloor(l, x, z) ? 0 : p.Inside(l - 1, x, z) ? 1 : 2)) Down(CapBelow, v == 1 ? white : soffit, M(r), F - Thick);
                // The cut edge of the floor round a stairwell or the open half of a tall room.
                if (l > 0) Edges((x, z) => p.HasFloor(l, x, z), (x, z) => p.Mass(l, x, z), (z, at, u0, u1, dir) => Face(K, trim, z, at, dir, u0, u1, F - Thick, F));
            }
            /// Ceilings under a floor go with that floor, so lifting it off opens the room.
            Kit CapBelow => K;

            /// Every stretch of border between a half meter that `a` takes and one next to it that it doesn't but `b` does. dir: which way out is.
            void Edges(Func<int, int, bool> a, Func<int, int, bool> b, Action<bool, float, float, float, int> each, bool walled = true)
            {
                bool Ina(int x, int z) => p.Ok(0, x, z) && a(x, z);
                foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? p.NX : p.NZ); at++) foreach (int dir in new[] { -1, 1 })
                        {
                            int from = -1; int n = z ? p.NZ : p.NX; for (int u = 0; u <= n; u++)
                            {
                                bool here = false; if (u < n) { var i = p.Beside(z, at, u, dir > 0 ? 0 : 1); var o = p.Beside(z, at, u, dir > 0 ? 1 : 0); here = Ina(i.x, i.z) && !Ina(o.x, o.z) && b(o.x, o.z) && (walled || !p.Wall(l, z, at, u)); }
                                if (here && from < 0) from = u; if (!here && from >= 0) { each(z, A(z, at), U(z, from), U(z, u), dir); from = -1; }
                            }
                        }
            }

            void Roofs()
            {
                var skin = p.Roof == 1 ? Sf("gravel", "#A9A39A") : Pt("#6A6C70", 0.2f); float top = N + 0.04f;
                foreach (var (r, v) in p.Areas((x, z) => p.RoofAt(l, x, z))) { var m = M(r); Down(Cap, v == 1 ? white : soffit, m, Ceil); if (v == 1) look.V.Roofs.Add(new Vessel.Block { R = m, Y0 = Ceil, Y1 = top }); }
                foreach (var (r, _) in p.Areas((x, z) => p.RoofAt(l, x, z) > 0 ? 1 : 0)) Up(Cap, skin, M(r), top);
                // The edge: a clean band all round, higher where there's a parapet.
                float high = p.Roof == 1 ? 0.5f : 0.1f; Edge((x, z) => p.RoofAt(l, x, z) > 0, (x, z) => l + 1 >= HomePlan.Levels || !p.Mass(l + 1, x, z), Cap, band, p.Roof == 1 ? T + 0.05f : 0, 0.14f, p.Roof == 2 ? N - 0.16f : Ceil - 0.02f, N + high);
                if (p.Roof == 2) Edge((x, z) => p.RoofAt(l, x, z) > 0, (x, z) => l + 1 >= HomePlan.Levels || !p.Mass(l + 1, x, z), Cap, soffit, 0, 0.14f, Ceil - 0.01f, N - 0.16f);
            }

            /// A band along the border of `set`: from `outer` past the line to `deep` this side of that.
            void Edge(Func<int, int, bool> set, Func<int, int, bool> open, Kit k, Material m, float outer, float deep, float y0, float y1)
            {
                bool S(int x, int z) => p.Ok(0, x, z) && set(x, z);
                Edges(set, open, (z, at, u0, u1, dir) =>
                {
                    // Round an outer corner the band runs on until it meets the other one.
                    int line = Mathf.RoundToInt((z ? at + p.NX * C / 2 : at) / C), a = Mathf.RoundToInt((z ? u0 : u0 + p.NX * C / 2) / C), b = Mathf.RoundToInt((z ? u1 : u1 + p.NX * C / 2) / C);
                    var before = p.Beside(z, line, a - 1, dir > 0 ? 0 : 1); var after = p.Beside(z, line, b, dir > 0 ? 0 : 1); if (!S(before.x, before.z)) u0 -= outer; if (!S(after.x, after.z)) u1 += outer;
                    Bar(k, m, z, at + dir * outer, at + dir * (outer - deep), u0, u1, y0, y1);
                });
            }

            /// The line of each floor, showing outside.
            void Bands()
            {
                if (l > 0) Edge((x, z) => p.Mass(l, x, z), (x, z) => true, K, band, T + 0.045f, T + 0.06f, F - Thick - 0.01f, F - 0.004f);
                else Edge((x, z) => p.Mass(0, x, z), (x, z) => true, K, Sf("concrete", "#A5A29B"), T + 0.03f, T + 0.2f, 0, F - 0.004f);
            }

            // ---------- Walls ----------

            Material Skin(bool z, int at, int u, int side) { var e = p.At(l, z, at, u); var (x, k) = p.Beside(z, at, u, side); if (p.Deep) return p.Inside(l, x, k) ? Sheen(Pick(VaultWalls, side == 0 ? e.P : e.Q)) : Rock; return p.Inside(l, x, k) ? Of(Pick(HomePaint, side == 0 ? e.P : e.Q)) : Of(Pick(HomeClad, e.O)); }
            static Material Rock => Sf("rock", "#4A4B4E");
            bool InRoom(bool z, int at, int u, int side) { var (x, k) = p.Beside(z, at, u, side); return p.Inside(l, x, k); }
            float Low(bool room) => room ? F : l == 0 ? 0 : F - 0.004f;
            float High => N - 0.012f;

            void Wall(bool z, int at, int a, int b)
            {
                float line = A(z, at), u0 = U(z, a) + (p.PostOn(l, z, at, a) ? T : 0), u1 = U(z, b) - (p.PostOn(l, z, at, b) ? T : 0);
                var holes = new List<(float a, float b, float y0, float y1, BuiltGap g)>(); foreach (var g in p.Gaps) if (g.l == l && g.z == z && g.at == at && g.m * 0.25f > a * C && g.m * 0.25f < b * C) { HomePlan.Span(g, out float s0, out float s1); float shift = z ? 0 : -p.NX * C / 2; var k = HomePlan.Kinds[g.k]; holes.Add((s0 + shift, s1 + shift, F + k.Sill, F + k.Sill + k.H, g)); }
                holes.Sort((q, w) => q.a.CompareTo(w.a));
                for (int side = 0; side < 2; side++)
                {
                    int dir = side == 0 ? -1 : 1;
                    for (int u = a; u < b;)
                    {
                        var m = Skin(z, at, u, side); bool room = InRoom(z, at, u, side); int e = u + 1; while (e < b && InRoom(z, at, e, side) == room && Skin(z, at, e, side) == m) e++;
                        float s0 = Mathf.Max(U(z, u), u0), s1 = Mathf.Min(U(z, e), u1), low = Low(room); void Part(float q0, float q1, float y0, float y1) => Face(K, m, z, line + dir * T, dir, Mathf.Max(q0, s0), Mathf.Min(q1, s1), y0, y1); float from = s0;
                        void Foot(float q0, float q1) { q0 = Mathf.Max(q0, s0); q1 = Mathf.Min(q1, s1); if (room && p.Deep) { Panels(z, line, dir, q0, q1, side == 0 ? p.At(l, z, at, u).P : p.At(l, z, at, u).Q); return; } if (room && q1 - q0 > 0.02f) Bar(K, trim, z, line + dir * T, line + dir * (T + 0.014f), q0, q1, F, F + 0.11f, false); }
                        foreach (var h in holes) { Part(from, h.a, low, High); Part(h.a, h.b, h.y1, High); if (h.y0 > F + 0.01f) Part(h.a, h.b, low, h.y0); else if (low < F) Part(h.a, h.b, low, F); Foot(from, h.a); if (h.y0 > F + 0.12f) Foot(h.a, h.b); from = h.b; }
                        Part(from, s1, low, High); Foot(from, s1); u = e;
                    }
                }
                // The cut top, seen when the roof is off.
                Lid(z, line, u0, u1);
                float solid = u0 - T; void Block(float q0, float q1, float y0, float y1) { if (q1 - q0 > 0.01f && y1 - y0 > 0.05f) Stop(z, line - T, line + T, q0, q1, y0, y1); } float bottom = l == 0 ? 0 : F;
                foreach (var h in holes)
                {
                    Gap(z, line, h.g, h.a, h.b, h.y0, h.y1); var k = HomePlan.Kinds[h.g.k]; if (!k.Door) continue; Block(solid, h.a, bottom, Ceil); Block(h.a, h.b, h.y1, Ceil); solid = h.b;
                    if (k.Key == "slider") { float q = (h.b - h.a) / 4; Block(h.a, h.a + q, bottom, h.y1); Block(h.b - q, h.b, bottom, h.y1); }
                }
                Block(solid, u1 + T, bottom, Ceil);
            }
            void Lid(bool z, float line, float u0, float u1) { if (z) Up(K, dark, Rect.MinMaxRect(line - T, u0, line + T, u1), High); else Up(K, dark, Rect.MinMaxRect(u0, line - T, u1, line + T), High); }

            void Posts()
            {
                for (int gx = 0; gx <= p.NX; gx++) for (int gz = 0; gz <= p.NZ; gz++)
                    {
                        if (!p.Post(l, gx, gz)) continue; float x = X(gx), z = Z(gz); bool s = p.Wall(l, true, gx, gz - 1), n = p.Wall(l, true, gx, gz), w = p.Wall(l, false, gz, gx - 1), e = p.Wall(l, false, gz, gx);
                        // The paint comes from the nearest piece of wall that looks the same way, or else round the corner.
                        void Side(bool alongZ, int dir, bool wall, (bool z, int at, int u, int side, bool on)[] from)
                        {
                            if (wall) return; int cx = alongZ ? (dir > 0 ? gx : gx - 1) : gx, cz = alongZ ? gz : (dir > 0 ? gz : gz - 1); bool room = p.Inside(l, cx, cz) || (alongZ ? p.Inside(l, cx, cz - 1) : p.Inside(l, cx - 1, cz)); Material m = null;
                            foreach (var f in from) if (f.on && InRoom(f.z, f.at, f.u, f.side) == room) { m = Skin(f.z, f.at, f.u, f.side); break; } if (m == null) m = p.Deep ? room ? Sheen(VaultWalls[0]) : Rock : room ? Of(HomePaint[0]) : Of(HomeClad[0]);
                            Face(K, m, alongZ, (alongZ ? x : z) + dir * T, dir, (alongZ ? z : x) - T, (alongZ ? z : x) + T, Low(room), High); if (room) Bar(K, trim, alongZ, (alongZ ? x : z) + dir * T, (alongZ ? x : z) + dir * (T + 0.014f), (alongZ ? z : x) - T, (alongZ ? z : x) + T, F, F + 0.11f, false);
                        }
                        Side(true, -1, w, new[] { (true, gx, gz, 0, n), (true, gx, gz - 1, 0, s), (false, gz, gx, 0, e), (false, gz, gx, 1, e) }); Side(true, 1, e, new[] { (true, gx, gz, 1, n), (true, gx, gz - 1, 1, s), (false, gz, gx - 1, 0, w), (false, gz, gx - 1, 1, w) });
                        Side(false, -1, s, new[] { (false, gz, gx, 0, e), (false, gz, gx - 1, 0, w), (true, gx, gz, 0, n), (true, gx, gz, 1, n) }); Side(false, 1, n, new[] { (false, gz, gx, 1, e), (false, gz, gx - 1, 1, w), (true, gx, gz - 1, 0, s), (true, gx, gz - 1, 1, s) });
                        Up(K, dark, Rect.MinMaxRect(x - T, z - T, x + T, z + T), High); Stop(true, x - T, x + T, z - T, z + T, l == 0 ? 0 : F, Ceil);
                    }
            }

            // ---------- Doors and windows ----------

            void Gap(bool z, float line, BuiltGap g, float a, float b, float y0, float y1)
            {
                var kind = HomePlan.Kinds[g.k]; var frame = Pt(HomeFrames[Mathf.Clamp(g.f, 0, HomeFrames.Length - 1)].hex, 0.5f); const float W = 0.055f, Deep = T + 0.02f; bool door = kind.Door; var trimmed = kind.Key == "inside" || kind.Key == "open" ? trim : frame;
                void B(Kit k, Material m, float q0, float q1, float h0, float h1, float d0, float d1) => Bar(k, m, z, line + d0, line + d1, q0, q1, h0, h1); if (kind.Key == "round") { BigDoor(line, (a + b) / 2); return; }
                B(K, trimmed, a, a + W, y0, y1, -Deep, Deep); B(K, trimmed, b - W, b, y0, y1, -Deep, Deep); B(K, trimmed, a, b, y1 - W, y1, -Deep, Deep);
                if (door) B(K, kind.Key == "slider" ? frame : Pt("#8E8A82", 0.5f), a, b, F - 0.01f, F + 0.012f, -Deep, Deep); else B(K, trimmed, a, b, y0, y0 + W, -Deep, Deep);
                void Sheet(Kit k, float q0, float q1, float h0, float h1, float at = 0) => B(k, Pane, q0, q1, h0, h1, at - 0.008f, at + 0.008f);
                if (!door)
                {
                    for (int i = 1; i < kind.Panes; i++) { float q = Mathf.Lerp(a, b, i / (float)kind.Panes); B(K, frame, q - 0.025f, q + 0.025f, y0, y1, -0.04f, 0.04f); }
                    Sheet(Glass, a + W, b - W, y0 + W, y1 - W); if (kind.Sill > 0.5f) foreach (int s in new[] { -1, 1 }) B(K, s < 0 == false ? trim : trimmed, a - 0.05f, b + 0.05f, y0 - 0.035f, y0 + 0.004f, s * T, s * (T + 0.06f));
                    return;
                }
                if (kind.Key == "open") return;
                Vector3 At(float q, float y, float d = 0) => z ? new Vector3(line + d, y, q) : new Vector3(q, y, line + d); var along = Quaternion.Euler(0, z ? -90 : 0, 0); var lo = F + 0.014f; float hi = y1 - W - 0.004f; var outward = z ? Vector3.right : Vector3.forward;
                HomeLeaf Leaf(float hinge, float swing, Vector3 slide, Action<Kit, Kit> draw)
                {
                    var t = new GameObject("Door").transform; t.SetParent(on, false); t.localPosition = At(hinge, lo); t.localRotation = along; Kit k = new Kit { Chart = true }, gl = new Kit(); draw(k, gl); k.Build(t, "Leaf", true, true); if (gl.Verts > 0) gl.Build(t, "Leaf glass", false, true); look.Triangles += k.Verts / 2;
                    var leaf = new HomeLeaf { T = t, Shut = t.localPosition, Turn = along, Swing = z ? -swing : swing, Slide = slide, At = At((a + b) / 2, F), Out = outward, Level = l, Wide = b - a > 1.7f }; look.Leaves.Add(leaf); return leaf;
                }
                float w = b - a - 2 * W - 0.012f, h = hi - lo; string hex = HomeLeaves[Mathf.Clamp(g.d, 0, HomeLeaves.Length - 1)].hex;
                if (kind.Key == "front")
                    Leaf(a + W + 0.006f, 1, Vector3.zero, (k, gl) =>
                    {
                        var wood = Sf("timber", hex); Box(k, wood, 0, w, 0, h, -0.03f, 0.03f); foreach (int s in new[] { -1, 1 }) { for (int i = 1; i < 6; i++) Box(k, dark, 0.05f, w - 0.05f, h * i / 6 - 0.006f, h * i / 6 + 0.006f, s * 0.03f, s * 0.0325f); float q = w - 0.13f; k.Tube(Nickel, new Vector3(q, 0.55f, s * 0.085f), new Vector3(q, 1.75f, s * 0.085f), 0.017f, 10); foreach (float y in new[] { 0.7f, 1.6f }) k.Tube(Nickel, new Vector3(q, y, s * 0.03f), new Vector3(q, y, s * 0.085f), 0.011f, 6); }
                    });
                else if (kind.Key == "inside")
                    Leaf(a + W + 0.006f, 1, Vector3.zero, (k, gl) =>
                    {
                        var paint = Pt(g.d == 0 ? "#EFEDE6" : hex, 0.4f); Box(k, paint, 0, w, 0, h, -0.021f, 0.021f); foreach (int s in new[] { -1, 1 }) { foreach (var (y0b, y1b) in new[] { (0.16f, h * 0.44f), (h * 0.44f + 0.12f, h - 0.16f) }) { Box(k, paint, 0.13f, w - 0.13f, y0b, y0b + 0.03f, s * 0.021f, s * 0.031f); Box(k, paint, 0.13f, w - 0.13f, y1b - 0.03f, y1b, s * 0.021f, s * 0.031f); Box(k, paint, 0.13f, 0.16f, y0b, y1b, s * 0.021f, s * 0.031f); Box(k, paint, w - 0.16f, w - 0.13f, y0b, y1b, s * 0.021f, s * 0.031f); } k.Tube(Nickel, new Vector3(w - 0.07f, 1.02f, s * 0.021f), new Vector3(w - 0.07f, 1.02f, s * 0.065f), 0.012f, 8); k.Tube(Nickel, new Vector3(w - 0.075f, 1.02f, s * 0.065f), new Vector3(w - 0.19f, 1.02f, s * 0.065f), 0.01f, 8); }
                    });
                else
                {
                    void Framed(Kit k, Kit gl, float x0, float x1, float d) { const float s = 0.06f; Box(k, frame, x0, x0 + s, 0, h, d - 0.022f, d + 0.022f); Box(k, frame, x1 - s, x1, 0, h, d - 0.022f, d + 0.022f); Box(k, frame, x0, x1, 0, 0.1f, d - 0.022f, d + 0.022f); Box(k, frame, x0, x1, h - s, h, d - 0.022f, d + 0.022f); Box(gl, Pane, x0 + s, x1 - s, 0.1f, h - s, d - 0.006f, d + 0.006f); }
                    if (kind.Key == "double")
                    {
                        float half = w / 2 - 0.004f; void Pull(Kit k, float x) { foreach (int s in new[] { -1, 1 }) { k.Tube(Nickel, new Vector3(x, 0.75f, s * 0.07f), new Vector3(x, 1.45f, s * 0.07f), 0.012f, 8); foreach (float y in new[] { 0.85f, 1.35f }) k.Tube(Nickel, new Vector3(x, y, s * 0.02f), new Vector3(x, y, s * 0.07f), 0.009f, 6); } }
                        Leaf(a + W + 0.006f, 1, Vector3.zero, (k, gl) => { Framed(k, gl, 0, half, 0); Pull(k, half - 0.1f); }); Leaf(b - W - 0.006f, -1, Vector3.zero, (k, gl) => { Framed(k, gl, -half, 0, 0); Pull(k, -half + 0.1f); });
                    }
                    else
                    {
                        // Four panels: the outer two stand still, the inner two slide in front of them.
                        float q = w / 4; var t0 = At(a + W + 0.006f, lo); Kit kf = new Kit { Chart = true }, gf = new Kit(); Framed(kf, gf, 0, q + 0.03f, -0.035f); Framed(kf, gf, q * 3 - 0.03f, w, -0.035f); var still = new GameObject("Still panels").transform; still.SetParent(on, false); still.localPosition = t0; still.localRotation = along; kf.Build(still, "Frames", true, true); gf.Build(still, "Panes", false, true);
                        var move = z ? Vector3.forward : Vector3.right; Leaf(a + W + 0.006f, 0, -move * (q - 0.03f), (k, gl) => { Framed(k, gl, q, q * 2, 0.035f); Box(k, Nickel, q * 2 - 0.05f, q * 2 - 0.03f, 0.9f, 1.3f, 0.057f, 0.085f); }); Leaf(a + W + 0.006f, 0, move * (q - 0.03f), (k, gl) => { Framed(k, gl, q * 2, q * 3, 0.035f); Box(k, Nickel, q * 2 + 0.03f, q * 2 + 0.05f, 0.9f, 1.3f, 0.057f, 0.085f); });
                    }
                }
                // Outside: a lamp by the door that shines up and down the wall.
                int u = Mathf.FloorToInt((z ? a : a + p.NX * C / 2) / C), line_ = Mathf.RoundToInt((z ? line + p.NX * C / 2 : line) / C); bool r0 = InRoom(z, line_, u, 0), r1 = InRoom(z, line_, u, 1); if (r0 == r1) return; int o = r0 ? 1 : -1;
                foreach (float q in kind.W < 1.5f ? new[] { b + 0.32f } : new[] { a - 0.32f, b + 0.32f }) { int c = Mathf.FloorToInt((z ? q : q + p.NX * C / 2) / C); if (!p.Wall(l, z, line_, c) || InRoom(z, line_, c, o > 0 ? 1 : 0) || Near(g, q)) continue; Bar(K, dark, z, line + o * T, line + o * (T + 0.09f), q - 0.045f, q + 0.045f, F + 1.75f, F + 2.05f); foreach (float y in new[] { 1.742f, 2.05f }) Bar(K, lit, z, line + o * (T + 0.015f), line + o * (T + 0.075f), q - 0.03f, q + 0.03f, F + y, F + y + 0.008f); }
            }
            bool Near(BuiltGap but, float q) { float s = but.z ? 0 : -p.NX * C / 2; foreach (var g in p.Gaps) if (g != but && g.l == l && g.z == but.z && g.at == but.at) { HomePlan.Span(g, out float a, out float b); if (q > a + s - 0.12f && q < b + s + 0.12f) return true; } return false; }

            // ---------- Railings and stairs ----------

            /// Glass along every edge you could fall off.
            void Rails()
            {
                if (l == 0) return; var steel = Pt("#2C2E31", 0.6f);
                bool Open(int x, int z) => p.HasFloor(l, x, z);
                foreach (bool z in new[] { true, false }) for (int at = 0; at <= (z ? p.NX : p.NZ); at++) foreach (int dir in new[] { -1, 1 })
                        {
                            int n = z ? p.NZ : p.NX, from = -1; bool Need(int u)
                            {
                                if (u >= n || p.Wall(l, z, at, u)) return false; var i = p.Beside(z, at, u, dir > 0 ? 0 : 1); var o = p.Beside(z, at, u, dir > 0 ? 1 : 0); if (!Open(i.x, i.z) || Open(o.x, o.z)) return false;
                                // The top step comes out here.
                                if (p.HasHole(l, o.x, o.z)) { var s = p.StairOver(l - 1, o.x, o.z); if (s != null && ((s.t & 1) == 0) != z && (s.t < 2 ? -1 : 1) == dir) { var r = HomePlan.Foot(s); int end = s.t == 0 ? r.yMax : s.t == 1 ? r.xMax : s.t == 2 ? r.yMin : r.xMin; if (end == at) return false; } }
                                return true;
                            }
                            for (int u = 0; u <= n; u++)
                            {
                                bool here = Need(u); if (here && from < 0) from = u; if (here || from < 0) continue; float line = A(z, at) + dir * 0.03f, u0 = U(z, from), u1 = U(z, u); from = -1;
                                Bar(Glass, Pane, z, line - 0.007f, line + 0.007f, u0 + 0.02f, u1 - 0.02f, F + 0.06f, F + Rail - 0.03f); Bar(K, steel, z, line - 0.022f, line + 0.022f, u0 - 0.01f, u1 + 0.01f, F + Rail - 0.03f, F + Rail); Bar(K, steel, z, line - 0.02f, line + 0.02f, u0, u1, F - 0.004f, F + 0.06f);
                                int posts = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.5f)); for (int i = 0; i <= posts; i++) { float q = Mathf.Lerp(u0 + 0.02f, u1 - 0.02f, i / (float)posts); Bar(K, steel, z, line - 0.018f, line + 0.018f, q - 0.018f, q + 0.018f, F, F + Rail - 0.02f); }
                                Stop(z, line - 0.01f, line + 0.01f, u0, u1, F, F + Rail);
                            }
                        }
            }

            void Stair(BuiltStair s)
            {
                var r = M(HomePlan.Foot(s)); bool z = (s.t & 1) == 0, rising = s.t < 2; float u0 = z ? r.yMin : r.xMin, u1 = z ? r.yMax : r.xMax, s0 = z ? r.xMin : r.yMin, s1 = z ? r.xMax : r.yMax, len = u1 - u0; const int n = 18; var tread = Of(Pick(HomeFloors, s.f)); var steel = Pt("#2C2E31", 0.6f);
                // Where you walk: a slope through the middle of the steps.
                look.V.Floors.Add(new Vessel.Floor { R = r, Y0 = rising ? F : N, Y1 = rising ? N : F, Along = z ? 1 : 2 });
                float Y(float u) => Mathf.Lerp(F, N, rising ? (u - u0) / len : (u1 - u) / len); void B(Material m, float a0, float a1, float q0, float q1, float y0, float y1) => Bar(K, m, z, a0, a1, q0, q1, y0, y1);
                float I(int i) => rising ? u0 + len * i / n : u1 - len * i / n; float inA = s0 + 0.02f, inB = s1 - 0.02f;
                for (int i = 0; i < n; i++)
                {
                    float a = I(i), b = I(i + 1), top = Mathf.Lerp(F, N, (i + 1f) / n) - 0.02f, nose = rising ? -0.03f : 0.03f; B(tread, inA - 0.01f, inB + 0.01f, a + nose, b, top - 0.04f, top); Bar(K, white, z, inA, inB, a, b, F, top - 0.04f, false);
                }
                // Beside a wall the rail stands clear of it.
                bool Walled(bool high) { int line = z ? (high ? HomePlan.Foot(s).xMax : HomePlan.Foot(s).xMin) : (high ? HomePlan.Foot(s).yMax : HomePlan.Foot(s).yMin); var foot = HomePlan.Foot(s); for (int u = z ? foot.yMin : foot.xMin; u < (z ? foot.yMax : foot.xMax); u++) if (p.Wall(l, z, line, u) || p.Wall(l + 1, z, line, u)) return true; return false; }
                foreach (float at in new[] { s0 + (Walled(false) ? T + 0.06f : 0.035f), s1 - (Walled(true) ? T + 0.06f : 0.035f) })
                {
                    Vector3 P(float u, float up) => z ? new Vector3(at, Y(u) + up, u) : new Vector3(u, Y(u) + up, at); K.Tube(steel, P(u0, 0.95f), P(u1, 0.95f), 0.022f, 8);
                    for (int i = 0; i < n; i++) { float u = (I(i) + I(i + 1)) / 2; K.Tube(steel, P(u, 0), P(u, 0.94f), 0.008f, 5, false); }
                    for (float u = u0; u < u1 - 0.01f; u += 0.25f) { float ya = Y(u), yb = Y(Mathf.Min(u + 0.25f, u1)); Stop(z, at - 0.01f, at + 0.01f, u, Mathf.Min(u + 0.25f, u1), Mathf.Min(ya, yb), Mathf.Max(ya, yb) + 0.93f); }
                }
                // Solid underneath: from below you walk round it.
                for (float u = u0; u < u1 - 0.01f; u += 0.25f) { float y = Mathf.Min(Y(u), Y(Mathf.Min(u + 0.25f, u1))) - 0.06f; if (y > F + 0.4f) Stop(z, s0 + 0.02f, s1 - 0.02f, u, Mathf.Min(u + 0.25f, u1), F, y); }
            }

            /// The elevator on this story: its own white housing from floor to ceiling, doors to the room.
            void Elevator(BuiltLift s)
            {
                var r = M(HomePlan.Foot(s)); Vector3 front = s.t == 0 ? new Vector3(r.center.x, F, r.yMin) : s.t == 1 ? new Vector3(r.xMin, F, r.center.y) : s.t == 2 ? new Vector3(r.center.x, F, r.yMax) : new Vector3(r.xMax, F, r.center.y), ahead = s.t == 0 ? Vector3.back : s.t == 1 ? Vector3.left : s.t == 2 ? Vector3.forward : Vector3.right;
                float turn = s.t == 0 ? 270 : s.t == 1 ? 0 : s.t == 2 ? 90 : 180; front -= ahead * 0.04f; bool roofed = p.Inside(l, HomePlan.Foot(s).xMin, HomePlan.Foot(s).yMin);
                var lift = HomeLift.Booth(on, on.TransformPoint(front), turn + on.eulerAngles.y, roofed ? white : Of(HomeClad[0]), roofed ? Ceil - F - 0.004f : 2.75f, (s.t & 1) == 0 ? r.height - 0.06f : r.width - 0.06f); lift.Storied = true; look.Lifts[l] = lift;
                look.V.Blocks.Add(new Vessel.Block { R = r, Y0 = l == 0 ? 0 : F, Y1 = roofed ? Ceil : F + 2.75f });
                var at = front + ahead * 0.1f + Vector3.up * 1.3f; look.Calls[l] = I == null ? null : I.MainThing(on, "homelift" + l, "Elevator", at, s.t % 2 == 0 ? new Vector3(1.8f, 2.4f, 0.3f) : new Vector3(0.3f, 2.4f, 1.8f), front + ahead * 0.75f, on.eulerAngles.y + (s.t == 0 ? 0 : s.t == 1 ? 90 : s.t == 2 ? 180 : 270));
            }

            // ---------- Light ----------

            /// Panels in every ceiling, about one for each 4.5 m, and the lamps that go with them.
            void Lights()
            {
                var box = new Dictionary<int, RectInt>();
                for (int x = 0; x < p.NX; x++) for (int z = 0; z < p.NZ; z++) { int r = p.Room[l, x, z]; if (r == 0) continue; if (!box.TryGetValue(r, out var b)) box[r] = new RectInt(x, z, 1, 1); else { int x0 = Mathf.Min(b.xMin, x), z0 = Mathf.Min(b.yMin, z); box[r] = new RectInt(x0, z0, Mathf.Max(b.xMax, x + 1) - x0, Mathf.Max(b.yMax, z + 1) - z0); } }
                foreach (var kv in box)
                {
                    var b = kv.Value; int nx = Mathf.Max(1, Mathf.RoundToInt(b.width / 9f)), nz = Mathf.Max(1, Mathf.RoundToInt(b.height / 9f));
                    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
                        {
                            float gx = b.xMin + b.width * (i + 0.5f) / nx, gz = b.yMin + b.height * (k + 0.5f) / nz; if (!Roofed(kv.Key, gx, gz)) { if (nx * nz > 1) continue; if (!Find(kv.Key, b, ref gx, ref gz)) continue; }
                            float x = X(gx), z = Z(gz); bool under = l + 1 < HomePlan.Levels && p.HasFloor(l + 1, Mathf.FloorToInt(gx), Mathf.FloorToInt(gz)); var kit = under ? (LampsAbove ??= new Kit { Chart = true }) : Cap; bool turn = b.height > b.width; float a = turn ? 0.07f : 0.7f, d = turn ? 0.7f : 0.07f;
                            Box(kit, dark, x - a - 0.02f, x + a + 0.02f, Ceil - 0.02f, Ceil, z - d - 0.02f, z + d + 0.02f); Box(kit, lit, x - a, x + a, Ceil - 0.026f, Ceil - 0.02f, z - d, z + d);
                            var lamp = new GameObject("Home lamp").AddComponent<Light>(); lamp.transform.SetParent(on, false); lamp.transform.localPosition = new Vector3(x, Ceil - 0.4f, z); lamp.type = LightType.Point; lamp.range = 7.5f; lamp.intensity = 2.1f; lamp.shadows = LightShadows.None; lamp.color = Shapes.Hex("#FFE9C8"); lamp.enabled = false; look.Lamps.Add(lamp);
                        }
                }
                // Lamps that hang under the floor above go up with that floor: they're drawn in this level's own roof group.
                if (LampsAbove != null) LampsAbove.Build(cap, "Ceiling lamps", false, true);
            }
            Kit LampsAbove;
            bool Roofed(int room, float gx, float gz) { int x = Mathf.FloorToInt(gx), z = Mathf.FloorToInt(gz); for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (!p.Ok(l, x + i, z + k) || p.Room[l, x + i, z + k] != room || !(p.Top[l, x + i, z + k] || p.HasFloor(l + 1, x + i, z + k))) return false; return true; }
            bool Find(int room, RectInt b, ref float gx, ref float gz) { float best = 1e9f, cx = gx, cz = gz; bool any = false; for (int x = b.xMin; x < b.xMax; x++) for (int z = b.yMin; z < b.yMax; z++) { if (!Roofed(room, x + 0.5f, z + 0.5f)) continue; float d = (x + 0.5f - cx) * (x + 0.5f - cx) + (z + 0.5f - cz) * (z + 0.5f - cz); if (d < best) { best = d; gx = x + 0.5f; gz = z + 0.5f; any = true; } } return any; }

            // ---------- The inner vault ----------

            /// Floors: a black mirror where you chose one, with the ceiling's lights hung upside down below it.
            void DeepFloors()
            {
                var clear = new Kit(); var below = new Kit(); var pit = Pt("#050608", 0);
                foreach (var (r, v) in p.Areas((x, z) => p.HasFloor(0, x, z) ? p.Slab[0, x, z] : 0)) { look.V.Floors.Add(new Vessel.Floor { R = M(r), Y0 = F }); if (v != 1) { Up(K, Sheen(Pick(VaultFloors, v - 1)), M(r), F); continue; } Up(clear, Smoked, M(r), F); Up(below, pit, M(r), F - (Ceil - F) - 0.3f); }
                // What closes the pit at its sides, so you never look out from under the floor.
                Edges((x, z) => p.HasFloor(0, x, z) && p.Slab[0, x, z] == 1, (x, z) => !(p.HasFloor(0, x, z) && p.Slab[0, x, z] == 1), (z, at, u0, u1, dir) => Face(below, pit, z, at, -dir, u0, u1, F - (Ceil - F) - 0.3f, F - 0.002f));
                if (clear.Verts > 0) { clear.Build(on, "Mirror floor", false, true); below.Build(on, "Under the floor", false, true); }
            }
            bool MirrorAt(float x, float z) { int i = Mathf.FloorToInt(x / C + p.NX * 0.5f), k = Mathf.FloorToInt(z / C); return p.HasFloor(0, i, k) && p.Slab[0, i, k] == 1; }

            /// Seams between the panels every meter and a line of light along the floor and under the ceiling.
            void Panels(bool z, float line, int dir, float q0, float q1, int finish)
            {
                if (q1 - q0 < 0.05f) return; float a = line + dir * T; void Strip(Material m, float u0, float u1, float y0, float y1, float d) => Bar(K, m, z, a, a + dir * d, u0, u1, y0, y1, true);
                Strip(trim, q0, q1, F, F + 0.1f, 0.016f); Strip(lit, q0, q1, F + 0.1f, F + 0.112f, 0.012f); Strip(trim, q0, q1, Ceil - 0.1f, Ceil, 0.03f); Strip(lit, q0, q1, Ceil - 0.112f, Ceil - 0.1f, 0.026f); if (finish == 3 || finish == 6) return;
                for (float u = Mathf.Ceil(q0 + 0.05f); u < q1 - 0.05f; u += 1) { Strip(trim, u - 0.008f, u + 0.008f, F + 0.112f, Ceil - 0.112f, 0.004f); if (finish < 3 && Mathf.RoundToInt(u) % 3 == 0) Strip(lit, u - 0.006f, u + 0.006f, F + 0.3f, Ceil - 0.3f, 0.007f); } Strip(trim, q0, q1, F + 1.28f, F + 1.292f, 0.004f);
            }

            void BigDoor(float line, float mid)
            {
                int lv = p.Ups[VaultUp.Door]; var g = new GameObject("Vault door").transform; g.SetParent(on, false); g.localPosition = V(mid, F, line - 0.08f); var k = new Kit { Chart = true }; VaultFrame(k, lv, lit); Slab(k, Pt("#2A2D32", 0.5f), -1.15f, 1.15f, -0.01f, 0.012f, -0.14f, 0.3f, true); k.Build(g, "Frame", true, true);
                var t = new GameObject("Leaf").transform; t.SetParent(g, false); t.localPosition = V(-1.06f, 0, 0.08f); var d = new Kit { Chart = true }; VaultLeaf(d, lv); d.Build(t, "Leaf", true, true); look.Triangles += (k.Verts + d.Verts) / 2;
                look.Leaves.Add(new HomeLeaf { T = t, Shut = t.localPosition, Turn = Quaternion.identity, Swing = 1, At = V(mid, F, line), Out = Vector3.forward, Level = 0, Wide = true, Heavy = true });
            }

            /// Hexagons, strips or rings across every ceiling, seen again in the floor.
            void DeepLights()
            {
                var up = new Kit(); var under = new Kit(); var soft = Shapes.Glow(Color.Lerp(VaultGlow(p.Glow), Color.black, 0.45f)); float y = Ceil - 0.03f, low = F - (Ceil - F) + 0.03f;
                bool Free(float x, float z, int room) { int i = Mathf.FloorToInt(x / C + p.NX * 0.5f), k = Mathf.FloorToInt(z / C); return p.Ok(0, i, k) && p.Room[0, i, k] == room; }
                void Seg(Vector3 a, Vector3 b, int room) { const float e = 0.16f; foreach (var q in new[] { a, b }) if (!Free(q.x - e, q.z, room) || !Free(q.x + e, q.z, room) || !Free(q.x, q.z - e, room) || !Free(q.x, q.z + e, room)) return; Strip(up, lit, a, b, y, 0.035f); if (MirrorAt(a.x, a.z) && MirrorAt(b.x, b.z)) Strip(under, soft, a, b, low, 0.045f); }
                void Strip(Kit k, Material m, Vector3 a, Vector3 b, float h, float half) { var d = b - a; float len = d.magnitude; if (len < 0.01f) return; var mid = (a + b) / 2; mid.y = h; k.Box(m, mid, V(half * 2, 0.025f, len), Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0), Vector2.one, true, true); }
                var box = new Dictionary<int, Rect>(); for (int i = 0; i < p.NX; i++) for (int k = 0; k < p.NZ; k++) { int r = p.Room[0, i, k]; if (r == 0) continue; var c = Rect.MinMaxRect(X(i), Z(k), X(i + 1), Z(k + 1)); box[r] = box.TryGetValue(r, out var b) ? Rect.MinMaxRect(Mathf.Min(b.xMin, c.xMin), Mathf.Min(b.yMin, c.yMin), Mathf.Max(b.xMax, c.xMax), Mathf.Max(b.yMax, c.yMax)) : c; }
                foreach (var kv in box)
                {
                    var b = kv.Value; int room = kv.Key; Vector2 mid = b.center;
                    if (p.Lamp == 0)
                    {
                        // Honeycomb: every edge once.
                        const float s = 0.72f; float w = s * 1.7320508f, h = s * 1.5f; int nx = Mathf.CeilToInt(b.width / w / 2) + 1, nz = Mathf.CeilToInt(b.height / h / 2) + 1;
                        for (int q = -nz; q <= nz; q++) for (int i = -nx; i <= nx; i++) { float cx = mid.x + (i + (q & 1) * 0.5f) * w, cz = mid.y + q * h; Vector3 P(int n) { float a = (60 * n + 30) * Mathf.Deg2Rad; return V(cx + Mathf.Cos(a) * s, 0, cz + Mathf.Sin(a) * s); } Seg(P(0), P(1), room); Seg(P(1), P(2), room); Seg(P(5), P(0), room); }
                    }
                    else if (p.Lamp == 1) { bool turn = b.height > b.width; float wide = turn ? b.width : b.height, len = turn ? b.height : b.width; int n = Mathf.Max(1, Mathf.RoundToInt(wide / 1.6f)); for (int i = 0; i < n; i++) { float q = (turn ? b.xMin : b.yMin) + wide * (i + 0.5f) / n, from = (turn ? b.yMin : b.xMin) + 0.4f; for (float u = from; u < from + len - 1.2f; u += 1.2f) { Vector3 a = turn ? V(q, 0, u) : V(u, 0, q), c = turn ? V(q, 0, u + 1) : V(u + 1, 0, q); Seg(a, c, room); } } }
                    else { int nx = Mathf.Max(1, Mathf.RoundToInt(b.width / 3.4f)), nz = Mathf.Max(1, Mathf.RoundToInt(b.height / 3.4f)); for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) foreach (float r in new[] { 0.55f, 1.05f }) for (int n = 0; n < 24; n++) { float a = n * Mathf.PI / 12, c = (n + 1) * Mathf.PI / 12; float cx = b.xMin + b.width * (i + 0.5f) / nx, cz = b.yMin + b.height * (k + 0.5f) / nz; Seg(V(cx + Mathf.Cos(a) * r, 0, cz + Mathf.Sin(a) * r), V(cx + Mathf.Cos(c) * r, 0, cz + Mathf.Sin(c) * r), room); } }
                    int lx = Mathf.Max(1, Mathf.RoundToInt(b.width / 5)), lz = Mathf.Max(1, Mathf.RoundToInt(b.height / 5)); for (int i = 0; i < lx; i++) for (int k = 0; k < lz; k++) { float x = b.xMin + b.width * (i + 0.5f) / lx, z = b.yMin + b.height * (k + 0.5f) / lz; if (!Free(x, z, room)) continue; var lamp = new GameObject("Vault lamp").AddComponent<Light>(); lamp.transform.SetParent(on, false); lamp.transform.localPosition = V(x, Ceil - 0.7f, z); lamp.type = LightType.Point; lamp.range = 8.5f; lamp.intensity = 2.4f; lamp.shadows = LightShadows.None; lamp.color = Color.Lerp(VaultGlow(p.Glow), Color.white, 0.35f); lamp.enabled = false; look.Lamps.Add(lamp); }
                }
                // Lasers: red lines over your head across the hall and up the walls beside the big door.
                if (p.Ups[VaultUp.Security] >= 2) { var red = Shapes.Glow(Shapes.Hex("#FF2230")); float x0 = X(Hall.xMax) - 4 + 0.1f, x1 = X(Hall.xMax) - 0.1f; for (int i = 0; i < 7; i++) { float z = Z(Hall.yMin) + 0.6f + i * 0.62f; up.Tube(red, V(x0, F + 2.35f + (i % 3) * 0.14f, z), V(x1, F + 2.35f + ((i + 1) % 3) * 0.14f, z + 0.35f), 0.006f, 4, false); } float d = Z(DeepFrontLine) + T + 0.07f; foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float a = X(WayX) + s * 1.7f, b = X(WayX) + s * 3.3f; if (!p.HasFloor(0, WayX + s * 7 - (s < 0 ? 1 : 0), DeepFrontLine)) continue; up.Tube(red, V(a, F + 0.3f + i * 0.4f, d), V(b, F + 0.3f + ((i * 2 + 3) % 6) * 0.4f, d), 0.005f, 4, false); } }
                if (p.Ups[VaultUp.Security] >= 1) { var k = new Kit { Chart = true }; foreach (var b in box.Values) { var at = V(b.xMax - 0.3f, Ceil - 0.22f, b.yMax - 0.3f); if (!Free(at.x, at.z, Mathf.Max(1, p.Room[0, Mathf.FloorToInt(at.x / C + p.NX * 0.5f), Mathf.FloorToInt(at.z / C)]))) continue; k.Tube(Pt("#D9DCE0", 0.5f), at + V(0.16f, 0.1f, 0.16f), at, 0.02f, 8); k.Box(Pt("#E4E7EA", 0.5f), at - V(0.06f, 0, 0.06f), V(0.1f, 0.1f, 0.26f), Quaternion.Euler(18, 45 + 180, 0), Vector2.one, true, true); k.Dome(Shapes.Glow(Shapes.Hex("#FF2E3C")), at - V(0.14f, 0.03f, 0.14f), 0.018f, 0.018f, 6, 2); } if (k.Verts > 0) k.Build(cap, "Cameras", false, true); }
                if (up.Verts > 0) up.Build(cap, "Ceiling lights", false, true); if (under.Verts > 0) under.Build(on, "Lights in the floor", false, true);
            }
            const int DeepFrontLine = HomePlan.DeepFront, WayX = HomePlan.WayX; static RectInt Hall => HomePlan.Hall;

            /// The way in through the rock, the equipment, and what blocks you.
            public static void Inner(HomePlan p, BuiltLook look, bool photo)
            {
                float F = HomePlan.FloorY(0), x = p.X(WayX); var on = look.Floor[0]; var k = new Kit { Chart = true }; var dark = Pt("#1B1E24", 0.5f);
                if (!photo) { look.V.Floors.Add(new Vessel.Floor { R = Rect.MinMaxRect(x - 0.8f, -1.5f, x + 0.8f, p.Z(Hall.yMin) + 0.1f), Y0 = F }); look.V.Gates.Add(Rect.MinMaxRect(x - 0.8f, -1.5f, x + 0.8f, -0.85f)); foreach (int s in new[] { -1, 1 }) { Slab(k, dark, s < 0 ? x - 1 : x + 0.8f, s < 0 ? x - 0.8f : x + 1, F - 0.05f, F + 2.5f, 0.05f, p.Z(Hall.yMin) - T, true); look.V.Blocks.Add(new Vessel.Block { R = Rect.MinMaxRect(s < 0 ? x - 1.2f : x + 0.8f, 0, s < 0 ? x - 0.8f : x + 1.2f, p.Z(Hall.yMin)), Y0 = F, Y1 = F + 2.6f }); } Slab(k, dark, x - 1, x + 1, F + 2.5f, F + 2.62f, 0.05f, p.Z(Hall.yMin) - T, true); Slab(k, dark, x - 1, x + 1, F - 0.1f, F, 0.05f, p.Z(Hall.yMin) + 0.1f, true); k.Build(on, "Way in", false, true); }
                foreach (var f in p.Fixes)
                {
                    int lv = p.Ups[f.k]; if (f.off || lv == 0) continue; var u = VaultUp.All[f.k]; var r = HomePlan.Foot(f); var a = Rect.MinMaxRect(p.X(r.xMin), p.Z(r.yMin), p.X(r.xMax), p.Z(r.yMax)); Vector3 ahead = f.t == 0 ? Vector3.back : f.t == 1 ? Vector3.left : f.t == 2 ? Vector3.forward : Vector3.right; float deep = u.D * 0.5f;
                    bool wall = false; { bool z = (f.t & 1) == 1; int at = f.t == 0 ? r.yMax : f.t == 2 ? r.yMin : f.t == 1 ? r.xMax : r.xMin; for (int i = z ? r.yMin : r.xMin; i < (z ? r.yMax : r.xMax); i++) wall |= p.Wall(0, z, at, i); }
                    var stand = V(a.center.x, F, a.center.y) + ahead * (deep / 2 - (wall ? 0.1f : 0)); var g = VaultFix(on, f.k, lv, p.Full[f.k], VaultGlow(p.Glow)); g.localPosition = stand; g.localRotation = Quaternion.Euler(0, f.t * 90, 0);
                    look.V.Blocks.Add(new Vessel.Block { R = a, Y0 = F, Y1 = F + 2.4f }); if (photo || I == null) continue;
                    var center = V(a.center.x, F + 1.1f, a.center.y); look.Fixes[f.k] = I.MainThing(on, "vaultup-" + u.Key, u.Name, center, V(a.width, 2.2f, a.height), stand + ahead * 0.55f, on.eulerAngles.y + f.t * 90);
                }
                // The board in the hall: a lit drawing of the vault, for changing it and for what you can add.
                {
                    var b = new Kit { Chart = true }; float w = p.X(Hall.xMax) - T - 0.02f, z0 = p.Z(Hall.yMin) + 1.9f, z1 = z0 + 1.5f; var ink = Shapes.Glow(Shapes.Hex("#0E3A5C")); var line = Shapes.Glow(Shapes.Hex("#BFE6FF")); Slab(b, Pt("#D9A441", 0.85f), w - 0.05f, w, F + 1.02f, F + 2.02f, z0, z1, true); Slab(b, ink, w - 0.058f, w - 0.05f, F + 1.06f, F + 1.98f, z0 + 0.04f, z1 - 0.04f, true);
                    void L(float u0, float u1, float v0, float v1) => Slab(b, line, w - 0.064f, w - 0.058f, F + 1.06f + v0, F + 1.06f + v1, z0 + 0.04f + u0, z0 + 0.04f + u1, true); float s = Mathf.Min(1.3f / (p.NX * C), 0.82f / (p.NZ * C)), ox = 0.71f - p.NX * C * s / 2, oy = 0.05f;
                    foreach (var (zz, at, u0, u1) in p.Runs(0)) { float a0 = ox + (zz ? at : u0) * C * s, a1 = ox + (zz ? at : u1) * C * s, c0 = oy + (zz ? u0 : at) * C * s, c1 = oy + (zz ? u1 : at) * C * s; L(a0 - 0.004f, a1 + 0.004f, c0 - 0.004f, c1 + 0.004f); }
                    b.Build(on, "Drawing board", false, true); if (!photo && I != null) look.Board = I.MainThing(on, "vaultboard", "Your inner vault", V(w - 0.05f, F + 1.5f, (z0 + z1) / 2), V(0.2f, 1.1f, 1.6f), V(w - 0.95f, 0, (z0 + z1) / 2), on.eulerAngles.y + 90);
                }
                look.V.Ready();
            }

            // ---------- Round the house ----------

            /// Where you step in from, a slab outside each door, a path to the street, and what cars and people walk round.
            public static void Yard(HomePlan p, BuiltLook look)
            {
                float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; void Take(float x, float z) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
                for (int x = 0; x < p.NX; x++) for (int z = 0; z < p.NZ; z++) if (p.Mass(0, x, z)) { Take(p.X(x), p.Z(z)); Take(p.X(x + 1), p.Z(z + 1)); }
                foreach (var (z, at, a, b) in p.Runs(0)) { Take(z ? p.X(at) : p.X(a), z ? p.Z(a) : p.Z(at)); Take(z ? p.X(at) : p.X(b), z ? p.Z(b) : p.Z(at)); }
                if (x1 < x0) return; const float Way = 0.9f; var round = Rect.MinMaxRect(x0 - Way, z0 - Way, x1 + Way, z1 + Way); void Strip(Rect s) { foreach (var q in p.Ramp > 0 ? Basement.Without(new List<Rect> { s }, Rect.MinMaxRect(p.X(p.RampCells.xMin), -9, p.X(p.RampCells.xMax), p.Z(p.RampCells.yMax))) : new List<Rect> { s }) { look.V.Gates.Add(q); look.V.Floors.Add(new Vessel.Floor { R = q, Y0 = 0 }); } } Strip(round);
                foreach (var (r, _) in p.Areas((x, z) => p.Inside(0, x, z) ? 1 : 0)) look.Solids.Add(Rect.MinMaxRect(p.X(r.xMin), p.Z(r.yMin), p.X(r.xMax), p.Z(r.yMax)));
                var k = new Kit { Chart = true }; var stone = Sf("concrete", "#C2BEB4"); bool path = false;
                foreach (var g in p.Gaps)
                {
                    if (g.l != 0 || !HomePlan.Kinds[g.k].Door) continue; HomePlan.Span(g, out float a, out float b); int u = Mathf.FloorToInt(g.m * 0.5f); var lo = p.Beside(g.z, g.at, u, 0); var hi = p.Beside(g.z, g.at, u, 1); int o = !p.Mass(0, lo.x, lo.z) ? -1 : !p.Mass(0, hi.x, hi.z) ? 1 : 0; if (o == 0) continue;
                    float shift = g.z ? 0 : -p.NX * C / 2, line = g.z ? p.X(g.at) : p.Z(g.at), e0 = a + shift - 0.35f, e1 = b + shift + 0.35f; Bar(k, stone, g.z, line + o * (T + 0.03f), line + o * 1.5f, e0, e1, 0, 0.075f, false); var slab = g.z ? Rect.MinMaxRect(Mathf.Min(line, line + o * 1.5f), e0, Mathf.Max(line, line + o * 1.5f), e1) : Rect.MinMaxRect(e0, Mathf.Min(line, line + o * 1.5f), e1, Mathf.Max(line, line + o * 1.5f)); look.V.Floors.Add(new Vessel.Floor { R = slab, Y0 = 0.075f });
                    // The step reaches further out than the strip round the house: you have to be able to walk straight off it.
                    var off = Rect.MinMaxRect(slab.xMin - Way, slab.yMin - Way, slab.xMax + Way, slab.yMax + Way); Strip(off);
                    if (path || g.z || o > 0) continue; int c = Mathf.FloorToInt((a + b) / 2 / C); bool clear = true; for (int z = 0; z < g.at && clear; z++) clear = !p.Mass(0, c, z) && !p.Wall(0, false, z, c) && !(p.Ramp > 0 && p.RampCells.Contains(new Vector2Int(c, z))); if (!clear) continue; path = true;
                    float mid = (a + b) / 2 + shift; for (float z = line - 1.62f; z > 0.3f; z -= 0.82f) Box(k, stone, mid - 0.75f, mid + 0.75f, 0, 0.035f, Mathf.Max(0.02f, z - 0.7f), z, false);
                }
                look.V.Ready(); if (k.Verts > 0) k.Build(look.Floor[0], "Steps", true, true);
            }
        }
    }
}
