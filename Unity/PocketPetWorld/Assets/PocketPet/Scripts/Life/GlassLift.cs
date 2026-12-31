using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The glass elevators: one cab, used inside the towers, on the front of them and in the parking garages,
    /// the frame it climbs, and the whole tower you ride past (LifeTower.cs moves it).
    public partial class Town
    {
        static readonly TowerStyle[] towerSkins = new TowerStyle[5];
        /// What the outside of each of the five towers is made of.
        static TowerStyle TowerSkin(int kind) => towerSkins[kind] ??= kind == 0 ? Tailored(4, "#2E3B4E", "#93A3B5", "#9CC4E6", 4) : kind == 1 ? Tailored(8, "#E6DED0", "#F4EFE4", "#C2D8DE", 4) : kind == 2 ? Tailored(5, "#23413A", "#7FA396", "#9AD8C2", 4) : kind == 3 ? Tailored(3, "#6A4A38", "#A88A6C", "#D8C4A4", 4) : Tailored(6, "#3B3F5C", "#7E84A8", "#B4B8E8", 4);

        /// Elevator steel. Satin, not a mirror: real brushed metal only shows what's around it, which indoors is close to nothing, so it came out black.
        static Material Satin(string hex = "#A4A9B0") => Shapes.Mat(Shapes.Hex(hex), 0.5f);

        /// A glass elevator cab. The floor's middle is at the origin, the doors are on the -z side and the other three
        /// sides are clear glass. `gap` is half the doorway.
        public static Transform GlassCab(Transform parent, string name, float w, float d, float h, float gap, bool shut)
        {
            var cab = new GameObject(name).transform; cab.SetParent(parent, false);
            var k = new Kit { Chart = true };
            var steel = Satin(); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.85f); var dark = Shapes.Mat(Shapes.Hex("#24272D"), 0.55f);
            var marble = Surf.Get("marble", "#E8E1D3"); var glass = Fit.HouseGlass; var glow = Shapes.Glow(Shapes.Hex("#FFF1D8"));
            float x = w / 2, z = d / 2, head = h - 0.32f;
            // The floor: pale marble in a dark border with a brass line, on a steel tray.
            k.Box(steel, V(0, -0.1f, 0), V(w, 0.17f, d), 0, 0.5f, false, false);
            k.Box(dark, V(0, -0.2f, 0), V(w - 0.3f, 0.06f, d - 0.3f), 0, 0.5f, false, true);
            k.Box(dark, V(0, -0.01f, 0), V(w, 0.012f, d)); k.Box(marble, V(0, 0, 0), V(w - 0.5f, 0.008f, d - 0.5f));
            foreach (int e in new[] { -1, 1 }) { k.Box(brass, V(e * (x - 0.25f), 0.001f, 0), V(0.022f, 0.012f, d - 0.478f)); k.Box(brass, V(0, 0.001f, e * (z - 0.25f)), V(w - 0.478f, 0.012f, 0.022f)); }
            // The glass, in a slim frame: a rail along the floor, one at the ceiling, a post in each far corner.
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(glass, V(e * (x - 0.03f), (0.1f + head) / 2, 0.11f), V(0.014f, head - 0.1f, d - 0.3f));
                k.Box(steel, V(e * (x - 0.03f), 0.045f, 0), V(0.06f, 0.11f, d)); k.Box(steel, V(e * (x - 0.03f), h / 2, z - 0.03f), V(0.06f, h, 0.06f));
                k.Box(steel, V(e * (x - 0.03f), h / 2, -z + 0.13f), V(0.06f, h, 0.05f));
            }
            k.Box(glass, V(0, (0.1f + head) / 2, z - 0.03f), V(w - 0.12f, head - 0.1f, 0.014f)); k.Box(steel, V(0, 0.045f, z - 0.03f), V(w - 0.12f, 0.11f, 0.06f));
            // A handrail round the three glass sides, held off it on little arms.
            float rx = x - 0.12f, rz = z - 0.12f; const float ry = 0.98f;
            k.Tube(steel, V(-rx, ry, rz), V(rx, ry, rz), 0.019f, 10);
            foreach (int e in new[] { -1, 1 })
            {
                k.Tube(steel, V(e * rx, ry, -z + 0.2f), V(e * rx, ry, rz), 0.019f, 10); k.Dome(steel, V(e * rx, ry - 0.01f, rz), 0.024f, 0.03f, 10, 3);
                foreach (float at in new[] { -z + 0.35f, z - 0.4f }) k.Tube(steel, V(e * rx, ry - 0.005f, at), V(e * (x - 0.036f), ry - 0.045f, at), 0.009f, 6);
                k.Tube(steel, V(e * (x * 0.55f), ry - 0.005f, rz), V(e * (x * 0.55f), ry - 0.045f, z - 0.036f), 0.009f, 6);
            }
            // The ceiling: a steel band all round, light washing down from a cove behind it, a brushed panel floating in the middle.
            foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(e * (x - 0.05f), h - 0.16f, 0), V(0.1f, 0.32f, d), 0, 0.5f, true, true); k.Box(steel, V(0, h - 0.16f, e * (z - 0.05f)), V(w - 0.2f, 0.32f, 0.1f), 0, 0.5f, true, true); }
            k.Box(dark, V(0, h - 0.02f, 0), V(w, 0.04f, d), 0, 0.5f, true, true);
            k.Box(glow, V(0, h - 0.06f, 0), V(w - 0.22f, 0.02f, d - 0.22f), 0, 0.5f, false, true);
            k.Box(steel, V(0, h - 0.13f, 0), V(w - 0.62f, 0.05f, d - 0.62f), 0, 0.5f, true, true);
            // What holds it up: a beam over the roof with the hoist's wheel, and the shoes that grip the rails.
            k.Box(dark, V(0, h + 0.12f, 0), V(w - 0.5f, 0.16f, 0.24f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(dark, V(e * (x - 0.3f), h + 0.05f, 0), V(0.14f, 0.12f, 0.34f)); foreach (float y in new[] { 0.35f, h - 0.3f }) k.Box(dark, V(e * (x + 0.06f), y, -z + 0.14f), V(0.14f, 0.26f, 0.12f), 0, 0.5f, true, true); }
            k.Tube(steel, V(-0.05f, h + 0.27f, 0), V(0.05f, h + 0.27f, 0), 0.17f, 18);
            // The front: brushed steel either side of the doorway and over it.
            const float top = 2.45f; float side = x - gap;
            foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(e * (gap + side / 2), h / 2, -z + 0.03f), V(side, h, 0.06f)); k.Box(brass, V(e * (gap + 0.012f), top / 2, -z + 0.03f), V(0.024f, top, 0.07f)); }
            k.Box(steel, V(0, (top + h) / 2, -z + 0.03f), V(gap * 2, h - top, 0.06f), 0, 0.5f, true, true); k.Box(brass, V(0, top + 0.012f, -z + 0.03f), V(gap * 2, 0.024f, 0.07f), 0, 0.5f, true, true);
            k.Box(brass, V(0, 0.004f, -z + 0.03f), V(gap * 2, 0.012f, 0.07f));
            // The buttons, on the panel to the right as you look out of the glass, and the display over the doors.
            float bx = gap + side / 2 + 0.01f, bz = -z + 0.062f; var lit = Shapes.Glow(Shapes.Hex("#FFD79A"));
            k.Box(dark, V(bx, 1.22f, bz + 0.004f), V(Mathf.Min(0.24f, side - 0.08f), 0.62f, 0.012f), 0, 0.5f, true, true);
            for (int r = 0; r < 6; r++) foreach (int e in new[] { -1, 1 }) { var at = V(bx + e * 0.05f, 0.99f + r * 0.09f, bz + 0.01f); k.Tube(steel, at, at + V(0, 0, 0.009f), 0.03f, 14); k.Tube(r == 0 && e < 0 ? lit : dark, at, at + V(0, 0, 0.012f), 0.021f, 12); }
            k.Box(Shapes.Mat(Shapes.Hex("#101216"), 0.08f), V(0, top + 0.21f, -z + 0.106f), V(0.5f, 0.18f, 0.016f), 0, 0.5f, true, true);      // in front of the ceiling's steel band
            if (shut) foreach (int e in new[] { -1, 1 }) CabLeaf(k, V(e * gap / 2, 0, -z + 0.03f), gap);
            k.Build(cab, name, false, true);
            return cab;
        }

        /// One of the two sliding doors, its foot in the middle at `at`: satin steel, or another metal, with fine upright lines.
        public static void CabLeaf(Kit k, Vector3 at, float w, float h = 2.44f, Material body = null, Material line = null)
        {
            body ??= Satin("#969CA4"); line ??= Shapes.Mat(Shapes.Hex("#5C626A"), 0.45f);
            k.Box(body, at + V(0, h / 2 + 0.005f, 0), V(w - 0.006f, h, 0.036f), 0, 0.5f, true, true);
            foreach (int f in new[] { -1, 1 }) { for (int i = 0; i < 6; i++) k.Box(line, at + V((i / 5f - 0.5f) * w, h / 2 + 0.005f, f * 0.018f), V(0.009f, h - 0.14f, 0.008f)); k.Box(line, at + V(0, 0.16f, f * 0.018f), V(w - 0.04f, 0.009f, 0.0085f), 0, 0.5f, true, true); }
        }

        /// The outside of a tower, floor plate 28 by 18 around the origin, ground at 0, a floor every 4 meters and the
        /// elevator's landings up the middle of the +z side. Floors 1 to 24 are in `body`; the roof is its own piece.
        public static void TallTower(Transform parent, int kind, out Transform body, out Transform crown)
        {
            var s = TowerSkin(kind); var r = Rect.MinMaxRect(-14.2f, -9.2f, 14.2f, 9.14f); const float y0 = 7.44f, y1 = 95.44f; const int floors = 22;
            var k = new Kit { Chart = true }; var stone = Surf.Get(kind == 1 ? "ashlar" : "marble", TowerStyles[kind].stone);
            Shaft(k, s, r, y0, floors, 11 + kind * 7, 2);      // the +z side is made here, around the landings
            var back = new Side(r, 1); float mid = back.Wide / 2; const float half = 2.1f;
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? 0 : mid + half, wide = mid - half; Bays(s, wide, out int n, out float pier); float u = (60 + e * 11) * s.Cell.x * Mathf.Max(1, s.Cell.z), v = 12 * s.Cell.y;
                // Two centimeters proud of the plain wall behind it.
                back.Wall(k, s.Wall, a + pier, a + wide - pier, y0, y1, 0.012f, u, v);
                if (s.Fin > 0) { var fm = s.Masonry ? Surf.Get(s.Set, s.FinHex, s.Zoom) : Pt(s.FinHex, 0.6f); float w = s.Masonry ? 0.24f : 0.035f; for (int b = 0; b <= n; b += s.Masonry ? 2 : 1) back.Box(k, fm, a + pier + b * s.Cell.x - w, a + pier + b * s.Cell.x + w, y0, y1, s.Fin, 0.02f, false); }
            }
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(r, i); e.Box(k, stone, 0, e.Wide, 7.1f, y0 + 0.1f, 0.1f); e.Box(k, stone, 0, 1.6f, 0, 7.1f, 0.1f); e.Box(k, stone, e.Wide - 1.6f, e.Wide, 0, 7.1f, 0.1f);
                float wide = e.Wide - 3.2f; int panes = Mathf.Max(1, Mathf.RoundToInt(wide / 3));
                k.Quad(HallGlass, e.P(1.6f, 0), e.P(1.6f, 7.1f), e.P(e.Wide - 1.6f, 7.1f), e.P(e.Wide - 1.6f, 0), Vector2.zero, new Vector2(0, 7.1f) / 2, new Vector2(panes * 3, 7.1f) / 2, new Vector2(panes * 3, 0) / 2);
            }
            // The landings: a strip of the building's own stone with the doors of every floor in it, and a small lamp over each.
            var steel = Satin("#9CA2A9"); var trim = Shapes.Mat(Shapes.Hex(kind == 1 ? "#B8924A" : "#8F969C"), 0.8f); var lamp = Shapes.Glow(Shapes.Hex(TowerStyles[kind].light)); var seam = Shapes.Mat(Shapes.Hex("#3A3D42"), 0.4f);
            back.Box(k, stone, mid - half, mid + half, 0, y1, 0.035f);
            for (int f = 1; f <= 24; f++)
            {
                float y = (f - 1) * 4; back.Box(k, trim, mid - 1.06f, mid + 1.06f, y, y + 2.54f, 0.042f); back.Box(k, steel, mid - 0.98f, mid + 0.98f, y, y + 2.46f, 0.047f); back.Box(k, seam, mid - 0.006f, mid + 0.006f, y, y + 2.46f, 0.049f);
                back.Box(k, lamp, mid - 0.3f, mid + 0.3f, y + 2.74f, y + 2.8f, 0.05f); if (f > 1) back.Box(k, trim, mid - half, mid + half, y - 0.3f, y - 0.24f, 0.05f);
            }
            body = k.Build(parent, "Tower body", false, true).transform;

            var c = new Kit { Chart = true }; var plant = Shapes.Mat(Shapes.Hex("#8A8F99"), 0.3f); var metal = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.7f); var glass = Fit.HouseGlass;
            c.Box(s.Stone, V(0, 95.72f, -0.03f), V(28.7f, 0.56f, 18.44f), 0, 0.5f, true, true); c.Ground(Surf.Get("gravel", "#8B867C"), Rect.MinMaxRect(-14, -9, 14, 8.9f), 96.012f);
            foreach (var (at, size) in new[] { (V(0, 96.55f, -9.1f), V(28, 1.1f, 0.03f)), (V(-14.1f, 96.55f, 0), V(0.03f, 1.1f, 18)), (V(14.1f, 96.55f, 0), V(0.03f, 1.1f, 18)), (V(-8.1f, 96.55f, 9.05f), V(12, 1.1f, 0.03f)), (V(8.1f, 96.55f, 9.05f), V(12, 1.1f, 0.03f)) }) { c.Box(glass, at, size); c.Box(metal, at + Vector3.up * 0.57f, V(size.x + 0.04f, 0.06f, size.z + 0.04f), 0, 0.5f, true, true); }
            c.Box(plant, V(-9, 97.3f, -5.6f), V(6, 2.6f, 4)); c.Box(metal, V(-9, 98.65f, -5.6f), V(6.3f, 0.1f, 4.3f), 0, 0.5f, true, true); c.Box(plant, V(9, 96.9f, -5.6f), V(3.6f, 1.6f, 2.6f)); foreach (int e in new[] { -1, 1 }) c.Cyl(seam, V(9 + e * 0.85f, 97.7f, -5.6f), 0.62f, 0.16f, 18);
            c.Box(stone, V(0, 97.5f, 8.9f), V(4.2f, 3, 0.4f)); c.Box(trim, V(0, 99.03f, 8.9f), V(4.3f, 0.08f, 0.5f), 0, 0.5f, true, true);
            crown = c.Build(parent, "Tower roof", false, true).transform;
        }

        /// What the inside cab climbs: two rails held to the wall at every floor, the beam over the roof and the glass round
        /// the foot. The same axes as TallTower.
        public static GameObject LiftRails(Transform parent)
        {
            var k = new Kit { Chart = true }; var steel = Satin("#959BA2"); var dark = Shapes.Mat(Shapes.Hex("#2A2E35"), 0.55f); var stone = Surf.Get("marble", "#8E9298"); const float top = 99.9f, z = 9.5f;
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(steel, V(e * 1.68f, top / 2, z), V(0.1f, top, 0.16f)); k.Box(dark, V(e * 1.62f, top / 2, z + 0.02f), V(0.03f, top, 0.05f));
                for (int f = 1; f <= 25; f++) k.Box(dark, V(e * 1.7f, f * 4 - 0.5f, z - 0.17f), V(0.2f, 0.16f, 0.3f), 0, 0.5f, true, true);
                k.Box(steel, V(e * 1.68f, top, 10.6f), V(0.14f, 0.2f, 2.5f), 0, 0.5f, true, true); k.Tube(steel, V(e * 1.68f, top - 1.9f, z + 0.05f), V(e * 1.68f, top - 0.08f, 11.6f), 0.05f, 8);
            }
            k.Box(dark, V(0, top + 0.02f, 10.4f), V(3.5f, 0.26f, 0.5f), 0, 0.5f, true, true); k.Box(steel, V(0, top + 0.24f, 10.6f), V(3.9f, 0.08f, 2.9f), 0, 0.5f, true, true);
            LiftFoot(k, V(0, 0, 9.2f), 2.05f, 2.9f, 1, stone, steel);
            return k.Build(parent, "Elevator rails", false, true);
        }

        /// Glass on a stone curb round the place where the cab comes down. `at` is at the wall; `outward` is which way it stands out.
        static void LiftFoot(Kit k, Vector3 at, float half, float deep, int outward, Material stone, Material steel)
        {
            var glass = Fit.HouseGlass; const float curb = 0.2f, tall = 2.5f; float mid = outward * deep / 2, far = outward * deep;
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(stone, at + V(e * half, curb / 2 - 0.1f, mid), V(0.18f, curb + 0.2f, deep)); k.Box(glass, at + V(e * half, (curb + tall) / 2, mid), V(0.02f, tall - curb, deep - 0.08f)); k.Box(steel, at + V(e * half, tall, mid), V(0.06f, 0.05f, deep), 0, 0.5f, true, true);
                k.Box(steel, at + V(e * half, tall / 2, far), V(0.07f, tall, 0.07f));
            }
            k.Box(stone, at + V(0, curb / 2 - 0.1f, far), V(half * 2 + 0.18f, curb + 0.2f, 0.18f)); k.Box(glass, at + V(0, (curb + tall) / 2, far), V(half * 2 - 0.08f, tall - curb, 0.02f)); k.Box(steel, at + V(0, tall, far), V(half * 2, 0.05f, 0.06f), 0, 0.5f, true, true);
        }

        /// The elevator on the street side of a tower: rails on a braced steel frame, a lit cap at the top, glass round the
        /// foot, and the cab. `face` is where the front wall is; above `back` the wall steps back by 2 meters.
        void ScenicLift(Transform t, float ex, float face, float back, string light, Material stone)
        {
            var k = new Kit { Chart = true }; var steel = Satin(); var dark = Shapes.Mat(Shapes.Hex("#3A3F47"), 0.55f); float z = face - 0.44f; const float top = TowerHeight + 0.9f;
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(steel, V(ex + e * 1.72f, top / 2, z), V(0.2f, top, 0.22f)); k.Box(dark, V(ex + e * 1.6f, top / 2, z - 0.04f), V(0.05f, top, 0.06f));
                k.Tube(steel, V(ex + e * 1.72f, top - 2.6f, z - 0.08f), V(ex + e * 1.72f, top - 0.25f, face - 2.9f), 0.06f, 8);
            }
            for (float y = 4; y <= TowerHeight - 1; y += 4)
            {
                float wall = y > back ? face + 2 : face; k.Box(steel, V(ex, y, z), V(3.3f, 0.16f, 0.1f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) k.Box(steel, V(ex + e * 1.72f, y, (z + wall) / 2 + 0.05f), V(0.12f, 0.12f, wall - z), 0, 0.5f, true, true);
                if (y < TowerHeight - 4) k.Tube(dark, V(ex - 1.6f, y, z + 0.02f), V(ex + 1.6f, y + 4, z + 0.02f), 0.022f, 5, false); if (y < TowerHeight - 4) k.Tube(dark, V(ex + 1.6f, y, z + 0.05f), V(ex - 1.6f, y + 4, z + 0.05f), 0.022f, 5, false);
            }
            k.Box(steel, V(ex, top + 0.05f, face - 1.68f), V(4.1f, 0.42f, 2.75f), 0, 0.5f, true, true); k.Box(dark, V(ex, top - 0.2f, face - 1.68f), V(3.6f, 0.1f, 2.4f), 0, 0.5f, false, true);
            LiftFoot(k, V(ex, 0, face), 2.05f, 3.1f, -1, stone, steel); k.Box(dark, V(ex, 0.045f, face - 1.55f), V(4, 0.03f, 3));
            k.Build(t, "Elevator frame", true, true);
            var g = new Kit(); g.Box(Shapes.Glow(Shapes.Hex(light)), V(ex, top - 0.27f, face - 1.68f), V(3.2f, 0.04f, 2.0f), 0, 0.5f, false, true); LampGlows.Add(g.Build(t, "Elevator cap light", false).GetComponentInChildren<Renderer>());
            var cab = GlassCab(t, "Scenic elevator", 2.9f, 2.1f, 2.85f, 0.97f, true); cab.localRotation = Quaternion.Euler(0, 180, 0); cab.localPosition = V(ex, 0.34f, face - 1.75f);
            TowerCabs.Add((cab, 0.34f, TowerHeight - 4.2f));
            var at = t.position; Solids.Add(new Rect(at.x + ex - 2.15f, at.z + face - 3.2f, 4.3f, 3.2f));
        }
    }

    public partial class Workplace
    {
        readonly Transform[] tallBody = new Transform[5], tallCrown = new Transform[5];
        Transform rails, cables; Light cabLamp; UnityEngine.UI.Text cabDigits; bool riding, streetDressed, cabDark; string digitsShown;

        /// The cab you ride in: glass on three sides, the doors toward the building.
        void BuildCab()
        {
            const float w = 2.94f, d = 2.44f; var cab = Town.GlassCab(root, "Elevator cab", w, d, 2.85f, CabGap, false); CabTransform = cab; cab.position = P(14, 0, 18.28f + d / 2);
            Transform Leaf(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); var k = new Kit { Chart = true }; Town.CabLeaf(k, Vector3.zero, CabGap + 0.036f); k.Build(t, name, false, true); return t; }
            CabDoorL = Leaf("Door L"); CabDoorR = Leaf("Door R"); CabDoors(0);
            // The cables it hangs on: as long as there is tower left above it.
            cables = new GameObject("Elevator cables").transform; cables.SetParent(cab, false); cables.localPosition = V(0, 3.1f, 0); var c = new Kit(); foreach (float x in new[] { -0.09f, -0.03f, 0.03f, 0.09f }) c.Tube(Shapes.Mat(Shapes.Hex("#33363B"), 0.4f), V(x, 0, 0), V(x, 1, 0), 0.008f, 4, false); c.Build(cables, "Cables", false, true);
            // One soft lamp, lit only while you ride after dark: by day it only put glare on the glass.
            cabLamp = new GameObject("Cab lamp").AddComponent<Light>(); cabLamp.transform.SetParent(cab, false); cabLamp.transform.localPosition = V(0, 2.3f, -0.2f); cabLamp.type = LightType.Point; cabLamp.range = 4; cabLamp.intensity = 0.6f; cabLamp.color = Shapes.Hex("#FFEBCB"); cabLamp.shadows = LightShadows.None; cabLamp.enabled = false;
            // The floor number over the doors.
            var go = new GameObject("Floor display", typeof(RectTransform)); go.transform.SetParent(cab, false); var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(50, 17); rt.localScale = Vector3.one * 0.01f; rt.localPosition = V(0, 2.66f, -d / 2 + 0.122f); rt.localRotation = Quaternion.Euler(0, 180, 0);
            cabDigits = Ui.Label("Number", rt, "L", Ui.SignSmall, new Color(1, 0.72f, 0.28f), true); cabDigits.font = Ui.SignFont; cabDigits.horizontalOverflow = HorizontalWrapMode.Overflow; Ui.Stretch(cabDigits.rectTransform, 0, 0, 0, 0); cabDigits.transform.localScale = Vector3.one * (13f / Ui.SignSmall);
            // The rails stand on the plaza and stay with the building, not with you.
            rails = Town.LiftRails(backdrop).transform; rails.localPosition = backdrop.InverseTransformPoint(P(14, 0.12f, 9));
        }

        const float CabGap = 0.97f;

        /// The tower you're in, seen from its own elevator. Made the first time you go into it.
        void WakeTower(int kind)
        {
            if (kind < 0) return;
            for (int i = 0; i < 5; i++) if (tallBody[i] != null && i != kind) { tallBody[i].gameObject.SetActive(false); tallCrown[i].gameObject.SetActive(false); }
            if (tallBody[kind] != null) return;
            var holder = new GameObject("Tower outside " + kind).transform; holder.SetParent(backdrop, false); holder.localPosition = rails.localPosition;
            Town.TallTower(holder, kind, out tallBody[kind], out tallCrown[kind]);
        }

        /// Cars in the street below, made the first time you go up.
        void DressStreet()
        {
            if (streetDressed) return; streetDressed = true; var c = backdrop.TransformPoint(rails.localPosition);
            int n = 0; foreach (var (x, z, yaw) in new[] { (-38f, 41f, 90f), (-20f, 41f, 90f), (6f, 41f, 90f), (30f, 41f, 90f), (-29f, 47f, 270f), (-6f, 47f, 270f), (22f, 47f, 270f), (47f, 47f, 270f), (5f, 66f, 0f), (11f, 79f, 180f), (-67f, 20f, 0f), (77f, 12f, 0f) }) GarageView.StandIn(backdrop, 5 + n * 7, n++, c + V(x, -0.1f, z), yaw);
        }

        void CableLength(float level) { if (cables != null) cables.localScale = V(1, Mathf.Max(0.2f, (25 - level) * Facade.Storey + 0.85f), 1); }

        /// The number over the doors, and the lamp.
        void CabShows(float level)
        {
            string now = Mathf.RoundToInt(level) <= 1 ? "L" : Mathf.RoundToInt(level) >= 25 ? "R" : Mathf.RoundToInt(level).ToString(); if (cabDigits != null && now != digitsShown) cabDigits.text = digitsShown = now;
            if (cabLamp != null) cabLamp.enabled = riding && cabDark;
        }
    }
}
